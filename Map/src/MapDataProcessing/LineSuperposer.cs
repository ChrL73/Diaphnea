// SPDX-FileCopyrightText: 2016-2018, 2026 Christophe LEFEBVRE <https://github.com/ChrL73>
// SPDX-FileCopyrightText: 2026 BillKindCode <https://github.com/BillKindCode>
// SPDX-License-Identifier: AGPL-3.0-only

namespace MapDataProcessing
{
    internal class LineSuperposer
    {
        private double _threshold;
        private int _nX;
        private int _nY;
        private int _nZ;
        private double _dx;
        private double _dy;
        private double _dz;
        private double _xMin;
        private double _xMax;
        private double _yMin;
        private double _yMax;
        private double _zMin;
        private double _zMax;

        private readonly List<SuperposerSegment> _segmentList = new List<SuperposerSegment>();
        private readonly Dictionary<int, SuperposerArea> _areaDictionary = new Dictionary<int, SuperposerArea>();

        internal void AddReferenceLine(List<GeoPoint> pointList)
        {
            int i, n = pointList.Count;
            for (i = 0; i < n - 1; ++i)
            {
                _segmentList.Add(new SuperposerSegment(pointList, i));
            }
        }

        internal int ClassifySegments(double threshold)
        {
            if (GeoPoint.XMin is not double xMin ||
                GeoPoint.XMax is not double xMax ||
                GeoPoint.YMin is not double yMin ||
                GeoPoint.YMax is not double yMax ||
                GeoPoint.ZMin is not double zMin ||
                GeoPoint.ZMax is not double zMax)
            {
                MessageLogger.AddMessage(XmlLogLevelEnum.ERROR, "Geographic bounds have not been initialized");
                return -1;
            }

            _threshold = threshold;

            _xMin = xMin;
            _xMax = xMax;
            _yMin = yMin;
            _yMax = yMax;
            _zMin = zMin;
            _zMax = zMax;

            _dx = _xMax - _xMin;
            _dy = _yMax - _yMin;
            _dz = _zMax - _zMin;

            if (_dx <= 0.0 || _dy <= 0.0 || _dz <= 0.0)
            {
                MessageLogger.AddMessage(XmlLogLevelEnum.ERROR, "Invalid geographic bounds: all three dimensions must be positive");
                return -1;
            }

            double d = _dx;
            if (_dy > d)
            {
                d = _dy;
            }

            if (_dz > d)
            {
                d = _dz;
            }

            _nX = (int)Math.Ceiling(50.0 * _dx / d);
            _nY = (int)Math.Ceiling(50.0 * _dy / d);
            _nZ = (int)Math.Ceiling(50.0 * _dz / d);

            foreach (SuperposerSegment segment in _segmentList)
            {
                IndexSegment(segment);
            }

            return 0;
        }

        internal void SuperposeLine(List<GeoPoint> pointList)
        {
            List<GeoPoint>? currentReferenceLine = null;
            int i1 = -1;
            int i2 = -1;
            int j1 = -1;
            int j2 = -1;

            int j, n = pointList.Count;
            for (j = 1; j < n - 1; ++j)
            {
                SuperposerPoint? nearestPoint = GetNearestPoint(pointList[j]);

                if (nearestPoint != null)
                {
                    if (currentReferenceLine == null)
                    {
                        currentReferenceLine = nearestPoint.Line;
                        i1 = nearestPoint.I;
                        i2 = nearestPoint.I;
                        j1 = j;
                        j2 = j;
                    }
                    else
                    {
                        if (nearestPoint.Line == currentReferenceLine)
                        {
                            i2 = nearestPoint.I;
                            j2 = j;
                        }
                        else
                        {
                            ReplaceLine(pointList, j1, j2, currentReferenceLine, i1, i2);
                            j += pointList.Count - n;
                            n = pointList.Count;

                            currentReferenceLine = nearestPoint.Line;
                            i1 = nearestPoint.I;
                            i2 = nearestPoint.I;
                            j1 = j;
                            j2 = j;
                        }
                    }
                }
                else
                {
                    if (currentReferenceLine != null)
                    {
                        ReplaceLine(pointList, j1, j2, currentReferenceLine, i1, i2);
                        j += pointList.Count - n;
                        n = pointList.Count;
                    }

                    currentReferenceLine = null;
                }
            }

            if (currentReferenceLine != null)
            {
                ReplaceLine(pointList, j1, j2, currentReferenceLine, i1, i2);
            }

            n = pointList.Count;
            for (j = 0; j < n - 1; ++j)
            {
                if (DistanceCalculator.GetDistance(pointList[j], pointList[j + 1]) < 0.00001)
                {
                    pointList.RemoveAt(j);
                    --j;
                    --n;
                }
            }
        }

