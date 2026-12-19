// SPDX-FileCopyrightText: 2016-2018, 2026 Christophe LEFEBVRE <https://github.com/ChrL73>
// SPDX-License-Identifier: AGPL-3.0-only

namespace MapDataProcessing
{
    internal class PointMapElement : MapElement
    {
        /*private KmlFileData _kmlFile = null;
        private readonly ItemId _itemId = new ItemId();*/

        internal PointMapElement(String id, MapData mapData, XmlName[] name, XmlName[]? shortName, double importance, List<string> lookIds, string categoryId) :
            base(id, mapData, name, shortName, importance, lookIds, categoryId)
        {
        }

        protected override bool AllowMultiline() { return false; }
        //internal ItemId ItemId { get { return _itemId; } }

        internal override int AddKmlFile(String path)
        {
            throw new NotImplementedException();

            /*KmlFileData data = KmlFileData.getData(path);

            if (data.Type == KmlFileTypeEnum.LINE)
            {
                MessageLogger.addMessage(XmlLogLevelEnum.ERROR, String.Format("Can not add line file '{0}' to point element '{1}'", path, Id));
                return -1;
            }
            else if (data.Type == KmlFileTypeEnum.POLYGON)
            {
                MessageLogger.addMessage(XmlLogLevelEnum.ERROR, String.Format("Can not add polygon file '{0}' to point element '{1}'", path, Id));
                return -1;
            }
            else if (data.Type == KmlFileTypeEnum.POINT)
            {
                if (_kmlFile != null)
                {
                    MessageLogger.addMessage(XmlLogLevelEnum.ERROR, String.Format("Can not add several files ('{0}' and '{1}') to point element '{2}'", _kmlFile.Path, path, Id));
                    return -1;
                }
                else
                {
                    _kmlFile = data;
                }
            }

            return 0;*/
        }

        /*internal GeoPoint Point
        {
            get
            {
                return _kmlFile.PointList[0];
            }
        }*/

        internal override int FormParts1()
        {
            throw new NotImplementedException();

            /*if (_kmlFile == null)
            {
                MessageLogger.addMessage(XmlLogLevelEnum.ERROR, String.Format("No KML file associated to element '{0}'", Id));
                return -1;
            }

            return 0;*/
        }

        internal override int FormParts2()
        {
            throw new NotImplementedException();

            //return 0;
        }

        internal override int GenerateCode(CodeGenerator codeGenerator)
        {
            throw new NotImplementedException();

            /*codeGenerator.addPointElement(this, _mapData.XmlMapData.parameters.projection);

            return 0;*/
        }
    }
}
