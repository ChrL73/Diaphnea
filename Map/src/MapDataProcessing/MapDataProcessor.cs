// SPDX-FileCopyrightText: 2016-2018, 2026 Christophe LEFEBVRE <https://github.com/ChrL73>
// SPDX-License-Identifier: AGPL-3.0-only

using System.Text;
using System.Globalization;
using System.Xml;
using System.Xml.Schema;
using System.Xml.Serialization;

namespace MapDataProcessing
{
    internal class MapDataProcessor
    {
        private readonly String _configFile;
        private MapData? _mapData;
        private readonly Dictionary<String, MapElement> _elementDictionary = new Dictionary<string, MapElement>();
        private readonly Dictionary<String, List<LineMapElement>> _attachedLineElementDictionary = new Dictionary<string, List<LineMapElement>>();
        private readonly Dictionary<String, List<LineMapElement>> _attachedPolygonElementDictionary = new Dictionary<string, List<LineMapElement>>();
        private readonly Dictionary<String, int> _fileNameDictionary = new Dictionary<string, int>();
        private readonly ElementLinker _elementLinker = new ElementLinker();

        internal MapDataProcessor(String configFile)
        {
            _configFile = configFile;
        }

        internal int Run()
        {
            int result = 0;

            PolygonLinePart.Reset();
            PolygonPolygonPart.Reset();
            LineLinePart.Reset();
            GeoPoint.Reset();
            ElementName.Reset();
            ItemId.Reset();
            Look.Reset();
            Category.Reset();
            KmlFileData.Reset();
            MultipointItem.Reset();

            if (result == 0)
            {
                MessageLogger.AddMessage(XmlLogLevelEnum.MESSAGE, String.Format("Loading configurationfile {0} ...", _configFile));
                result = LoadData();
            }

            if (!MessageLogger.IsInitialized)
            {
                MessageLogger.Initialize(MessageLogger.LogFileName, MessageLogger.FileLogLevel, MessageLogger.ConsoleLogLevel);
            }

            if (_mapData == null)
            {
                MessageLogger.AddMessage(XmlLogLevelEnum.ERROR, "_mapData is null after LoadData()");
                return -1;
            }

            if (result == 0)
            {
                MessageLogger.AddMessage(XmlLogLevelEnum.MESSAGE, "Creating elements...");
                result = CreateElements();
            }

            if (result == 0)
            {
                MessageLogger.AddMessage(XmlLogLevelEnum.MESSAGE, "Linking line elements...");
                result = AttachElements();
            }

            if (result == 0)
            {
                MessageLogger.AddMessage(XmlLogLevelEnum.MESSAGE, "Adding KML files...");
                result = AddKmlFiles(_mapData.XmlMapData.parameters.kmlDir);
            }

            if (result == 0)
            {
                MessageLogger.AddMessage(XmlLogLevelEnum.MESSAGE, "Forming elements parts...");
                result = FormParts();
            }

            if (result == 0)
            {
                MessageLogger.AddMessage(XmlLogLevelEnum.MESSAGE, "Smoothing line parts of polygon elements...");
                result = PolygonLinePart.SmoothAll(_mapData);
            }

            if (result == 0)
            {
                MessageLogger.AddMessage(XmlLogLevelEnum.MESSAGE, "Smoothing polygon parts of polygon elements...");
                result = PolygonPolygonPart.SmoothAll(_mapData);
            }

            if (result == 0)
            {
                MessageLogger.AddMessage(XmlLogLevelEnum.MESSAGE, "Classifying segment for superposing algorithm...");
                foreach (XmlResolution xmlResolution in _mapData.XmlMapData.resolutionList)
                {
                    result = _mapData.LineSuperposerDictionary[xmlResolution].ClassifySegments(_mapData.XmlMapData.parameters.superposingThreshold);

                    if (result != 0)
                    {
                        break;
                    }
                }
            }

            if (result == 0)
            {
                MessageLogger.AddMessage(XmlLogLevelEnum.MESSAGE, "Smoothing line parts of line elements...");
                result = LineLinePart.SmoothAll(_mapData);
            }

            if (result == 0)
            {
                MessageLogger.AddMessage(XmlLogLevelEnum.MESSAGE, "Forming contours of polygon elements...");
                result = FormContours();
            }

            if (result == 0)
            {
                MessageLogger.AddMessage(XmlLogLevelEnum.MESSAGE, "Linking elements...");
                result = LinkElements();
            }

            if (result == 0)
            {
                MessageLogger.AddMessage(XmlLogLevelEnum.MESSAGE, "C++ code generation...");
                result = GenerateCode();
                Console.WriteLine();
            }

            return result;
        }

