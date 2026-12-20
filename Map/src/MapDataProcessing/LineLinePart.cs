// SPDX-FileCopyrightText: 2016-2018, 2026 Christophe LEFEBVRE <https://github.com/ChrL73>
// SPDX-License-Identifier: AGPL-3.0-only

using MapDataProcessing;

namespace MapDataProcessing
{
    internal class LineLinePart : IAttachment
    {
        private static Dictionary<KmlFileData, LineLinePart> _partDictionary = new Dictionary<KmlFileData, LineLinePart>();

        internal static void ClearAll()
        {
            _partDictionary.Clear();
        }

        internal static bool Exists(KmlFileData lineData)
        {
            return _partDictionary.ContainsKey(lineData);
        }

        /*internal static LineLinePart? GetPart(KmlFileData lineData, string elementId)
        {
            if (PolygonLinePart.Exists(lineData))
            {
                MessageLogger.AddMessage(XmlLogLevelEnum.ERROR, String.Format("The same line KML file ({0}) can not be use for a line element and for a polygon element", lineData.Path));
                return null;
            }

            LineLinePart part;
            if (!_partDictionary.TryGetValue(lineData, out part))
            {
                //part = new LineLinePart(lineData, elementId);
                part = new LineLinePart(lineData);
                _partDictionary.Add(lineData, part);
            }

            return part;
        }

        private readonly KmlFileData _lineData;
        private readonly bool _superposable;
        private readonly MultipointItem _smoothedLineMapItem;
        private bool _smoothed = false;
        internal int MapItemCppOffset { get { return _smoothedLineMapItem.CppOffset; } }

        //private LineLinePart(KmlFileData lineData, string element0Id)
        private LineLinePart(KmlFileData lineData)
        {
            _lineData = lineData;
            _superposable = (!Path.GetFileName(_lineData.Path).Contains("!"));
            //_smoothedLineMapItem = new DatabaseMapItem(false, element0Id);
            _smoothedLineMapItem = new DatabaseMapItem(false);
        }

        internal List<GeoPoint> GetLine(XmlResolution resolution)
        {
            return _smoothedLineMapItem.GetLine(resolution);
        }

        internal GeoPoint Point1 { get { return _lineData.PointList[0]; } }
        internal GeoPoint Point2 { get { return _lineData.PointList[_lineData.PointList.Count - 1]; } }

        internal IAttachment Attachment1 { get; set; }
        internal IAttachment Attachment2 { get; set; }*/

        public List<GeoPoint> AttachmentLine { get { throw new NotImplementedException() /*return _lineData.PointList*/; } }
        public MultipointItem SmoothedAttachmentLine { get { throw new NotImplementedException() /*return _smoothedLineMapItem*/; } }

        /*internal static int SmoothAll(MapData mapData)
        {
            foreach (LineLinePart part in _partDictionary.Values)
            {
                if (part.smooth(mapData) != 0) return -1;
            }

            return 0;
        }

        private int Smooth(MapData mapData)
        {
            if (_smoothed) return 0;
            if (Attachment1 is LineLinePart)
            {
                _smoothedLineMapItem.Cap1Round = false;
                ((LineLinePart)Attachment1).Smooth(mapData);
            }

            if (Attachment2 is LineLinePart)
            {
                _smoothedLineMapItem.Cap2Round = false;
                ((LineLinePart)Attachment2).Smooth(mapData);
            }

            foreach (XmlResolution resolution in mapData.XmlMapData.resolutionList)
            {
                List<GeoPoint> line = new List<GeoPoint>(_lineData.PointList);
                if (Attachment1 != null) line[0] = DistanceCalculator.getNearestPoint(Attachment1.SmoothedAttachmentLine.getPointList(resolution), Point1);
                if (Attachment2 != null) line[line.Count - 1] = DistanceCalculator.getNearestPoint(Attachment2.SmoothedAttachmentLine.getPointList(resolution), Point2);

                LineSuperposer superposer = _superposable ? mapData.LineSuperposerDictionary[resolution] : null;
                List <GeoPoint> smoothedLine = Smoother.smoothLine(line, resolution, _lineData.Path, superposer, false);
                if (smoothedLine == null) return -1;
                _smoothedLineMapItem.AddLine(resolution, smoothedLine);
                if (KmlWriter.write(smoothedLine, KmlFileTypeEnum.LINE, "Lines", Path.GetFileName(_lineData.Path), resolution) != 0) return -1;
            }

            _smoothed = true;
            return 0;
        }

        internal static int GenerateCode(CodeGenerator codeGenerator, MapData mapData)
        {
            foreach (LineLinePart part in _partDictionary.Values)
            {
                if (part._smoothedLineMapItem.generateCode(codeGenerator, mapData, Path.GetFileNameWithoutExtension(part._lineData.Path)) != 0) return -1;
            }

            return 0;
        }*/
    }
}
