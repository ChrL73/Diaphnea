// SPDX-FileCopyrightText: 2016-2018, 2026 Christophe LEFEBVRE <https://github.com/ChrL73>
// SPDX-License-Identifier: AGPL-3.0-only

namespace MapDataProcessing
{
    internal class ItemId
    {
        private static int _counter = -1;
        internal static void Reset() { _counter = -1; }
        internal static int MaxValue { get { return _counter; } }

        private readonly int _value;
        internal ItemId() { _value = ++_counter; }
        internal int Value { get { return _value; } }
    }
}
