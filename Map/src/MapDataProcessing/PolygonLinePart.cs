// SPDX-FileCopyrightText: 2016-2018, 2026 Christophe LEFEBVRE <https://github.com/ChrL73>
// SPDX-License-Identifier: AGPL-3.0-only

namespace MapDataProcessing
{
    internal class PolygonLinePart : IAttachment
    {
        private static Dictionary<KmlFileData, PolygonLinePart> _partDictionary = new Dictionary<KmlFileData, PolygonLinePart>();

        internal static void Reset()
        {
            _partDictionary.Clear();
        }

        internal static bool Exists(KmlFileData lineData)
        {
            return _partDictionary.ContainsKey(lineData);
        }

        internal static PolygonLinePart? GetPart(KmlFileData lineData, KmlFileData pointData1, KmlFileData pointData2, string elementId)
        {
            if (LineLinePart.Exists(lineData))
            {
                MessageLogger.AddMessage(XmlLogLevelEnum.ERROR, String.Format("The same line KML file ({0}) can not be use for a line element and for a polygon element", lineData.Path));
                return null;
            }

            PolygonLinePart? part;
            if (!_partDictionary.TryGetValue(lineData, out part))
            {
                //part = new PolygonLinePart(lineData, pointData1, pointData2, elementId);
                part = new PolygonLinePart(lineData, pointData1, pointData2);
                _partDictionary.Add(lineData, part);
            }
            else
            {
                if (pointData1 != part._pointData1)
                {
                    MessageLogger.AddMessage(XmlLogLevelEnum.ERROR, String.Format("Different point1s ('{0}' and '{1}') for line polygon part '{2}'",
                                             pointData1.Path, part._pointData1.Path, lineData.Path));
                    return null;
                }
                else if (pointData2 != part._pointData2)
                {
                    MessageLogger.AddMessage(XmlLogLevelEnum.ERROR, String.Format("Different point2s ('{0}' and '{1}') for line polygon part '{2}'",
                                             pointData2.Path, part._pointData2.Path, lineData.Path));
                    return null;
                }
            }

            return part;
        }

        internal static PolygonLinePart? GetPart(KmlFileData lineData)
        {
            PolygonLinePart? part;
            if (_partDictionary.TryGetValue(lineData, out part))
            {
                return part;
            }

            MessageLogger.AddMessage(XmlLogLevelEnum.ERROR, $"Polygon line part '{lineData.Path}' does not exist");
            return null;
        }

        private readonly KmlFileData _lineData;
        private readonly KmlFileData _pointData1;
        private readonly KmlFileData _pointData2;
        private readonly MultipointItem _smoothedLineMapItem;

        //private PolygonLinePart(KmlFileData lineData, KmlFileData pointData1, KmlFileData pointData2, string element0Id)
        private PolygonLinePart(KmlFileData lineData, KmlFileData pointData1, KmlFileData pointData2)
        {
            _lineData = lineData;
            _pointData1 = pointData1;
            _pointData2 = pointData2;
            //_smoothedLineMapItem = new MultipointItem(false, element0Id);
            _smoothedLineMapItem = new MultipointItem(false);
        }

        internal KmlFileData Line { get { return _lineData; } }
        internal KmlFileData Point1 { get { return _pointData1; } }
        internal KmlFileData Point2 { get { return _pointData2; } }
        //internal int MapItemCppOffset { get { return _smoothedLineMapItem.CppOffset; } }*/

        internal List<GeoPoint>? GetPointList(XmlResolution resolution)
        {
            return _smoothedLineMapItem.GetPointList(resolution);
        }

        internal static int SmoothAll(MapData mapData)
        {
            foreach (PolygonLinePart part in _partDictionary.Values)
            {
                List<GeoPoint> line = new List<GeoPoint>();
                line.Add(part.Point1.PointList[0]);
                line.AddRange(part.Line.PointList);
                line.Add(part.Point2.PointList[0]);

                foreach (XmlResolution resolution in mapData.XmlMapData.resolutionList)
                {
                    List<GeoPoint>? smoothedLine = Smoother.SmoothLine(line, resolution, part.Line.Path, mapData.LineSuperposerDictionary[resolution], true);
                    if (smoothedLine == null)
                    {
                        return -1;
                    }

                    part._smoothedLineMapItem.AddLine(resolution, smoothedLine);
                    if (KmlWriter.Write(smoothedLine, KmlFileTypeEnum.LINE, "Polygons_Lines", Path.GetFileName(part.Line.Path), resolution) != 0)
                    {
                        return -1;
                    }
                }
            }

            return 0;
        }

        internal static int GenerateCode(CodeGenerator codeGenerator, MapData mapData)
        {
            foreach (PolygonLinePart part in _partDictionary.Values)
            {
                if (part._smoothedLineMapItem.GenerateCode(codeGenerator, mapData, Path.GetFileNameWithoutExtension(part.Line.Path)) != 0)
                {
                    return -1;
                }
            }

            return 0;
        }

        public List<GeoPoint> AttachmentLine
        {
            get
            {
                List<GeoPoint> line = new List<GeoPoint>();
                line.Add(_pointData1.PointList[0]);
                line.AddRange(_lineData.PointList);
                line.Add(_pointData2.PointList[0]);
                return line;
            }
        }

        public MultipointItem SmoothedAttachmentLine { get { return _smoothedLineMapItem; } }
    }
}
