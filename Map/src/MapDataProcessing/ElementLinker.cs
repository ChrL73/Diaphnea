// SPDX-FileCopyrightText: 2016-2018, 2026 Christophe LEFEBVRE <https://github.com/ChrL73>
// SPDX-License-Identifier: AGPL-3.0-only

namespace MapDataProcessing
{
    internal class ElementLinker
    {
        internal XmlResolution? Resolution { get; set; }
        internal XmlProjectionEnum? Projection { get; set; }
        internal double LinePointLinkThreshold { get; set; }

        private double _yMin = Double.MaxValue;
        private double _yMax = Double.MinValue;
        private const int BandCount = 5000;
        private const int Digits = 4;
        private readonly double _dy1 = 0.3 * Math.Pow(10.0, -Digits);
        private readonly double _dy2 = 0.6 * Math.Pow(10.0, -Digits);

        private readonly Dictionary<string, MapElement> _elementDictionary = new Dictionary<string, MapElement>();
        private readonly List<LinkerSegment> _segmentList = new List<LinkerSegment>();
        private readonly List<LinkerSegment>[] _segmentArray = new List<LinkerSegment>[BandCount];
        private readonly Dictionary<LineMapElement, HashSet<LineMapElement>> _attachmentDictionary = new Dictionary<LineMapElement, HashSet<LineMapElement>>();
        private readonly Dictionary<LineMapElement, LineMapElement> _downstreamDictionary = new Dictionary<LineMapElement, LineMapElement>();
        private readonly Dictionary<PolygonMapElement, HashSet<PolygonMapElement>> _neighborPolygonDictionary = new Dictionary<PolygonMapElement, HashSet<PolygonMapElement>>();

        internal void AddElement(string id, MapElement element)
        {
            _elementDictionary.Add(id, element);
        }

        internal int AddPolygon(PolygonMapElement element)
        {
            if (Resolution == null)
            {
                MessageLogger.AddMessage(XmlLogLevelEnum.ERROR, "Resolution is null in ElementLinker");
                return -1;
            }

            if (Projection == null)
            {
                MessageLogger.AddMessage(XmlLogLevelEnum.ERROR, "Projection is null in ElementLinker");
                return -1;
            }

            List<GeoPoint>? contour = element.GetContourLine(Resolution);

            if (contour == null)
            {
                MessageLogger.AddMessage(XmlLogLevelEnum.ERROR, $"Contour line is not defined for PolygonMapElement {element.Id} for resolution {Resolution.sampleLength1}");
                return -1;
            }

            int i, n = contour.Count;
            for (i = 0; i < n - 1; ++i)
            {
                double x1, y1, x2, y2;
                if (contour[i].GetProjection(Projection.Value, out x1, out y1) != 0)
                {
                    return -1;
                }

                if (contour[i + 1].GetProjection(Projection.Value, out x2, out y2) != 0)
                {
                    return -1;
                }

                LinkerSegment segment = new LinkerSegment(element, x1, y1, x2, y2);
                _segmentList.Add(segment);

                if (i == 0)
                {
                    if (y1 < _yMin)
                    {
                        _yMin = y1;
                    }

                    if (y1 > _yMax)
                    {
                        _yMax = y1;
                    }
                }

                if (y2 < _yMin)
                {
                    _yMin = y2;
                }

                if (y2 > _yMax)
                {
                    _yMax = y2;
                }
            }

            return 0;
        }

        internal int ClassifySegments()
        {
            if (_segmentList.Count == 0)
            {
                return 0;
            }

            if (_yMax <= _yMin)
            {
                MessageLogger.AddMessage(XmlLogLevelEnum.ERROR, "Invalid vertical bounds in ElementLinker");
                return -1;
            }

            int i;
            for (i = 0; i < BandCount; ++i)
            {
                _segmentArray[i] = new List<LinkerSegment>();
            }

            foreach (LinkerSegment segment in _segmentList)
            {
                double y1 = Math.Round((double)BandCount * (segment.Y1 - _yMin) / (_yMax - _yMin), Digits) + _dy1;
                double y2 = Math.Round((double)BandCount * (segment.Y2 - _yMin) / (_yMax - _yMin), Digits) + _dy1;

                if (y1 <= y2)
                {
                    segment.Y1 = y1;
                    segment.Y2 = y2;
                }
                else
                {
                    segment.Y1 = y2;
                    segment.Y2 = y1;
                    double x = segment.X1;
                    segment.X1 = segment.X2;
                    segment.X2 = x;
                }

                int i1 = GetIndex(segment.Y1);
                int i2 = GetIndex(segment.Y2);

                for (i = i1; i <= i2; ++i)
                {
                    _segmentArray[i].Add(segment);
                }
            }

            return 0;
        }

