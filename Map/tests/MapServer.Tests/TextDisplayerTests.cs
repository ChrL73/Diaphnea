// SPDX-FileCopyrightText: 2027 Christophe LEFEBVRE <https://github.com/ChrL73>
// SPDX-License-Identifier: AGPL-3.0-only

using System.Text.Json;

namespace MapServer.Tests
{
    [TestClass]
    public sealed class TextDisplayerTests
    {
        [TestMethod]
        public async Task PointTextPlacement()
        {
            List<(string MessageType, string Json)> responses = await MapServerRunner.GetResponses("6 _France fr 800 600 0 n n n Antibes", 1401);

            Assert.HasCount(2, responses);
            Assert.AreEqual("6", responses[0].MessageType);
            Assert.AreEqual("7", responses[1].MessageType);

            using JsonDocument renderDocument = JsonDocument.Parse(responses[0].Json);

            double xFocus = renderDocument.RootElement.GetProperty("xFocus").GetDouble();
            double yFocus = renderDocument.RootElement.GetProperty("yFocus").GetDouble();
            double scale = renderDocument.RootElement.GetProperty("scale").GetDouble();

            using JsonDocument textDocument = JsonDocument.Parse(responses[1].Json);

            JsonElement root = textDocument.RootElement;
            JsonElement lines = root.GetProperty("t");

            Assert.AreEqual("Antibes", root.GetProperty("e").GetString());
            Assert.AreEqual(1, lines.GetArrayLength());
            Assert.AreEqual("Antibes", lines[0][0].GetString());
            Assert.AreEqual(81, root.GetProperty("look").GetInt32());
            Assert.IsTrue(root.GetProperty("s").GetInt32() > 0);

            double x1 = root.GetProperty("x1").GetDouble();
            double x2 = root.GetProperty("x2").GetDouble();
            double y1 = root.GetProperty("y1").GetDouble();
            double y2 = root.GetProperty("y2").GetDouble();

            // The text bounding box must have positive dimensions.
            Assert.IsTrue(x1 < x2);
            Assert.IsTrue(y1 < y2);

            // The text must be entirely inside the viewport.
            Assert.IsTrue(x1 >= xFocus - 400.0 / scale);
            Assert.IsTrue(x2 <= xFocus + 400.0 / scale);
            Assert.IsTrue(y1 >= yFocus - 300.0 / scale);
            Assert.IsTrue(y2 <= yFocus + 300.0 / scale);

            // The text must not cover the point center.
            Assert.IsTrue(x2 < xFocus || x1 > xFocus || y2 < yFocus || y1 > yFocus);
        }

        [TestMethod]
        public async Task LineTextPlacement()
        {
            List<(string MessageType, string Json)> responses = await MapServerRunner.GetResponses("6 _France fr 800 600 0 n n n Aulne", 1402);

            Assert.HasCount(2, responses);
            Assert.AreEqual("6", responses[0].MessageType);
            Assert.AreEqual("7", responses[1].MessageType);

            using JsonDocument renderDocument = JsonDocument.Parse(responses[0].Json);

            double xFocus = renderDocument.RootElement.GetProperty("xFocus").GetDouble();
            double yFocus = renderDocument.RootElement.GetProperty("yFocus").GetDouble();
            double scale = renderDocument.RootElement.GetProperty("scale").GetDouble();

            using JsonDocument textDocument = JsonDocument.Parse(responses[1].Json);

            JsonElement root = textDocument.RootElement;
            JsonElement lines = root.GetProperty("t");

            Assert.AreEqual("Aulne", root.GetProperty("e").GetString());
            Assert.AreEqual(1, lines.GetArrayLength());
            Assert.AreEqual("Aulne", lines[0][0].GetString());
            Assert.AreEqual(54, root.GetProperty("look").GetInt32());
            Assert.AreEqual(20, root.GetProperty("s").GetInt32());

            double x1 = root.GetProperty("x1").GetDouble();
            double x2 = root.GetProperty("x2").GetDouble();
            double y1 = root.GetProperty("y1").GetDouble();
            double y2 = root.GetProperty("y2").GetDouble();

            // The text bounding box must have positive dimensions.
            Assert.IsTrue(x1 < x2);
            Assert.IsTrue(y1 < y2);

            // The text must be entirely inside the viewport.
            Assert.IsTrue(x1 >= xFocus - 400.0 / scale);
            Assert.IsTrue(x2 <= xFocus + 400.0 / scale);
            Assert.IsTrue(y1 >= yFocus - 300.0 / scale);
            Assert.IsTrue(y2 <= yFocus + 300.0 / scale);
        }

