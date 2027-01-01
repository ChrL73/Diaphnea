// SPDX-FileCopyrightText: 2026-2027 Christophe LEFEBVRE <https://github.com/ChrL73>
// SPDX-License-Identifier: AGPL-3.0-only

using System.Text.Json;

namespace MapServer.Tests
{
    [TestClass]
    public sealed class RenderTests
    {
        [TestMethod]
        [DataRow(0, 82, 701)]
        [DataRow(1, 85, 702)]
        [DataRow(2, 88, 703)]
        public async Task SinglePointWithAutomaticFraming(int lookIndex, int expectedLookId, int seed)
        {
            string json = await MapServerRunner.GetRenderResponseJson($"6 _France fr 800 600 {lookIndex} 0 - - Antibes", seed);

            using JsonDocument document = JsonDocument.Parse(json);
            JsonElement root = document.RootElement;

            JsonElement items = root.GetProperty("items");

            Assert.AreEqual(1, items.GetArrayLength());
            Assert.AreEqual(2, items[0].GetArrayLength());
            Assert.AreEqual(130, items[0][0].GetInt32());
            Assert.AreEqual(expectedLookId, items[0][1].GetInt32());

            Assert.AreEqual(356.383, root.GetProperty("xFocus").GetDouble(), 0.001);
            Assert.AreEqual(360.756, root.GetProperty("yFocus").GetDouble(), 0.001);
            Assert.AreEqual(1000.0 / 35.0, root.GetProperty("scale").GetDouble(), 0.0001);
        }

        [TestMethod]
        [DataRow(1, 350, 360, 711)]
        [DataRow(5, 360, 365, 712)]
        [DataRow(20, 350, 350, 713)]
        public async Task SinglePointWithExplicitFraming(int scale, int xFocus, int yFocus, int seed)
        {
            string json = await MapServerRunner.GetRenderResponseJson($"6 _France fr 800 600 0 {scale} {xFocus} {yFocus} Antibes", seed);

            using JsonDocument document = JsonDocument.Parse(json);
            JsonElement root = document.RootElement;

            JsonElement items = root.GetProperty("items");

            Assert.AreEqual(1, items.GetArrayLength());
            Assert.AreEqual(2, items[0].GetArrayLength());
            Assert.AreEqual(130, items[0][0].GetInt32());
            Assert.AreEqual(82, items[0][1].GetInt32());

            Assert.AreEqual((double)xFocus, root.GetProperty("xFocus").GetDouble());
            Assert.AreEqual((double)yFocus, root.GetProperty("yFocus").GetDouble());
            Assert.AreEqual((double)scale, root.GetProperty("scale").GetDouble());
        }

        [TestMethod]
        [DataRow(20, 410, 360, 721)] // Left
        [DataRow(20, 300, 360, 722)] // Right
        [DataRow(20, 356, 420, 723)] // Above
        [DataRow(20, 356, 300, 724)] // Below
        public async Task PointOutsideViewportIsExcluded(int scale, int xFocus, int yFocus, int seed)
        {
            string json = await MapServerRunner.GetResponseJson($"6 _France fr 800 600 0 {scale} {xFocus} {yFocus} Antibes", "6", seed);

            using JsonDocument document = JsonDocument.Parse(json);
            JsonElement root = document.RootElement;

            Assert.AreEqual(0, root.GetProperty("items").GetArrayLength());

            Assert.AreEqual((double)xFocus, root.GetProperty("xFocus").GetDouble());
            Assert.AreEqual((double)yFocus, root.GetProperty("yFocus").GetDouble());
            Assert.AreEqual((double)scale, root.GetProperty("scale").GetDouble());
        }

