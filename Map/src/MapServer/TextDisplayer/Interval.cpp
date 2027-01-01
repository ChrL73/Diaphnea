// SPDX-FileCopyrightText: 2016-2018, 2027 Christophe LEFEBVRE <https://github.com/ChrL73>
// SPDX-License-Identifier: AGPL-3.0-only

#include "Interval.h"

#include <utility>

namespace map_server
{
    Interval Interval::getIntersection(const Interval& i) const
    {
        if (_emptySet || i._emptySet)
        {
            return std::move(Interval());
        }

        if (i._a < _a)
        {
            if (i._b < _b)
            {
                return std::move(Interval(_a, i._b));
            }

            return std::move(Interval(_a, _b));
        }

        if (_b < i._b)
        {
            return std::move(Interval(i._a, _b));
        }

        return std::move(Interval(i._a, i._b));
    }
}