        [TestMethod]
        public async Task PolygonTextPlacement()
        {
            List<(string MessageType, string Json)> responses = await MapServerRunner.GetResponses("6 _France fr 800 600 0 n n n 01", 1403);

            Assert.HasCount(2, responses);
            Assert.AreEqual("6", responses[0].MessageType);
            Assert.AreEqual("7", responses[1].MessageType);

            using JsonDocument renderDocument = JsonDocument.Parse(responses[0].Json);

            double xFocus = renderDocument.RootElement.GetProperty("xFocus").GetDouble();
            double yFocus = renderDocument.RootElement.GetProperty("yFocus").GetDouble();
            double scale = renderDocument.RootElement.GetProperty("scale").GetDouble();

            using JsonDocument textDocument = JsonDocument.Parse(responses[1].Json);

            JsonElement root = textDocument.RootElement;
            JsonElement lines = root.GetProperty("t");

            Assert.AreEqual("01", root.GetProperty("e").GetString());
            Assert.AreEqual(1, lines.GetArrayLength());
            Assert.AreEqual("Ain (01)", lines[0][0].GetString());
            Assert.AreEqual(15, root.GetProperty("look").GetInt32());
            Assert.AreEqual(21, root.GetProperty("s").GetInt32());

            double x1 = root.GetProperty("x1").GetDouble();
            double x2 = root.GetProperty("x2").GetDouble();
            double y1 = root.GetProperty("y1").GetDouble();
            double y2 = root.GetProperty("y2").GetDouble();

            // The text bounding box must have positive dimensions.
            Assert.IsTrue(x1 < x2);
            Assert.IsTrue(y1 < y2);

            // The text must be entirely inside the viewport.
            Assert.IsTrue(x1 >= xFocus - 400.0 / scale);
            Assert.IsTrue(x2 <= xFocus + 400.0 / scale);
            Assert.IsTrue(y1 >= yFocus - 300.0 / scale);
            Assert.IsTrue(y2 <= yFocus + 300.0 / scale);
        }