        [TestMethod]
        [DataRow(20, 378, 360, 731)] // Left
        [DataRow(20, 335, 360, 732)] // Right
        [DataRow(20, 356, 377, 733)] // Above
        [DataRow(20, 356, 345, 734)] // Below
        public async Task PointOutsideViewportButInsideExtendedAreaReturnsRemoveText(int scale, int xFocus, int yFocus, int seed)
        {
            List<(string MessageType, string Json)> responses = await MapServerRunner.GetResponses($"6 _France fr 800 600 0 {scale} {xFocus} {yFocus} Antibes", seed);

            Assert.HasCount(2, responses);
            Assert.AreEqual("8", responses[0].MessageType);

            using JsonDocument removeTextDocument = JsonDocument.Parse(responses[0].Json);
            Assert.AreEqual("Antibes", removeTextDocument.RootElement.GetProperty("e").GetString());

            Assert.AreEqual("6", responses[1].MessageType);

            using JsonDocument renderDocument = JsonDocument.Parse(responses[1].Json);
            JsonElement root = renderDocument.RootElement;

            JsonElement items = root.GetProperty("items");

            Assert.AreEqual(1, items.GetArrayLength());
            Assert.AreEqual(2, items[0].GetArrayLength());
            Assert.AreEqual(130, items[0][0].GetInt32());
            Assert.AreEqual(82, items[0][1].GetInt32());

            Assert.AreEqual((double)xFocus, root.GetProperty("xFocus").GetDouble());
            Assert.AreEqual((double)yFocus, root.GetProperty("yFocus").GetDouble());
            Assert.AreEqual((double)scale, root.GetProperty("scale").GetDouble());
        }

        [TestMethod]
        public async Task UnknownLanguageReturnsRemoveTextAndError()
        {
            List<(string MessageType, string Json)> responses = await MapServerRunner.GetResponses("6 _France unknown 800 600 0 0 - - Antibes", 741);

            Assert.HasCount(3, responses);

            Assert.AreEqual("8", responses[0].MessageType);
            using JsonDocument removeTextDocument = JsonDocument.Parse(responses[0].Json);
            Assert.AreEqual("Antibes", removeTextDocument.RootElement.GetProperty("e").GetString());

            Assert.AreEqual("6", responses[1].MessageType);
            using JsonDocument renderDocument = JsonDocument.Parse(responses[1].Json);

            JsonElement items = renderDocument.RootElement.GetProperty("items");

            Assert.AreEqual(1, items.GetArrayLength());
            Assert.AreEqual(2, items[0].GetArrayLength());
            Assert.AreEqual(130, items[0][0].GetInt32());
            Assert.AreEqual(82, items[0][1].GetInt32());

            Assert.AreEqual("10", responses[2].MessageType);
            using JsonDocument errorDocument = JsonDocument.Parse(responses[2].Json);
            Assert.AreEqual(12, errorDocument.RootElement.GetProperty("error").GetInt32());
            Assert.AreEqual("Unknown language id ('unknown') in RENDER request", errorDocument.RootElement.GetProperty("message").GetString());
        }

        [TestMethod]
        [DataRow("06 PACA", 751)]
        [DataRow("PACA 06", 752)]
        public async Task CoveredElementReturnsRemoveText(string elementIds, int seed)
        {
            List<(string MessageType, string Json)> responses = await MapServerRunner.GetRenderResponses($"6 _France fr 800 600 0 1 350 360 {elementIds}", seed);

            Assert.HasCount(2, responses);

            Assert.AreEqual("8", responses[0].MessageType);
            using JsonDocument removeTextDocument = JsonDocument.Parse(responses[0].Json);
            Assert.AreEqual("PACA", removeTextDocument.RootElement.GetProperty("e").GetString());

            Assert.AreEqual("6", responses[1].MessageType);
            using JsonDocument renderDocument = JsonDocument.Parse(responses[1].Json);
            JsonElement items = renderDocument.RootElement.GetProperty("items");
            Assert.IsTrue(items.EnumerateArray().Any(item => item[1].GetInt32() == 11), "The region fill is missing");
            Assert.IsTrue(items.EnumerateArray().Any(item => item[1].GetInt32() == 17), "The department fill is missing");
        }

