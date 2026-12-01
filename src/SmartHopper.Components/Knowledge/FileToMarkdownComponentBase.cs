/*
 * SmartHopper - AI-powered Grasshopper Plugin
 * Copyright (C) 2024-2026 Marc Roca Musach
 *
 * This library is free software; you can redistribute it and/or
 * modify it under the terms of the GNU Lesser General Public
 * License as published by the Free Software Foundation; either
 * version 3 of the License, or (at your option) any later version.
 *
 * This library is distributed in the hope that it will be useful,
 * but WITHOUT ANY WARRANTY; without even the implied warranty of
 * MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU
 * Lesser General Public License for more details.
 *
 * You should have received a copy of the GNU Lesser General Public License
 * along with this library; if not, see <https://www.gnu.org/licenses/lgpl-3.0.html>.
 */

using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Grasshopper.Kernel;
using Grasshopper.Kernel.Data;
using Grasshopper.Kernel.Types;
using Newtonsoft.Json.Linq;
using SmartHopper.Core.ComponentBase;
using SmartHopper.Core.DataTree;
using SmartHopper.Core.Grasshopper.AITools;
using SmartHopper.Core.Models;
using SmartHopper.Core.Parameters;
using SmartHopper.Core.Types;
using SmartHopper.DocumentProcessing;
using SmartHopper.ProviderSdk.AICall.Core.Interactions;
using SmartHopper.ProviderSdk.Diagnostics;
using SmartHopper.ProviderSdk.Documents;
using SmartHopper.ProviderSdk.Logging;

namespace SmartHopper.Components.Knowledge
{
    /// <summary>
    /// Shared base for the local file-to-Markdown components (<c>File To Markdown</c> and
    /// <c>File to AI</c>). Converts files through the <c>file2md</c> tool contract locally —
    /// no AI provider or model required — and emits the same four outputs on every component:
    /// <c>Markdown</c> (with <c>[Image N]</c> placeholders where embedded images were, N being
    /// the asset's 1-based position in that file's <c>Images</c> branch), <c>Rendered Pages</c>,
    /// <c>Images</c> and <c>Format</c>. Components that set <see cref="EmitInputPayload"/> also
    /// emit the packaged multimodal <c>Input &gt;</c> payload as their first output; packaging
    /// performs no provider call.
    /// </summary>
    public abstract class FileToMarkdownComponentBase : StatefulComponentBase
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="FileToMarkdownComponentBase"/> class.
        /// </summary>
        /// <param name="name">The component's display name.</param>
        /// <param name="nickname">The component's nickname.</param>
        /// <param name="description">Description of the component's functionality.</param>
        /// <param name="category">Category in the Grasshopper toolbar.</param>
        /// <param name="subCategory">Subcategory in the Grasshopper toolbar.</param>
        protected FileToMarkdownComponentBase(
            string name,
            string nickname,
            string description,
            string category,
            string subCategory)
            : base(name, nickname, description, category, subCategory)
        {
        }

        /// <summary>
        /// Gets a value indicating whether the component emits the packaged multimodal
        /// <c>Input &gt;</c> payload as its first output. Default is false — only the
        /// <c>File to AI</c> input adapter enables it.
        /// </summary>
        protected virtual bool EmitInputPayload => false;

        /// <inheritdoc/>
        protected override ProcessingOptions ComponentProcessingOptions => new ProcessingOptions
        {
            Topology = ProcessingTopology.ItemGraft,
            OnlyMatchingPaths = false,
            GroupIdenticalBranches = false,
        };

