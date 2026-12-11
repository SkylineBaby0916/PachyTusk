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
    public class UniformMedium
    {
        private readonly double[] _attenuationDbPerM;
        private readonly double _soundSpeedMPerS;
        private readonly double _airDensityKgPerM3;
        private readonly double _impedance;

        // -- [AIR-05] Initialize uniform medium ------------------------------------------------ --
        // Computes uniform air density, attenuation, sound speed, and acoustic impedance.
        public UniformMedium(double ambientPressureHpa, double temperatureK, double humidityPercent)
        {
            _airDensityKgPerM3 = CalculateDensityKgPerM3(temperatureK, ambientPressureHpa * 100, humidityPercent);
            _attenuationDbPerM = CalculateAttenuationDbPerM(ambientPressureHpa / 10, temperatureK, humidityPercent);
            _soundSpeedMPerS = AcousticMath.SoundSpeedMPerS(
                temperatureK - 273.15,
                humidityPercent,
                ambientPressureHpa * 100);
            _impedance = _airDensityKgPerM3 * _soundSpeedMPerS;
        }

        // -- [AIR-06] Compute ISO 9613-1 attenuation ------------------------------------------- --
        // Computes pure-tone air attenuation in dB/m from frequency, T, P, and humidity.
        public static double ComputeIso9613AttenuationDbPerM(
            double frequencyHz,
            double temperatureK,
            double pressureKpa,
            double humidityPercent)
        {
            double molarConcentration = humidityPercent
                * Math.Pow(10, -6.8346 * Math.Pow(273.16 / temperatureK, 1.261) + 4.6151)
                / (pressureKpa / 101.325);
            double frO = (pressureKpa / 101.325)
                * (24 + 4.04 * Math.Pow(10, 4) * molarConcentration
                * ((0.02 + molarConcentration) / (0.391 + molarConcentration)));
            double frN = (pressureKpa / 101.325)
                * Math.Pow(temperatureK / 293.15, -1.0 / 2)
                * (9 + 280 * molarConcentration
                * Math.Exp(-4.170 * (Math.Pow(temperatureK / 293.15, -1.0 / 3) - 1)));
            double z = 0.1068
                * Math.Exp(-3352 / temperatureK)
                * Math.Pow(frN + frequencyHz * frequencyHz / frN, -1);
            double y = Math.Pow(temperatureK / 293.15, -5.0 / 2)
                * (0.01275 * Math.Exp(-2239.1 / temperatureK)
                * Math.Pow(frO + frequencyHz * frequencyHz / frO, -1) + z);
            return 8.686 * frequencyHz * frequencyHz
                * ((1.84 * Math.Pow(10, -11)
                * Math.Pow(pressureKpa / 101.325, -1)
                * Math.Pow(temperatureK / 293.15, 1.0 / 2)) + y);
        }

        public double[] AttenuationDbPerM()
        {
            return _attenuationDbPerM;
        }

        public double SoundSpeedMPerS()
        {
            return _soundSpeedMPerS;
        }

        public double Impedance()
        {
            return _impedance;
        }

        // -- [AIR-07] Calculate air density ---------------------------------------------------- --
        // Computes humid-air density in kg/m3 from temperature, pressure, and relative humidity.
        private static double CalculateDensityKgPerM3(double temperatureK, double pressurePa, double humidityPercent)
        {
            double gasConstant = 287.05;
            double tempC = temperatureK - 273.15;
            double vaporPressurePa = humidityPercent * 6.1078 * Math.Pow(10, (7.5 * tempC) / (237.3 + tempC));
            return (pressurePa / (gasConstant * temperatureK)) * (1 - 0.378 * vaporPressurePa / pressurePa);
        }

        // -- [AIR-08] Calculate band air attenuation ------------------------------------------- --
        // Evaluates ISO 9613-1 air attenuation in dB/m across all 8 bands.
        private static double[] CalculateAttenuationDbPerM(
            double pressureKpa,
            double temperatureK,
            double humidityPercent)
        {
            double[] frequenciesHz = AcousticMath.BandCenterFrequenciesHz();
            double[] attenuationDbPerM = new double[frequenciesHz.Length];
            for (int band = 0; band < frequenciesHz.Length; band++)
            {
                attenuationDbPerM[band] = ComputeIso9613AttenuationDbPerM(
                    frequenciesHz[band],
                    temperatureK,
                    pressureKpa,
                    humidityPercent);
            }

            return attenuationDbPerM;
        }
    }
}
