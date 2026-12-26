// SPDX-FileCopyrightText: 2016-2018, 2026 Christophe LEFEBVRE <https://github.com/ChrL73>
// SPDX-License-Identifier: AGPL-3.0-only

using System.Globalization;
using System.Text;

namespace MapDataProcessing
{
    internal class CodeGenerator : IDisposable
    {
        private readonly string _dirName;
        private readonly MapData _mapData;

        private readonly Dictionary<string, StreamWriter> _streamWriterDictionary = new Dictionary<string, StreamWriter>();

        private int _currentStringOffset;
        private int _currentIntArrayOffset;
        //private int _currentDoubleArrayOffset;
        private int _currentPointElementOffset;
        private int _currentLineElementOffset;
        private int _currentPolygonElementOffset;
        private int _currentMultipointItemOffset;
        private int _currentPointLookOffset;
        private int _currentLineLookOffset;
        private int _currentPolygonLookOffset;
        private int _currentNameTranslationOffset;
        private int _currentElementNameOffset;
        private int _currentPointListOffset;

        private int _pointElementCount;
        private int _lineElementCount;
        private int _polygonElementCount;

        private readonly Dictionary<string, int> _stringDictionary = new Dictionary<string, int>();
        private readonly string[] _itemDataArray;

        internal CodeGenerator(string dirName, MapData mapData)
        {
            _dirName = dirName;
            _mapData = mapData;

            DirectoryInfo dirInfo = new DirectoryInfo(dirName);
            foreach (FileInfo file in dirInfo.GetFiles())
            {
                file.Delete();
            }

            _currentStringOffset = 1;
            _currentIntArrayOffset = 1;
            //_currentDoubleArrayOffset = 0;
            _currentPointElementOffset = 0;
            _currentLineElementOffset = 0;
            _currentPolygonElementOffset = 0;
            _currentMultipointItemOffset = 0;
            _currentPointLookOffset = 0;
            _currentLineLookOffset = 0;
            _currentPolygonLookOffset = 0;
            _currentNameTranslationOffset = 0;
            _currentElementNameOffset = 0;
            _currentPointListOffset = 0;

            _pointElementCount = 0;
            _lineElementCount = 0;
            _polygonElementCount = 0;

            _stringDictionary.Add("", 0);

            _itemDataArray = new string[(ItemId.MaxValue + 1) * mapData.XmlMapData.resolutionList.Length];
        }

        internal void Initialize()
        {
            Append("Strings.cpp", "namespace map_server\n{\nunsigned char strings[] =\n{\n// 0: Empty string\n0");
            Append("IntArrays.cpp", "namespace map_server\n{\nint intArrays[] =\n{\n0");
            //append("DoubleArrays.cpp", "namespace map_server\n{\ndouble doubleArrays[] =\n{");
            Append("PointElements.cpp", "namespace map_server\n{\nint pointElements[] =\n{");
            Append("LineElements.cpp", "namespace map_server\n{\nint lineElements[] =\n{");
            Append("PolygonElements.cpp", "namespace map_server\n{\nint polygonElements[] =\n{");
            Append("MultipointItems.cpp", "namespace map_server\n{\nint multipointItems[] =\n{");
            Append("PointLooks.cpp", "namespace map_server\n{\nint pointLooks[] =\n{");
            Append("LineLooks.cpp", "namespace map_server\n{\nint lineLooks[] =\n{");
            Append("PolygonLooks.cpp", "namespace map_server\n{\nint polygonLooks[] =\n{");
            Append("NameTranslations.cpp", "namespace map_server\n{\nint nameTranslations[] =\n{");
            Append("ElementNames.cpp", "namespace map_server\n{\nint elementNames[] =\n{");
            Append("PointLists.cpp", "#include \"PointLists.h\"\n\nnamespace map_server\n{\n\ntypedef struct { int a; int b; double *c; } pList;\n\npList pointLists[] =\n{");
            Append("PointLists.h", "#pragma once\n\nnamespace map_server\n{\n");
            Append("ItemData.cpp", "namespace map_server\n{\n");
        }

