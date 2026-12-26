// SPDX-FileCopyrightText: 2016-2018, 2026 Christophe LEFEBVRE <https://github.com/ChrL73>
// SPDX-License-Identifier: AGPL-3.0-only

namespace MapDataProcessing
{
    internal class PolygonMapElement : MapElement
    {
        private readonly List<string> _coveredElementList;

        private readonly List<KmlFileData> _pointKmlFileList = new List<KmlFileData>();
        private readonly List<KmlFileData> _lineKmlFileList = new List<KmlFileData>();
        private readonly List<KmlFileData> _polygonKmlFileList = new List<KmlFileData>();

        private readonly Dictionary<KmlFileData, List<OrientedPolygonLinePart>> _linePartDictionary = new Dictionary<KmlFileData, List<OrientedPolygonLinePart>>();
        private readonly List<OrientedLineList> _compoundPolygonList = new List<OrientedLineList>();
        private readonly List<PolygonPolygonPart> _polygonPartList = new List<PolygonPolygonPart>();
        private readonly MultipointItem _contourMapItem;

        internal PolygonMapElement(String id, MapData mapData, XmlName[] name, XmlName[]? shortName, double importance, List<string> lookIds,
                                   string categoryId, List<string> coveredElementList) :
            base(id, mapData, name, shortName, importance, lookIds, categoryId)
        {
            _coveredElementList = coveredElementList;
            _contourMapItem = new MultipointItem(true);
        }

        protected override bool AllowMultiline() { return true; }

        internal List<GeoPoint>? GetContourLine(XmlResolution resolution)
        {
            return _contourMapItem.GetPointList(resolution);
        }

        internal List<string> CoveredElementList { get { return _coveredElementList; } }
        internal List<OrientedLineList> CompoundPolygonList { get { return _compoundPolygonList; } }
        internal List<PolygonPolygonPart> PolygonPartList { get { return _polygonPartList; } }
        internal MultipointItem ContourMapItem { get { return _contourMapItem; } }

        internal override int AddKmlFile(String path)
        {
            KmlFileData data = KmlFileData.GetData(path);
            if (data.Type == KmlFileTypeEnum.POINT)
            {
                _pointKmlFileList.Add(data);
            }

            if (data.Type == KmlFileTypeEnum.LINE)
            {
                _lineKmlFileList.Add(data);
            }

            if (data.Type == KmlFileTypeEnum.POLYGON)
            {
                _polygonKmlFileList.Add(data);
            }

            return 0;
        }