        internal void AddAttachment(LineMapElement line1, LineMapElement line2)
        {
            if (!_attachmentDictionary.TryGetValue(line1, out HashSet<LineMapElement>? attachments))
            {
                attachments = new HashSet<LineMapElement>();
                _attachmentDictionary.Add(line1, attachments);

                // The first line attachment in the XML defines the downstream river.
                _downstreamDictionary.Add(line1, line2);
            }

            attachments.Add(line2);
        }

        internal void AddNeighbor(PolygonMapElement polygon1, PolygonMapElement polygon2)
        {
            if (!_neighborPolygonDictionary.TryGetValue(polygon1, out HashSet<PolygonMapElement>? neighbors))
            {
                neighbors = new HashSet<PolygonMapElement>();
                _neighborPolygonDictionary.Add(polygon1, neighbors);
            }

            neighbors.Add(polygon2);
        }

        internal HashSet<MapElement>? GetLinked1Elements(MapElement element)
        {
            HashSet<MapElement> linked1Elements = new HashSet<MapElement>();

            if (element is PointMapElement)
            {
                if (GetLinked1Polygons((PointMapElement)element, linked1Elements) != 0)
                {
                    return null;
                }

                if (GetLinked1Lines((PointMapElement)element, linked1Elements) != 0)
                {
                    return null;
                }
            }
            else if (element is LineMapElement)
            {
                if (GetLinked1Polygons((LineMapElement)element, linked1Elements) != 0)
                {
                    return null;
                }
            }
            else if (element is PolygonMapElement)
            {
                if (GetLinked1Polygons((PolygonMapElement)element, linked1Elements) != 0)
                {
                    return null;
                }
            }

            return linked1Elements;
        }

        internal HashSet<MapElement>? GetDownstreamElements(MapElement element)
        {
            HashSet<MapElement> downstreamElements = new HashSet<MapElement>();

            if (element is LineMapElement currentElement)
            {
                while (_downstreamDictionary.TryGetValue(currentElement, out LineMapElement? downstream))
                {
                    if (downstream == element || !downstreamElements.Add(downstream))
                    {
                        MessageLogger.AddMessage(XmlLogLevelEnum.ERROR, $"Circular river attachment detected for element '{element.Id}'");
                        return null;
                    }

                    currentElement = downstream;
                }
            }

            return downstreamElements;
        }

        internal HashSet<MapElement>? GetLinked2Elements(MapElement element)
        {
            HashSet<MapElement> linked2Elements = new HashSet<MapElement>();

            if (element is LineMapElement)
            {
                if (GetLinked2Lines((LineMapElement)element, linked2Elements) != 0)
                {
                    return null;
                }
            }
            else if (element is PolygonMapElement)
            {
                if (GetLinked2Polygons((PolygonMapElement)element, linked2Elements) != 0)
                {
                    return null;
                }
            }

            return linked2Elements;
        }

        private int GetLinked1Polygons(PointMapElement pointElement, HashSet<MapElement> linked1Polygons)
        {
            if (Projection == null)
            {
                MessageLogger.AddMessage(XmlLogLevelEnum.ERROR, "Projection is null in ElementLinker");
                return -1;
            }

            GeoPoint? point = pointElement.Point;
            if (point == null)
            {
                MessageLogger.AddMessage(XmlLogLevelEnum.ERROR, $"No point defined for PointElement {pointElement.Id}");
                return -1;
            }

            double x, y;
            if (point.GetProjection(Projection.Value, out x, out y) != 0)
            {
                return -1;
            }

            GetLinkedPolygons(x, y, linked1Polygons);
            return 0;
        }

