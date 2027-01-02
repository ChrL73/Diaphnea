// SPDX-FileCopyrightText: 2027 Christophe LEFEBVRE <https://github.com/ChrL73>
// SPDX-License-Identifier: AGPL-3.0-only

using System.Globalization;
using System.Text.Json;
using System.Xml.Linq;

namespace MapServer.Tests
{
    [TestClass]
    public sealed class SvgTests
    {
        [TestMethod]
        public async Task PolygonSvgGeneration()
        {
            string output = await MapServerRunner.Run("svg 0 6 _France fr 800 600 0 n n n Bretagne", TimeSpan.FromSeconds(10));

            string[] parts = output.Split(' ', 4);

            Assert.HasCount(4, parts);
            Assert.AreEqual("svg", parts[0]);
            Assert.AreEqual("0", parts[1]);
            Assert.AreEqual("9", parts[2]);

            using JsonDocument document = JsonDocument.Parse(parts[3]);
            string svg = document.RootElement.GetProperty("svg").GetString()!;

            XDocument svgDocument = XDocument.Parse(svg);
            XNamespace ns = "http://www.w3.org/2000/svg";

            Assert.IsNotNull(svgDocument.Root);
            Assert.AreEqual(ns + "svg", svgDocument.Root.Name);
            Assert.AreEqual("800", svgDocument.Root.Attribute("width")?.Value);
            Assert.AreEqual("600", svgDocument.Root.Attribute("height")?.Value);

            XElement[] paths = svgDocument.Descendants(ns + "path").ToArray();

            XElement[] filledPaths = paths.Where(path => path.Attribute("style")!.Value.Contains("fill-rule:evenodd")).ToArray();

            Assert.HasCount(1, filledPaths);

            string fillStyle = filledPaths[0].Attribute("style")!.Value;

            Assert.IsTrue(fillStyle.Contains("fill:#e6f3e9", StringComparison.OrdinalIgnoreCase));
            Assert.IsTrue(fillStyle.Contains("fill-opacity:1"));
            Assert.IsTrue(fillStyle.Contains("stroke:none"));

            XElement[] contourPaths = paths.Except(filledPaths).ToArray();

            Assert.IsTrue(contourPaths.Length > 0);

            foreach (XElement path in contourPaths)
            {
                string style = path.Attribute("style")!.Value;

                Assert.IsTrue(style.Contains("fill:none"));
                Assert.IsTrue(style.Contains("stroke:#008020", StringComparison.OrdinalIgnoreCase));
                Assert.IsTrue(style.Contains("stroke-opacity:1"));
            }

            foreach (XElement path in paths)
            {
                string coordinates = path.Attribute("d")!.Value;

                Assert.IsTrue(coordinates.StartsWith("M "));
                Assert.IsTrue(coordinates.Contains("C "));
            }
        }

        [TestMethod]
        public async Task PointSvgGeneration()
        {
            string output = await MapServerRunner.Run("svg 0 6 _France fr 800 600 0 n n n Antibes", TimeSpan.FromSeconds(10));

            string[] parts = output.Split(' ', 4);

            Assert.HasCount(4, parts);
            Assert.AreEqual("svg", parts[0]);
            Assert.AreEqual("0", parts[1]);
            Assert.AreEqual("9", parts[2]);

            using JsonDocument document = JsonDocument.Parse(parts[3]);
            string svg = document.RootElement.GetProperty("svg").GetString()!;

            XDocument svgDocument = XDocument.Parse(svg);
            XNamespace ns = "http://www.w3.org/2000/svg";

            XElement[] circles = svgDocument.Descendants(ns + "circle").ToArray();

            Assert.HasCount(1, circles);
            Assert.IsFalse(svgDocument.Descendants(ns + "path").Any());

            XElement circle = circles[0];

            Assert.AreEqual(400.0, (double)circle.Attribute("cx")!, 0.001);
            Assert.AreEqual(300.0, (double)circle.Attribute("cy")!, 0.001);

            double scale = 1000.0 / 35.0;
            double sizeFactor = 1.25 / (0.5 + scale);
            double expectedRadius = 0.5 * 7.2 * scale * sizeFactor;

            Assert.AreEqual(expectedRadius, (double)circle.Attribute("r")!, 0.001);
            Assert.AreEqual(scale * sizeFactor, (double)circle.Attribute("stroke-width")!, 0.001);

            Assert.AreEqual("#c080ff", circle.Attribute("fill")!.Value.ToLowerInvariant());
            Assert.AreEqual("1", circle.Attribute("fill-opacity")!.Value);
            Assert.AreEqual("black", circle.Attribute("stroke")!.Value);
        }

