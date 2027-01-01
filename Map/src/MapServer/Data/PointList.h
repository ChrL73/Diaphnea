// SPDX-FileCopyrightText: 2016-2018, 2027 Christophe LEFEBVRE <https://github.com/ChrL73>
// SPDX-License-Identifier: AGPL-3.0-only

#pragma once

#include "MapData.h"

#include <cstddef>

namespace map_server
{
    class PointList
    {
    private:
        // Array of 6*n doubles (x1_1, y1_1, x2_1, y2_1, x_1, y_1,  ... , x1_n, y1_n, x2_n, y2_n, x_n, y_n)
        int _pointCount; // n
        int _padding;
        const double* _points;

    public:
        std::size_t getPointCount(void) const { return _pointCount; }
        const double* getPoint(std::size_t i) const { return _points + 6 * i; }
    };
}
