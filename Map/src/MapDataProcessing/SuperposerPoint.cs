// SPDX-FileCopyrightText: 2016-2018, 2026 Christophe LEFEBVRE <https://github.com/ChrL73>
// SPDX-License-Identifier: AGPL-3.0-only

namespace MapDataProcessing
{
    internal class SuperposerPoint
    {
        private readonly List<GeoPoint> _line;
        private readonly int _i;

        internal SuperposerPoint(List<GeoPoint> line, int i)
        {
            _line = line;
            _i = i;
        }

        internal List<GeoPoint> Line { get { return _line; } }
        internal int I { get { return _i; } }
    }
}