        internal void CompleteGeneration(string mapInfo)
        {
            string code = String.Format(
                "namespace map_server\n{{\n    int pointElementCount = {0};\n    int lineElementCount = {1};\n    int polygonElementCount = {2};\n",
                _pointElementCount, _lineElementCount, _polygonElementCount);
            Append("MapData.cpp", code);

            int mapInfoOffset = GetStringOffset(mapInfo);
            XmlParameters parameters = _mapData.XmlMapData.parameters;
            code = String.Format(
                "    double zoomMinDistance = {0};\n    double zoomMaxDistance = {1};\n    double resolutionThreshold = {2};\n    double sizeParameter1 = {3};\n    double sizeParameter2 = {4};\n    int mapInfo = {5};\n",
                parameters.zoomMinDistance.ToString(CultureInfo.InvariantCulture), parameters.zoomMaxDistance.ToString(CultureInfo.InvariantCulture),
                parameters.resolutionThreshold.ToString(CultureInfo.InvariantCulture), parameters.sizeParameter1.ToString(CultureInfo.InvariantCulture),
                parameters.sizeParameter2.ToString(CultureInfo.InvariantCulture), mapInfoOffset);
            Append("MapData.cpp", code);

            List<string> sampleLengthList = new List<string>();
            int i, n = _mapData.XmlMapData.resolutionList.Length;
            for (i = 0; i < n; ++i)
            {
                XmlResolution resolution = _mapData.XmlMapData.resolutionList[i];
                double sampleLength = resolution.sampleLength1 * (double)resolution.sampleRatio;
                sampleLengthList.Add(sampleLength.ToString(CultureInfo.InvariantCulture));
            }

            code = String.Format("    int sampleLengthCount = {0};\n    double sampleLengths[] = {{{1}}};\n", n, String.Join(", ", sampleLengthList));
            Append("MapData.cpp", code);

            List<int> languageIdOffsetList = new List<int>();
            foreach (XmlLanguage language in _mapData.XmlMapData.parameters.languageList)
            {
                languageIdOffsetList.Add(GetStringOffset(language.id.ToString()));
            }
            code = String.Format("    int languageCount = {0};\n    int languageIds[] = {{{1}}};\n    int itemCount = {2};\n}}\n",
                                 _mapData.XmlMapData.parameters.languageList.Count(), String.Join(", ", languageIdOffsetList), ItemId.MaxValue + 1);
            Append("MapData.cpp", code);

            Append("ItemData.cpp", "unsigned char *itemData[] = {\n");
            int j;
            for (j = 0; j <= ItemId.MaxValue; ++j)
            {
                List<string> data = new List<string>();
                for (i = 0; i < n; ++i)
                {
                    data.Add(_itemDataArray[j * n + i]);
                }

                Append("ItemData.cpp", String.Join(",", data));
                if (j != ItemId.MaxValue)
                {
                    Append("ItemData.cpp", ",");
                }

                Append("ItemData.cpp", "\n");
            }

            Append("ItemData.cpp", "};\n");

            Append("Strings.cpp", "\n};\n}\n");
            Append("IntArrays.cpp", "\n};\n}\n");
            //append("DoubleArrays.cpp", "\n};\n}\n");
            Append("PointElements.cpp", "\n};\n}\n");
            Append("LineElements.cpp", "\n};\n}\n");
            Append("PolygonElements.cpp", "\n};\n}\n");
            Append("MultipointItems.cpp", "\n};\n}\n");
            Append("PointLooks.cpp", "\n};\n}\n");
            Append("LineLooks.cpp", "\n};\n}\n");
            Append("PolygonLooks.cpp", "\n};\n}\n");
            Append("NameTranslations.cpp", "\n};\n}\n");
            Append("ElementNames.cpp", "\n};\n}\n");
            Append("PointLists.cpp", "\n};\n}\n");
            Append("PointLists.h", "\n}\n");
            Append("ItemData.cpp", "\n}\n");
        }

        private int GetStringOffset(string str)
        {
            int offset;
            if (!_stringDictionary.TryGetValue(str, out offset))
            {
                offset = _currentStringOffset;
                _stringDictionary.Add(str, _currentStringOffset);

                string code = String.Format(",\n// {0} \"{1}\"\n", _currentStringOffset, str);

                byte[] bytes = Encoding.UTF8.GetBytes(str);
                code += String.Join(",", bytes);
                code += ",0";

                _currentStringOffset += bytes.Count() + 1;

                Append("Strings.cpp", code);
            }

            return offset;
        }

