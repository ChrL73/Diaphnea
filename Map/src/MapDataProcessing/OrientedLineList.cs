// SPDX-FileCopyrightText: 2016-2018, 2026 Christophe LEFEBVRE <https://github.com/ChrL73>
// SPDX-License-Identifier: AGPL-3.0-only

namespace MapDataProcessing
{
    internal class OrientedLineList
    {
        private readonly List<OrientedPolygonLinePart> _lineList = new List<OrientedPolygonLinePart>();

        internal List<OrientedPolygonLinePart> LineList { get { return _lineList; } }
    }
}
