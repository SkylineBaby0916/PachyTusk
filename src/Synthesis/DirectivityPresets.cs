// PachyTusk. Licensed under the GNU General Public License v3 or later.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using PachyTusk.Engine.Air;
using PachyTusk.Engine.Result;

namespace PachyTusk.Synthesis
{
    public static class DirectivityPresets
    {
        public const double MouthSphereRadiusM = 0.09;

        public static readonly string[] ReceiverNames =
        {
            "omnidirectional",
            "subcardioid",
            "cardioid",
            "supercardioid",
            "hypercardioid",
            "figure-8",
        };

        public static readonly string[] SourceNames = ReceiverNames.Concat(new[] { "mouth" }).ToArray();

        private static readonly Dictionary<int, Complex[]> _mouthTermCache = new Dictionary<int, Complex[]>();

        // -- [SYN-10] Resolve first-order polar coefficient ------------------------------------ --
        // Maps first-order pattern names to pressure weight a in a + (1 - a) cos(theta).
        public static double FirstOrderCoefficient(string name)
        {
            switch (name)
            {
                case "omnidirectional":
                    return 1;
                case "subcardioid":
                    return 0.7;
                case "cardioid":
                    return 0.5;
                case "supercardioid":
                    return (Math.Sqrt(3) - 1) / 2;
                case "hypercardioid":
                    return 0.25;
                case "figure-8":
                    return 0;
                default:
                    throw new ArgumentException($"Unknown preset '{name}'.");
            }
        }

        public static double FirstOrderDb(double coefficient, double thetaDeg)
        {
            double pressure = Math.Abs(coefficient + (1 - coefficient) * Math.Cos(thetaDeg * Math.PI / 180));
            return pressure > 0 ? Math.Max(Microphone.FloorDb, 20 * Math.Log10(pressure)) : Microphone.FloorDb;
        }

        public static double GainDb(string name, int band, double thetaDeg)
        {
            return name == "mouth"
                ? MouthDb(band, thetaDeg)
                : FirstOrderDb(FirstOrderCoefficient(name), thetaDeg);
        }

        // -- [SYN-11] Evaluate rigid-sphere mouth directivity ---------------------------------- --
        // Sums Legendre series for a point source on a 9 cm rigid sphere normalized on-axis.
        public static double MouthDb(int band, double thetaDeg)
        {
            Complex[] terms = MouthTerms(band);
            double cosTheta = Math.Cos(thetaDeg * Math.PI / 180);
            Complex directivity = 0;
            Complex onAxis = 0;
            double previous2 = 0;
            double previous1 = 0;
            for (int n = 0; n < terms.Length; n++)
            {
                double legendre = n == 0
                    ? 1
                    : n == 1
                        ? cosTheta
                        : ((2 * n - 1) * cosTheta * previous1 - (n - 1) * previous2) / n;
                directivity += terms[n] * legendre;
                onAxis += terms[n];
                previous2 = previous1;
                previous1 = legendre;
            }

            return Math.Max(Microphone.FloorDb, 20 * Math.Log10(directivity.Magnitude / onAxis.Magnitude));
        }

        // -- [SYN-12] Compute mouth Hankel series terms ---------------------------------------- --
        // Computes and caches (2n + 1) (-i)^n / h_n'(ka) at the exact octave mid-band frequency.
        public static Complex[] MouthTerms(int band)
        {
            lock (_mouthTermCache)
            {
                if (_mouthTermCache.TryGetValue(band, out Complex[] cached))
                {
                    return cached;
                }

                double soundSpeedMPerS = AcousticMath.SoundSpeedMPerS(20, 50, 101325);
                double ka = 2 * Math.PI * Bands.ExactHz(band) / soundSpeedMPerS * MouthSphereRadiusM;
                List<Complex> hankel = new List<Complex>
                {
                    -Complex.ImaginaryOne * Complex.Exp(Complex.ImaginaryOne * ka) / ka,
                    -Complex.Exp(Complex.ImaginaryOne * ka) * (ka + Complex.ImaginaryOne) / (ka * ka),
                };
                List<Complex> terms = new List<Complex>();
                double largest = 0;
                Complex minusI = -Complex.ImaginaryOne;
                for (int n = 0; ; n++)
                {
                    while (hankel.Count < n + 1)
                    {
                        int m = hankel.Count;
                        hankel.Add((2 * m - 1) / ka * hankel[m - 1] - hankel[m - 2]);
                    }

                    Complex derivative = n == 0 ? -hankel[1] : hankel[n - 1] - (n + 1) / ka * hankel[n];
                    Complex term = (2 * n + 1) * Complex.Pow(minusI, n) / derivative;
                    largest = Math.Max(largest, term.Magnitude);
                    terms.Add(term);
                    if (n > ka && term.Magnitude < 1e-15 * largest)
                    {
                        break;
                    }
                }

                return _mouthTermCache[band] = terms.ToArray();
            }
        }
    }
}
