// SPDX-FileCopyrightText: 2027 Christophe LEFEBVRE <https://github.com/ChrL73>
// SPDX-License-Identifier: AGPL-3.0-only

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
            Assert.IsTrue(svgDocument.Descendants(ns + "path").Any());
        }
    }
}