        [TestMethod]
        [DataRow(1)]
        [DataRow(10)]
        public async Task LineSvgGeneration(int scale)
        {
            string output = await MapServerRunner.Run($"svg 0 6 _France fr 800 600 0 {scale} -485 -175 Aulne", TimeSpan.FromSeconds(10));

            string[] parts = output.Split(' ', 4);

            Assert.HasCount(4, parts);
            Assert.AreEqual("svg", parts[0]);
            Assert.AreEqual("0", parts[1]);
            Assert.AreEqual("9", parts[2]);

            using JsonDocument document = JsonDocument.Parse(parts[3]);
            string svg = document.RootElement.GetProperty("svg").GetString()!;

            XDocument svgDocument = XDocument.Parse(svg);
            XNamespace ns = "http://www.w3.org/2000/svg";

            XElement[] paths = svgDocument.Descendants(ns + "path").ToArray();

            Assert.HasCount(1, paths);

            XElement path = paths[0];

            Dictionary<string, string> style = path.Attribute("style")!.Value
                .Split(';')
                .Select(property => property.Split(':', 2))
                .ToDictionary(property => property[0], property => property[1]);

            Assert.AreEqual("none", style["fill"]);
            Assert.AreEqual("#0000ff", style["stroke"].ToLowerInvariant());
            Assert.AreEqual("1", style["stroke-opacity"]);
            Assert.AreEqual("round", style["stroke-linejoin"]);

            double sizeFactor = 1.25 / (0.5 + scale);
            double expectedWidth = 1.4 * scale * sizeFactor;

            double actualWidth = double.Parse(style["stroke-width"], CultureInfo.InvariantCulture);

            Assert.AreEqual(expectedWidth, actualWidth, 0.001);

            string coordinates = path.Attribute("d")!.Value;

            Assert.IsTrue(coordinates.StartsWith("M "));
            Assert.IsTrue(coordinates.Contains("C "));
        }

        [TestMethod]
        public async Task CustomColorsAreApplied()
        {
            string output = await MapServerRunner.Run("svg 0 6 _France fr 800 600 0 n n n Bretagne # 9 #ff0000 0.6 10 #00ff00 0.8 11 #7878ff 0.4", TimeSpan.FromSeconds(10));

            string[] parts = output.Split(' ', 4);

            Assert.HasCount(4, parts);
            Assert.AreEqual("svg", parts[0]);
            Assert.AreEqual("0", parts[1]);
            Assert.AreEqual("9", parts[2]);

            using JsonDocument document = JsonDocument.Parse(parts[3]);
            string svg = document.RootElement.GetProperty("svg").GetString()!;

            XDocument svgDocument = XDocument.Parse(svg);
            XNamespace ns = "http://www.w3.org/2000/svg";

            XElement[] paths = svgDocument.Descendants(ns + "path").ToArray();

            XElement[] filledPaths = paths.Where(path => path.Attribute("style")!.Value.Contains("fill-rule:evenodd")).ToArray();

            Assert.HasCount(1, filledPaths);

            string[] fillStyle = filledPaths[0].Attribute("style")!.Value.Split(';');

            Assert.IsTrue(fillStyle.Contains("fill:#7878ff"));
            Assert.IsTrue(fillStyle.Contains("fill-opacity:0.4"));

            XElement[] contourPaths = paths.Except(filledPaths).ToArray();

            Assert.IsTrue(contourPaths.Length > 0);

            foreach (XElement path in contourPaths)
            {
                string[] style = path.Attribute("style")!.Value.Split(';');

                Assert.IsTrue(style.Contains("stroke:#00ff00"));
                Assert.IsTrue(style.Contains("stroke-opacity:0.8"));
            }

            XElement[] texts = svgDocument.Descendants(ns + "text").ToArray();

            Assert.HasCount(1, texts);
            Assert.AreEqual("Bretagne", texts[0].Value);
            Assert.AreEqual("#ff0000", texts[0].Attribute("fill")!.Value);
            Assert.AreEqual("0.6", texts[0].Attribute("fill-opacity")!.Value);

            Assert.AreEqual("Liberation Sans, Arial, sans-serif",
            texts[0].Attribute("font-family")!.Value);
        }
    }
}
