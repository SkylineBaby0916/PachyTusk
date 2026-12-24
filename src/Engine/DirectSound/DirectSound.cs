//'Pachyderm-Acoustic: Geometrical Acoustics for Rhinoceros (GPL)
//'
//'This file is part of Pachyderm-Acoustic.
//'
//'Copyright (c) 2008-2026, Open Research in Acoustical Science and Education, Inc. - a 501(c)3 nonprofit
//'Pachyderm-Acoustic is free software; you can redistribute it and/or modify
//'it under the terms of the GNU General Public License as published
//'by the Free Software Foundation; either version 3 of the License, or
//'(at your option) any later version.
//'Pachyderm-Acoustic is distributed in the hope that it will be useful,
//'but WITHOUT ANY WARRANTY; without even the implied warranty of
//'MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the
//'GNU General Public License for more details.
//'
//'You should have received a copy of the GNU General Public
//'License along with Pachyderm-Acoustic; if not, write to the Free Software
//'Foundation, Inc., 675 Mass Ave, Cambridge, MA 02139, USA.
// Modified for PachyTusk (2026); the methods are described in METHODS.md.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using PachyTusk.Engine.Air;
using PachyTusk.Engine.Geometry;
using PachyTusk.Engine.RayTracing;
using PachyTusk.Engine.Receiver;
using PachyTusk.Engine.Source;

namespace PachyTusk.Engine.DirectSound
{
    public class DirectSound : SimulationTask
    {
        private readonly GeodesicSource _source;
        private readonly List<Point> _receivers;
        private readonly Scene _scene;
        private readonly double _soundSpeedMPerS;
        private readonly double[] _soundPowerLevelDb;
        private readonly int[] _selectedBands;
        private readonly double[] _impedances;
        private bool[] _isVisible;
        private double[][] _energy;
        private double[] _arrivalTimesS;
        private Point[][] _diffractionPaths;
        private double[] _diffractionTimesS;
        private Thread _worker;
        private int _completedReceiverCount;

        // -- [DRS-01] Construct direct sound solver -------------------------------------------- --
        // Initializes receiver coordinates, air impedance, and selected bands for direct sound.
        public DirectSound(GeodesicSource source, ReceiverBank receiverBank, Scene scene, int[] bands)
        {
            _isVisible = new bool[receiverBank.Count];
            _energy = new double[receiverBank.Count][];
            _arrivalTimesS = new double[receiverBank.Count];
            _diffractionPaths = new Point[receiverBank.Count][];
            _diffractionTimesS = new double[receiverBank.Count];
            _scene = scene;
            _soundSpeedMPerS = scene.SoundSpeedMPerS();
            _source = source;
            _receivers = new List<Point>();
            _impedances = new double[receiverBank.Count];

            for (int i = 0; i < receiverBank.Count; i++)
            {
                _impedances[i] = _scene.Impedance();
                _receivers.Add(receiverBank.Origin(i));
            }

            _soundPowerLevelDb = _source.SoundPowerLevelDb();
            if (bands == null || bands.Length == 0 || bands.Any(band => band < 0 || band >= BandCount))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(bands),
                    "Select spectral band indices from 0 through " + (BandCount - 1) + ".");
            }