        internal int AddPointElement(PointMapElement element, XmlProjectionEnum projection)
        {
            int idOffset = GetStringOffset(element.Id);
            int itemId = element.ItemId.Value;

            double x = 0.0, y = 0.0;
            GeoPoint? point = element.Point;
            if (point == null)
            {
                MessageLogger.AddMessage(XmlLogLevelEnum.ERROR, $"No GeoPoint for element {element.Id}");
                return -1;
            }

            if (point.GetProjection(projection, out x, out y) != 0)
            {
                return -1;
            }

            y = -y;
            int[] xInt = DoubleToIntArray(x);
            int[] yInt = DoubleToIntArray(y);

            int[] importance = DoubleToIntArray(element.Importance);

            List<int> lookOffsetList = new List<int>();
            foreach (Look look in element.Looks)
            {
                lookOffsetList.Add(look.CppOffset);
            }

            int looksOffset = 0;
            if (lookOffsetList.Count() != 0)
            {
                looksOffset = GetIntArrayOffset(lookOffsetList);
            }

            int framingLevel = element.Category.XmlCategory.framingLevel;

            int? translationsOffset = AddElementName(element);
            if (translationsOffset == null)
            {
                return -1;
            }

            int infoJsonOffset = GetStringOffset(element.GetInfoJson());

            string code = String.Format("{0}\n// {1} \"{2}\", ...\n{3},{4},{5},{6},{7},{8},{9},{10},{11},{12},{13},{14},{15}",
                _currentPointElementOffset == 0 ? "" : ",", _currentPointElementOffset, element.Id,
                idOffset, itemId, xInt[0], xInt[1], yInt[0], yInt[1], importance[0], importance[1], lookOffsetList.Count(), looksOffset,
                framingLevel, translationsOffset, infoJsonOffset);

            Append("PointElements.cpp", code);
            _currentPointElementOffset += 13;
            ++_pointElementCount;

            string infoJson = String.Format("{{\"type\":\"point\",\"x\":{0},\"y\":{1}}}", x.ToString("G6", CultureInfo.InvariantCulture), y.ToString("G6", CultureInfo.InvariantCulture));
            byte[] bytes = Encoding.UTF8.GetBytes(infoJson);
            Append("ItemData.cpp", String.Format("unsigned char _{0}__j[] = {{{1},0}};\n", element.Id, String.Join(",", bytes)));

            int i, n = _mapData.XmlMapData.resolutionList.Length;
            for (i = 0; i < n; ++i)
            {
                _itemDataArray[itemId * n + i] = String.Format("_{0}__j", element.Id);
            }

            return 0;
        }

        internal int AddLineElement(LineMapElement element)
        {
            int idOffset = GetStringOffset(element.Id);

            List<int> itemOffsetList = new List<int>();
            foreach (LineLinePart part in element.PartList)
            {
                itemOffsetList.Add(part.MapItemCppOffset);
            }

            int itemsOffset = 0;
            if (itemOffsetList.Count() != 0)
            {
                itemsOffset = GetIntArrayOffset(itemOffsetList);
            }

            List<int> lookOffsetList = new List<int>();
            foreach (Look look in element.Looks)
            {
                lookOffsetList.Add(look.CppOffset);
            }

            int looksOffset = 0;
            if (lookOffsetList.Count() != 0)
            {
                looksOffset = GetIntArrayOffset(lookOffsetList);
            }

            int framingLevel = element.Category.XmlCategory.framingLevel;

            int[] importance = DoubleToIntArray(element.Importance);

            int? translationsOffset = AddElementName(element);
            if (translationsOffset == null)
            {
                return -1;
            }

            int infoJsonOffset = GetStringOffset(element.GetInfoJson());

            string code = String.Format("{0}\n// {1} \"{2}\", ...\n{3},{4},{5},{6},{7},{8},{9},{10},{11},{12}",
                _currentLineElementOffset == 0 ? "" : ",", _currentLineElementOffset, element.Id,
                idOffset, itemOffsetList.Count(), itemsOffset, lookOffsetList.Count(), looksOffset,
                framingLevel, importance[0], importance[1], translationsOffset, infoJsonOffset);

            Append("LineElements.cpp", code);
            _currentLineElementOffset += 10;
            ++_lineElementCount;

            return 0;
        }

