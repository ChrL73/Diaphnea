// SPDX-FileCopyrightText: 2016-2018, 2026 Christophe LEFEBVRE <https://github.com/ChrL73>
// SPDX-License-Identifier: AGPL-3.0-only

using System.Globalization;
using System.Reflection;
using System.Text;
using System.Xml;

namespace MapDataProcessing
{
    internal class KmlWriter
    {
        static private CultureInfo _cultureInfo = new CultureInfo("en-US");

        static internal int Write(List<GeoPoint> pointList, KmlFileTypeEnum type, String subDir, String fileName, XmlResolution resolution)
        {
            String dir = resolution.outputDir + "/" + subDir;
            if (!Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            String? templateResource = null;
            if (type == KmlFileTypeEnum.LINE)
            {
                templateResource = "MapDataProcessing.LineTemplate.kml";
            }
            else if (type == KmlFileTypeEnum.POLYGON)
            {
                templateResource = "MapDataProcessing.PolygonTemplate.kml";
            }
            else if (type == KmlFileTypeEnum.POINT)
            {
                templateResource = "MapDataProcessing.PointTemplate.kml";
            }

            if (templateResource == null)
            {
                MessageLogger.AddMessage(XmlLogLevelEnum.ERROR, String.Format("Can not find KML template for type '{0}' to write file '{1}'", type, fileName));
                return -1;
            }
            else
            {
                Assembly assembly = Assembly.GetExecutingAssembly();

                XmlDocument document = new XmlDocument();
                document.PreserveWhitespace = true;

                using (Stream? stream = assembly.GetManifestResourceStream(templateResource))
                {
                    if (stream == null)
                    {
                        MessageLogger.AddMessage(XmlLogLevelEnum.ERROR, $"Failed to load resource {templateResource}");
                        return -1;
                    }

                    try
                    {
                        document.Load(stream);
                    }
                    catch (Exception e)
                    {
                        MessageLogger.AddMessage(XmlLogLevelEnum.ERROR, $"Failed to load XML document {templateResource}: {e.Message}");
                        return -1;
                    }
                }

                XmlNode? coordinatesNode = document.GetElementsByTagName("coordinates").Item(0);
                if (coordinatesNode == null)
                {
                    MessageLogger.AddMessage(XmlLogLevelEnum.ERROR, $"Failed to get 'coordinates' node in {templateResource}");
                    return -1;
                }

                String indentationPattern = coordinatesNode.InnerText;
                if (!indentationPattern.Contains("\n"))
                {
                    indentationPattern = "\n";
                }

                StringBuilder coordinates = new StringBuilder();
                foreach (GeoPoint point in pointList)
                {
                    coordinates.Append("   ");
                    coordinates.Append(point.Longitude.ToString("#.######", _cultureInfo));
                    coordinates.Append(",");
                    coordinates.Append(point.Latitude.ToString("#.######", _cultureInfo));
                    coordinates.Append(indentationPattern);
                }

                XmlText xmlText = document.CreateTextNode(coordinates.ToString());
                coordinatesNode.AppendChild(xmlText);
                document.Save(dir + "/" + fileName);
            }

            return 0;
        }
    }
}