        private int LoadData()
        {
            XmlReader reader;
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.ValidationType = ValidationType.Schema;
            settings.ValidationFlags |= XmlSchemaValidationFlags.ProcessInlineSchema;
            settings.ValidationFlags |= XmlSchemaValidationFlags.ProcessSchemaLocation;
            settings.ValidationFlags |= XmlSchemaValidationFlags.ProcessIdentityConstraints;

            // Enable external schema resolution.
            settings.XmlResolver = new XmlUrlResolver();

            // Treat all validation warnings as errors.
            settings.ValidationFlags |= XmlSchemaValidationFlags.ReportValidationWarnings;
            settings.ValidationEventHandler += (_, e) => throw e.Exception;

            try
            {
                reader = XmlReader.Create(_configFile, settings);
            }
            catch (Exception e)
            {
                Console.WriteLine("Fail to open file {0}", _configFile);
                Console.WriteLine(e.Message);
                return -1;
            }

            using (reader)
            {
                try
                {
                    while (reader.Read())
                    {
                    }
                }
                catch (Exception e)
                {
                    Console.WriteLine("Error in file {0}", _configFile);
                    Console.WriteLine(e.Message);
                    if (e.InnerException != null)
                    {
                        Console.WriteLine(e.InnerException.Message);
                    }

                    return -1;
                }
            }

            try
            {
                reader = XmlReader.Create(_configFile, settings);
            }
            catch (Exception e)
            {
                Console.WriteLine("Fail to open file {0}", _configFile);
                Console.WriteLine(e.Message);
                return -1;
            }

            XmlSerializer serializer = new XmlSerializer(typeof(XmlMapData));
            XmlMapData? mapData = null;

            using (reader)
            {
                try
                {
                    mapData = (XmlMapData?)serializer.Deserialize(reader) ?? throw new InvalidOperationException("Deserialization returned null.");
                }
                catch (Exception e)
                {
                    Console.WriteLine("Fail to deserialize content of file {0}", _configFile);
                    Console.WriteLine(e.Message);
                    if (e.InnerException != null)
                    {
                        Console.WriteLine(e.InnerException.Message);
                    }

                    return -1;
                }
            }

            double previousSampleLength = 0.0;

            foreach (XmlResolution resolution in mapData.resolutionList)
            {
                double sampleLength = resolution.sampleLength1 * resolution.sampleRatio;

                if (sampleLength <= previousSampleLength)
                {
                    MessageLogger.AddMessage(XmlLogLevelEnum.ERROR, "Sampling lengths must be in strictly increasing order");
                    return -1;
                }

                previousSampleLength = sampleLength;
            }

            _mapData = new MapData(mapData);

            MessageLogger.Initialize(mapData.parameters.logFileName, mapData.parameters.fileLogLevel, mapData.parameters.consoleLogLevel);

            return 0;
        }