        internal int AddPolygonElement(PolygonMapElement element)
        {
            List<int> itemOffsetList = new List<int>();
            foreach (OrientedLineList list in element.CompoundPolygonList)
            {
                foreach (OrientedPolygonLinePart linePart in list.LineList)
                {
                    itemOffsetList.Add(linePart.MapItemCppOffset);
                }
            }

            foreach (PolygonPolygonPart part in element.PolygonPartList)
            {
                itemOffsetList.Add(part.MapItemCppOffset);
            }

            int idOffset = GetStringOffset(element.Id);

            int itemsOffset = 0;
            if (itemOffsetList.Count() != 0)
            {
                itemsOffset = GetIntArrayOffset(itemOffsetList);
            }

            int coveredElementsOffset = 0;
            if (element.CoveredElementList.Count() != 0)
            {
                List<int> stringOffsets = new List<int>();
                foreach (string str in element.CoveredElementList)
                {
                    stringOffsets.Add(GetStringOffset(str));
                }

                coveredElementsOffset = GetIntArrayOffset(stringOffsets);
            }

            int[] importance = DoubleToIntArray(element.Importance);

            List<int> lookOffsetList = new List<int>();
            foreach (Look look in element.Looks)
            {
                lookOffsetList.Add(look.CppOffset);
            }

            int looksOffset = 0;
            if (lookOffsetList.Count() != 0)
            {
                looksOffset = GetIntArrayOffset(lookOffsetList);
            }

            int framingLevel = element.Category.XmlCategory.framingLevel;

            int? translationsOffset = AddElementName(element);
            if (translationsOffset == null)
            {
                return -1;
            }

            int infoJsonOffset = GetStringOffset(element.GetInfoJson());

            string code = String.Format("{0}\n// {1} \"{2}\", ...\n{3},{4},{5},{6},{7},{8},{9},{10},{11},{12},{13},{14},{15}",
                _currentPolygonElementOffset == 0 ? "" : ",", _currentPolygonElementOffset, element.Id,
                idOffset, element.ContourMapItem.CppOffset, itemOffsetList.Count(), itemsOffset,
                element.CoveredElementList.Count(), coveredElementsOffset, importance[0], importance[1],
                lookOffsetList.Count(), looksOffset, framingLevel, translationsOffset, infoJsonOffset);

            Append("PolygonElements.cpp", code);
            _currentPolygonElementOffset += 13;
            ++_polygonElementCount;

            return 0;
        }

        private int? AddElementName(MapElement element)
        {
            Dictionary<string, List<List<string>>> nameDictionary = element.NameDictionary;

            List<int> translationOffset = new List<int>();

            int i, n = _mapData.XmlMapData.parameters.languageList.Count();
            for (i = 0; i < n; ++i)
            {
                string languageId = _mapData.XmlMapData.parameters.languageList[i].id.ToString();

                if (nameDictionary.ContainsKey(languageId))
                {
                    List<List<string>> translation = nameDictionary[languageId];
                    List<int> nameOffset = new List<int>();

                    foreach (List<string> name in translation)
                    {
                        List<int> lineOffset = new List<int>();
                        foreach (string line in name)
                        {
                            lineOffset.Add(GetStringOffset(line));
                        }

                        int linesOffset = 0;
                        if (lineOffset.Count() != 0)
                        {
                            linesOffset = GetIntArrayOffset(lineOffset);
                        }

                        string code1 = String.Format("{0}\n// {1}\n{2},{3}", _currentElementNameOffset == 0 ? "" : ",", _currentElementNameOffset, lineOffset.Count(), linesOffset);
                        Append("ElementNames.cpp", code1);
                        nameOffset.Add(_currentElementNameOffset);
                        _currentElementNameOffset += 2;
                    }

                    int namesOffset = 0;
                    if (nameOffset.Count() != 0) namesOffset = GetIntArrayOffset(nameOffset);

                    string code2 = String.Format("{0}\n// {1}\n{2},{3}", _currentNameTranslationOffset == 0 ? "" : ",", _currentNameTranslationOffset, nameOffset.Count(), namesOffset);
                    Append("NameTranslations.cpp", code2);
                    translationOffset.Add(_currentNameTranslationOffset);
                    _currentNameTranslationOffset += 2;
                }
                else
                {
                    MessageLogger.AddMessage(XmlLogLevelEnum.ERROR, $"Missing name for element '{element.Id}' in language '{languageId}'");
                    return null;
                }
            }

            if (translationOffset.Count() != 0)
            {
                return GetIntArrayOffset(translationOffset);
            }

            return 0;
        }

