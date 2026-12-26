// SPDX-FileCopyrightText: 2016-2018, 2026 Christophe LEFEBVRE <https://github.com/ChrL73>
// SPDX-License-Identifier: AGPL-3.0-only

namespace MapDataProcessing
{
    internal abstract class MapElement
    {
        private readonly String _id;
        protected readonly MapData _mapData;
        private readonly ElementName _name;
        private readonly ElementName _shortName;
        private readonly double _importance;
        private readonly List<Look> _looks = new List<Look>();
        private readonly Category _category;

        internal HashSet<MapElement> LinkedElements1 { get; } = new HashSet<MapElement>();
        internal HashSet<MapElement> LinkedElements2 { get; } = new HashSet<MapElement>();
        private readonly Dictionary<string, List<List<string>>> _nameDictionary = new Dictionary<string, List<List<string>>>();

        internal double Importance { get { return _importance; } }
        internal List<Look> Looks { get { return _looks; } }

        internal Dictionary<string, List<List<string>>> NameDictionary { get { return _nameDictionary; } }

        internal MapElement(String id, MapData mapData, XmlName[] name, XmlName[]? shortName, double importance, List<string> lookIds, string categoryId)
        {
            _id = id;
            _mapData = mapData;
            _name = new ElementName(name);
            _shortName = new ElementName(shortName);
            _importance = importance;
            _category = mapData.GetCategory(categoryId);

            foreach (string lookId in lookIds)
            {
                _looks.Add(mapData.GetLook(lookId));
            }

            AddName(_name);
            AddName(_shortName);
        }

        abstract protected bool AllowMultiline();
        abstract internal int AddKmlFile(String path);
        abstract internal int FormParts1();
        abstract internal int FormParts2();

        internal string Id { get { return _id; } }
        protected MapData MapData { get { return _mapData; } }
        internal Category Category { get { return _category; } }

        private void AddName(ElementName name)
        {
            foreach (KeyValuePair<string, string> pair in name.Dictionary)
            {
                if (!string.IsNullOrWhiteSpace(pair.Value))
                {
                    AddName(pair.Key, pair.Value);
                }
            }
        }

        private void AddName(string languageId, string name)
        {
            if (!AllowMultiline())
            {
                List<string> lineList = new List<string>();
                lineList.Add(name);

                if (!_nameDictionary.ContainsKey(languageId)) _nameDictionary.Add(languageId, new List<List<string>>());
                _nameDictionary[languageId].Add(lineList);
            }
            else
            {
                bool firstCharFound = false;
                int startIndex = 0;
                List<string> wordList = new List<string>();
                List<int> wordSizeList = new List<int>();

                int i, n = name.Length;
                for (i = 0; i < n; ++i)
                {
                    if (i == n - 1 || (firstCharFound && (name[i] == '-' || name[i] == ' ') && name[i + 1] != '-' && name[i + 1] != ' '))
                    {
                        string word = name.Substring(startIndex, i + 1 - startIndex);
                        wordList.Add(word);
                        wordSizeList.Add(word.Length);
                        startIndex = i + 1;
                    }
                    else if (name[i] != '-' && name[i] != ' ')
                    {
                        firstCharFound = true;
                    }
                }

                n = wordList.Count() - 1;
                int k;
                for (k = 0; k <= n; ++k)
                {
                    // The goal of this algorithm is:
                    // Find the best way to split a (n+1)-word string into k+1 lines.
                    // (The best split is the one that minimizes the text width.
                    // The text width is the width of the longest line)
                    // There are C(n, k) ways to split a (n+1)-word string into k+1 lines
                    // (where C(n, k) is the number of k-combinations from a set of n elements)
                    List<string>? bestLineList = null;
                    int bestWidth = Int32.MaxValue;
                    int combinationCount = Combinations.GetCount(n, k);
                    for (i = 0; i < combinationCount; ++i)
                    {
                        List<string> lineList = new List<string>();
                        int width = 0;
                        int index0 = 0;
                        int j;
                        for (j = 0; j <= k; ++j)
                        {
                            int index;
                            if (j < k)
                            {
                                index = Combinations.Get(n, k, i, j);
                            }
                            else
                            {
                                index = n;
                            }

                            int w = 0;
                            string line = "";
                            int p;
                            for (p = index0; p <= index; ++p)
                            {
                                line += wordList[p];
                                w += wordSizeList[p];
                            }

                            while (line.Length > 0 && line[line.Length - 1] == ' ')
                            {
                                line = line.Remove(line.Length - 1);
                                --w;
                            }

                            lineList.Add(line);
                            index0 = index + 1;
                            if (w > width)
                            {
                                width = w;
                            }
                        }

                        if (width < bestWidth)
                        {
                            bestWidth = width;
                            bestLineList = lineList;
                        }
                    }

                    if (!_nameDictionary.ContainsKey(languageId))
                    {
                        _nameDictionary.Add(languageId, new List<List<string>>());
                    }

                    if (bestLineList == null)
                    {
                        throw new InvalidOperationException($"Cannot find a line combination for name '{name}'");
                    }

                    _nameDictionary[languageId].Add(bestLineList);
                }
            }
        }

        internal string GetInfoJson()
        {
            List<string> linkedElements1Array = new List<string>();
            foreach (MapElement linkedElement in LinkedElements1) linkedElements1Array.Add(String.Format("\"{0}\"", linkedElement.Id));
            string linkedElements1 = String.Join(",", linkedElements1Array);

            List<string> linkedElements2Array = new List<string>();
            foreach (MapElement linkedElement in LinkedElements2) linkedElements2Array.Add(String.Format("\"{0}\"", linkedElement.Id));
            string linkedElements2 = String.Join(",", linkedElements2Array);

            string tmp = String.Format("{{\"names\":{0},\"linkedElements1\":[{1}],\"linkedElements2\":[{2}],\"category\":{3}}}",
                _name.GetJson(), linkedElements1, linkedElements2, _category.Id);

            return tmp;
        }

        abstract internal int GenerateCode(CodeGenerator codeGenerator);
    }
}
