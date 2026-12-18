// SPDX-FileCopyrightText: 2016-2018, 2026 Christophe LEFEBVRE <https://github.com/ChrL73>
// SPDX-License-Identifier: AGPL-3.0-only

namespace MapDataProcessing
{
    internal abstract class Look
    {
        private static int _counter = -1;
        internal static void Reset() { _counter = -1; }

        private readonly int _id;
        internal int Id { get { return _id; } }

        protected Look() { _id = ++_counter; }

        internal int CppOffset { get; set; }

        internal abstract int GenerateCode(CodeGenerator codeGenerator);
        internal abstract string GetJson();
    }
}