        internal int AddMultipointItem(double xMin, double xMax, double yMin, double yMax, int itemId, string itemName, List<List<double>> lineList, bool cap1Round, bool cap2Round, string type)
        {
            int offset = _currentMultipointItemOffset;

            int[] xMinInt = DoubleToIntArray(xMin);
            int[] xMaxInt = DoubleToIntArray(xMax);
            int[] yMinInt = DoubleToIntArray(-yMax);
            int[] yMaxInt = DoubleToIntArray(-yMin);

            int i = 0;
            List<int> pointListOffsets = new List<int>();
            StringBuilder fileContent = new StringBuilder();
            fileContent.Append("namespace map_server\n{\n");
            foreach (List<double> pointList in lineList)
            {
                pointListOffsets.Add(AddPointList(pointList, itemName, itemId, fileContent, i, type));
                ++i;
            }

            fileContent.Append("\n}\n");

            string fileName = String.Format("_{0}.cpp", itemName.Replace("#", "_").Replace("!", "_").Replace("~", "_"));
            File.WriteAllText(Path.Combine(_dirName, fileName), fileContent.ToString());

            int pointArrayOffset = GetIntArrayOffset(pointListOffsets);

            string code = String.Format("{0}\n// {1} ({2})\n{3},{4},{5},{6},{7},{8},{9},{10},{11},{12},{13},{14}",
                offset == 0 ? "" : ",", offset, itemName,
                xMinInt[0], xMinInt[1], xMaxInt[0], xMaxInt[1], yMinInt[0], yMinInt[1], yMaxInt[0], yMaxInt[1], itemId, pointArrayOffset,
                cap1Round ? 1 : 0, cap2Round ? 1 : 0);

            Append("MultipointItems.cpp", code);
            _currentMultipointItemOffset += 12;

            return offset;
        }

        private int AddPointList(List<double> pointList, string itemName, int itemId, StringBuilder fileContent, int i, string type)
        {
            // TODO: Return error if several 'itemCppId' are identical
            // TODO: Handle other incorrect chars than '_', '!' and '~' or return error if 'itemName' contains such chars
            string itemCppId = String.Format("_{0}_{1}", itemName.Replace("#", "_").Replace("!", "_").Replace("~", "_"), i);

            Append("PointLists.h", String.Format("extern double {0}[];\n", itemCppId));

            int offset = _currentPointListOffset;

            //int arrayOffset = getDoubleArrayOffset(pointList);
            fileContent.Append(String.Format("double {0}[] =\n{{{1}}};\n",
                itemCppId, String.Join(",", pointList.Select(v => v.ToString("G", CultureInfo.InvariantCulture)))));

            List<string> pointJsonList = new List<string>();
            int j, n = pointList.Count() / 6;
            for (j = 0; j < n; ++j)
            {
                double x = pointList[j * 6 + 4];
                double y = pointList[j * 6 + 5];
                string pointJson = String.Format("{{\"x\":{0},\"y\":{1}}}", x.ToString("G6", CultureInfo.InvariantCulture), y.ToString("G6", CultureInfo.InvariantCulture));
                pointJsonList.Add(pointJson);
            }
            string infoJson = String.Format("{{\"type\":\"{0}\",\"points\":[{1}]}}", type, String.Join(",", pointJsonList));

            byte[] bytes = Encoding.UTF8.GetBytes(infoJson);
            fileContent.Append(String.Format("unsigned char {0}__j[] = {{{1},0}};\n", itemCppId, String.Join(",", bytes)));

            Append("ItemData.cpp", String.Format("extern unsigned char {0}__j[];\n", itemCppId));
            _itemDataArray[itemId * _mapData.XmlMapData.resolutionList.Length + i] = String.Format("{0}__j", itemCppId);

            string code = String.Format("{0}\n// {1}\n{2},0,{3}",
                offset == 0 ? "" : ",", offset, pointList.Count() / 6, itemCppId);

            Append("PointLists.cpp", code);
            _currentPointListOffset += 1;

            return offset;
        }