        /// <inheritdoc/>
        protected override void RegisterAdditionalInputParams(GH_Component.GH_InputParamManager pManager)
        {
            pManager.AddTextParameter("File Path", "F", "Local path(s) to the file(s) to convert.", GH_ParamAccess.tree);
            pManager.AddBooleanParameter("Remove Headers", "RH", "When true (default), removes repeating page headers and footers from PDF and DOCX files.", GH_ParamAccess.tree, true);
            pManager.AddTextParameter("Pages", "P", "Optional PDF page selection as a JSON array of unique 1-based page numbers (e.g. [1,3]). An empty string selects the whole document; an empty array is invalid.", GH_ParamAccess.tree, string.Empty);
            pManager.AddTextParameter("Region", "R", "Optional PDF detail region as a JSON object {page, x, y, width, height} with normalized top-left coordinates inside a selected page.", GH_ParamAccess.tree, string.Empty);
            pManager[pManager.ParamCount - 1].Optional = true;
            pManager[pManager.ParamCount - 2].Optional = true;
        }

        /// <inheritdoc/>
        protected override void RegisterAdditionalOutputParams(GH_Component.GH_OutputParamManager pManager)
        {
            if (this.EmitInputPayload)
            {
                pManager.AddParameter(
                    new AIInputPayloadParameter(),
                    "Input >",
                    ">",
                    "Packaged file content (Markdown + visual evidence) ready to wire into any AI output component's 'Input >' parameter.",
                    GH_ParamAccess.tree);
            }

            pManager.AddTextParameter("Markdown", "Md", "Converted file content in Markdown format. Each extracted embedded image is marked by a '[Image N]' placeholder matching its 1-based position in the Images output.", GH_ParamAccess.tree);
            pManager.AddParameter(new VersatileImageParameter(), "Rendered Pages", "Pgs", "Rendered page images of the document in document order, including any requested region crops (PDF sources).", GH_ParamAccess.tree);
            pManager.AddParameter(new VersatileImageParameter(), "Images", "Img", "Embedded image assets extracted from the document in document order; '[Image N]' placeholders in the Markdown output mark where each image was (connect to Image Viewer, Image to AI, or AI Image To Text).", GH_ParamAccess.tree);
            pManager.AddTextParameter("Format", "Fmt", "Detected source file format (e.g., pdf, docx, xlsx, html).", GH_ParamAccess.tree);
        }

        /// <inheritdoc/>
        protected override AsyncWorkerBase CreateWorker(Action<string> progressReporter)
        {
            return new FileToMarkdownWorker(this, this.AddRuntimeMessage, this.ComponentProcessingOptions);
        }

        /// <summary>
        /// Builds the ONE ordered multimodal source payload via the shared
        /// <see cref="DocumentEvidenceInteractionBuilder"/>: identity/coverage header,
        /// then each selected page's text followed by its model-visible renders/crops
        /// in page order, all under one TurnId with source provenance. No provider
        /// call happens while packaging; scanned pages with empty text still produce
        /// image-bearing payloads.
        /// </summary>
        private static AIInputPayload BuildInputPayload(File2MdToolResult converted, string filePath, string markdown)
        {
            var document = converted.Document;
            if (document != null)
            {
                var interactions = DocumentEvidenceInteractionBuilder.Build(document, markdown);
                return interactions.Count == 0 ? null : AIInputPayload.FromInteractions(interactions);
            }

            // Non-document sources (no pages): wrap the result in a neutral
            // page-less DocumentEvidence so the shared builder emits the same
            // one-TurnId source/provenance contract as PDF content.
            var neutral = new DocumentEvidence
            {
                DocumentId = "sha256-" + Convert.ToHexString(
                    SHA256.HashData(Encoding.UTF8.GetBytes(filePath + "\n" + (markdown ?? string.Empty))))
                    .ToLowerInvariant(),
                SourceName = filePath,
                Format = converted.Format,
                Images = converted.TypedImages,
                Coverage = new DocumentCoverage { IsComplete = true },
            };
            var built = DocumentEvidenceInteractionBuilder.Build(neutral, markdown);
            return built.Count == 0 ? null : AIInputPayload.FromInteractions(built);
        }