        private int CreateElements()
        {
            if (_mapData == null)
            {
                MessageLogger.AddMessage(XmlLogLevelEnum.ERROR, "_mapData is null in CreateElements()");
                return -1;
            }

            try
            {
                foreach (XmlPolygonElement xmlPolygonElement in _mapData.XmlMapData.elementList.polygonElementList)
                {
                    String id = xmlPolygonElement.id.Substring(2);

                    List<string> coveredElementList = new List<string>();
                    foreach (XmlCoveredElement coveredElement in xmlPolygonElement.coveredElementList)
                    {
                        coveredElementList.Add(coveredElement.id.Substring(2));
                    }

                    List<string> lookIds = new List<string>();
                    foreach (XmlPolygonLookRef lookRef in xmlPolygonElement.looks)
                    {
                        lookIds.Add(lookRef.id);
                    }

                    double importance = _mapData.GetCategory(xmlPolygonElement.category).Importance + xmlPolygonElement.importance;

                    PolygonMapElement polygonMapElement = new PolygonMapElement(id, _mapData, xmlPolygonElement.name, xmlPolygonElement.shortName,
                                                                                importance, lookIds, xmlPolygonElement.category, coveredElementList);
                    _elementDictionary.Add(id, polygonMapElement);
                    _elementLinker.AddElement(id, polygonMapElement);
                }

                foreach (XmlLineElement xmlLineElement in _mapData.XmlMapData.elementList.lineElementList)
                {
                    String id = xmlLineElement.id.Substring(2);

                    List<string> lookIds = new List<string>();
                    foreach (XmlLineLookRef lookRef in xmlLineElement.looks)
                    {
                        lookIds.Add(lookRef.id);
                    }

                    double importance = _mapData.GetCategory(xmlLineElement.category).Importance + xmlLineElement.importance;

                    LineMapElement lineMapElement = new LineMapElement(id, _mapData, xmlLineElement.name, xmlLineElement.shortName, importance, lookIds, xmlLineElement.category);
                    _elementDictionary.Add(id, lineMapElement);
                    _elementLinker.AddElement(id, lineMapElement);
                }

                foreach (XmlPointElement xmlPointElement in _mapData.XmlMapData.elementList.pointElementList)
                {
                    String id = xmlPointElement.id.Substring(2);

                    List<string> lookIds = new List<string>();
                    foreach (XmlPointLookRef lookRef in xmlPointElement.looks)
                    {
                        lookIds.Add(lookRef.id);
                    }

                    double importance = _mapData.GetCategory(xmlPointElement.category).Importance + xmlPointElement.importance;

                    PointMapElement pointMapElement = new PointMapElement(id, _mapData, xmlPointElement.name, xmlPointElement.shortName, importance, lookIds, xmlPointElement.category);
                    _elementDictionary.Add(id, pointMapElement);
                    _elementLinker.AddElement(id, pointMapElement);
                }
            }
            catch (InvalidOperationException e)
            {
                MessageLogger.AddMessage(XmlLogLevelEnum.ERROR, $"Cannot create map elements: {e.Message}");
                return -1;
            }

            return 0;
        }

        private int AttachElements()
        {
            if (_mapData == null)
            {
                MessageLogger.AddMessage(XmlLogLevelEnum.ERROR, "_mapData is null in AttachElements()");
                return -1;
            }

            foreach (XmlLineElement xmlLineElement in _mapData.XmlMapData.elementList.lineElementList)
            {
                String id = xmlLineElement.id.Substring(2);
                LineMapElement lineMapElement = (LineMapElement)_elementDictionary[id];

                foreach (XmlAttachedElement xmlAttachedElement in xmlLineElement.attachmentList)
                {
                    string attachedElementId = xmlAttachedElement.id.Substring(2);
                    MapElement attachedElement = _elementDictionary[attachedElementId];
                    bool onlyForLinker = xmlAttachedElement.onlyForLinkerSpecified && xmlAttachedElement.onlyForLinker;

                    if (attachedElement is LineMapElement)
                    {
                        if (!onlyForLinker)
                        {
                            if (!_attachedLineElementDictionary.ContainsKey(attachedElementId))
                            {
                                _attachedLineElementDictionary.Add(attachedElementId, new List<LineMapElement>());
                            }

                            _attachedLineElementDictionary[attachedElementId].Add(lineMapElement);
                        }

                        _elementLinker.AddAttachment(lineMapElement, (LineMapElement)attachedElement);
                    }
                    else if (attachedElement is PolygonMapElement)
                    {
                        if (!onlyForLinker)
                        {
                            if (!_attachedPolygonElementDictionary.ContainsKey(attachedElementId))
                            {
                                _attachedPolygonElementDictionary.Add(attachedElementId, new List<LineMapElement>());
                            }

                            _attachedPolygonElementDictionary[attachedElementId].Add(lineMapElement);
                        }
                    }
                    else
                    {
                        MessageLogger.AddMessage(XmlLogLevelEnum.ERROR,
                                                 String.Format("Element '{0}' can not be attached to element '{1}': Only line elements and polygon elements can be attached",
                                                 attachedElementId, id));
                        return -1;
                    }
                }
            }

            return 0;
        }