            _selectedBands = bands.Distinct().ToArray();
        }

        public int BandCount => _soundPowerLevelDb == null ? 8 : _soundPowerLevelDb.Length;

        public bool IsVisible(int receiverIndex)
        {
            return _isVisible[receiverIndex];
        }

        public double ArrivalTimeS(int receiverIndex)
        {
            return _arrivalTimesS[receiverIndex];
        }

        public double[] BandEnergies(int receiverIndex)
        {
            return _energy[receiverIndex];
        }

        public Point[] DiffractionPath(int receiverIndex)
        {
            return _diffractionPaths[receiverIndex];
        }

        public double DiffractionTimeS(int receiverIndex)
        {
            return _diffractionTimesS[receiverIndex];
        }

        public void Begin()
        {
            ThreadStart start = new ThreadStart(Calculate);
            _worker = new Thread(start);
            _worker.Start();
        }

        // -- [DRS-02] Poll direct-sound worker thread ------------------------------------------ --
        // Reports whether the direct-sound background worker thread is currently running.
        public override ThreadState ThreadState()
        {
            if (_worker.ThreadState == System.Threading.ThreadState.Running
                || _worker.ThreadState == System.Threading.ThreadState.WaitSleepJoin)
            {
                return System.Threading.ThreadState.Running;
            }

            return System.Threading.ThreadState.Stopped;
        }

        public void CombineThreadLocalResults()
        {
        }

        // -- [DRS-03] Compute direct and diffracted energy ------------------------------------- --
        // Evaluates line-of-sight visibility and direct or barrier-diffracted energy per receiver.
        public void Calculate()
        {
            _isVisible = new bool[_receivers.Count];
            _energy = new double[_receivers.Count][];
            _arrivalTimesS = new double[_receivers.Count];
            _diffractionPaths = new Point[_receivers.Count][];
            _diffractionTimesS = new double[_receivers.Count];

            Parallel.For(0, _receivers.Count, i =>
            {
                Random random = new Random(i * 1000 + 1);
                _impedances[i] = _scene.Impedance();
                CheckVisibility(i, random.Next(), _source.Origin);

                Vector direction = _receivers[i] - _source.Origin;
                double distanceM = direction.Length();
                _arrivalTimesS[i] = distanceM / _soundSpeedMPerS;
                direction /= distanceM;
                _ = random.Next();
                double[] powerW = _source.DirectPowerW();

                _energy[i] = new double[BandCount];
                if (!_isVisible[i])
                {
                    Point[] path = new Point[0];
                    double pathLengthM = 0;
                    double[] attenuation = ComputeBarrierDiffraction(_source.Origin, i, ref path, ref pathLengthM);
                    _diffractionPaths[i] = path;
                    _diffractionTimesS[i] = pathLengthM / _soundSpeedMPerS;
                    for (int band = 0; band < BandCount; band++)
                    {
                        _energy[i][band] = powerW[band]
                            * attenuation[band]
                            * Math.Pow(10, -0.1 * _scene.AttenuationDbPerM()[band] * pathLengthM)
                            / (4 * Math.PI * pathLengthM * pathLengthM);
                    }
                }
                else
                {
                    for (int band = 0; band < BandCount; band++)
                    {
                        _energy[i][band] = powerW[band]
                            * Math.Pow(10, -0.1 * _scene.AttenuationDbPerM()[band] * distanceM)
                            / (4 * Math.PI * distanceM * distanceM);
                    }
                }

                for (int band = 0; band < BandCount; band++)
                {
                    if (!_selectedBands.Contains(band))
                    {
                        _energy[i][band] = 0;
                    }
                }

                _completedReceiverCount++;
            });
        }

        // -- [DRS-04] Check direct line-of-sight visibility ------------------------------------ --
        // Casts one ray from source to receiver to determine whether the direct path is clear.
        private void CheckVisibility(int receiverIndex, int rayId, Point sourceOrigin)
        {
            Vector direction = _receivers[receiverIndex] - sourceOrigin;
            double distanceM = direction.Length();
            direction.Normalize();
            Ray ray = new Ray(sourceOrigin, direction, 0, rayId);
            while (true)
            {
                if (_scene.Shoot(ray, out _, out _, out _, out _, out double hitDistanceM))
                {
                    _isVisible[receiverIndex] = hitDistanceM >= distanceM;
                    break;
                }

                _isVisible[receiverIndex] = true;
                break;
            }
        }

        // -- [DRS-05] Compute barrier diffraction attenuation ---------------------------------- --
        // Finds shortest single- or multi-edge taut-string path and evaluates barrier attenuation.
        private double[] ComputeBarrierDiffraction(
            Point sourcePoint,
            int receiverIndex,
            ref Point[] path,
            ref double distanceM)
        {
            List<Point[]> paths = new List<Point[]>();
            List<double> pathLengthsM = new List<double>();
            List<double> pathDeltasM = new List<double>();

            List<Point> candidatePoints = new List<Point>();
            List<double> candidateLengthsM = new List<double>();
            List<Vector> candidateNormals = new List<Vector>();
            List<double> candidatePositionsM = new List<double>();
            List<double> candidateHeightsM = new List<double>();

            double[] frequenciesHz = AcousticMath.BandCenterFrequenciesHz();
            double directLengthM = (sourcePoint - _receivers[receiverIndex]).Length();

            object singleLock = new object();
            object multiLock = new object();

            Vector axisDir = _receivers[receiverIndex] - sourcePoint;
            axisDir.Normalize();

            Edge[] rawEdges = _scene.RawEdges;
            Parallel.For(0, rawEdges.Length, edgeIndex =>
            {
                Random random = new Random();
                if (FindClosestEdgePoint(sourcePoint, _receivers[receiverIndex], rawEdges[edgeIndex], out Point pt))
                {
                    Vector toEdge = pt - sourcePoint;
                    double length1M = toEdge.Length();
                    toEdge /= length1M;
                    if (GeometryMath.Dot(toEdge, axisDir) > 0)
                    {
                        Vector fromReceiver = pt - _receivers[receiverIndex];
                        double length2M = fromReceiver.Length();
                        fromReceiver /= length2M;
                        if (GeometryMath.Dot(fromReceiver, axisDir) < 0)
                        {
                            if (!(IsSegmentOccluded(sourcePoint, pt, 0, ref random)
                                || IsSegmentOccluded(pt, _receivers[receiverIndex], 0, ref random)))
                            {
                                lock (singleLock)
                                {
                                    double totalM = (sourcePoint - pt).Length()
                                        + (_receivers[receiverIndex] - pt).Length();
                                    pathLengthsM.Add(totalM);
                                    pathDeltasM.Add(totalM - directLengthM);
                                    paths.Add(new Point[3] { sourcePoint, pt, _receivers[receiverIndex] });
                                }
                            }
                            else if (paths.Count == 0)
                            {
                                lock (multiLock)
                                {
                                    Vector planeNormal = GeometryMath.Cross(toEdge, fromReceiver);
                                    planeNormal.Normalize();
                                    candidateNormals.Add(planeNormal);
                                    candidateLengthsM.Add(length1M + length2M);
                                    candidatePoints.Add(pt);
                                    double axialM = GeometryMath.Dot(axisDir, toEdge * length1M);
                                    candidatePositionsM.Add(axialM);
                                    candidateHeightsM.Add(
                                        Math.Sqrt(Math.Max(0.0, length1M * length1M - axialM * axialM)));
                                }
                            }
                        }
                    }
                }
            });

            double[] attenuation = new double[BandCount];

            if (paths.Count == 0 && candidatePoints.Count > 0)
            {
                List<List<Point>> clusterPaths = new List<List<Point>>();
                List<List<double>> clusterLengthsM = new List<List<double>>();
                List<List<double>> clusterPositionsM = new List<List<double>>();
                List<List<double>> clusterHeightsM = new List<List<double>>();
                do
                {
                    Vector refNormal = candidateNormals[0];

                    List<Point> selectedPath = new List<Point> { candidatePoints[0] };
                    List<double> selectedLength = new List<double> { candidateLengthsM[0] };
                    List<double> selectedT = new List<double> { candidatePositionsM[0] };
                    List<double> selectedZ = new List<double> { candidateHeightsM[0] };

                    List<Point> remainPath = new List<Point>();
                    List<double> remainLength = new List<double>();
                    List<Vector> remainNormal = new List<Vector>();
                    List<double> remainT = new List<double>();
                    List<double> remainZ = new List<double>();

                    for (int i = 1; i < candidatePoints.Count; i++)
                    {
                        double alignment = GeometryMath.Dot(refNormal, candidateNormals[i]);
                        if (alignment > 0.8)
                        {
                            selectedPath.Add(candidatePoints[i]);
                            selectedLength.Add(candidateLengthsM[i]);
                            selectedT.Add(candidatePositionsM[i]);
                            selectedZ.Add(candidateHeightsM[i]);
                        }
                        else
                        {
                            remainPath.Add(candidatePoints[i]);
                            remainLength.Add(candidateLengthsM[i]);
                            remainNormal.Add(candidateNormals[i]);
                            remainT.Add(candidatePositionsM[i]);
                            remainZ.Add(candidateHeightsM[i]);
                        }
                    }

                    clusterPaths.Add(selectedPath);
                    clusterLengthsM.Add(selectedLength);
                    clusterPositionsM.Add(selectedT);
                    clusterHeightsM.Add(selectedZ);
                    candidatePoints = remainPath;
                    candidateLengthsM = remainLength;
                    candidateNormals = remainNormal;
                    candidatePositionsM = remainT;
                    candidateHeightsM = remainZ;
                }
                while (candidatePoints.Count > 0);

                for (int i = 0; i < clusterPositionsM.Count; i++)
                {
                    int[] indices = Enumerable.Range(0, clusterPositionsM[i].Count).ToArray();
                    Array.Sort(clusterPositionsM[i].ToArray(), indices);
                    double[] ct = indices.Select(k => clusterPositionsM[i][k]).ToArray();
                    double[] cz = indices.Select(k => clusterHeightsM[i][k]).ToArray();
                    Point[] cPath = indices.Select(k => clusterPaths[i][k]).ToArray();

                    List<int> hull = new List<int>();
                    double HullT(int k)
                    {
                        return k < 0 ? 0 : k >= ct.Length ? directLengthM : ct[k];
                    }

                    double HullZ(int k)
                    {
                        return k < 0 || k >= ct.Length ? 0 : cz[k];
                    }

                    List<int> chain = new List<int> { -1 };
                    for (int k = 0; k <= ct.Length; k++)
                    {
                        while (chain.Count >= 2)
                        {
                            int o = chain[chain.Count - 2];
                            int a = chain[chain.Count - 1];
                            double cross = (HullT(a) - HullT(o)) * (HullZ(k) - HullZ(o))
                                - (HullZ(a) - HullZ(o)) * (HullT(k) - HullT(o));
                            if (cross >= 0)
                            {
                                chain.RemoveAt(chain.Count - 1);
                            }
                            else
                            {
                                break;
                            }
                        }

                        chain.Add(k);
                    }

                    for (int k = 1; k < chain.Count - 1; k++)
                    {
                        hull.Add(chain[k]);
                    }

                    if (hull.Count == 0)
                    {
                        continue;
                    }

                    List<Point> candidate = new List<Point> { sourcePoint };
                    foreach (int k in hull)
                    {
                        candidate.Add(cPath[k]);
                    }

                    candidate.Add(_receivers[receiverIndex]);
                    paths.Add(candidate.ToArray());

                    double lengthM = 0;
                    for (int k = 0; k < candidate.Count - 1; k++)
                    {
                        lengthM += (candidate[k] - candidate[k + 1]).Length();
                    }

                    double deltaM = lengthM - directLengthM;
                    if (hull.Count > 1)
                    {
                        int first = hull[0];
                        int last = hull[hull.Count - 1];
                        double s1 = cz[first] / ct[first];
                        double s2 = cz[last] / (directLengthM - ct[last]);
                        double tO = s2 * directLengthM / (s1 + s2);
                        double zO = s1 * tO;
                        deltaM = Math.Sqrt(tO * tO + zO * zO)
                            + Math.Sqrt((directLengthM - tO) * (directLengthM - tO) + zO * zO)
                            - directLengthM;
                    }

                    pathLengthsM.Add(lengthM);
                    pathDeltasM.Add(deltaM);
                }
            }

            if (pathLengthsM.Count == 0)
            {
                path = new Point[0];
                distanceM = directLengthM;
                return attenuation;
            }

            double minLengthM = pathLengthsM.Min();
            int minIndex = pathLengthsM.IndexOf(minLengthM);
            path = paths[minIndex];
            for (int band = 0; band < BandCount; band++)
            {
                double nf = Math.Sqrt(2 * Math.PI * 2 * frequenciesHz[band] * pathDeltasM[minIndex] / _soundSpeedMPerS);
                double xt = nf > 1e-6 ? nf / Math.Tanh(nf) : 1.0;
                attenuation[band] = 1.0 / (Math.Sqrt(10.0) * xt * xt);
            }

            distanceM = minLengthM;
            return attenuation;
        }

        // -- [DRS-06] Test segment occlusion with tolerance ------------------------------------ --
        // Casts an occlusion ray inset by 1 mm at both endpoints to avoid edge self-intersection.
        private bool IsSegmentOccluded(Point startPoint, Point endPoint, int threadIndex, ref Random random)
        {
            const double samePointToleranceM = 0.001;
            Vector direction = startPoint - endPoint;
            double maxLengthM = direction.Length() - samePointToleranceM;
            double traversedM = samePointToleranceM;
            direction.Normalize();
            Ray ray = new Ray(endPoint + direction * samePointToleranceM, direction, threadIndex, random.Next());

            _scene.Shoot(ray, 0, out IntersectionEvent hit);
            if (!hit.HasHit)
            {
                return false;
            }

            traversedM += hit.DistanceM;
            return traversedM < maxLengthM;
        }

        // -- [DRS-07] Find closest point between line and edge --------------------------------- --
        // Computes the closest interior point on a barrier edge to the source-receiver segment.
        private bool FindClosestEdgePoint(Point sourcePoint, Point receiverPoint, Edge edge, out Point point)
        {
            Vector d1 = sourcePoint - receiverPoint;
            Vector d2 = edge.End - edge.Start;
            Vector r = receiverPoint - edge.Start;
            double a = GeometryMath.Dot(d1, d1);
            double e = GeometryMath.Dot(d2, d2);
            double f = GeometryMath.Dot(d2, r);
            if (a <= double.Epsilon && e <= double.Epsilon)
            {
                point = edge.Start;
                return false;
            }

            double c = GeometryMath.Dot(d1, r);
            if (e <= double.Epsilon)
            {
                point = edge.Start;
                return false;
            }

            double b = GeometryMath.Dot(d1, d2);
            double denom = a * e - b * b;
            double s = denom != 0.0f ? Math.Min(Math.Max((b * f - c * e) / denom, 0.0f), 1.0f) : 0.0f;
            double t = (b * s + f) / e;
            if (t < 0.0f)
            {
                point = edge.Start;
                return false;
            }

            if (t > 1.0f)
            {
                point = edge.End;
                return false;
            }

            point = new Point(edge.Start.X + d2.Dx * t, edge.Start.Y + d2.Dy * t, edge.Start.Z + d2.Dz * t);
            return true;
        }
    }
}