        internal override int FormParts1()
        {
            if (_pointKmlFileList.Count == 0 && _lineKmlFileList.Count == 0 && _polygonKmlFileList.Count == 0)
            {
                MessageLogger.AddMessage(XmlLogLevelEnum.ERROR, String.Format("No Kml file associated to element '{0}'", Id));
                return -1;
            }

            if (_pointKmlFileList.Count != _lineKmlFileList.Count)
            {
                MessageLogger.AddMessage(XmlLogLevelEnum.ERROR, String.Format("Point count ({0}) should be equal to line count ({1}) for element '{2}'",
                                                                              _pointKmlFileList.Count, _lineKmlFileList.Count, Id));
                return -1;
            }

            if (_pointKmlFileList.Count == 1)
            {
                MessageLogger.AddMessage(XmlLogLevelEnum.ERROR, String.Format("Point count ({0}) can not be equal to 1 for element '{1}'",
                                                                              _pointKmlFileList.Count, Id));
                return -1;
            }

            double dMaxInKm = MapData.XmlMapData.parameters.maxConnectionDistanceInKm;

            foreach (KmlFileData line in _lineKmlFileList)
            {
                KmlFileData? point1 = GetNearestPoint(line.PointList[0]);
                if (point1 == null)
                {
                    MessageLogger.AddMessage(XmlLogLevelEnum.ERROR, String.Format("Can't associate point1 to line '{0}' for element '{1}' with maxConnectionDistanceInKm={2}",
                                                                                  line.Path, Id, dMaxInKm));
                    return -1;
                }

                KmlFileData? point2 = GetNearestPoint(line.PointList[line.PointList.Count - 1]);
                if (point2 == null)
                {
                    MessageLogger.AddMessage(XmlLogLevelEnum.ERROR, String.Format("Can't associate point2 to line '{0}' for element '{1}' with maxConnectionDistanceInKm={2}",
                                                                                  line.Path, Id, dMaxInKm));
                    return -1;
                }

                PolygonLinePart? part = PolygonLinePart.GetPart(line, point1, point2, Id);
                if (part == null)
                {
                    return -1;
                }

                OrientedPolygonLinePart directPart = new OrientedPolygonLinePart(part, OrientationEnum.DIRECT);
                OrientedPolygonLinePart inversePart = new OrientedPolygonLinePart(part, OrientationEnum.INVERSE);

                if (!_linePartDictionary.ContainsKey(point1))
                {
                    _linePartDictionary.Add(point1, new List<OrientedPolygonLinePart>());
                }

                _linePartDictionary[point1].Add(directPart);

                if (!_linePartDictionary.ContainsKey(point2))
                {
                    _linePartDictionary.Add(point2, new List<OrientedPolygonLinePart>());
                }

                _linePartDictionary[point2].Add(inversePart);
            }

            if (_linePartDictionary.Count != _lineKmlFileList.Count)
            {
                MessageLogger.AddMessage(XmlLogLevelEnum.ERROR, String.Format("Fail to form parts for element '{0}': {1} lines in element, {2} parts formed",
                                                                              Id, _lineKmlFileList.Count, _linePartDictionary.Count));
                return -1;
            }

            foreach (KeyValuePair<KmlFileData, List<OrientedPolygonLinePart>> pair in _linePartDictionary)
            {
                if (pair.Value.Count != 2)
                {
                    MessageLogger.AddMessage(XmlLogLevelEnum.ERROR, String.Format("Fail to form parts for element '{0}': {1} oriented lines instead of 2 for point '{2}'",
                                                                                  Id, pair.Value.Count, pair.Key.Path));
                    return -1;
                }
            }

            while (_linePartDictionary.Count != 0)
            {
                OrientedPolygonLinePart startPart = _linePartDictionary.First().Value[0];
                OrientedPolygonLinePart? nextPart = startPart;

                OrientedLineList orientedLineList = new OrientedLineList();
                List<KmlFileData> keysToRemove = new List<KmlFileData>();

                while (true)
                {
                    orientedLineList.LineList.Add(nextPart);
                    keysToRemove.Add(nextPart.Point1);
                    nextPart = GetNextPart(nextPart);
                    if (nextPart == startPart || nextPart == null)
                    {
                        break;
                    }
                }

                if (nextPart == null)
                {
                    MessageLogger.AddMessage(XmlLogLevelEnum.ERROR, String.Format("Fail to sort parts for element '{0}' (Next part not found)", Id));
                    return -1;
                }

                foreach (KmlFileData key in keysToRemove)
                {
                    _linePartDictionary.Remove(key);
                }

                _compoundPolygonList.Add(orientedLineList);
            }

            foreach (KmlFileData polygon in _polygonKmlFileList)
            {
                PolygonPolygonPart part = PolygonPolygonPart.GetPart(polygon, Id);
                _polygonPartList.Add(part);
            }

            return 0;
        }

        internal override int FormParts2()
        {
            return 0;
        }

        private OrientedPolygonLinePart? GetNextPart(OrientedPolygonLinePart part)
        {
            List<OrientedPolygonLinePart>? partList;
            if (!_linePartDictionary.TryGetValue(part.Point2, out partList))
            {
                return null;
            }

            if (partList[0].Line == part.Line && partList[1].Line != part.Line)
            {
                return partList[1];
            }

            if (partList[0].Line != part.Line && partList[1].Line == part.Line)
            {
                return partList[0];
            }

            return null;
        }

        private KmlFileData? GetNearestPoint(GeoPoint point)
        {
            KmlFileData? result = null;
            double dMin = MapData.XmlMapData.parameters.maxConnectionDistanceInKm;

            foreach (KmlFileData kmlFileData in _pointKmlFileList)
            {
                GeoPoint p = kmlFileData.PointList[0];
                double d = DistanceCalculator.GetDistance(p, point);
                if (d < dMin)
                {
                    result = kmlFileData;
                    dMin = d;
                }
            }

            return result;
        }

