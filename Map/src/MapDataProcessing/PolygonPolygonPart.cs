// SPDX-FileCopyrightText: 2016-2018, 2026 Christophe LEFEBVRE <https://github.com/ChrL73>
// SPDX-License-Identifier: AGPL-3.0-only

namespace MapDataProcessing
{
    internal class PolygonPolygonPart : IAttachment
    {
        private static Dictionary<KmlFileData, PolygonPolygonPart> _partDictionary = new Dictionary<KmlFileData, PolygonPolygonPart>();

        internal static void Reset()
        {
            _partDictionary.Clear();
        }

        internal static PolygonPolygonPart GetPart(KmlFileData polygonData, string elementId)
        {
            PolygonPolygonPart? part;
            if (!_partDictionary.TryGetValue(polygonData, out part))
            {
                //part = new PolygonPolygonPart(polygonData, elementId);
                part = new PolygonPolygonPart(polygonData);
                _partDictionary.Add(polygonData, part);
            }

            return part;
        }

        private readonly KmlFileData _polygonData;
        private readonly MultipointItem _smoothedPolygonMapItem;
        internal int MapItemCppOffset { get { return _smoothedPolygonMapItem.CppOffset; } }

        //private PolygonPolygonPart(KmlFileData polygonData, string element0Id)
        private PolygonPolygonPart(KmlFileData polygonData)
        {
            _polygonData = polygonData;
            //_smoothedPolygonMapItem = new MultipointItem(false, element0Id);
            _smoothedPolygonMapItem = new MultipointItem(false);
        }

        internal KmlFileData Polygon { get { return _polygonData; } }

        internal List<GeoPoint>? GetPointList(XmlResolution resolution)
        {
            return _smoothedPolygonMapItem.GetPointList(resolution);
        }

        internal static int SmoothAll(MapData mapData)
        {
            foreach (PolygonPolygonPart part in _partDictionary.Values)
            {
                List<GeoPoint> line = new List<GeoPoint>(part.Polygon.PointList);

                foreach (XmlResolution resolution in mapData.XmlMapData.resolutionList)
                {
                    List<GeoPoint>? smoothedPolygon = Smoother.SmoothPolygon(line, resolution, part.Polygon.Path);
                    if (smoothedPolygon == null)
                    {
                        return -1;
                    }

                    part._smoothedPolygonMapItem.AddLine(resolution, smoothedPolygon);
                    if (KmlWriter.Write(smoothedPolygon, KmlFileTypeEnum.POLYGON, "Polygons_Polygons", Path.GetFileName(part.Polygon.Path), resolution) != 0)
                    {
                        return -1;
                    }
                }
            }

            return 0;
        }

        internal static int GenerateCode(CodeGenerator codeGenerator, MapData mapData)
        {
            foreach (PolygonPolygonPart part in _partDictionary.Values)
            {
                if (part._smoothedPolygonMapItem.GenerateCode(codeGenerator, mapData, Path.GetFileNameWithoutExtension(part.Polygon.Path)) != 0)
                {
                    return -1;
                }
            }

            return 0;
        }

        public List<GeoPoint> AttachmentLine { get { return _polygonData.PointList; } }
        public MultipointItem SmoothedAttachmentLine { get { throw new NotImplementedException() /* return _smoothedPolygonMapItem*/; } }
    }
}
