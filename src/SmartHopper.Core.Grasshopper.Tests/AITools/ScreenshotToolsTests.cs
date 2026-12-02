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

namespace SmartHopper.Core.Grasshopper.Tests.AITools
{
    using System;
    using System.Collections.Generic;
    using System.Drawing;
    using System.IO;
    using System.Linq;
    using System.Text.Json.Nodes;
    using System.Threading.Tasks;
    using Json.Schema;
    using Newtonsoft.Json.Linq;
    using SmartHopper.Core.Grasshopper.AITools;
    using SmartHopper.Core.Grasshopper.Utils.Internal;
    using SmartHopper.Core.Types;
    using SmartHopper.Infrastructure.AICall.Tools;
    using SmartHopper.Infrastructure.AITools;
    using SmartHopper.Infrastructure.Mcp;
    using SmartHopper.ProviderSdk.AICall.Core.Returns;
    using Xunit;

    /// <summary>
    /// Tests screenshot encoding and projection through the existing MCP tool adapter without Rhino runtime access.
    /// </summary>
    public class ScreenshotToolsTests
    {
        [Fact]
        public void EncodeToBase64Png_ResizesWithinBoundsAndPreservesAspectRatio()
        {
            using var bitmap = new Bitmap(200, 100);

            var result = ImageCaptureUtilities.EncodeToBase64Png(bitmap, 100, 100);

            Assert.Equal(100, result.Width);
            Assert.Equal(50, result.Height);
            byte[] bytes = Convert.FromBase64String(result.ImageBase64);
            Assert.Equal(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }, bytes.Take(8).ToArray());
            using var stream = new MemoryStream(bytes);
            using var decoded = new Bitmap(stream);
            Assert.Equal(100, decoded.Width);
            Assert.Equal(50, decoded.Height);
        }

        [Fact]
        public void VersatileImage_FromBase64PreservesPngPayloadAndMimeType()
        {
            var image = VersatileImage.FromBase64("iVBORw0KGgo=", "image/png");

            Assert.Equal(VersatileImageKind.Base64, image.Kind);
            Assert.Equal("iVBORw0KGgo=", image.RawValue);
            Assert.Equal("image/png", image.MimeType);
        }

        [Fact]
        public void BuildDescriptors_ExposesScreenshotToolsAsReadOnlyThroughMcp()
        {
            var tools = BuildTools(new FakeCanvasCaptureService(), new FakeViewportCaptureService());
            var adapter = BuildAdapter(tools);

            var descriptors = adapter.BuildDescriptors();
            var canvas = descriptors.Single(tool => tool.Name == "canvas_screenshot");
            var viewport = descriptors.Single(tool => tool.Name == "viewport_screenshot");

            Assert.True(canvas.Annotations.ReadOnlyHint);
            Assert.False(canvas.Annotations.DestructiveHint);
            Assert.Contains("vision", canvas.Tags);
            Assert.Equal(1920, (int?)canvas.InputSchema["properties"]?["maxWidth"]?["default"]);
            Assert.Null(canvas.OutputSchema["properties"]?["imageBase64"]);
            Assert.DoesNotContain("imageBase64", canvas.OutputSchema["required"]?.Values<string>() ?? Enumerable.Empty<string>());
            Assert.True(viewport.Annotations.ReadOnlyHint);
            Assert.False(viewport.Annotations.DestructiveHint);
            Assert.Equal(1024, (int?)viewport.InputSchema["properties"]?["width"]?["default"]);
            Assert.Equal("string", (string?)viewport.InputSchema["properties"]?["viewName"]?["type"]);
        }

