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

namespace PachyTusk.Engine.Air
{
    public static class AcousticMath
    {
        // -- [AIR-01] Convert pressure to energy ----------------------------------------------- --
        // Converts acoustic pressure in pascals to energy flux using characteristic impedance.
        public static double EnergyFromPressure(double pressurePa, double impedance = 405)
        {
            return pressurePa * pressurePa / impedance;
        }

        // -- [AIR-02] Convert energy to pressure ----------------------------------------------- --
        // Converts acoustic energy flux to pressure in pascals using characteristic impedance.
        public static double PressureFromEnergy(double energy, double impedance = 405)
        {
            return Math.Sqrt(energy * impedance);
        }

        // -- [AIR-03] Compute sound speed ------------------------------------------------------ --
        // Computes humid-air sound speed in m/s from temperature, relative humidity, and pressure.
        public static double SoundSpeedMPerS(double temperatureC, double humidityPercent, double pressurePa)
        {
            double temp = temperatureC;
            double pressure = pressurePa;
            double kelvin = temp + 273.15;
            double co2Fraction = 0.0004;
            double enhancement = 1.00062 + 3.14e-8 * pressure + 5.6e-7 * temp * temp;
            double saturationPressure = Math.Exp(
                1.2811805e-5 * kelvin * kelvin
                - 1.9509874e-2 * kelvin
                + 34.04926034
                - 6.3536311e3 / kelvin);
            double vaporFraction = humidityPercent / 100 * enhancement * saturationPressure / pressure;
            return 331.5024 + 0.603055 * temp - 0.000528 * temp * temp
                + (51.471935 + 0.1495874 * temp - 0.000782 * temp * temp) * vaporFraction
                + (-1.82e-7 + 3.73e-8 * temp - 2.93e-10 * temp * temp) * pressure
                + (-85.20931 - 0.228525 * temp + 5.91e-5 * temp * temp) * co2Fraction
                - 2.835149 * vaporFraction * vaporFraction
                - 2.15e-13 * pressure * pressure
                + 29.179762 * co2Fraction * co2Fraction
                + 0.000486 * vaporFraction * pressure * co2Fraction;
        }

        // -- [AIR-04] Compute band center frequencies ------------------------------------------ --
        // Returns the 8 exact base-10 mid-band frequencies from 63 Hz to 8 kHz.
        public static double[] BandCenterFrequenciesHz()
        {
            double[] frequenciesHz = new double[8];
            for (int i = 0; i < 8; i++)
            {
                frequenciesHz[i] = 1000.0 * Math.Pow(10, 0.3 * (i - 4));
            }

            return frequenciesHz;
        }
    }
}