        [TestMethod]
        public async Task MultipleTextPlacement()
        {
            const int width = 1410;
            const int height = 907;

            string[] requestedElementIds =
            [
                "Bretagne", "22", "29", "35", "56",
                "Aulne", "Blavet", "Ille", "Rance", "Trieux", "Vilaine",
                "Quimper", "Rennes", "SaintBrieuc", "Vannes",
                "Brest", "Chateaulin", "Dinan", "Fougeres", "Guingamp",
                "Lannion", "Lorient", "Morlaix", "Pontivy", "Redon", "SaintMalo"
            ];

            List<(string MessageType, string Json)> responses =
                await MapServerRunner.GetResponses($"6 _France fr {width} {height} 0 n n n {string.Join(" ", requestedElementIds)}", 1404);

            foreach ((string messageType, string json) in responses)
            {
                Assert.IsTrue(messageType is "6" or "7" or "8", $"Unexpected response: {messageType} {json}");
            }

            Assert.AreEqual(1, responses.Count(response => response.MessageType == "6"));

            using JsonDocument renderDocument = JsonDocument.Parse(responses.Single(response => response.MessageType == "6").Json);

            double xFocus = renderDocument.RootElement.GetProperty("xFocus").GetDouble();
            double yFocus = renderDocument.RootElement.GetProperty("yFocus").GetDouble();
            double scale = renderDocument.RootElement.GetProperty("scale").GetDouble();

            double xMin = xFocus - 0.5 * width / scale;
            double xMax = xFocus + 0.5 * width / scale;
            double yMin = yFocus - 0.5 * height / scale;
            double yMax = yFocus + 0.5 * height / scale;

            List<(string ElementId, double X1, double X2, double Y1, double Y2)> textBoxes = [];
            HashSet<string> elementIds = [];

            foreach ((string messageType, string json) in responses)
            {
                if (messageType != "7")
                {
                    continue;
                }

                using JsonDocument document = JsonDocument.Parse(json);
                JsonElement root = document.RootElement;

                string elementId = root.GetProperty("e").GetString()!;

                Assert.IsTrue(requestedElementIds.Contains(elementId), $"Unexpected text for element {elementId}");

                Assert.IsTrue(elementIds.Add(elementId), $"Duplicate text for element {elementId}");

                double x1 = root.GetProperty("x1").GetDouble();
                double x2 = root.GetProperty("x2").GetDouble();
                double y1 = root.GetProperty("y1").GetDouble();
                double y2 = root.GetProperty("y2").GetDouble();

                // The text bounding box must have positive dimensions.
                Assert.IsTrue(x1 < x2, $"Invalid text width for {elementId}");
                Assert.IsTrue(y1 < y2, $"Invalid text height for {elementId}");

                // The text must be entirely inside the viewport.
                Assert.IsTrue(x1 >= xMin && x2 <= xMax && y1 >= yMin && y2 <= yMax, $"Text outside viewport for {elementId}");

                textBoxes.Add((elementId, x1, x2, y1, y2));
            }

            // At least 24 of the 26 requested elements must have a text.
            Assert.IsTrue(textBoxes.Count >= 24, $"Only {textBoxes.Count} texts were placed");

            // Bretagne is covered by selected departments, so its text must be removed.
            Assert.AreEqual(1, responses.Count(response => response.MessageType == "8"));
            using JsonDocument removeTextDocument = JsonDocument.Parse(responses.Single(response => response.MessageType == "8").Json);
            Assert.AreEqual("Bretagne", removeTextDocument.RootElement.GetProperty("e").GetString());
            Assert.IsFalse(elementIds.Contains("Bretagne"));

            // Text bounding boxes must not overlap.
            for (int i = 0; i < textBoxes.Count; ++i)
            {
                for (int j = i + 1; j < textBoxes.Count; ++j)
                {
                    bool overlap =
                        textBoxes[i].X1 < textBoxes[j].X2 &&
                        textBoxes[i].X2 > textBoxes[j].X1 &&
                        textBoxes[i].Y1 < textBoxes[j].Y2 &&
                        textBoxes[i].Y2 > textBoxes[j].Y1;

                    Assert.IsFalse(overlap, $"Overlapping texts: {textBoxes[i].ElementId} and {textBoxes[j].ElementId}");
                }
            }
        }

        [TestMethod]
        [DataRow("fr", "Rhin", 1405)]
        [DataRow("en", "Rhine", 1406)]
        public async Task MultilingualTextPlacement(string language, string expectedText, int seed)
        {
            List<(string MessageType, string Json)> responses = await MapServerRunner.GetResponses($"6 _France {language} 800 600 0 n n n Rhin", seed);

            Assert.HasCount(2, responses);
            Assert.AreEqual("6", responses[0].MessageType);
            Assert.AreEqual("7", responses[1].MessageType);

            using JsonDocument document = JsonDocument.Parse(responses[1].Json);

            JsonElement root = document.RootElement;
            JsonElement lines = root.GetProperty("t");

            Assert.AreEqual("Rhin", root.GetProperty("e").GetString());
            Assert.AreEqual(1, lines.GetArrayLength());
            Assert.AreEqual(expectedText, lines[0][0].GetString());
            Assert.AreEqual(54, root.GetProperty("look").GetInt32());
            Assert.AreEqual(13, root.GetProperty("s").GetInt32());
        }
    }
}