        [Fact]
        public async Task ExecuteAsync_CanvasScreenshotReturnsPngMetadataThroughMcp()
        {
            var canvasService = new FakeCanvasCaptureService();
            var tools = BuildTools(canvasService, new FakeViewportCaptureService());
            var adapter = BuildAdapter(tools);

            var result = await adapter.ExecuteAsync(
                "canvas_screenshot",
                new JObject { ["maxWidth"] = 800, ["maxHeight"] = 600 }).ConfigureAwait(false);

            Assert.False(result.IsError);
            Assert.Equal(800, canvasService.MaxWidth);
            Assert.Equal(600, canvasService.MaxHeight);
            Assert.Equal("canvas-png", (string?)result.Payload["imageBase64"]);
            Assert.Equal("image/png", (string?)result.Payload["mimeType"]);
            Assert.Equal("model", (string?)result.Payload["imageAudience"]);
            Assert.Equal(640, (int?)result.Payload["width"]);
            Assert.Equal(360, (int?)result.Payload["height"]);
        }

        [Fact]
        public async Task McpWire_CanvasScreenshotStructuredContentMatchesAdvertisedOutputSchema()
        {
            var tools = BuildTools(new ValidPngCanvasCaptureService(), new FakeViewportCaptureService());
            var adapter = BuildAdapter(tools);
            using var dispatcher = new JsonRpcDispatcher(new McpServerOptions(), adapter);
            var fileName = $"screenshot-schema-{Guid.NewGuid():N}.png";
            string? savedTo = null;

            try
            {
                var raw = await dispatcher.DispatchAsync(
                    "{\"jsonrpc\":\"2.0\",\"id\":1,\"method\":\"tools/call\",\"params\":{\"name\":\"canvas_screenshot\",\"arguments\":{\"maxWidth\":1280,\"maxHeight\":720,\"savePath\":\"" + fileName + "\"}}}").ConfigureAwait(false);

                var response = JObject.Parse(raw!);
                Assert.Equal(false, (bool?)response["result"]?["isError"]);
                Assert.Equal("image", (string?)response["result"]?["content"]?[0]?["type"]);
                Assert.False(string.IsNullOrWhiteSpace((string?)response["result"]?["content"]?[0]?["data"]));
                var structured = (JObject?)response["result"]?["structuredContent"];
                Assert.NotNull(structured);
                Assert.Null(structured!["imageBase64"]);
                savedTo = (string?)structured["savedTo"];
                Assert.False(string.IsNullOrWhiteSpace(savedTo));

                var descriptor = adapter.BuildDescriptors().Single(tool => tool.Name == "canvas_screenshot");
                AssertSchemaValid(descriptor.OutputSchema, structured);

                var inlineRaw = await dispatcher.DispatchAsync(
                    "{\"jsonrpc\":\"2.0\",\"id\":2,\"method\":\"tools/call\",\"params\":{\"name\":\"canvas_screenshot\",\"arguments\":{\"maxWidth\":1280,\"maxHeight\":720}}}").ConfigureAwait(false);
                var inlineResponse = JObject.Parse(inlineRaw!);
                Assert.Equal(false, (bool?)inlineResponse["result"]?["isError"]);
                Assert.Equal("image", (string?)inlineResponse["result"]?["content"]?[0]?["type"]);
                var inlineStructured = (JObject?)inlineResponse["result"]?["structuredContent"];
                Assert.NotNull(inlineStructured);
                Assert.Null(inlineStructured!["imageBase64"]);
                Assert.Null(inlineStructured["savedTo"]);
                AssertSchemaValid(descriptor.OutputSchema, inlineStructured);
            }
            finally
            {
                if (!string.IsNullOrWhiteSpace(savedTo) && File.Exists(savedTo))
                {
                    File.Delete(savedTo);
                }
            }
        }

        [Fact]
        public async Task ExecuteAsync_ViewportScreenshotReturnsResolvedViewThroughMcp()
        {
            var viewportService = new FakeViewportCaptureService();
            var tools = BuildTools(new FakeCanvasCaptureService(), viewportService);
            var adapter = BuildAdapter(tools);

            var result = await adapter.ExecuteAsync(
                "viewport_screenshot",
                new JObject { ["viewName"] = "Perspective", ["width"] = 900, ["height"] = 700 }).ConfigureAwait(false);

            Assert.False(result.IsError);
            Assert.Equal("Perspective", viewportService.ViewName);
            Assert.Equal(900, viewportService.Width);
            Assert.Equal(700, viewportService.Height);
            Assert.Equal("viewport-png", (string?)result.Payload["imageBase64"]);
            Assert.Equal("Perspective", (string?)result.Payload["viewName"]);
        }

