// SPDX-FileCopyrightText: 2016-2018, 2026 Christophe LEFEBVRE <https://github.com/ChrL73>
// SPDX-License-Identifier: AGPL-3.0-only

using System.Text.Json;

namespace MapDataProcessing
{
    internal class ElementName
    {
        // TODO (#2): Remove global language state.
        //private static HashSet<string> _languages = new HashSet<string>();

        internal static void Reset()
        {
            //_languages.Clear();
        }

        private readonly SortedDictionary<string, string> _dictionary = new SortedDictionary<string, string>();

        internal ElementName(XmlName[]? name)
        {
            if (name != null)
            {
                foreach (XmlName translation in name)
                {
                    string languageId = translation.language.ToString();
                    //_languages.Add(languageId);
                    _dictionary.Add(languageId, translation.text);
                }
            }
        }

        internal ElementName(XmlName[]? name, XmlName[]? suffix) : this(name)
        {
            if (suffix != null)
            {
                foreach (XmlName translation in suffix)
                {
                    string languageId = translation.language.ToString();

                    if (_dictionary.TryGetValue(languageId, out string? value))
                    {
                        _dictionary[languageId] = value + translation.text;
                    }
                }
            }
        }

        internal SortedDictionary<string, string> Dictionary { get { return _dictionary; } }

        internal string GetJson()
        {
            throw new NotImplementedException();

            /*Dictionary<string, string> names = new();

            foreach (string languageId in _languages)
            {
                names[languageId] = _dictionary.TryGetValue(languageId, out string? name) ? name : string.Empty;
            }

            return JsonSerializer.Serialize(names);*/
        }
    }
}
