// PachyTusk. Licensed under the GNU General Public License v3 or later.

using System;

namespace PachyTusk.Synthesis
{
    public sealed class Orientation
    {
        public static readonly Orientation None = new Orientation();

        private readonly double[,] _matrix = new double[3, 3];

        // -- [SYN-26] Build yaw-pitch-roll rotation matrix ------------------------------------- --
        // Composes Rz(yaw) * Rx(pitch) * Ry(roll) mapping local (+Y forward, +Z up) to world.
        public Orientation(double yawDeg = 0, double pitchDeg = 0, double rollDeg = 0)
        {
            YawDeg = yawDeg;
            PitchDeg = pitchDeg;
            RollDeg = rollDeg;
            double cosYaw = Math.Cos(yawDeg * Math.PI / 180);
            double sinYaw = Math.Sin(yawDeg * Math.PI / 180);
            double cosPitch = Math.Cos(pitchDeg * Math.PI / 180);
            double sinPitch = Math.Sin(pitchDeg * Math.PI / 180);
            double cosRoll = Math.Cos(rollDeg * Math.PI / 180);
            double sinRoll = Math.Sin(rollDeg * Math.PI / 180);
            double[,] rotZ = new[,] { { cosYaw, -sinYaw, 0 }, { sinYaw, cosYaw, 0 }, { 0, 0, 1 } };
            double[,] rotX = new[,] { { 1, 0, 0 }, { 0, cosPitch, -sinPitch }, { 0, sinPitch, cosPitch } };
            double[,] rotY = new[,] { { cosRoll, 0, sinRoll }, { 0, 1, 0 }, { -sinRoll, 0, cosRoll } };
            double[,] combined = Multiply(Multiply(rotZ, rotX), rotY);
            for (int i = 0; i < 3; i++)
            {
                for (int j = 0; j < 3; j++)
                {
                    _matrix[i, j] = combined[i, j];
                }
            }
        }

        public double YawDeg { get; }

        public double PitchDeg { get; }

        public double RollDeg { get; }

        public void ToWorld(double x, double y, double z, out double worldX, out double worldY, out double worldZ)
        {
            worldX = _matrix[0, 0] * x + _matrix[0, 1] * y + _matrix[0, 2] * z;
            worldY = _matrix[1, 0] * x + _matrix[1, 1] * y + _matrix[1, 2] * z;
            worldZ = _matrix[2, 0] * x + _matrix[2, 1] * y + _matrix[2, 2] * z;
        }

        public void ToLocal(double x, double y, double z, out double localX, out double localY, out double localZ)
        {
            localX = _matrix[0, 0] * x + _matrix[1, 0] * y + _matrix[2, 0] * z;
            localY = _matrix[0, 1] * x + _matrix[1, 1] * y + _matrix[2, 1] * z;
            localZ = _matrix[0, 2] * x + _matrix[1, 2] * y + _matrix[2, 2] * z;
        }

        public override string ToString()
        {
            return $"yaw {YawDeg} deg, pitch {PitchDeg} deg, roll {RollDeg} deg";
        }

        // -- [SYN-27] Multiply two 3x3 rotation matrices --------------------------------------- --
        // Computes the matrix product left * right for composing yaw, pitch, and roll rotations.
        private static double[,] Multiply(double[,] left, double[,] right)
        {
            double[,] product = new double[3, 3];
            for (int i = 0; i < 3; i++)
            {
                for (int j = 0; j < 3; j++)
                {
                    for (int k = 0; k < 3; k++)
                    {
                        product[i, j] += left[i, k] * right[k, j];
                    }
                }
            }

            return product;
        }
    }
}