        [Fact]
        public async Task ExecuteAsync_CaptureFailureReturnsMcpToolError()
        {
            var tools = BuildTools(new FailingCanvasCaptureService(), new FakeViewportCaptureService());
            var adapter = BuildAdapter(tools);

            var result = await adapter.ExecuteAsync("canvas_screenshot", new JObject()).ConfigureAwait(false);

            Assert.True(result.IsError);
            Assert.Contains("No active Grasshopper canvas", result.ErrorMessage, StringComparison.Ordinal);
        }

        [Fact]
        public async Task ExecuteAsync_RejectsOversizedDimensionsBeforeCapture()
        {
            var canvasService = new FakeCanvasCaptureService();
            var tools = BuildTools(canvasService, new FakeViewportCaptureService());
            var adapter = BuildAdapter(tools);

            var result = await adapter.ExecuteAsync(
                "canvas_screenshot",
                new JObject { ["maxWidth"] = ImageCaptureUtilities.MaximumDimension + 1 }).ConfigureAwait(false);

            Assert.True(result.IsError);
            Assert.Null(canvasService.MaxWidth);
            Assert.Contains("between 1 and 4096", result.ErrorMessage, StringComparison.Ordinal);
        }

        [Fact]
        public void BuildDescriptors_ExposesHiResToolAsReadOnlyThroughMcp()
        {
            var tools = BuildTools(new FakeCanvasCaptureService(), new FakeViewportCaptureService(), new FakeCanvasHiResCaptureService());
            var adapter = BuildAdapter(tools);

            var descriptors = adapter.BuildDescriptors();
            var hiRes = descriptors.Single(tool => tool.Name == "canvas_hi-res_screenshot");

            Assert.True(hiRes.Annotations.ReadOnlyHint);
            Assert.False(hiRes.Annotations.DestructiveHint);
            Assert.Contains("vision", hiRes.Tags);
            Assert.Equal("Canvas.Vision", tools["canvas_hi-res_screenshot"].Category);
            Assert.Equal(2.0, (double?)hiRes.InputSchema["properties"]?["scale"]?["default"]);
        }

        [Fact]
        public async Task ExecuteAsync_CanvasHiResMapsRequestAndReturnsPngThroughMcp()
        {
            var hiResService = new FakeCanvasHiResCaptureService();
            var tools = BuildTools(new FakeCanvasCaptureService(), new FakeViewportCaptureService(), hiResService);
            var adapter = BuildAdapter(tools);
            var guid = Guid.NewGuid();

            var result = await adapter.ExecuteAsync(
                "canvas_hi-res_screenshot",
                new JObject
                {
                    ["scope"] = "guids",
                    ["guids"] = new JArray(guid.ToString()),
                    ["padding"] = 30,
                    ["scale"] = 2.0,
                    ["background"] = "white",
                }).ConfigureAwait(false);

            Assert.False(result.IsError);
            var request = hiResService.Request;
            Assert.NotNull(request);
            Assert.Equal(CanvasHiResScope.Guids, request!.Scope);
            Assert.Equal(guid, Assert.Single(request.Guids));
            Assert.Equal(30f, request.Padding);
            Assert.Equal(2f, request.Scale);
            Assert.Equal(Color.White.ToArgb(), request.Background.ToArgb());
            Assert.Equal("hires-png", (string?)result.Payload["imageBase64"]);
            Assert.Equal("image/png", (string?)result.Payload["mimeType"]);
            Assert.Equal("display", (string?)result.Payload["imageAudience"]);
            Assert.Equal(2048, (int?)result.Payload["width"]);
        }

        [Fact]
        public async Task ExecuteAsync_CanvasHiResDefaultsScaleToTwo()
        {
            var hiResService = new FakeCanvasHiResCaptureService();
            var tools = BuildTools(new FakeCanvasCaptureService(), new FakeViewportCaptureService(), hiResService);
            var adapter = BuildAdapter(tools);

            var result = await adapter.ExecuteAsync(
                "canvas_hi-res_screenshot",
                new JObject { ["scope"] = "document" }).ConfigureAwait(false);

            Assert.False(result.IsError);
            Assert.NotNull(hiResService.Request);
            Assert.Equal(2f, hiResService.Request!.Scale);
        }