        private sealed class FileToMarkdownWorker : AsyncWorkerBase
        {
            private readonly FileToMarkdownComponentBase parent;
            private readonly ProcessingOptions processingOptions;
            private GH_Structure<GH_String> filePathTree;
            private GH_Structure<GH_String> removeHeadersTree;
            private GH_Structure<GH_String> pagesTree;
            private GH_Structure<GH_String> regionTree;
            private bool hasWork;

            private GH_Structure<GH_AIInputPayload> resultPayload;
            private GH_Structure<GH_String> resultMarkdown;
            private GH_Structure<GH_String> resultFormat;
            private GH_Structure<GH_VersatileImage> resultImages;
            private GH_Structure<GH_VersatileImage> resultRenderedPages;

            public FileToMarkdownWorker(
                FileToMarkdownComponentBase parent,
                Action<GH_RuntimeMessageLevel, string> addRuntimeMessage,
                ProcessingOptions processingOptions)
                : base(parent, addRuntimeMessage)
            {
                this.parent = parent;
                this.processingOptions = processingOptions;
            }

            /// <inheritdoc/>
            public override void GatherInput(IGH_DataAccess DA, out int dataCount)
            {
                this.filePathTree = new GH_Structure<GH_String>();
                DA.GetDataTree("File Path", out this.filePathTree);

                GH_Structure<GH_Boolean> removeTree;
                DA.GetDataTree("Remove Headers", out removeTree);

                this.removeHeadersTree = File2MdToolResult.ConvertBoolTreeToString(removeTree, "true");

                DA.GetDataTree("Pages", out this.pagesTree);
                DA.GetDataTree("Region", out this.regionTree);

                this.hasWork = this.filePathTree != null && this.filePathTree.PathCount > 0 && this.filePathTree.DataCount > 0;
                dataCount = this.hasWork ? this.filePathTree.DataCount : 0;

                this.resultPayload = new GH_Structure<GH_AIInputPayload>();
                this.resultMarkdown = new GH_Structure<GH_String>();
                this.resultFormat = new GH_Structure<GH_String>();
                this.resultImages = new GH_Structure<GH_VersatileImage>();
                this.resultRenderedPages = new GH_Structure<GH_VersatileImage>();
            }

            /// <inheritdoc/>
            public override async Task DoWorkAsync(CancellationToken token)
            {
                this.resultPayload = new GH_Structure<GH_AIInputPayload>();
                this.resultMarkdown = new GH_Structure<GH_String>();
                this.resultFormat = new GH_Structure<GH_String>();
                this.resultImages = new GH_Structure<GH_VersatileImage>();
                this.resultRenderedPages = new GH_Structure<GH_VersatileImage>();

                if (!this.hasWork)
                {
                    return;
                }

                try
                {
                    var inputTrees = new Dictionary<string, GH_Structure<GH_String>>
                    {
                        { "File Path", this.filePathTree },
                        { "RemoveHeaders", this.removeHeadersTree },
                        { "Pages", this.pagesTree ?? new GH_Structure<GH_String>() },
                        { "Region", this.regionTree ?? new GH_Structure<GH_String>() },
                    };

                    var resultTrees = await this.parent.RunProcessingAsync<GH_String>(
                        inputTrees,
                        async branchInputs => await this.ProcessItem(branchInputs, token).ConfigureAwait(false),
                        this.processingOptions,
                        token).ConfigureAwait(false);

                    if (this.parent.EmitInputPayload)
                    {
                        this.resultPayload = DataTreeProcessor.ExtractTypedTree<GH_AIInputPayload>(resultTrees, "Input >");
                    }

                    this.resultMarkdown = DataTreeProcessor.ExtractTypedTree<GH_String>(resultTrees, "Markdown");
                    this.resultFormat = DataTreeProcessor.ExtractTypedTree<GH_String>(resultTrees, "Format");
                    this.resultImages = DataTreeProcessor.ExtractTypedTree<GH_VersatileImage>(resultTrees, "Images");
                    this.resultRenderedPages = DataTreeProcessor.ExtractTypedTree<GH_VersatileImage>(resultTrees, "Rendered Pages");
                }
                catch (OperationCanceledException)
                {
                    this.CollectMessage(SHRuntimeMessageSeverity.Warning, "Operation was cancelled.");
                }
                catch (Exception ex)
                {
                    Logger.For<FileToMarkdownWorker>().Exception(ex, $"[FileToMarkdown] Error: {ex.Message}");
                    this.CollectMessage(SHRuntimeMessageSeverity.Error, ex.Message);
                }
            }

