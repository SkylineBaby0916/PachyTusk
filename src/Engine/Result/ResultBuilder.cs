// PachyTusk. Licensed under the GNU General Public License v3 or later.

using System;
using System.Linq;
using PachyTusk.Engine.Geometry;
using PachyTusk.Engine.ImageSource;
using PachyTusk.Engine.Receiver;
using PachyTusk.Engine.Source;

namespace PachyTusk.Engine.Result
{
    public static class ResultBuilder
    {
        // -- [RES-15] Build source-receiver simulation result ---------------------------------- --
        // Combines direct sound, image sources, and ray-traced early/late data into ResultData.
        public static ResultData Build(
            GeodesicSource source,
            DirectSound.DirectSound directSound,
            ImageSourceData imageSource,
            DirectionalReceiver receiver,
            int receiverIndex,
            int pairSeed)
        {
            ResultData result = new ResultData
            {
                SourcePowerW = (double[])source.SoundPowerW.Clone(),
                Settings = receiver.Settings,
                CutoffTimeS = receiver.CutoffTimeS,
                LateBinCount = receiver.LateBinCount,
                RandomSeed = pairSeed,
            };

            if (result.SourcePowerW.Length != Bands.Count)
            {
                throw new NotSupportedException("Octave bands only.");
            }

            {
                Point sourceOrigin = source.Origin;
                Point receiverOrigin = receiver.Origin;
                double dx = receiverOrigin.X - sourceOrigin.X;
                double dy = receiverOrigin.Y - sourceOrigin.Y;
                double dz = receiverOrigin.Z - sourceOrigin.Z;
                double lengthM = Math.Sqrt(dx * dx + dy * dy + dz * dz);
                DeterministicPath directPath = new DeterministicPath
                {
                    TimeS = directSound.ArrivalTimeS(receiverIndex),
                    Order = 0,
                    DepartureX = dx / lengthM,
                    DepartureY = dy / lengthM,
                    DepartureZ = dz / lengthM,
                    ArrivalX = -dx / lengthM,
                    ArrivalY = -dy / lengthM,
                    ArrivalZ = -dz / lengthM,
                };

                Point[] diffractionPoints = directSound.DiffractionPath(receiverIndex);
                if (!directSound.IsVisible(receiverIndex) && diffractionPoints != null && diffractionPoints.Length > 2)
                {
                    Vector departure = diffractionPoints[1] - diffractionPoints[0];
                    departure.Normalize();
                    Vector arrival = diffractionPoints[diffractionPoints.Length - 2]
                        - diffractionPoints[diffractionPoints.Length - 1];
                    arrival.Normalize();
                    directPath.TimeS = directSound.DiffractionTimeS(receiverIndex);
                    directPath.DepartureX = departure.Dx;
                    directPath.DepartureY = departure.Dy;
                    directPath.DepartureZ = departure.Dz;
                    directPath.ArrivalX = arrival.Dx;
                    directPath.ArrivalY = arrival.Dy;
                    directPath.ArrivalZ = arrival.Dz;
                }

                double[] directEnergies = directSound.BandEnergies(receiverIndex);
                for (int band = 0; band < Bands.Count; band++)
                {
                    directPath.Energy[band] = directEnergies[band];
                }

                if (directPath.Energy.Any(energy => energy > 0))
                {
                    result.Deterministic.Add(directPath);
                }
            }

            if (imageSource != null)
            {
                foreach (SpecularPath reflection in imageSource.Paths[receiverIndex])
                {
                    Point[] vertices = reflection.Path[0];
                    Vector departure = vertices[1] - vertices[0];
                    departure.Normalize();
                    Vector arrival = vertices[vertices.Length - 2] - vertices[vertices.Length - 1];
                    arrival.Normalize();
                    DeterministicPath path = new DeterministicPath
                    {
                        TimeS = reflection.TravelTimeS,
                        Order = reflection.ReflectionSequence.Length,
                        DepartureX = departure.Dx,
                        DepartureY = departure.Dy,
                        DepartureZ = departure.Dz,
                        ArrivalX = arrival.Dx,
                        ArrivalY = arrival.Dy,
                        ArrivalZ = arrival.Dz,
                    };

                    for (int band = 0; band < Bands.Count; band++)
                    {
                        path.Energy[band] = reflection.Energy(band)[0];
                    }

                    result.Deterministic.Add(path);
                }
            }

            result.EarlyArrivals = receiver.EarlyArrivals();
            float[] rawLate = receiver.LateRaw;
            double scale = receiver.EnergyScale;
            result.Late = new double[rawLate.Length];
            for (long i = 0; i < rawLate.Length; i++)
            {
                result.Late[i] = rawLate[i] * scale;
            }

            return result;
        }
    }
}
