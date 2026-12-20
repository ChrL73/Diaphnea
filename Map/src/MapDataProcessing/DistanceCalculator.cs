// SPDX-FileCopyrightText: 2016-2018, 2026 Christophe LEFEBVRE <https://github.com/ChrL73>
// SPDX-License-Identifier: AGPL-3.0-only

namespace MapDataProcessing
{
    internal class DistanceCalculator
    {
        // Distance between a polyline and a point
        static internal double GetDistance(List<GeoPoint> line, GeoPoint point)
        {
            int n = line.Count;
            if (n == 0)
            {
                return Double.MaxValue;
            }

            if (n == 1)
            {
                return GetDistance(line[0], point);
            }

            double dMin = Double.MaxValue;
            int i;
            for (i = 1; i < n; ++i)
            {
                double d = GetDistance(line[i - 1], line[i], point);
                if (d < dMin)
                {
                    dMin = d;
                }
            }

            return dMin;
        }

        // Distance between segment [A1, A2] and point B
        static internal double GetDistance(GeoPoint a1, GeoPoint a2, GeoPoint b)
        {
            double ux = a2.X - a1.X;
            double uy = a2.Y - a1.Y;
            double uz = a2.Z - a1.Z;
            double r = Math.Sqrt(ux * ux + uy * uy + uz * uz);

            if (r == 0.0)
            {
                return GetDistance(a1, b);
            }

            ux /= r;
            uy /= r;
            uz /= r;

            double vx = b.X - a1.X;
            double vy = b.Y - a1.Y;
            double vz = b.Z - a1.Z;
            double a = vx * ux + vy * uy + vz * uz;

            if (a <= 0)
            {
                return GetDistance(a1, b);
            }

            if (a >= r)
            {
                return GetDistance(a2, b);
            }

            GeoPoint c = new GeoPoint(a1.X + a * ux, a1.Y + a * uy, a1.Z + a * uz);
            return GetDistance(c, b);
        }

        // Distance between point A and point B
        static internal double GetDistance(GeoPoint a, GeoPoint b)
        {
            double dx = b.X - a.X;
            double dy = b.Y - a.Y;
            double dz = b.Z - a.Z;

            return Math.Sqrt(dx * dx + dy * dy + dz * dz);
        }

        static internal GeoPoint? GetNearestPoint(List<GeoPoint> line, GeoPoint point)
        {
            int n = line.Count;
            if (n == 0)
            {
                return null;
            }

            if (n == 1)
            {
                return line[0];
            }

            double dMin = Double.MaxValue;
            int i, i0 = 1;
            for (i = 1; i < n; ++i)
            {
                double d = GetDistance(line[i - 1], line[i], point);
                if (d < dMin)
                {
                    dMin = d;
                    i0 = i;
                }
            }

            return GetNearestPoint(line[i0 - 1], line[i0], point);
        }

        static internal GeoPoint GetNearestPoint(GeoPoint a1, GeoPoint a2, GeoPoint b)
        {
            double ux = a2.X - a1.X;
            double uy = a2.Y - a1.Y;
            double uz = a2.Z - a1.Z;
            double r = Math.Sqrt(ux * ux + uy * uy + uz * uz);

            if (r == 0.0)
            {
                return a1;
            }

            ux /= r;
            uy /= r;
            uz /= r;

            double vx = b.X - a1.X;
            double vy = b.Y - a1.Y;
            double vz = b.Z - a1.Z;
            double a = vx * ux + vy * uy + vz * uz;

            if (a <= 0)
            {
                return a1;
            }

            if (a >= r)
            {
                return a2;
            }

            return new GeoPoint(a1.X + a * ux, a1.Y + a * uy, a1.Z + a * uz);
        }
    }
}