            private async Task<Dictionary<string, List<IGH_Goo>>> ProcessItem(Dictionary<string, List<GH_String>> branchInputs, CancellationToken token)
            {
                var emitPayload = this.parent.EmitInputPayload;
                var outputs = new Dictionary<string, List<IGH_Goo>>
                {
                    { "Markdown", new List<IGH_Goo>() },
                    { "Format", new List<IGH_Goo>() },
                    { "Images", new List<IGH_Goo>() },
                    { "Rendered Pages", new List<IGH_Goo>() },
                };

                if (emitPayload)
                {
                    outputs["Input >"] = new List<IGH_Goo>();
                }

                if (!branchInputs.TryGetValue("File Path", out var pathBranch) || pathBranch == null)
                {
                    return outputs;
                }

                var removeBranch = branchInputs.TryGetValue("RemoveHeaders", out var rh) ? rh : new List<GH_String>();
                var pagesBranch = branchInputs.TryGetValue("Pages", out var pg) ? pg : new List<GH_String>();
                var regionBranch = branchInputs.TryGetValue("Region", out var rg) ? rg : new List<GH_String>();

                var normalizedLists = DataTreeProcessor.NormalizeBranchLengths(
                    new List<List<GH_String>> { pathBranch, removeBranch, pagesBranch, regionBranch });
                pathBranch = normalizedLists[0];
                removeBranch = normalizedLists[1];
                pagesBranch = normalizedLists[2];
                regionBranch = normalizedLists[3];

                for (int i = 0; i < pathBranch.Count; i++)
                {
                    token.ThrowIfCancellationRequested();

                    var ghPath = pathBranch[i];
                    bool removeHeaders = bool.TryParse(removeBranch[i]?.Value, out var rhValue) ? rhValue : true;
                    var filePath = ghPath?.Value;

                    var outputsAdded = false;
                    List<int> pages = null;
                    DocumentRegionSelection region = null;
                    var pagesError = TryParseSelectionJson(pagesBranch[i]?.Value, DocumentSelectionJsonParser.TryParsePages, out pages);
                    var regionError = TryParseSelectionJson(regionBranch[i]?.Value, DocumentSelectionJsonParser.TryParseRegion, out region);
                    var selectionError = pagesError ?? regionError;

                    if (selectionError != null)
                    {
                        this.CollectMessage(SHRuntimeMessageSeverity.Error, $"{selectionError} (file: '{filePath}')", SHRuntimeMessageOrigin.Tool);
                    }
                    else if (ghPath == null || string.IsNullOrWhiteSpace(filePath))
                    {
                        // Empty path: emit aligned empty outputs, no message.
                    }
                    else
                    {
                        File2MdToolResult converted = null;
                        IReadOnlyList<SHRuntimeMessage> toolMessages = null;
                        try
                        {
                            (converted, toolMessages) = await File2MdToolResult.CallAsync(
                                filePath,
                                removeHeaders,
                                extractImages: true,
                                preserveFormatting: true,
                                preserveComments: true,
                                preserveFootnotes: true,
                                preserveEndnotes: true,
                                pages: pages,
                                region: region,
                                cancellationToken: token).ConfigureAwait(false);
                        }
                        catch (OperationCanceledException)
                        {
                            throw;
                        }
                        catch (Exception ex)
                        {
                            this.CollectMessage(SHRuntimeMessageSeverity.Warning, $"Error converting {filePath}: {ex.Message}");
                        }

                        if (converted == null)
                        {
                            // Surface the tool's own diagnostics (e.g. a locked/unreadable
                            // file) instead of hiding the reason behind a generic warning.
                            var surfaced = false;
                            foreach (var msg in toolMessages ?? Array.Empty<SHRuntimeMessage>())
                            {
                                if (msg == null)
                                {
                                    continue;
                                }

                                this.CollectMessage(msg.Severity, msg.Message, msg.Origin);
                                surfaced = true;
                            }

                            if (!surfaced)
                            {
                                this.CollectMessage(SHRuntimeMessageSeverity.Warning, $"Tool 'file2md' returned no result for '{filePath}'.", SHRuntimeMessageOrigin.Tool);
                            }
                        }
                        else
                        {
                            outputs["Markdown"].Add(new GH_String(converted.Markdown));
                            outputs["Format"].Add(new GH_String(converted.Format));

                            foreach (var img in converted.Images)
                            {
                                var kind = img.SourceReference?.Kind;
                                if (kind == SourceContentKind.Page || kind == SourceContentKind.Crop)
                                {
                                    outputs["Rendered Pages"].Add(new GH_VersatileImage(img));
                                }
                                else
                                {
                                    outputs["Images"].Add(new GH_VersatileImage(img));
                                }
                            }

                            if (emitPayload)
                            {
                                outputs["Input >"].Add(new GH_AIInputPayload(BuildInputPayload(converted, filePath, converted.Markdown)));
                            }

                            foreach (var w in converted.Warnings)
                            {
                                this.CollectMessage(SHRuntimeMessageSeverity.Warning, w, SHRuntimeMessageOrigin.Tool);
                            }

                            outputsAdded = true;
                        }
                    }

                    if (!outputsAdded)
                    {
                        // Keep every per-item output aligned on failures: empty text
                        // values and a null payload placeholder.
                        outputs["Markdown"].Add(new GH_String(string.Empty));
                        outputs["Format"].Add(new GH_String(string.Empty));
                        if (emitPayload)
                        {
                            outputs["Input >"].Add(new GH_AIInputPayload(null));
                        }
                    }
                }

                return outputs;
            }

