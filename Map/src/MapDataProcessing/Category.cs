// SPDX-FileCopyrightText: 2016-2018, 2026 Christophe LEFEBVRE <https://github.com/ChrL73>
// SPDX-License-Identifier: AGPL-3.0-only

namespace MapDataProcessing
{
    internal class Category
    {
        private static int _counter = -1;
        internal static void Reset() { _counter = -1; }

        private readonly int _id;
        internal int Id { get { return _id; } }

        private readonly XmlCategory _xmlCategory;

        internal XmlCategory XmlCategory { get { return _xmlCategory; } }

        internal Category(XmlCategory xmlCategory)
        {
            _id = ++_counter;
            _xmlCategory = xmlCategory;
        }

        internal double Importance { get { return _xmlCategory.importance; } }
    }
}
