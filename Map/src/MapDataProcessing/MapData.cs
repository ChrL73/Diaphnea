// SPDX-FileCopyrightText: 2016-2018, 2026 Christophe LEFEBVRE <https://github.com/ChrL73>
// SPDX-License-Identifier: AGPL-3.0-only

namespace MapDataProcessing
{
    internal class MapData
    {
        private readonly string _dataFileName;
        private readonly XmlMapData _xmlMapData;
        private readonly Dictionary<string, Look> _lookDictionary = new Dictionary<string, Look>();
        private readonly List<Look> _lookList = new List<Look>();
        private readonly Dictionary<string, Category> _categoryDictionary = new Dictionary<string, Category>();
        private readonly List<Category> _categoryList = new List<Category>();

        private readonly Dictionary<XmlResolution, LineSuperposer> _lineSuperposerDictionary = new Dictionary<XmlResolution, LineSuperposer>();

        internal MapData(string dataFileName, XmlMapData xmlMapData)
        {
            _dataFileName = dataFileName;
            _xmlMapData = xmlMapData;
            foreach (XmlPolygonLook1 polygonLook1 in _xmlMapData.lookList.polygonLookList1)
            {
                Look look = new PolygonLook(polygonLook1, _xmlMapData.lookList.nameSuffixes);
                _lookDictionary.Add(polygonLook1.id, look);
                _lookList.Add(look);
            }

            foreach (XmlPolygonLook2 polygonLook2 in _xmlMapData.lookList.polygonLookList2)
            {
                Look look = new PolygonLook(polygonLook2, _xmlMapData.lookList.nameSuffixes);
                _lookDictionary.Add(polygonLook2.id, look);
                _lookList.Add(look);
            }

            foreach (XmlLineLook lineLook in _xmlMapData.lookList.lineLookList)
            {
                Look look = new LineLook(lineLook, _xmlMapData.lookList.nameSuffixes);
                _lookDictionary.Add(lineLook.id, look);
                _lookList.Add(look);
            }

            foreach (XmlPointLook pointLook in _xmlMapData.lookList.pointLookList)
            {
                Look look = new PointLook(pointLook, _xmlMapData.lookList.nameSuffixes);
                _lookDictionary.Add(pointLook.id, look);
                _lookList.Add(look);
            }

            foreach (XmlCategory xmlCategory in _xmlMapData.categoryList)
            {
                Category category = new Category(xmlCategory);
                _categoryDictionary.Add(xmlCategory.id, category);
                _categoryList.Add(category);
            }

            foreach (XmlResolution xmlResolution in _xmlMapData.resolutionList)
            {
                _lineSuperposerDictionary.Add(xmlResolution, new LineSuperposer());
            }
        }

        internal XmlMapData XmlMapData
        {
            get { return _xmlMapData; }
        }

        /*internal string DataFileName
        {
            get { return _dataFileName; }
        }*/

        internal Look GetLook(string id)
        {
            // The caller must provide an existing look ID.
            // XML schema validation ensures this for look references.
            return _lookDictionary[id];
        }

        internal List<Look> LookList { get { return _lookList; } }

        internal Category GetCategory(string id)
        {
            // The caller must provide an existing category ID.
            // XML schema validation ensures this for category references.
            return _categoryDictionary[id];
        }

        //internal List<Category> CategoryList { get { return _categoryList; } }

        internal Dictionary<XmlResolution, LineSuperposer> LineSuperposerDictionary { get { return _lineSuperposerDictionary; } }
    }
}