        [Fact]
        public async Task ExecuteAsync_CanvasHiResRejectsInvalidScope()
        {
            var tools = BuildTools(new FakeCanvasCaptureService(), new FakeViewportCaptureService(), new FakeCanvasHiResCaptureService());
            var adapter = BuildAdapter(tools);

            var result = await adapter.ExecuteAsync(
                "canvas_hi-res_screenshot",
                new JObject { ["scope"] = "bogus" }).ConfigureAwait(false);

            Assert.True(result.IsError);
            Assert.Contains("Unknown scope", result.ErrorMessage, StringComparison.Ordinal);
        }

        private static IReadOnlyDictionary<string, AITool> BuildTools(
            ICanvasCaptureService canvasService,
            IViewportCaptureService viewportService,
            ICanvasHiResCaptureService? hiResService = null)
        {
            return new Screenshots(canvasService, viewportService, hiResService)
                .GetTools()
                .ToDictionary(tool => tool.Name, StringComparer.Ordinal);
        }

        private static AIToolMcpAdapter BuildAdapter(IReadOnlyDictionary<string, AITool> tools)
        {
            Task<AIReturn> Execute(AIToolCall call)
            {
                return tools[call.GetToolCall().Name].Execute(call);
            }

            return new AIToolMcpAdapter(new McpServerOptions(), () => tools, Execute);
        }

        private static void AssertSchemaValid(JObject schemaJson, JObject instance)
        {
            var schema = JsonSchema.FromText(schemaJson.ToString());
            var instanceNode = JsonNode.Parse(instance.ToString());
            var evaluation = schema.Evaluate(instanceNode);
            Assert.True(evaluation.IsValid, "structuredContent does not satisfy the advertised MCP outputSchema");
        }

        private sealed class FakeCanvasCaptureService : ICanvasCaptureService
        {
            public int? MaxWidth { get; private set; }

            public int? MaxHeight { get; private set; }

            public Task<ImageCaptureResult> CaptureCanvasAsync(int? maxWidth, int? maxHeight)
            {
                this.MaxWidth = maxWidth;
                this.MaxHeight = maxHeight;
                return Task.FromResult(new ImageCaptureResult("canvas-png", 640, 360));
            }
        }

        private sealed class ValidPngCanvasCaptureService : ICanvasCaptureService
        {
            public Task<ImageCaptureResult> CaptureCanvasAsync(int? maxWidth, int? maxHeight)
            {
                const string onePixelPng = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==";
                return Task.FromResult(new ImageCaptureResult(onePixelPng, 1280, 543));
            }
        }

        private sealed class FakeViewportCaptureService : IViewportCaptureService
        {
            public string? ViewName { get; private set; }

            public int? Width { get; private set; }

            public int? Height { get; private set; }

            public Task<ImageCaptureResult> CaptureViewportAsync(string? viewName, int? width, int? height)
            {
                this.ViewName = viewName;
                this.Width = width;
                this.Height = height;
                return Task.FromResult(new ImageCaptureResult("viewport-png", 900, 600, viewName ?? "Perspective"));
            }
        }

        private sealed class FakeCanvasHiResCaptureService : ICanvasHiResCaptureService
        {
            public CanvasHiResCaptureRequest? Request { get; private set; }

            public Task<ImageCaptureResult> CaptureHiResAsync(CanvasHiResCaptureRequest request)
            {
                this.Request = request;
                return Task.FromResult(new ImageCaptureResult("hires-png", 2048, 1024));
            }
        }

        private sealed class FailingCanvasCaptureService : ICanvasCaptureService
        {
            public Task<ImageCaptureResult> CaptureCanvasAsync(int? maxWidth, int? maxHeight)
            {
                throw new InvalidOperationException("No active Grasshopper canvas is available.");
            }
        }
    }
}
