// SPDX-FileCopyrightText: 2016-2018, 2026 Christophe LEFEBVRE <https://github.com/ChrL73>
// SPDX-License-Identifier: AGPL-3.0-only

namespace MapDataProcessing
{
    internal class SuperposerArea
    {
        private readonly List<SuperposerSegment> _segmentList = new List<SuperposerSegment>();

        internal void AddSegment(SuperposerSegment segment) { _segmentList.Add(segment); }

        internal SuperposerPoint? GetNearestPoint(GeoPoint point, double threshold)
        {
            double dMin = threshold;
            int bestI = -1;

            int i, n = _segmentList.Count();
            for (i = 0; i < n; ++i)
            {
                double d = _segmentList[i].GetDistance(point);
                if (d < dMin)
                {
                    dMin = d;
                    bestI = i;
                }
            }

            if (bestI != -1)
            {
                return _segmentList[bestI].GetNearestExtremity(point);
            }

            return null;
        }
    }
}
