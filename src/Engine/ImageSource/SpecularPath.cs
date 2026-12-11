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
using System.Linq;
using PachyTusk.Engine.Air;
using PachyTusk.Engine.Geometry;
using PachyTusk.Engine.Source;

namespace PachyTusk.Engine.ImageSource
{
    public class SpecularPath
    {
        private readonly Point[] _validPath;
        private readonly double[] _pathEnergy;
        private readonly double _travelTimeS;
        private readonly double _pathLengthM;
        private readonly int[] _sequence;
        private string _identifier;

        // -- [IMG-20] Construct specular image-source path ------------------------------------- --
        // Copies reflection sequence, computes travel time, and applies absorption and scattering.
        internal SpecularPath(
            Point[] path,
            int[] planeSequence,
            int[] polygonSequence,
            Scene scene,
            GeodesicSource source,
            double soundSpeedMPerS,
            double[] pressuresPa,
            ref double directTimeS,
            int randomSeed,
            int[] bands)
        {
            _pathEnergy = new double[source.BandCount];
            _validPath = path;
            _sequence = (int[])planeSequence.Clone();

            for (int q = 1; q < _validPath.Length; q++)
            {
                double dx = _validPath[q].X - _validPath[q - 1].X;
                double dy = _validPath[q].Y - _validPath[q - 1].Y;
                double dz = _validPath[q].Z - _validPath[q - 1].Z;
                _pathLengthM += Math.Sqrt(dx * dx + dy * dy + dz * dz);
            }

            _travelTimeS = _pathLengthM / soundSpeedMPerS;
            Vector dir = _validPath[1] - _validPath[0];
            dir.Normalize();
            _ = new Random(randomSeed);

            FormatIdentifier(source.SourceIndex, directTimeS);

            for (int band = 0; band < BandCount; band++)
            {
                _pathEnergy[band] = AcousticMath.EnergyFromPressure(pressuresPa[band], scene.Impedance());
            }

            foreach (int q in polygonSequence)
            {
                double[] absorption = scene.AbsorptionMaterials[q].AbsorptionCoefficients();
                double[] scattering = scene.ScatteringMaterials[q].Coefficients();
                for (int band = 0; band < BandCount; band++)
                {
                    _pathEnergy[band] *= (1 - absorption[band]) * (1 - scattering[band]);
                    if (_pathEnergy[band] == 0)
                    {
                        _pathEnergy[band] = 1e-22;
                    }
                }
            }

            if (bands != null)
            {
                for (int band = 0; band < BandCount; band++)
                {
                    if (!bands.Contains(band))
                    {
                        _pathEnergy[band] = 0;
                    }
                }
            }
        }

        public Point[][] Path => new Point[][] { _validPath };

        public double TravelTimeS => _travelTimeS;

        public int[] ReflectionSequence => _sequence;

        // -- [IMG-21] Return specular path band energy ----------------------------------------- --
        // Returns the energy for one octave band or the broadband sum when band >= BandCount.
        public double[] Energy(int band)
        {
            if (band < BandCount)
            {
                return new double[] { _pathEnergy[band] };
            }

            return new double[] { _pathEnergy.Sum() };
        }

        public override string ToString()
        {
            return _identifier;
        }

        private int BandCount => _pathEnergy.Length;

        // -- [IMG-22] Format path identifier label --------------------------------------------- --
        // Builds a human-readable identifier string encoding source index, order, delay, and faces.
        private void FormatIdentifier(int sourceIndex, double directTimeS)
        {
            if (sourceIndex < 10)
            {
                _identifier = string.Format("S00{0}-", sourceIndex);
            }
            else if (sourceIndex < 100)
            {
                _identifier = string.Format("S0{0}-", sourceIndex);
            }
            else
            {
                _identifier = string.Format("S{0}-", sourceIndex);
            }

            if (_sequence.Length < 10)
            {
                _identifier = string.Concat(_identifier, string.Format("Order 00{0}: ", _sequence.Length));
            }
            else if (_sequence.Length < 100)
            {
                _identifier = string.Concat(_identifier, string.Format("Order 0{0}: ", _sequence.Length));
            }
            else
            {
                _identifier = string.Concat(_identifier, string.Format("Order {0}:", _sequence.Length));
            }

            _identifier = string.Concat(
                _identifier,
                string.Format("{0} ms. ", Math.Round((_travelTimeS - directTimeS) * 1000)));

            foreach (int surfaceIndex in _sequence)
            {
                _identifier = string.Concat(_identifier, surfaceIndex.ToString(), " ");
            }
        }
    }
}
