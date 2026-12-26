// SPDX-FileCopyrightText: 2016-2018, 2026 Christophe LEFEBVRE <https://github.com/ChrL73>
// SPDX-License-Identifier: AGPL-3.0-only

namespace MapDataProcessing
{
    internal class LineMapElement : MapElement
    {
        private readonly List<KmlFileData> _kmlFileList = new List<KmlFileData>();
        private readonly List<KmlFileData> _attachedLineLineKmlFileList = new List<KmlFileData>();
        private readonly List<KmlFileData> _attachedPolygonLineKmlFileList = new List<KmlFileData>();
        private readonly List<KmlFileData> _attachedPolygonPolygonKmlFileList = new List<KmlFileData>();

        private readonly List<LineLinePart> _partList = new List<LineLinePart>();

        internal List<LineLinePart> PartList { get { return _partList; } }

        internal LineMapElement(String id, MapData mapData, XmlName[] name, XmlName[]? shortName, double importance, List<string> lookIds, string categoryId) :
            base(id, mapData, name, shortName, importance, lookIds, categoryId)
        {
        }

        protected override bool AllowMultiline() { return false; }

        internal List<GeoPoint>? GetPoints(XmlResolution resolution)
        {
            List<GeoPoint> points = new List<GeoPoint>();
            foreach (LineLinePart part in _partList)
            {
                List<GeoPoint>? line = part.GetLine(resolution);
                if (line == null)
                {
                    MessageLogger.AddMessage(XmlLogLevelEnum.ERROR, $"No line for a LineLinePart of element {Id} for resolution {resolution.sampleLength1}");
                    return null;
                }

                points.AddRange(line);
            }

            return points;
        }

        internal double? GetDistance(GeoPoint point, XmlResolution resolution)
        {
            double d = Double.MaxValue;

            foreach (LineLinePart part in _partList)
            {
                List<GeoPoint>? line = part.GetLine(resolution);
                if (line == null)
                {
                    MessageLogger.AddMessage(XmlLogLevelEnum.ERROR, $"No line defined for LineLinePart for resolution {resolution.sampleLength1}");
                    return null;
                }

                double d1 = DistanceCalculator.GetDistance(line, point);
                if (d1 < d)
                {
                    d = d1;
                }
            }

            return d;
        }

        internal override int AddKmlFile(String path)
        {
            KmlFileData data = KmlFileData.GetData(path);

            if (data.Type == KmlFileTypeEnum.POINT)
            {
                MessageLogger.AddMessage(XmlLogLevelEnum.ERROR, String.Format("Can not add point file '{0}' to line element '{1}'", path, Id));
                return -1;
            }
            else if (data.Type == KmlFileTypeEnum.POLYGON)
            {
                MessageLogger.AddMessage(XmlLogLevelEnum.ERROR, String.Format("Can not add polygon file '{0}' to line element '{1}'", path, Id));
                return -1;
            }
            else if (data.Type == KmlFileTypeEnum.LINE)
            {
                _kmlFileList.Add(data);
            }

            return 0;
        }

        internal int AttachLineLineKmlFile(String path)
        {
            KmlFileData data = KmlFileData.GetData(path);

            if (data.Type == KmlFileTypeEnum.LINE)
            {
                _attachedLineLineKmlFileList.Add(data);
            }
            else
            {
                MessageLogger.AddMessage(XmlLogLevelEnum.ERROR, String.Format("Can not attach KML file '{0}' as line data to line element '{1}'", path, Id));
                return -1;
            }

            return 0;
        }

        internal int AttachPolygonLineKmlFile(String path)
        {
            KmlFileData data = KmlFileData.GetData(path);

            if (data.Type == KmlFileTypeEnum.LINE)
            {
                _attachedPolygonLineKmlFileList.Add(data);
            }
            else if (data.Type == KmlFileTypeEnum.POLYGON)
            {
                _attachedPolygonPolygonKmlFileList.Add(data);
            }

            return 0;
        }

        internal override int FormParts1()
        {
            if (_kmlFileList.Count == 0)
            {
                MessageLogger.AddMessage(XmlLogLevelEnum.ERROR, String.Format("No KML file associated to element '{0}'", Id));
                return -1;
            }

            return 0;
        }

        internal override int FormParts2()
        {
            double dMaxInKm = MapData.XmlMapData.parameters.maxConnectionDistanceInKm;

            foreach (KmlFileData linePath in _kmlFileList)
            {
                LineLinePart? part = LineLinePart.GetPart(linePath, Id);
                if (part == null)
                {
                    return -1;
                }

                List<IAttachment> attachCandidates = new List<IAttachment>();

                foreach (KmlFileData path in _kmlFileList)
                {
                    if (path != linePath)
                    {
                        LineLinePart? part2 = LineLinePart.GetPart(path, Id);
                        if (part2 == null)
                        {
                            return -1;
                        }

                        attachCandidates.Add(part2);
                    }
                }

                foreach (KmlFileData path in _attachedLineLineKmlFileList)
                {
                    if (path != linePath)
                    {
                        LineLinePart? part2 = LineLinePart.GetPart(path, Id);
                        if (part2 == null)
                        {
                            return -1;
                        }

                        attachCandidates.Add(part2);
                    }
                }

                foreach (KmlFileData path in _attachedPolygonLineKmlFileList)
                {
                    PolygonLinePart? part2 = PolygonLinePart.GetPart(path);
                    if (part2 == null)
                    {
                        return -1;
                    }

                    attachCandidates.Add(part2);
                }

                foreach (KmlFileData path in _attachedPolygonPolygonKmlFileList)
                {
                    PolygonPolygonPart part2 = PolygonPolygonPart.GetPart(path, Id);
                    if (part2 == null) return -1;
                    attachCandidates.Add(part2);
                }

                double d1 = dMaxInKm;
                double d2 = dMaxInKm;
                IAttachment? attachment1 = null;
                IAttachment? attachment2 = null;

                foreach (IAttachment attachment in attachCandidates)
                {
                    double d = DistanceCalculator.GetDistance(attachment.AttachmentLine, part.Point1);
                    if (d < d1)
                    {
                        d1 = d;
                        attachment1 = attachment;
                    }

                    d = DistanceCalculator.GetDistance(attachment.AttachmentLine, part.Point2);
                    if (d < d2)
                    {
                        d2 = d;
                        attachment2 = attachment;
                    }
                }

                part.Attachment1 = attachment1;
                part.Attachment2 = attachment2;
                _partList.Add(part);
            }

            return 0;
        }

        internal override int GenerateCode(CodeGenerator codeGenerator)
        {
            if (codeGenerator.AddLineElement(this) != 0)
            {
                return -1;
            }

            return 0;
        }
    }
}