        private int AddKmlFiles(String path)
        {
            FileAttributes attr;
            try
            {
                attr = File.GetAttributes(path);
            }
            catch (Exception e)
            {
                MessageLogger.AddMessage(XmlLogLevelEnum.ERROR, $"Cannot access KML path {path}: {e.Message}");
                return -1;
            }

            if ((attr & FileAttributes.Directory) == FileAttributes.Directory)
            {
                //MessageLogger.AddMessage(XmlLogLevelEnum.MESSAGE, String.Format("Browsing Kml path {0} ...", path));
                List<String> entries = new List<String>(Directory.EnumerateFileSystemEntries(path));

                // Ensure reproducible output across operating systems by processing files in a consistent order.
                entries.Sort(StringComparer.Ordinal);

                foreach (String entry in entries)
                {
                    if (AddKmlFiles(entry) != 0)
                    {
                        return -1;
                    }
                }
            }
            else
            {
                if (String.Equals(Path.GetExtension(path), ".kml", StringComparison.OrdinalIgnoreCase))
                {
                    if (AddKmlFile(path) != 0)
                    {
                        return -1;
                    }
                }
            }

            return 0;
        }

        private int AddKmlFile(string path)
        {
            if (_mapData == null)
            {
                MessageLogger.AddMessage(XmlLogLevelEnum.ERROR, "_mapData is null in AddKmlFile()");
                return -1;
            }

            string name = Path.GetFileNameWithoutExtension(path);
            if (_fileNameDictionary.ContainsKey(name))
            {
                MessageLogger.AddMessage(XmlLogLevelEnum.ERROR, String.Format("Several KML files have the same name '{0}'", name));
                return -1;
            }

            _fileNameDictionary.Add(name, 0);
            string[] idList = name.Split('_');
            string exclusionTag = _mapData.XmlMapData.parameters.exclusionTag;

            if (exclusionTag == null || !idList.Contains(exclusionTag))
            {
                int i, n = idList.Length;
                for (i = 0; i < n; ++i)
                {
                    string id = idList[i];

                    MapElement? element;
                    if (_elementDictionary.TryGetValue(id, out element))
                    {
                        if (element.AddKmlFile(path) != 0)
                        {
                            return -1;
                        }

                        if (element is PolygonMapElement)
                        {
                            KmlFileData data = KmlFileData.GetData(path);
                            if (data.Type == KmlFileTypeEnum.LINE)
                            {
                                int j;
                                for (j = i + 1; j < n; ++j)
                                {
                                    string id2 = idList[j];
                                    MapElement? element2;
                                    if (_elementDictionary.TryGetValue(id2, out element2))
                                    {
                                        PolygonMapElement? polygon2 = element2 as PolygonMapElement;
                                        if (polygon2 != null && element.Category.Id == polygon2.Category.Id)
                                        {
                                            _elementLinker.AddNeighbor((PolygonMapElement)element, polygon2);
                                        }
                                    }
                                }
                            }
                        }
                    }

                    List<LineMapElement>? lineElementList;
                    if (_attachedLineElementDictionary.TryGetValue(id, out lineElementList))
                    {
                        foreach (LineMapElement lineElement in lineElementList)
                        {
                            if (lineElement.AttachLineLineKmlFile(path) != 0)
                            {
                                return -1;
                            }
                        }
                    }

                    if (_attachedPolygonElementDictionary.TryGetValue(id, out lineElementList))
                    {
                        foreach (LineMapElement lineElement in lineElementList)
                        {
                            if (lineElement.AttachPolygonLineKmlFile(path) != 0)
                            {
                                return -1;
                            }
                        }
                    }
                }
            }

            return 0;
        }

        private int FormParts()
        {
            foreach (MapElement element in _elementDictionary.Values)
            {
                if (element.FormParts1() != 0)
                {
                    return -1;
                }
            }

            foreach (MapElement element in _elementDictionary.Values)
            {
                if (element.FormParts2() != 0)
                {
                    return -1;
                }
            }

            return 0;
        }

        private int FormContours()
        {
            foreach (PolygonMapElement element in _elementDictionary.Values.OfType<PolygonMapElement>())
            {
                if (element.FormContours() != 0)
                {
                    return -1;
                }
            }

            return 0;
        }