            /// <summary>
            /// Parses an optional selection input (<c>Pages</c>/<c>Region</c>) into its typed
            /// value; an empty input stays null and invalid JSON returns the parser's error.
            /// </summary>
            private static string TryParseSelectionJson<T>(string raw, TryParseSelection<T> parser, out T selection)
            {
                selection = default;
                if (string.IsNullOrWhiteSpace(raw))
                {
                    return null;
                }

                JToken token;
                try
                {
                    token = JToken.Parse(raw);
                }
                catch (Exception ex)
                {
                    return $"Invalid selection JSON: {ex.Message}";
                }

                return parser(token, out selection, out var error) ? null : error;
            }

            private delegate bool TryParseSelection<T>(JToken token, out T selection, out string error);

            /// <inheritdoc/>
            public override void SetOutput(IGH_DataAccess DA, out string errorMessage)
            {
                if (this.parent.EmitInputPayload)
                {
                    this.parent.SetPersistentOutput("Input >", this.resultPayload ?? new GH_Structure<GH_AIInputPayload>(), DA);
                }

                this.parent.SetPersistentOutput("Markdown", this.resultMarkdown ?? new GH_Structure<GH_String>(), DA);
                this.parent.SetPersistentOutput("Rendered Pages", this.resultRenderedPages ?? new GH_Structure<GH_VersatileImage>(), DA);
                this.parent.SetPersistentOutput("Images", this.resultImages ?? new GH_Structure<GH_VersatileImage>(), DA);
                this.parent.SetPersistentOutput("Format", this.resultFormat ?? new GH_Structure<GH_String>(), DA);
                errorMessage = null;
            }
        }
    }
}
