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

namespace SmartHopper.Core.Grasshopper.Tests.Converters
{
    using System.Collections.Generic;
    using SmartHopper.Core.Grasshopper.Converters;
    using SmartHopper.Core.Types;
    using SmartHopper.ProviderSdk.AICall.Core.Interactions;
    using Xunit;

    /// <summary>
    /// Unit tests for <see cref="MarkdownStyleCleanup"/>, <see cref="MarkdownListRenumberer"/>
    /// and <see cref="MarkdownImagePlaceholders"/>.
    /// </summary>
    public class MarkdownPostProcessingTests
    {
        [Fact]
        public void Cleanup_RemovesBlankLineBeforeNestedOrderedListStart()
        {
            const string input =
                "1. `h1` Beetles\n" +
                "   1. `h2` Etymology\n" +
                "   2. `h2` Distribution and Diversity\n" +
                "   3. `h2` Evolution\n" +
                "\n" +
                "      1. `h3` Late Paleozoic\n" +
                "      2. `h3` Jurassic\n";

            const string expected =
                "1. `h1` Beetles\n" +
                "   1. `h2` Etymology\n" +
                "   2. `h2` Distribution and Diversity\n" +
                "   3. `h2` Evolution\n" +
                "      1. `h3` Late Paleozoic\n" +
                "      2. `h3` Jurassic";

            string actual = MarkdownStyleCleanup.Cleanup(input);
            Assert.Equal(expected, actual);
        }

        [Fact]
        public void Cleanup_KeepsBlankLineBetweenParagraphAndNestedList()
        {
            const string input =
                "1. Item\n" +
                "   Paragraph in item.\n" +
                "\n" +
                "   1. Nested item\n";

            string actual = MarkdownStyleCleanup.Cleanup(input);
            Assert.Contains("Paragraph in item.", actual);
            Assert.Contains("   1. Nested item", actual);
        }

        [Fact]
        public void Cleanup_KeepsBlankLineBetweenTopLevelLists()
        {
            const string input =
                "1. First item\n" +
                "\n" +
                "1. New list starts here\n";

            string actual = MarkdownStyleCleanup.Cleanup(input);
            Assert.Contains("1. First item", actual);
            Assert.Contains("1. New list starts here", actual);
        }

        [Fact]
        public void Renumberer_RenumberesConsecutiveOrderedItems()
        {
            const string input =
                "1. A\n" +
                "1. B\n" +
                "1. C\n";

            string actual = MarkdownListRenumberer.Renumber(input);
            Assert.Equal("1. A\n2. B\n3. C\n", actual);
        }

        [Fact]
        public void Renumberer_PreservesSingleItemNumber()
        {
            const string input = "3. Results";

            string actual = MarkdownListRenumberer.Renumber(input);
            Assert.Equal("3. Results", actual);
        }

        [Fact]
        public void Renumberer_PreservesListStartingAboveOne()
        {
            const string input =
                "2. A\n" +
                "3. B\n" +
                "4. C";

            string actual = MarkdownListRenumberer.Renumber(input);
            Assert.Equal(input, actual);
        }

        [Fact]
        public void Renumberer_RenumbersNonSequentialKeepingStart()
        {
            const string input =
                "2. A\n" +
                "5. B\n" +
                "9. C";

            string actual = MarkdownListRenumberer.Renumber(input);
            Assert.Equal("2. A\n3. B\n4. C", actual);
        }

        [Fact]
        public void Renumberer_NewRunAfterContentKeepsOwnStart()
        {
            const string input =
                "1. A\n" +
                "Some paragraph.\n" +
                "5. B";

            string actual = MarkdownListRenumberer.Renumber(input);
            Assert.Equal(input, actual);
        }

        [Fact]
        public void Renumberer_PreservesNestedSequentialRun()
        {
            const string input =
                "1. A\n" +
                "   7. x\n" +
                "   8. y\n" +
                "2. B";

            string actual = MarkdownListRenumberer.Renumber(input);
            Assert.Equal(input, actual);
        }

        [Fact]
        public void Placeholders_AppendsMarkerForEmbeddedImageWithoutOne()
        {
            var images = new List<VersatileImage> { EmbeddedImage() };

            string actual = MarkdownImagePlaceholders.EnsurePlaceholders("Some text.", images);

            Assert.Equal("Some text.\n\n[Image 1]", actual);
        }

        [Fact]
        public void Placeholders_LeavesExistingMarkerUntouched()
        {
            var images = new List<VersatileImage> { EmbeddedImage() };
            const string markdown = "Some text.\n\n[Image 1]";

            Assert.Equal(markdown, MarkdownImagePlaceholders.EnsurePlaceholders(markdown, images));
        }

        [Fact]
        public void Placeholders_SkipsRenderedPagesAndCrops()
        {
            var images = new List<VersatileImage>
            {
                RenderedImage(SourceContentKind.Page),
                EmbeddedImage(),
                RenderedImage(SourceContentKind.Crop),
                EmbeddedImage(),
            };

            string actual = MarkdownImagePlaceholders.EnsurePlaceholders("Some text.", images);

            Assert.Equal("Some text.\n\n[Image 1]\n\n[Image 2]", actual);
        }

        [Fact]
        public void Placeholders_NoEmbeddedImagesReturnsMarkdownUnchanged()
        {
            const string markdown = "Some text.";

            Assert.Equal(markdown, MarkdownImagePlaceholders.EnsurePlaceholders(markdown, null));
            Assert.Equal(markdown, MarkdownImagePlaceholders.EnsurePlaceholders(markdown, new List<VersatileImage>()));
            Assert.Equal(
                markdown,
                MarkdownImagePlaceholders.EnsurePlaceholders(
                    markdown,
                    new List<VersatileImage> { RenderedImage(SourceContentKind.Page) }));
        }

        private static VersatileImage EmbeddedImage()
        {
            return VersatileImage.FromExtractedDocument(
                base64Data: "aW1hZ2VkYXRh",
                mimeType: "image/png",
                id: "img",
                context: "Document",
                pageOrSlide: 0,
                sourceDocument: "test.pdf");
        }

        private static VersatileImage RenderedImage(SourceContentKind kind)
        {
            return VersatileImage.FromExtractedDocument(
                base64Data: "aW1hZ2VkYXRh",
                mimeType: "image/png",
                id: "page-render",
                context: "Page 1",
                pageOrSlide: 1,
                sourceDocument: "test.pdf",
                source: new SourceContentReference
                {
                    DocumentId = "sha256-abc",
                    SourceName = "test.pdf",
                    PageNumber = 1,
                    AssetId = "page-1-render",
                    Kind = kind,
                });
        }
    }
}
