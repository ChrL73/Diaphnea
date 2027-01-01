// SPDX-FileCopyrightText: 2016-2018, 2027 Christophe LEFEBVRE <https://github.com/ChrL73>
// SPDX-License-Identifier: AGPL-3.0-only

#pragma once

#include "MapData.h"

namespace map_server
{
    class ElementName;

    class NameTranslation
    {
    private:
        // Array of ElementName
        int _nameCount;
        int _names;

    public:
        int getNameCount(void) const { return _nameCount; }
        const ElementName* getElementName(int i) const { return reinterpret_cast<const ElementName*>(elementNames + *(intArrays + _names + i)); }
    };
}
