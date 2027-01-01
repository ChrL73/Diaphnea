// SPDX-License-Identifier: AGPL-3.0-only
// SPDX-FileCopyrightText: 2026 BillKindCode <https://github.com/BillKindCode>

namespace MapDataProcessing.Tests
{
    [TestClass]
    [DoNotParallelize]
    public sealed class LineSuperposerTests
    {
        [TestMethod]
        public void SuperposeLineMatchesPointsNearTheMiddleOfLongSegments()
        {
            GeoPoint.Reset();
            try
            {
                // The line spans 50 unit cells. Its interior points lie just across
                // the Y and Z cell boundaries from the reference segments.
                List<GeoPoint> reference = [new(5, 2, 2), new(25, 2, 2), new(45, 2, 2)];
                List<GeoPoint> line =
                [
                    new(0, 0, 0),
                    new(5, 1.95, 1.95),
                    new(15, 1.95, 1.95),
                    new(25, 1.95, 1.95),
                    new(35, 1.95, 1.95),
                    new(45, 1.95, 1.95),
                    new(50, 5, 5)
                ];

                LineSuperposer superposer = new LineSuperposer();
                superposer.AddReferenceLine(reference);
                Assert.AreEqual(0, superposer.ClassifySegments(0.1));

                superposer.SuperposeLine(line);

                Assert.HasCount(5, line);
                Assert.AreSame(reference[1], line[2]);
            }
            finally
            {
                GeoPoint.Reset();
            }
        }
    }
}
