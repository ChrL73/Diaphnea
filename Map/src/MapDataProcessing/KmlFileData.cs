// SPDX-FileCopyrightText: 2016-2018, 2026 Christophe LEFEBVRE <https://github.com/ChrL73>
// SPDX-License-Identifier: AGPL-3.0-only

using System.Globalization;
using System.Xml;

namespace MapDataProcessing
{
    internal class KmlFileData
    {
        private static Dictionary<String, KmlFileData> _fileDictionary = new Dictionary<String, KmlFileData>();

        internal static KmlFileData GetData(String path)
        {
            KmlFileData? data;
            if (!_fileDictionary.TryGetValue(path, out data))
            {
                data = new KmlFileData(path);
                _fileDictionary.Add(path, data);
            }

            return data;
        }

        internal static void Reset()
        {
            _fileDictionary.Clear();
        }

        private readonly String _path;
        private readonly KmlFileTypeEnum _type = KmlFileTypeEnum.NONE;
        private readonly List<GeoPoint> _pointList = new List<GeoPoint>();

        private KmlFileData(String path)
        {
            _path = path;

            XmlDocument inputDocument = new XmlDocument();
            try
            {
                inputDocument.Load(path);
            }
            catch (Exception e)
            {
                MessageLogger.AddMessage(XmlLogLevelEnum.WARNING, $"Invalid file, {path} ignored: {e.Message}");
                return;
            }

            XmlNodeList inputCoordinatesList = inputDocument.GetElementsByTagName("coordinates");
            XmlNode? inputCoordinatesNode = inputCoordinatesList.Item(0);

            if (inputCoordinatesNode == null)
            {
                MessageLogger.AddMessage(XmlLogLevelEnum.WARNING, String.Format("No 'coordinates' tags found, file {0} ignored", path));
                return;
            }

            if (inputCoordinatesList.Count > 1)
            {
                MessageLogger.AddMessage(XmlLogLevelEnum.WARNING,
                    String.Format("More than one 'coordinates' tag in file {0}. Only the first one is taken into account", path));
            }

            XmlNode? parent = inputCoordinatesNode.ParentNode;
            while (parent != null)
            {
                if (parent.Name == "Point")
                {
                    _type = KmlFileTypeEnum.POINT;
                    break;
                }
                else if (parent.Name == "LineString")
                {
                    _type = KmlFileTypeEnum.LINE;
                    break;
                }
                else if (parent.Name == "Polygon")
                {
                    _type = KmlFileTypeEnum.POLYGON;
                    break;
                }

                parent = parent.ParentNode;
            }

            if (_type == KmlFileTypeEnum.NONE)
            {
                MessageLogger.AddMessage(XmlLogLevelEnum.WARNING, String.Format("'coordinates' tag is not included in either 'Point' or 'LineString' or 'Polygon' tag. {0} ignored", path));
                return;
            }

            String coordinates = inputCoordinatesNode.InnerText;

            if (string.IsNullOrWhiteSpace(coordinates))
            {
                MessageLogger.AddMessage(XmlLogLevelEnum.WARNING, $"Empty 'coordinates' tag, file {path} ignored");
                _type = KmlFileTypeEnum.NONE;
                return;
            }

            String[] pointArray = coordinates.Split(' ', '\n', '\t', '\r');

            foreach (String pointStr in pointArray)
            {
                if (pointStr.Length != 0)
                {
                    if (_type == KmlFileTypeEnum.POINT && _pointList.Count != 0)
                    {
                        MessageLogger.AddMessage(XmlLogLevelEnum.WARNING, String.Format("Point file must contain only one point, {0} ignored", path));
                        _type = KmlFileTypeEnum.NONE;
                        _pointList.Clear();
                        return;
                    }

                    String[] coordinateArray = pointStr.Split(',');

                    if (coordinateArray.Length < 2)
                    {
                        MessageLogger.AddMessage(XmlLogLevelEnum.WARNING, $"Invalid coordinates '{pointStr}', file {path} ignored");
                        _type = KmlFileTypeEnum.NONE;
                        _pointList.Clear();
                        return;
                    }

                    double lon;
                    if (!Double.TryParse(coordinateArray[0], NumberStyles.Number | NumberStyles.AllowExponent, CultureInfo.InvariantCulture, out lon))
                    {
                        MessageLogger.AddMessage(XmlLogLevelEnum.WARNING, String.Format("Invalid file, can't convert {0} to double, {1} ignored", coordinateArray[0], path));
                        _type = KmlFileTypeEnum.NONE;
                        _pointList.Clear();
                        return;
                    }

                    double lat;
                    if (!Double.TryParse(coordinateArray[1], NumberStyles.Number | NumberStyles.AllowExponent, CultureInfo.InvariantCulture, out lat))
                    {
                        MessageLogger.AddMessage(XmlLogLevelEnum.WARNING, String.Format("Invalid file, can't convert {0} to double, {1} ignored", coordinateArray[1], path));
                        _type = KmlFileTypeEnum.NONE;
                        _pointList.Clear();
                        return;
                    }

                    if (!double.IsFinite(lon) || lon < -180.0 || lon > 180.0 || !double.IsFinite(lat) || lat < -90.0 || lat > 90.0)
                    {
                        MessageLogger.AddMessage(XmlLogLevelEnum.WARNING, $"Invalid geographic coordinates '{pointStr}', file {path} ignored");
                        _type = KmlFileTypeEnum.NONE;
                        _pointList.Clear();
                        return;
                    }

                    _pointList.Add(new GeoPoint(lon, lat));
                }
            }

            if (_type == KmlFileTypeEnum.LINE && _pointList.Count < 2)
            {
                MessageLogger.AddMessage(XmlLogLevelEnum.WARNING, String.Format("Line file must contain at least 2 points, {0} ignored", path));
                _type = KmlFileTypeEnum.NONE;
                _pointList.Clear();
                return;
            }

            if (_type == KmlFileTypeEnum.POLYGON && _pointList.Count < 4)
            {
                MessageLogger.AddMessage(XmlLogLevelEnum.WARNING, String.Format("Polygon file must contain at least 4 points, {0} ignored", path));
                _type = KmlFileTypeEnum.NONE;
                _pointList.Clear();
                return;
            }

            if (_type == KmlFileTypeEnum.POLYGON && DistanceCalculator.GetDistance(_pointList[0], _pointList[^1]) != 0.0)
            {
                MessageLogger.AddMessage(XmlLogLevelEnum.WARNING, $"Polygon is not closed, file {path} ignored");
                _type = KmlFileTypeEnum.NONE;
                _pointList.Clear();
                return;
            }
        }

        internal String Path { get { return _path; } }
        internal KmlFileTypeEnum Type { get { return _type; } }
        internal List<GeoPoint> PointList { get { return _pointList; } }
    }
}