        private int LinkElements()
        {
            if (_mapData == null)
            {
                MessageLogger.AddMessage(XmlLogLevelEnum.ERROR, "_mapData is null in LinkElements()");
                return -1;
            }

            XmlResolution? bestResolution = null;
            foreach (XmlResolution resolution in _mapData.XmlMapData.resolutionList)
            {
                if (bestResolution == null || resolution.sampleLength1 * (double)resolution.sampleRatio < bestResolution.sampleLength1 * (double)bestResolution.sampleRatio)
                {
                    bestResolution = resolution;
                }
            }

            _elementLinker.Resolution = bestResolution;
            _elementLinker.Projection = _mapData.XmlMapData.parameters.projection;
            _elementLinker.LinePointLinkThreshold = _mapData.XmlMapData.parameters.linePointLinkThreshold;

            foreach (PolygonMapElement element in _elementDictionary.Values.OfType<PolygonMapElement>())
            {
                if (_elementLinker.AddPolygon(element) != 0)
                {
                    return -1;
                }
            }

            if (_elementLinker.ClassifySegments() != 0)
            {
                return -1;
            }

            foreach (MapElement element in _elementDictionary.Values)
            {
                HashSet<MapElement>? linked1Elements = _elementLinker.GetLinked1Elements(element);
                if (linked1Elements == null)
                {
                    return -1;
                }

                foreach (MapElement linked1Element in linked1Elements)
                {
                    element.LinkedElements1.Add(linked1Element);
                    linked1Element.LinkedElements1.Add(element);
                }

                HashSet<MapElement>? linked2Elements = _elementLinker.GetLinked2Elements(element);
                if (linked2Elements == null)
                {
                    return -1;
                }

                foreach (MapElement linked2Element in linked2Elements)
                {
                    element.LinkedElements2.Add(linked2Element);
                    linked2Element.LinkedElements2.Add(element);
                }
            }

            foreach (MapElement element in _elementDictionary.Values)
            {
                HashSet<MapElement> elementsToLink = new HashSet<MapElement>();

                {
                    // If 'element' is a river, all rivers along the stream to the sea (or ocean) must be linked to 'element'
                    HashSet<MapElement>? downstream1Elements = _elementLinker.GetDownstreamElements(element);
                    if (downstream1Elements == null)
                    {
                        return -1;
                    }

                    foreach (MapElement downstream1Element in downstream1Elements)
                    {
                        if (!elementsToLink.Contains(downstream1Element))
                        {
                            elementsToLink.Add(downstream1Element);
                        }
                    }
                }

                foreach (MapElement linkedElement in element.LinkedElements1)
                {
                    // If 'linkedElement' is a river, all rivers along the stream to the sea (or ocean) must be linked to 'element'
                    HashSet<MapElement>? downstream1Elements = _elementLinker.GetDownstreamElements(linkedElement);
                    if (downstream1Elements == null)
                    {
                        return -1;
                    }

                    foreach (MapElement downstream1Element in downstream1Elements)
                    {
                        if (downstream1Element != element)
                        {
                            elementsToLink.Add(downstream1Element);
                        }
                    }
                }

                foreach (MapElement elementToLink in elementsToLink)
                {
                    element.LinkedElements1.Add(elementToLink);
                }
            }

            foreach (MapElement element in _elementDictionary.Values)
            {
                foreach (MapElement linkedElement1 in element.LinkedElements1)
                {
                    element.LinkedElements2.Remove(linkedElement1);
                }

                element.LinkedElements1.Remove(element);
                element.LinkedElements2.Remove(element);
            }

            return 0;
        }

        private int GenerateCode()
        {
            if (_mapData == null)
            {
                MessageLogger.AddMessage(XmlLogLevelEnum.ERROR, "_mapData is null in GenerateCode()");
                return -1;
            }

            string dirName = Path.Combine(_mapData.XmlMapData.parameters.cppGenerationDir, _mapData.XmlMapData.parameters.mapId);

            try
            {
                Directory.CreateDirectory(dirName);
            }
            catch (Exception e)
            {
                MessageLogger.AddMessage(XmlLogLevelEnum.ERROR, String.Format("Cannot create generation folder ({0}): {1}", _mapData.XmlMapData.parameters.cppGenerationDir, e.Message));
                return -1;
            }

            using CodeGenerator codeGenerator = new CodeGenerator(dirName, _mapData);
            codeGenerator.Initialize();

            foreach (Look look in _mapData.LookList)
            {
                if (look.GenerateCode(codeGenerator) != 0)
                {
                    return -1;
                }
            }

            if (PolygonLinePart.GenerateCode(codeGenerator, _mapData) != 0)
            {
                return -1;
            }

            if (PolygonPolygonPart.GenerateCode(codeGenerator, _mapData) != 0)
            {
                return -1;
            }

            if (LineLinePart.GenerateCode(codeGenerator, _mapData) != 0)
            {
                return -1;
            }

            foreach (MapElement element in _elementDictionary.Values)
            {
                if (element.GenerateCode(codeGenerator) != 0)
                {
                    return -1;
                }
            }

            string? mapInfo = GetMapInfoJson();

            if (mapInfo == null)
            {
                return -1;
            }

            codeGenerator.CompleteGeneration(mapInfo);

            return 0;
        }