        internal int FormContours()
        {
            foreach (XmlResolution resolution in MapData.XmlMapData.resolutionList)
            {
                List<List<GeoPoint>> polygonList = new List<List<GeoPoint>>();
                List<List<GeoPoint>> polygonsToExport = new List<List<GeoPoint>>();

                foreach (OrientedLineList lineList in _compoundPolygonList)
                {
                    List<GeoPoint> list = new List<GeoPoint>();

                    foreach (OrientedPolygonLinePart part in lineList.LineList)
                    {
                        List<GeoPoint>? subList = part.GetPointList(resolution);

                        if (subList == null || subList.Count < 2)
                        {
                            MessageLogger.AddMessage(XmlLogLevelEnum.ERROR, $"Invalid line part '{part.Line.Path}' in polygon element '{Id}'");
                            return -1;
                        }

                        list.AddRange(subList);
                        list.RemoveAt(list.Count - 1);
                    }

                    if (list.Count < 3)
                    {
                        MessageLogger.AddMessage(XmlLogLevelEnum.ERROR, $"Cannot form contour of polygon element '{Id}': compound polygon contains fewer than 3 points");
                        return -1;
                    }

                    polygonList.Add(list);

                    List<GeoPoint> list2 = new List<GeoPoint>(list);
                    list2.Add(list2[0]);
                    polygonsToExport.Add(list2);
                }

                foreach (PolygonPolygonPart part in _polygonPartList)
                {
                    List<GeoPoint>? points = part.GetPointList(resolution);

                    if (points == null || points.Count < 4)
                    {
                        MessageLogger.AddMessage(XmlLogLevelEnum.ERROR, $"Invalid polygon part '{part.Polygon.Path}' in polygon element '{Id}'");
                        return -1;
                    }

                    List<GeoPoint> list = new List<GeoPoint>(points);

                    polygonsToExport.Add(new List<GeoPoint>(list));

                    list.RemoveAt(list.Count - 1);
                    polygonList.Add(list);
                }

                if (polygonList.Count == 0)
                {
                    MessageLogger.AddMessage(XmlLogLevelEnum.ERROR, $"Cannot form contour of polygon element '{Id}': no polygons found");
                    return -1;
                }

                GeoPoint newPoint;
                List<GeoPoint> contour = new List<GeoPoint>();
                bool first = true;
                foreach (GeoPoint point in polygonList[0])
                {
                    newPoint = new GeoPoint(point);
                    if (!first)
                    {
                        newPoint.BezierPredecessor = contour.Last();
                        contour.Last().BezierSuccessor = newPoint;
                    }

                    contour.Add(newPoint);
                    first = false;
                }

                contour.Last().BezierSuccessor = contour.First();
                contour.First().BezierPredecessor = contour.Last();

                GeoPoint anchorPoint = contour.Last();
                int i, n = polygonList.Count;
                for (i = 1; i < n; ++i)
                {
                    List<GeoPoint> polygon = polygonList[i];

                    GeoPoint firstPoint = new GeoPoint(polygon[0]);
                    contour.Add(firstPoint);

                    for (int j = 1; j < polygon.Count; ++j)
                    {
                        newPoint = new GeoPoint(polygon[j]);
                        newPoint.BezierPredecessor = contour.Last();
                        contour.Last().BezierSuccessor = newPoint;
                        contour.Add(newPoint);
                    }

                    contour.Last().BezierSuccessor = firstPoint;
                    firstPoint.BezierPredecessor = contour.Last();

                    contour.Add(firstPoint);
                    contour.Add(anchorPoint);
                }

                contour.Add(contour[0]);

                _contourMapItem.AddLine(resolution, contour);

                int index = 1;
                foreach (List<GeoPoint> pointList in polygonsToExport.OrderByDescending(Smoother.GetLineLength))
                {
                    if (polygonsToExport.Count > 1)
                    {
                        if (KmlWriter.Write(pointList, KmlFileTypeEnum.POLYGON, "Polygons", String.Format("{0}_#{1}.kml", Id, index), resolution) != 0)
                        {
                            return -1;
                        }
                    }
                    else
                    {
                        if (KmlWriter.Write(pointList, KmlFileTypeEnum.POLYGON, "Polygons", String.Format("{0}.kml", Id), resolution) != 0)
                        {
                            return -1;
                        }
                    }

                    ++index;
                }
            }

            return 0;
        }

        internal override int GenerateCode(CodeGenerator codeGenerator)
        {
            if (_contourMapItem.GenerateCode(codeGenerator, MapData, Id) != 0)
            {
                return -1;
            }

            if (codeGenerator.AddPolygonElement(this) != 0)
            {
                return -1;
            }

            return 0;
        }
    }
}