        private int GetLinked1Lines(PointMapElement pointElement, HashSet<MapElement> linked1Lines)
        {
            if (Resolution == null)
            {
                MessageLogger.AddMessage(XmlLogLevelEnum.ERROR, "Resolution is null in ElementLinker");
                return -1;
            }

            GeoPoint? point = pointElement.Point;
            if (point == null)
            {
                MessageLogger.AddMessage(XmlLogLevelEnum.ERROR, $"No point defined for PointElement {pointElement.Id}");
                return -1;
            }

            foreach (LineMapElement lineElement in _elementDictionary.Values.OfType<LineMapElement>())
            {
                double? distance = lineElement.GetDistance(point, Resolution);
                if (distance == null)
                {
                    return -1;
                }

                if (distance < LinePointLinkThreshold)
                {
                    linked1Lines.Add(lineElement);
                }
            }

            return 0;
        }

        private int GetLinked2Lines(LineMapElement lineElement, HashSet<MapElement> linked2Lines)
        {
            if (_attachmentDictionary.ContainsKey(lineElement))
            {
                foreach (LineMapElement linkedLine in _attachmentDictionary[lineElement])
                {
                    linked2Lines.Add(linkedLine);
                }
            }

            return 0;
        }

        private int GetLinked1Polygons(LineMapElement lineElement, HashSet<MapElement> linked1Polygons)
        {
            if (Resolution == null)
            {
                MessageLogger.AddMessage(XmlLogLevelEnum.ERROR, "Resolution is null in ElementLinker");
                return -1;
            }

            if (Projection == null)
            {
                MessageLogger.AddMessage(XmlLogLevelEnum.ERROR, "Projection is null in ElementLinker");
                return -1;
            }

            List<GeoPoint>? points = lineElement.GetPoints(Resolution);
            if (points == null)
            {
                return -1;
            }

            foreach (GeoPoint point in points)
            {
                double x, y;
                if (point.GetProjection(Projection.Value, out x, out y) != 0)
                {
                    MessageLogger.AddMessage(XmlLogLevelEnum.ERROR, "Projection error");
                    return -1;
                }

                GetLinkedPolygons(x, y, linked1Polygons);
            }

            return 0;
        }

        private int GetLinked1Polygons(PolygonMapElement polygonElement, HashSet<MapElement> linked1Polygons)
        {
            foreach (string elementId in polygonElement.CoveredElementList)
            {
                MapElement? element;
                if (_elementDictionary.TryGetValue(elementId, out element))
                {
                    if (element is PolygonMapElement)
                    {
                        linked1Polygons.Add((PolygonMapElement)element);
                    }
                }
            }

            return 0;
        }

        private void GetLinkedPolygons(double x, double y, HashSet<MapElement> polygons)
        {
            if (_segmentList.Count == 0)
            {
                return;
            }

            y = Math.Round((double)BandCount * (y - _yMin) / (_yMax - _yMin), Digits) + _dy2;
            int i = GetIndex(y);

            Dictionary<MapElement, int> intersectionCountDictionary = new Dictionary<MapElement, int>();

            foreach (LinkerSegment segment in _segmentArray[i])
            {
                if (y > segment.Y1 && y < segment.Y2)
                {
                    double xI = segment.X1 + (segment.X2 - segment.X1) * (y - segment.Y1) / (segment.Y2 - segment.Y1);
                    if (xI > x)
                    {
                        if (!intersectionCountDictionary.ContainsKey(segment.Element))
                        {
                            intersectionCountDictionary.Add(segment.Element, 1);
                        }
                        else
                        {
                            ++intersectionCountDictionary[segment.Element];
                        }
                    }
                }
            }

            foreach (KeyValuePair<MapElement, int> pair in intersectionCountDictionary)
            {
                if (pair.Value % 2 == 1)
                {
                    polygons.Add(pair.Key);
                }
            }
        }

        private int GetLinked2Polygons(PolygonMapElement polygonElement, HashSet<MapElement> linked2Polygons)
        {
            if (_neighborPolygonDictionary.ContainsKey(polygonElement))
            {
                foreach (PolygonMapElement neighborPolygon in _neighborPolygonDictionary[polygonElement])
                {
                    linked2Polygons.Add(neighborPolygon);
                }
            }

            return 0;
        }

        private int GetIndex(double y)
        {
            int index = (int)Math.Floor(y);

            if (index < 0)
            {
                index = 0;
            }

            if (index >= BandCount)
            {
                index = BandCount - 1;
            }

            return index;
        }
    }
}
