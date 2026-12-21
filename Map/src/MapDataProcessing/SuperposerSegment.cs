// SPDX-FileCopyrightText: 2016-2018, 2026 Christophe LEFEBVRE <https://github.com/ChrL73>
// SPDX-License-Identifier: AGPL-3.0-only

namespace MapDataProcessing
{
    internal class SuperposerSegment
    {
        private readonly List<GeoPoint> _line;
        private readonly int _i1;
        private readonly GeoPoint _a1;
        private readonly GeoPoint _a2;
        private readonly double _ux;
        private readonly double _uy;
        private readonly double _uz;
        private readonly double _r;

        internal GeoPoint A1 { get { return _a1; } }
        internal GeoPoint A2 { get { return _a2; } }

        internal SuperposerSegment(List<GeoPoint> line, int i1)
        {
            _line = line;
            _i1 = i1;
            _a1 = line[i1];
            _a2 = line[i1 + 1];

            _ux = _a2.X - _a1.X;
            _uy = _a2.Y - _a1.Y;
            _uz = _a2.Z - _a1.Z;
            _r = Math.Sqrt(_ux * _ux + _uy * _uy + _uz * _uz);

            if (_r != 0.0)
            {
                _ux /= _r;
                _uy /= _r;
                _uz /= _r;
            }
        }

        internal double GetDistance(GeoPoint b)
        {
            double vx = b.X - _a1.X;
            double vy = b.Y - _a1.Y;
            double vz = b.Z - _a1.Z;
            double a = vx * _ux + vy * _uy + vz * _uz;

            if (a <= 0)
            {
                return DistanceCalculator.GetDistance(_a1, b);
            }

            if (a >= _r)
            {
                return DistanceCalculator.GetDistance(_a2, b);
            }

            GeoPoint c = new GeoPoint(_a1.X + a * _ux, _a1.Y + a * _uy, _a1.Z + a * _uz);
            return DistanceCalculator.GetDistance(c, b);
        }

        internal SuperposerPoint GetNearestExtremity(GeoPoint b)
        {
            if (DistanceCalculator.GetDistance(_a1, b) > DistanceCalculator.GetDistance(_a2, b))
            {
                return new SuperposerPoint(_line, _i1 + 1);
            }

            return new SuperposerPoint(_line, _i1);
        }
    }
}