        [TestMethod]
        [DataRow("Antibes", 761)] // Point
        [DataRow("Aveyron", 763)] // Line
        [DataRow("06", 765)] // Polygon
        public async Task DuplicateElementsAreRenderedOnce(string elementId, int seed)
        {
            string expectedJson = await MapServerRunner.GetRenderResponseJson($"6 _France fr 800 600 0 0 - - {elementId}", seed);
            string actualJson = await MapServerRunner.GetRenderResponseJson($"6 _France fr 800 600 0 0 - - {elementId} {elementId} {elementId}", seed + 1);

            using JsonDocument expected = JsonDocument.Parse(expectedJson);
            using JsonDocument actual = JsonDocument.Parse(actualJson);

            Assert.IsTrue(expected.RootElement.GetProperty("items").GetArrayLength() > 0);
            Assert.IsTrue(JsonElement.DeepEquals(expected.RootElement, actual.RootElement));
        }

        [TestMethod]
        [DataRow("06", 16, 771)]
        [DataRow("PACA", 10, 772)]
        [DataRow("06 PACA", 10, 773)]
        [DataRow("PACA 06", 10, 774)]
        public async Task SharedPolygonBoundaryIsRenderedOnceWithExpectedLook(string elementIds, int expectedLookId, int seed)
        {
            List<(string MessageType, string Json)> responses = await MapServerRunner.GetRenderResponses($"6 _France fr 800 600 0 1 350 360 {elementIds}", seed);

            string json = responses.Single(response => response.MessageType == "6").Json;
            using JsonDocument document = JsonDocument.Parse(json);

            JsonElement items = document.RootElement.GetProperty("items");
            JsonElement[] boundaryItems = items.EnumerateArray().Where(item => item[0].GetInt32() == 524).ToArray();

            Assert.HasCount(1, boundaryItems);
            Assert.AreEqual(3, boundaryItems[0].GetArrayLength());
            Assert.AreEqual(expectedLookId, boundaryItems[0][1].GetInt32());
        }

        [TestMethod]
        [DataRow("1", 4, 781)]
        [DataRow("1.25", 3, 782)]
        [DataRow("2", 3, 783)]
        [DataRow("2.5", 2, 784)]
        [DataRow("4", 2, 785)]
        [DataRow("5", 1, 786)]
        [DataRow("8", 1, 787)]
        [DataRow("10", 0, 788)]
        [DataRow("20", 0, 789)]
        public async Task ResolutionDependsOnScale(string scale, int expectedResolutionIndex, int seed)
        {
            string json = await MapServerRunner.GetRenderResponseJson($"6 _France fr 800 600 0 {scale} 356 360 06 Antibes", seed);

            using JsonDocument document = JsonDocument.Parse(json);
            JsonElement items = document.RootElement.GetProperty("items");
            JsonElement polygon = items.EnumerateArray().Single(item => item[0].GetInt32() == 19);
            JsonElement point = items.EnumerateArray().Single(item => item[0].GetInt32() == 130);

            Assert.AreEqual(2, point.GetArrayLength());
            Assert.AreEqual(3, polygon.GetArrayLength());

            foreach (JsonElement item in items.EnumerateArray())
            {
                if (item[0].GetInt32() != 130)
                {
                    Assert.AreEqual(3, item.GetArrayLength());
                    Assert.AreEqual(expectedResolutionIndex, item[2].GetInt32());
                }
            }
        }