        private string? GetMapInfoJson()
        {
            if (_mapData == null)
            {
                MessageLogger.AddMessage(XmlLogLevelEnum.ERROR, "_mapData is null in GetMapInfoJson()");
                return null;
            }

            StringBuilder mapInfo = new StringBuilder();

            mapInfo.Append("{\"elementIds\":[\"");

            List<string> elementIdList = new List<string>();
            foreach (XmlPointElement xmlPointElement in _mapData.XmlMapData.elementList.pointElementList)
            {
                elementIdList.Add(xmlPointElement.id.Substring(2));
            }

            foreach (XmlLineElement xmlLineElement in _mapData.XmlMapData.elementList.lineElementList)
            {
                elementIdList.Add(xmlLineElement.id.Substring(2));
            }

            foreach (XmlPolygonElement xmlPolygonElement in _mapData.XmlMapData.elementList.polygonElementList)
            {
                elementIdList.Add(xmlPolygonElement.id.Substring(2));
            }

            mapInfo.Append(String.Join("\",\"", elementIdList));

            mapInfo.Append("\"],\"languages\":[");

            List<string> languageList = new List<string>();
            foreach (XmlLanguage xmlLanguage in _mapData.XmlMapData.parameters.languageList)
            {
                languageList.Add(String.Format("{{\"id\":\"{0}\",\"name\":\"{1}\"}}", xmlLanguage.id, xmlLanguage.name));
            }

            mapInfo.Append(String.Join(",", languageList));

            mapInfo.Append("],\"names\":{");
            List<string> nameList = new List<string>();
            foreach (XmlName xmlName in _mapData.XmlMapData.parameters.mapName)
            {
                nameList.Add(String.Format("\"{0}\":\"{1}\"", xmlName.language, xmlName.text));
            }

            mapInfo.Append(String.Join(",", nameList));

            mapInfo.Append("},\"categories\":[");

            List<string> categoryList = new List<string>();
            foreach (XmlCategory xmlCategory in _mapData.XmlMapData.categoryList)
            {
                StringBuilder categoryInfo = new StringBuilder();
                categoryInfo.Append("{");
                List<string> categoryNameList = new List<string>();
                foreach (XmlName xmlName in xmlCategory.name)
                {
                    categoryNameList.Add(String.Format("\"{0}\":\"{1}\"", xmlName.language, xmlName.text));
                }

                categoryInfo.Append(String.Join(",", categoryNameList));
                categoryInfo.Append("}");
                categoryList.Add(categoryInfo.ToString());
            }

            mapInfo.Append(String.Join(",", categoryList));

            mapInfo.Append("],\"looks\":[");

            List<string> lookList = new List<string>();
            foreach (Look look in _mapData.LookList)
            {
                lookList.Add(look.GetJson());
            }

            mapInfo.Append(String.Join(",", lookList));

            mapInfo.Append("],\"zoomMinDistance\":");
            mapInfo.Append(_mapData.XmlMapData.parameters.zoomMinDistance.ToString("G5", CultureInfo.InvariantCulture));
            mapInfo.Append(",\"zoomMaxDistance\":");
            mapInfo.Append(_mapData.XmlMapData.parameters.zoomMaxDistance.ToString("G5", CultureInfo.InvariantCulture));
            mapInfo.Append(",\"sizeParameter1\":");
            mapInfo.Append(_mapData.XmlMapData.parameters.sizeParameter1.ToString("G5", CultureInfo.InvariantCulture));
            mapInfo.Append(",\"sizeParameter2\":");
            mapInfo.Append(_mapData.XmlMapData.parameters.sizeParameter2.ToString("G5", CultureInfo.InvariantCulture));

            mapInfo.Append("}");

            return mapInfo.ToString();
        }
    }
}