        internal int AddPointLook(int lookId, XmlPointLook look)
        {
            int offset = _currentPointLookOffset;

            int[] pointSize = DoubleToIntArray(look.pointSize);
            int[] textSize = DoubleToIntArray(look.textSize);
            int[] pointOpacity = DoubleToIntArray((double)look.pointAlpha / 255.0);
            int[] textOpacity = DoubleToIntArray((double)look.textAlpha / 255.0);
            int pointColorOffset = GetStringOffset(String.Format("#{0:x2}{1:x2}{2:x2}", look.pointRed, look.pointGreen, look.pointBlue));
            int textColorOffset = GetStringOffset(String.Format("#{0:x2}{1:x2}{2:x2}", look.textRed, look.textGreen, look.textBlue));

            string code = String.Format("{0}\n// {1}\n{2},{3},{4},{5},{6},{7},{8},{9},{10},{11},{12},{13}",
                offset == 0 ? "" : ",", offset,
                lookId, (int)look.pointZIndex, pointSize[0], pointSize[1], pointOpacity[0], pointOpacity[1], pointColorOffset,
                textColorOffset, textSize[0], textSize[1], textOpacity[0], textOpacity[1]);

            Append("PointLooks.cpp", code);
            _currentPointLookOffset += 12;

            return offset;
        }

        internal int AddLineLook(int lookId, XmlLineLook look)
        {
            int offset = _currentLineLookOffset;

            int[] lineSize = DoubleToIntArray(look.lineSize);
            int[] textSize = DoubleToIntArray(look.textSize);
            int[] lineOpacity = DoubleToIntArray((double)look.lineAlpha / 255.0);
            int[] textOpacity = DoubleToIntArray((double)look.textAlpha / 255.0);
            int lineColorOffset = GetStringOffset(String.Format("#{0:x2}{1:x2}{2:x2}", look.lineRed, look.lineGreen, look.lineBlue));
            int textColorOffset = GetStringOffset(String.Format("#{0:x2}{1:x2}{2:x2}", look.textRed, look.textGreen, look.textBlue));

            string code = String.Format("{0}\n// {1}\n{2},{3},{4},{5},{6},{7},{8},{9},{10},{11},{12},{13}",
                offset == 0 ? "" : ",", offset,
                lookId, (int)look.lineZIndex, lineSize[0], lineSize[1], lineOpacity[0], lineOpacity[1], lineColorOffset,
                textColorOffset, textSize[0], textSize[1], textOpacity[0], textOpacity[1]);

            Append("LineLooks.cpp", code);
            _currentLineLookOffset += 12;

            return offset;
        }

