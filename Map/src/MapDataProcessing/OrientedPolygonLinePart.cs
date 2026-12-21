// SPDX-FileCopyrightText: 2016-2018, 2026 Christophe LEFEBVRE <https://github.com/ChrL73>
// SPDX-License-Identifier: AGPL-3.0-only

namespace MapDataProcessing
{
    internal class OrientedPolygonLinePart
    {
        private readonly PolygonLinePart _part;
        private readonly OrientationEnum _orientation;

        internal OrientedPolygonLinePart(PolygonLinePart part, OrientationEnum orientation)
        {
            _part = part;
            _orientation = orientation;
        }

        internal OrientationEnum Orientation { get { return _orientation; } }
        internal KmlFileData Line { get { return _part.Line; } }
        internal KmlFileData Point1 { get { return _orientation == OrientationEnum.DIRECT ? _part.Point1 : _part.Point2; } }
        internal KmlFileData Point2 { get { return _orientation == OrientationEnum.DIRECT ? _part.Point2 : _part.Point1; } }
        //internal int MapItemCppOffset { get { return _part.MapItemCppOffset; } }*/

        internal List<GeoPoint>? GetPointList(XmlResolution resolution)
        {
            List<GeoPoint>? points = _part.GetPointList(resolution);

            if (points == null)
            {
                MessageLogger.AddMessage(XmlLogLevelEnum.ERROR, $"Missing smoothed polygon line part '{_part.Line.Path}'");
                return null;
            }

            List<GeoPoint> list = new List<GeoPoint>(points);

            if (_orientation == OrientationEnum.INVERSE)
            {
                list.Reverse();
            }

            return list;
        }
    }
}