        [TestMethod]
        [DataRow("_France fr 800 600 0 0 - -", 10, "Not enough tokens in RENDER request (11 tokens, 12 expected)", 791)]
        [DataRow("_France fr abc 600 0 0 - - Antibes", 11, "Incorrect 'widthInPixels' parameter ('abc') in RENDER request (int expected)", 792)]
        [DataRow("_France fr 0 600 0 0 - - Antibes", 11, "Incorrect 'widthInPixels' parameter ('0') in RENDER request (1 <= widthInPixels < 10000 expected)", 793)]
        [DataRow("_France fr 800 abc 0 0 - - Antibes", 11, "Incorrect 'heightInPixels' parameter ('abc') in RENDER request (int expected)", 794)]
        [DataRow("_France fr 800 10000 0 0 - - Antibes", 11, "Incorrect 'heightInPixels' parameter ('10000') in RENDER request (1 <= heightInPixels < 10000 expected)", 795)]
        [DataRow("_France fr 800 600 abc 0 - - Antibes", 11, "Incorrect 'lookIndex' parameter ('abc') in RENDER request (int expected)", 796)]
        [DataRow("_France fr 800 600 -1 0 - - Antibes", 11, "Incorrect 'lookIndex' parameter ('-1') in RENDER request (index must be positive or zero)", 797)]
        public async Task InvalidRenderRequestReturnsError(string parameters, int errorCode, string errorMessage, int seed)
        {
            string json = await MapServerRunner.GetResponseJson($"6 {parameters}", "10", seed);

            string expectedJson = JsonSerializer.Serialize(new
            {
                error = errorCode,
                message = errorMessage
            });

            using JsonDocument expected = JsonDocument.Parse(expectedJson);
            using JsonDocument actual = JsonDocument.Parse(json);

            Assert.IsTrue(JsonElement.DeepEquals(expected.RootElement, actual.RootElement));
        }

        [TestMethod]
        [DataRow("Antibes Unknown1", true, 801)]
        [DataRow("Unknown1 Antibes", true, 803)]
        [DataRow("Unknown1", false, 805)]
        [DataRow("Unknown1 Unknown2", false, 807)]
        public async Task UnknownElementsAreHandledCorrectly(string elementIds, bool containsKnownElement, int seed)
        {
            const string requestPrefix = "6 _France fr 800 600 0 0 - -";

            if (containsKnownElement)
            {
                string expected = await MapServerRunner.GetRenderResponseJson($"{requestPrefix} Antibes", seed);
                string actual = await MapServerRunner.GetRenderResponseJson($"{requestPrefix} {elementIds}", seed + 1);

                Assert.AreEqual(expected, actual);
            }
            else
            {
                List<(string MessageType, string Json)> responses = await MapServerRunner.GetResponses($"{requestPrefix} {elementIds}", seed);

                Assert.HasCount(1, responses);
                Assert.AreEqual("10", responses[0].MessageType);

                using JsonDocument document = JsonDocument.Parse(responses[0].Json);

                Assert.AreEqual(12, document.RootElement.GetProperty("error").GetInt32());
                Assert.AreEqual($"All element ids are unknown ('{elementIds}') in RENDER request", document.RootElement.GetProperty("message").GetString());
            }
        }

        [TestMethod]
        [DataRow(3, "Paris Antibes", "Paris Antibes", 811)]
        [DataRow(4, "Paris Antibes", "Paris", 813)]
        [DataRow(6, "Paris Antibes", "Paris Antibes", 815)]
        [DataRow(3, "-Paris Antibes", "Antibes", 817)]
        [DataRow(0, "-Paris Antibes", "Paris Antibes", 819)]
        public async Task FramingLevelIsRespected(int framingLevel, string elementIds, string referenceElementIds, int seed)
        {
            string expectedJson = await MapServerRunner.GetRenderResponseJson($"6 _France fr 800 600 0 0 - - {referenceElementIds}", seed);
            string actualJson = await MapServerRunner.GetRenderResponseJson($"6 _France fr 800 600 0 {framingLevel} - - {elementIds}", seed + 1);

            using JsonDocument expected = JsonDocument.Parse(expectedJson);
            using JsonDocument actual = JsonDocument.Parse(actualJson);

            foreach (string property in new[] { "xFocus", "yFocus", "scale" })
            {
                Assert.AreEqual(expected.RootElement.GetProperty(property).GetDouble(), actual.RootElement.GetProperty(property).GetDouble(), $"Unexpected {property}");
            }
        }
    }
}