        internal int? AddPolygonLook(int lookId, XmlPolygonLook1? look1, XmlPolygonLook2? look2)
        {
            int contourZIndex, contourAlpha, contourRed, contourGreen, contourBlue;
            int fillZIndex, fillAlpha, fillRed, fillGreen, fillBlue;
            int textAlpha, textRed, textGreen, textBlue;
            double contourSize, textSize;

            if (look1 != null && look2 == null)
            {
                contourZIndex = look1.contourZIndex;
                contourAlpha = (int)look1.contourAlpha;
                contourRed = (int)look1.contourRed;
                contourGreen = (int)look1.contourGreen;
                contourBlue = (int)look1.contourBlue;
                contourSize = look1.contourSize;
                fillZIndex = look1.fillZIndex;
                fillAlpha = (int)look1.contourAlpha;
                fillRed = 255 - (int)((double)(255 - look1.contourRed) * look1.fillLightRatio);
                fillGreen = 255 - (int)((double)(255 - look1.contourGreen) * look1.fillLightRatio);
                fillBlue = 255 - (int)((double)(255 - look1.contourBlue) * look1.fillLightRatio);
                textAlpha = (int)look1.textAlpha;
                textRed = (int)look1.textRed;
                textGreen = (int)look1.textGreen;
                textBlue = (int)look1.textBlue;
                textSize = look1.textSize;
            }
            else if (look2 != null && look1 == null)
            {
                contourZIndex = look2.contourZIndex;
                contourAlpha = (int)look2.contourAlpha;
                contourRed = (int)look2.contourRed;
                contourGreen = (int)look2.contourGreen;
                contourBlue = (int)look2.contourBlue;
                contourSize = look2.contourSize;
                fillZIndex = look2.fillZIndex;
                fillAlpha = (int)look2.fillAlpha;
                fillRed = (int)look2.fillRed;
                fillGreen = (int)look2.fillGreen;
                fillBlue = (int)look2.fillBlue;
                textAlpha = (int)look2.textAlpha;
                textRed = (int)look2.textRed;
                textGreen = (int)look2.textGreen;
                textBlue = (int)look2.textBlue;
                textSize = look2.textSize;
            }
            else
            {
                MessageLogger.AddMessage(XmlLogLevelEnum.ERROR, "Exactly one of look1 and look2 must be non-null in CodeGenerator.AddPolygonLook");
                return null;
            }

            int offset = _currentPolygonLookOffset;

            int[] contourSizeInt = DoubleToIntArray(contourSize);
            int[] textSizeInt = DoubleToIntArray(textSize);
            int[] contourOpacity = DoubleToIntArray((double)contourAlpha / 255.0);
            int[] textOpacity = DoubleToIntArray((double)textAlpha / 255.0);
            int[] fillOpacity = DoubleToIntArray((double)fillAlpha / 255.0);
            int contourColorOffset = GetStringOffset(String.Format("#{0:x2}{1:x2}{2:x2}", contourRed, contourGreen, contourBlue));
            int textColorOffset = GetStringOffset(String.Format("#{0:x2}{1:x2}{2:x2}", textRed, textGreen, textBlue));
            int fillColorOffset = GetStringOffset(String.Format("#{0:x2}{1:x2}{2:x2}", fillRed, fillGreen, fillBlue));

            string code = String.Format("{0}\n// {1}\n{2},{3},{4},{5},{6},{7},{8},{9},{10},{11},{12},{13},{14},{15},{16},{17}",
                offset == 0 ? "" : ",", offset,
                lookId, contourZIndex, contourSizeInt[0], contourSizeInt[1], contourOpacity[0], contourOpacity[1], contourColorOffset,
                textColorOffset, textSizeInt[0], textSizeInt[1], textOpacity[0], textOpacity[1],
                fillZIndex, fillColorOffset, fillOpacity[0], fillOpacity[1]);

            Append("PolygonLooks.cpp", code);
            _currentPolygonLookOffset += 16;

            return offset;
        }

        private int GetIntArrayOffset(IEnumerable<int> values)
        {
            int offset = _currentIntArrayOffset;

            string code = String.Format(",\n// {0}\n{1}", offset, String.Join(",", values));
            Append("IntArrays.cpp", code);
            _currentIntArrayOffset += values.Count();

            return offset;
        }

        /*private int getDoubleArrayOffset(IEnumerable<double> values)
        {
            int offset = _currentDoubleArrayOffset;

            string code = String.Format("{0}\n// {1}\n{2}",
                offset == 0 ? "" : ",", offset, String.Join(",", values.Select(v => v.ToString("G", _cultureInfo))));
            append("DoubleArrays.cpp", code);
            _currentDoubleArrayOffset += values.Count();

            return offset;
        }*/

        private int[] DoubleToIntArray(double d)
        {
            byte[] b = BitConverter.GetBytes(d);
            int[] r = new int[2];
            r[0] = (((int)b[3]) << 24) | (((int)b[2]) << 16) | (((int)b[1]) << 8) | ((int)b[0]);
            r[1] = (((int)b[7]) << 24) | (((int)b[6]) << 16) | (((int)b[5]) << 8) | ((int)b[4]);
            return r;
        }

        private void Append(string fileName, string text)
        {
            string path = Path.Combine(_dirName, fileName);

            if (!_streamWriterDictionary.TryGetValue(path, out StreamWriter? file))
            {
                file = new StreamWriter(path);
                _streamWriterDictionary.Add(path, file);
            }

            file.Write(text);
        }

        public void Dispose()
        {
            foreach (StreamWriter file in _streamWriterDictionary.Values)
            {
                file.Dispose();
            }

            _streamWriterDictionary.Clear();
        }
    }
}