        private void ReplaceLine(List<GeoPoint> lineJ, int j1, int j2, List<GeoPoint> lineI, int i1, int i2)
        {
            if (i1 == i2 || i1 == i2 - 1 || i1 == i2 + 1 || j1 == j2 || j1 == j2 - 1)
            {
                return;
            }

            List<GeoPoint> line = new List<GeoPoint>();
            line.Add(new GeoPoint(0.5 * (lineI[i1].X + lineJ[j1].X), 0.5 * (lineI[i1].Y + lineJ[j1].Y), 0.5 * (lineI[i1].Z + lineJ[j1].Z)));

            int i;
            if (i2 > i1)
            {
                for (i = i1 + 1; i <= i2 - 1; ++i)
                {
                    line.Add(lineI[i]);
                }
            }
            else
            {
                for (i = i1 - 1; i >= i2 + 1; --i)
                {
                    line.Add(lineI[i]);
                }
            }

            line.Add(new GeoPoint(0.5 * (lineI[i2].X + lineJ[j2].X), 0.5 * (lineI[i2].Y + lineJ[j2].Y), 0.5 * (lineI[i2].Z + lineJ[j2].Z)));

            lineJ.RemoveRange(j1, j2 - j1 + 1);
            lineJ.InsertRange(j1, line);
        }

        private void IndexSegment(SuperposerSegment segment)
        {
            // Include cells near the interior of the segment as well as its endpoints.
            (int X, int Y, int Z) min = GetCell(
                Math.Min(segment.A1.X, segment.A2.X) - _threshold,
                Math.Min(segment.A1.Y, segment.A2.Y) - _threshold,
                Math.Min(segment.A1.Z, segment.A2.Z) - _threshold);
            (int X, int Y, int Z) max = GetCell(
                Math.Max(segment.A1.X, segment.A2.X) + _threshold,
                Math.Max(segment.A1.Y, segment.A2.Y) + _threshold,
                Math.Max(segment.A1.Z, segment.A2.Z) + _threshold);

            for (int i = min.X; i <= max.X; ++i)
            {
                for (int j = min.Y; j <= max.Y; ++j)
                {
                    for (int k = min.Z; k <= max.Z; ++k)
                    {
                        int index = GetIndex(i, j, k);
                        if (!_areaDictionary.TryGetValue(index, out SuperposerArea? area))
                        {
                            area = new SuperposerArea();
                            _areaDictionary.Add(index, area);
                        }

                        area.AddSegment(segment);
                    }
                }
            }
        }

        private (int X, int Y, int Z) GetCell(double x, double y, double z)
        {
            int iX = (int)Math.Clamp(Math.Floor(_nX * (x - _xMin) / _dx), 0, _nX - 1);
            int iY = (int)Math.Clamp(Math.Floor(_nY * (y - _yMin) / _dy), 0, _nY - 1);
            int iZ = (int)Math.Clamp(Math.Floor(_nZ * (z - _zMin) / _dz), 0, _nZ - 1);

            return (iX, iY, iZ);
        }

        private int GetIndex(int iX, int iY, int iZ)
        {
            return _nZ * (iX * _nY + iY) + iZ;
        }

        private SuperposerPoint? GetNearestPoint(GeoPoint point)
        {
            (int X, int Y, int Z) cell = GetCell(point.X, point.Y, point.Z);
            int index = GetIndex(cell.X, cell.Y, cell.Z);

            SuperposerArea? area = null;
            if (!_areaDictionary.TryGetValue(index, out area))
            {
                return null;
            }

            return area.GetNearestPoint(point, _threshold);
        }
    }
}
