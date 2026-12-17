# BRAS RS2: results

PachyTusk 1.0.0 compared with the measured impulse responses of BRAS scene RS2: a 1 m and a 2 m plate, each rigid and
absorbing.

## 1. BRAS scene description

From the BRAS documentation and scene data, version 3
([doi:10.14279/depositonce-6726.3](https://doi.org/10.14279/depositonce-6726.3)):

| | |
|---|---|
| Scene | RS2, simple reflection and diffraction (finite plate), p. 17 |
| Description | Reflection on and diffraction around square plates with edge lengths of 1 m and 2 m, with a rigid and an absorbing surface, at angles of incidence of 30°, 45° and 60°. The plates are 25 mm medium-density fibreboard (MDF); for the absorbing surface, 20 mm Rockfon SONAR-G was glued to the plate. Diffraction was not measured for the 2 m plate with the absorbing surface. The supporting structure is included in the scene geometry and may be removed for simulation. |
| Room | Fully anechoic chamber, TU Berlin, V = 1070 m³, f_low = 63 Hz |
| Conditions | 17.6 °C, 47 % relative humidity |
| Source | Genelec 8020c |
| Receiver | Omnidirectional microphone |
| Level calibration | RIRs in Pa; 80 dB at 1 kHz, 2 m in front of the loudspeaker (p. 3) |
| Positioning | Differences of up to 5.5 cm (3.4 cm on average) between acoustic and geometric positions for RS2–4 together (section 3.1) |
| MDF | `mat_MDF25mmA_plane`: normal-incidence data, to be used for all angles; measured from 100 Hz to 4 kHz, estimated and extrapolated outside (material description file) |
| Rockfon | `mat_RockFonSonarG`: angle-dependent absorption coefficients for 30°, 45° and 60°, measured from about 300 Hz to 15 kHz, estimated and extrapolated outside; data for an infinite surface, edge effects to be modelled or neglected by the user (material description file) |

## 2. What the scene addresses

Each impulse response contains the direct sound and either a reflection from the plate or sound diffracted around
it. Receivers MP1–MP3 are in front of the plate: depending on the pair and the plate size, the specular reflection
point lies on the plate or outside it. Receivers MP4 and MP5 are behind the plate: depending on the pair and the plate
size, the plate blocks the direct path or the direct path passes it. The scene addresses the arrival times, the level
of the direct sound, the level of the reflection from a finite plate with and without absorber, and the sound reaching
the receiver around the plate edges.

Geometry of each pair (distances in the plane of the front face of the plate):

| Plate | Pair | Direct path | Specular reflection point |
|---|---|---|---|
| 1 m rigid | LS1–MP1 | Unobstructed | On the plate, 0.50 m from the edge |
| 1 m rigid | LS1–MP2 | Unobstructed | Outside the plate, 0.16 m beyond the edge |
| 1 m rigid | LS1–MP3 | Unobstructed | Outside the plate, 0.96 m beyond the edge |
| 1 m rigid | LS2–MP1 | Unobstructed | Outside the plate, 0.16 m beyond the edge |
| 1 m rigid | LS2–MP2 | Unobstructed | On the plate, 0.50 m from the edge |
| 1 m rigid | LS2–MP3 | Unobstructed | Outside the plate, 0.35 m beyond the edge |
| 1 m rigid | LS3–MP1 | Unobstructed | Outside the plate, 0.96 m beyond the edge |
| 1 m rigid | LS3–MP2 | Unobstructed | Outside the plate, 0.35 m beyond the edge |
| 1 m rigid | LS3–MP3 | Unobstructed | On the plate, 0.50 m from the edge |
| 1 m rigid | LS4–MP4 | Passes the plate, 0.43 m beyond the edge | — |
| 1 m rigid | LS4–MP5 | Blocked by the plate, 0.25 m from the edge | — |
| 1 m rigid | LS5–MP4 | Passes the plate, 0.63 m beyond the edge | — |
| 1 m rigid | LS5–MP5 | Blocked by the plate, 0.50 m from the edge | — |
| 1 m rigid | LS6–MP4 | Passes the plate, 0.93 m beyond the edge | — |
| 1 m rigid | LS6–MP5 | Blocked by the plate, 0.12 m from the edge | — |
| 1 m absorbing | LS1–MP1 | Unobstructed | On the plate, 0.50 m from the edge |
| 1 m absorbing | LS2–MP2 | Unobstructed | On the plate, 0.50 m from the edge |
| 1 m absorbing | LS3–MP3 | Unobstructed | On the plate, 0.50 m from the edge |
| 2 m rigid | LS1–MP1 | Unobstructed | On the plate, 1.00 m from the edge |
| 2 m rigid | LS1–MP2 | Unobstructed | On the plate, 0.34 m from the edge |
| 2 m rigid | LS1–MP3 | Unobstructed | Outside the plate, 0.46 m beyond the edge |
| 2 m rigid | LS2–MP1 | Unobstructed | On the plate, 0.34 m from the edge |
| 2 m rigid | LS2–MP2 | Unobstructed | On the plate, 1.00 m from the edge |
| 2 m rigid | LS2–MP3 | Unobstructed | On the plate, 0.15 m from the edge |
| 2 m rigid | LS3–MP1 | Unobstructed | Outside the plate, 0.46 m beyond the edge |
| 2 m rigid | LS3–MP2 | Unobstructed | On the plate, 0.15 m from the edge |
| 2 m rigid | LS3–MP3 | Unobstructed | On the plate, 1.00 m from the edge |
| 2 m rigid | LS4–MP4 | Blocked by the plate, 0.07 m from the edge | — |
| 2 m rigid | LS4–MP5 | Blocked by the plate, 0.75 m from the edge | — |
| 2 m rigid | LS5–MP4 | Passes the plate, 0.13 m beyond the edge | — |
| 2 m rigid | LS5–MP5 | Blocked by the plate, 1.00 m from the edge | — |
| 2 m rigid | LS6–MP4 | Passes the plate, 0.43 m beyond the edge | — |
| 2 m rigid | LS6–MP5 | Blocked by the plate, 0.62 m from the edge | — |
| 2 m absorbing | LS1–MP1 | Unobstructed | On the plate, 1.00 m from the edge |
| 2 m absorbing | LS2–MP2 | Unobstructed | On the plate, 1.00 m from the edge |
| 2 m absorbing | LS3–MP3 | Unobstructed | On the plate, 1.00 m from the edge |

## 3. Simulation

| | |
|---|---|
| Source | Genelec 8020c from the BRAS directivity data, as for [RS1](../BRAS_RS1/README.md) ([`Genelec8020c_DIRS.json`](data/Genelec8020c_DIRS.json)); aimed at the centre of the plate, (0, 0, 1.02) |
| Receiver | Omnidirectional; ray tracing uses a receiver sphere of 1 m radius |
| Settings | 17.6 °C, 47 %, 16 turns, cut-off time 1 s, random seed 916 |
| Materials | BRAS third-octave values averaged to octave bands ([`materials_octave.csv`](data/materials_octave.csv)), entered with two decimals |
| Method | Image sources up to order 3 and ray tracing. Where the plate blocks the direct path, the direct sound diffracted over the plate edge is computed. Diffraction on reflection paths and transmission through the plate are not computed. The direct sound, its diffraction over the plate edge and the image sources are synthesised with minimum-phase filters, the ray-traced part with zero-phase octave-band filters. |

| Plate | Geometry | Pairs | File |
|---|---|---|---|
| 1 m rigid | `MDF`, a box from x = −0.027 to −0.002 m, y = −0.50 to 0.50 m, z = 0.52 to 1.52 m | All fifteen, in two runs: LS1–LS3 with MP1–MP3, LS4–LS6 with MP4–MP5 | [`RS2_Rigid.gh`](models/RS2_Rigid.gh) |
| 1 m absorbing | `RockFon`, a box from x = −0.020 to 0 m, and `MDF`, a box from x = −0.047 to −0.022 m; y and z as for the 1 m rigid plate | LS1–MP1, LS2–MP2, LS3–MP3, one run each | [`RS2_Absorbing.gh`](models/RS2_Absorbing.gh) |
| 2 m rigid | `MDF`, a box from x = −0.027 to −0.002 m, y = −1.00 to 1.00 m, z = 0.02 to 2.02 m | All fifteen, in two runs as for the 1 m plate | [`RS2_Rigid.gh`](models/RS2_Rigid.gh) |
| 2 m absorbing | `RockFon` and `MDF` as for the 1 m absorbing plate; y and z as for the 2 m rigid plate | LS1–MP1, LS2–MP2, LS3–MP3, one run each | [`RS2_Absorbing.gh`](models/RS2_Absorbing.gh) |

The boxes follow the plates of the BRAS scene geometry. The supporting structure was left out.

Positions (m) and loudspeaker orientation (yaw, pitch, roll in degrees), the same for both plates:

| | x | y | z | Orientation |
|---|---|---|---|---|
| LS1 | 3.460 | 2.000 | 1.020 | 120, 0, 0 |
| LS2 | 2.830 | 2.830 | 1.020 | 135, 0, 0 |
| LS3 | 2.000 | 3.460 | 1.020 | 150, 0, 0 |
| LS4 | 3.460 | −2.000 | 1.020 | 60, 0, 0 |
| LS5 | 2.830 | −2.830 | 1.020 | 45, 0, 0 |
| LS6 | 2.000 | −3.460 | 1.020 | 30, 0, 0 |
| MP1 | 3.460 | −2.000 | 1.020 | |
| MP2 | 2.830 | −2.830 | 1.020 | |
| MP3 | 2.000 | −3.460 | 1.020 | |
| MP4 | −0.710 | −0.710 | 1.020 | |
| MP5 | −0.710 | 0.710 | 1.020 | |

LS4–LS6 stand at the positions of MP1–MP3 and are therefore simulated in a run of their own.

Materials as entered:

| Material | | 63 | 125 | 250 | 500 | 1k | 2k | 4k | 8k |
|---|---|---|---|---|---|---|---|---|---|
| `MDF`, all runs | Absorption | 0.01 | 0.02 | 0.02 | 0.03 | 0.03 | 0.04 | 0.05 | 0.04 |
| | Scattering | 0.05 | 0.05 | 0.05 | 0.05 | 0.05 | 0.06 | 0.08 | 0.11 |
| `RockFon`, LS1–MP1 (30°) | Absorption | 0.03 | 0.12 | 0.24 | 0.46 | 0.74 | 0.90 | 0.87 | 0.78 |
| `RockFon`, LS2–MP2 (45°) | Absorption | 0.02 | 0.01 | 0.18 | 0.51 | 0.76 | 0.93 | 0.92 | 0.86 |
| `RockFon`, LS3–MP3 (60°) | Absorption | 0.02 | 0.05 | 0.13 | 0.51 | 0.86 | 0.98 | 0.98 | 0.93 |
| `RockFon`, all runs | Scattering | 0.05 | 0.05 | 0.05 | 0.05 | 0.06 | 0.09 | 0.12 | 0.17 |

To run it, open a file in Rhino 7 with PachyTusk 1.0.0 and set the output folder (default `C:\PachyTusk\RS2_Rigid`
or `C:\PachyTusk\RS2_Absorbing`) in the output-path panels and in the result-path panel. Both files hold the 1 m and
the 2 m plate and are saved with the 1 m plate connected to `GEO`; connect the 2 m plate for its results.

- Rigid: the file has one `SIM` per run and one `IR`. Set the `Run` toggles of both `SIM` to true. This gives
  `S01_R01.tusk` to `S03_R03.tusk` in `1-3` (S = LS1–LS3, R = MP1–MP3) and `S01_R01.tusk` to `S03_R02.tusk` in `4-6`
  (S = LS4–LS6, R = MP4–MP5). Then run `IR` once per loudspeaker: connect the yaw panel of the loudspeaker to
  `DIR-S`, enter the `.tusk` files of the loudspeaker in the result-path panel, connect the output-path panel of its
  run to `IR`, and set the `Run` toggle of `IR` to true. The file is saved set up for LS4.
- Absorbing: one run per pair. For each run, connect the source and receiver of the pair to `SIM`, the absorption
  coefficients of its angle to the `RockFon` material and the yaw panel of the loudspeaker to `DIR-S`, then set the
  `Run` toggles of `SIM` and of `IR` to true. With one source and one receiver connected, PachyTusk names the result
  `S01_R01`; the results of LS2–MP2 and LS3–MP3 were renamed `S02_R02` and `S03_R03`. The file is saved set up for
  LS1–MP1.

The measured RIRs are `RS2_RIR_<plate>_<surface>_LS*_MP*.wav` in the BRAS download.

## 4. Comparison

- Measured RIRs in Pa at 44.1 kHz; simulated WAVs (channel 1) in units of 20 µPa at 48 kHz.
- Geometric arrival times use the speed of sound of the simulation (342.46 m/s at 17.6 °C, 47 %).
- First arrival: the direct sound, or, where the plate blocks the direct path, the shortest path over an edge of the
  front face of the plate. Reflection: the specular reflection, or, where the specular reflection point lies outside
  the plate, the shortest path over an edge of the front face of the plate.
- Time alignment of the measured RIRs (their input-to-output latency was removed by BRAS, section 3.4.1): the first
  arrival is located as below, within ±1.2 ms of its geometric arrival time, and the time axis is shifted to match it.
- Arrival times: maximum of the Hilbert envelope within ±0.6 ms of the geometric arrival time, after 8×
  band-limited upsampling (zero padding of the spectrum).
- Direct sound and reflection: each cut from 1.0 ms before to 1.5 ms after its peak, with 0.3 ms raised-cosine
  tapers inside the cut, from its first to its last whole sample. The end of the direct-sound cut and the start of
  the reflection cut are each limited to half the gap between the two peaks minus 0.05 ms from their own peak. In
  these data this shortens no cut. For MP4 and MP5 only the first arrival is cut.
- Whole response: 0 to 30 ms of each file, not time-shifted, faded out with a raised cosine over the last 2 ms.
- Octave-band energy at the nominal centre frequencies f_c (63 Hz to 8 kHz): spectrum of the cut signal with a
  2¹⁷-point FFT, energy summed over f_c/√2 ≤ f < f_c·√2, in dB re (20 µPa)²·s. Energy-time curves: squared
  pressure, 0.2 ms moving average, in dB re (20 µPa)².
- Differences are PachyTusk minus measured.
- Absorber: the reflection minus the direct sound of the absorbing plate, minus the same quantity of the rigid plate
  of the same size and pair, for the measured and the simulated responses each.
- Figures show the three pairs simulated for every plate (rows: plate; columns: pair), and for the rigid plates three
  pairs with the reflection point near or beyond a plate edge and three pairs behind the plate. The band axis is
  logarithmic in frequency; hatching covers the frequencies below f_low (63 Hz) and, for the reflection and the whole
  response of the absorbing plates, below the lower limit of the angle-dependent absorption data (300 Hz). The
  measurement range of the MDF data (100 Hz to 4 kHz) is not marked. The tables list every simulated pair.

## 5. Results

### Energy-time curves

![Energy-time curves](results/figures/RS2_energy_time.png)

### Delay between reflection and direct sound

Pairs with the specular reflection point on the plate:

| Plate | Pair | Measured (ms) | PachyTusk (ms) | Difference (ms) |
|---|---|---|---|---|
| 1 m rigid | LS1–MP1 | 11.723 | 11.669 | −0.054 |
| 1 m rigid | LS2–MP2 | 6.834 | 6.857 | +0.023 |
| 1 m rigid | LS3–MP3 | 3.149 | 3.146 | −0.003 |
| 1 m absorbing | LS1–MP1 | 11.678 | 11.646 | −0.032 |
| 1 m absorbing | LS2–MP2 | 6.845 | 6.852 | +0.006 |
| 1 m absorbing | LS3–MP3 | 3.107 | 3.117 | +0.011 |
| 2 m rigid | LS1–MP1 | 11.689 | 11.669 | −0.020 |
| 2 m rigid | LS1–MP2 | 8.968 | 8.940 | −0.028 |
| 2 m rigid | LS2–MP1 | 9.033 | 8.940 | −0.093 |
| 2 m rigid | LS2–MP2 | 6.944 | 6.857 | −0.088 |
| 2 m rigid | LS2–MP3 | 4.595 | 4.646 | +0.051 |
| 2 m rigid | LS3–MP2 | 4.683 | 4.646 | −0.037 |
| 2 m rigid | LS3–MP3 | 3.166 | 3.146 | −0.020 |
| 2 m absorbing | LS1–MP1 | 11.667 | 11.646 | −0.021 |
| 2 m absorbing | LS2–MP2 | 6.791 | 6.852 | +0.060 |
| 2 m absorbing | LS3–MP3 | 3.129 | 3.117 | −0.012 |

### Direct sound

![Direct sound](results/figures/RS2_direct.png)

Difference (dB); for MP4 and MP5, the first arrival:

| Plate | Pair | 63 | 125 | 250 | 500 | 1k | 2k | 4k | 8k |
|---|---|---|---|---|---|---|---|---|---|
| 1 m rigid | LS1–MP1 | +2.3 | +0.9 | +0.1 | −0.8 | −1.1 | −1.4 | −0.1 | +2.0 |
| 1 m rigid | LS1–MP2 | +1.8 | +0.7 | +0.1 | −0.7 | −1.1 | −1.4 | −0.2 | +2.1 |
| 1 m rigid | LS1–MP3 | +1.4 | +0.6 | +0.1 | −0.7 | −1.0 | −1.3 | −0.2 | +2.1 |
| 1 m rigid | LS2–MP1 | +2.0 | +0.8 | +0.1 | −0.8 | −1.2 | −1.6 | −0.4 | +1.7 |
| 1 m rigid | LS2–MP2 | +1.5 | +0.6 | +0.1 | −0.8 | −1.1 | −1.5 | −0.5 | +1.8 |
| 1 m rigid | LS2–MP3 | +1.0 | +0.5 | +0.1 | −0.7 | −1.0 | −1.3 | −0.4 | +1.9 |
| 1 m rigid | LS3–MP1 | +1.9 | +0.9 | +0.3 | −0.6 | −0.7 | −0.7 | +0.6 | +2.9 |
| 1 m rigid | LS3–MP2 | +1.2 | +0.7 | +0.3 | −0.6 | −0.7 | −0.7 | +0.5 | +2.8 |
| 1 m rigid | LS3–MP3 | +1.1 | +0.7 | +0.3 | −0.6 | −0.6 | −0.7 | +0.2 | +2.4 |
| 1 m rigid | LS4–MP4 | +1.1 | +1.0 | +0.8 | −0.4 | −1.3 | −0.4 | −0.2 | +1.4 |
| 1 m rigid | LS4–MP5 | −10.6 | −10.2 | −9.4 | −7.4 | −0.7 | −3.4 | +0.5 | +1.0 |
| 1 m rigid | LS5–MP4 | −0.8 | −0.4 | −0.4 | −1.1 | −0.4 | −0.9 | −0.4 | +1.4 |
| 1 m rigid | LS5–MP5 | −10.5 | −10.8 | −10.9 | −10.6 | −8.9 | −2.6 | +0.7 | −0.4 |
| 1 m rigid | LS6–MP4 | +0.9 | +0.6 | +0.3 | −0.5 | −0.6 | −0.8 | +0.1 | +2.2 |
| 1 m rigid | LS6–MP5 | −4.7 | −5.1 | −5.1 | −3.6 | −0.1 | −0.1 | +1.1 | +5.6 |
| 1 m absorbing | LS1–MP1 | +2.0 | +0.7 | −0.1 | −0.9 | −1.3 | −1.8 | −0.8 | +0.9 |
| 1 m absorbing | LS2–MP2 | +2.1 | +0.9 | +0.3 | −0.6 | −0.7 | −0.6 | +0.6 | +2.9 |
| 1 m absorbing | LS3–MP3 | +1.5 | +0.9 | +0.4 | −0.6 | −0.7 | −0.8 | 0.0 | +2.3 |
| 2 m rigid | LS1–MP1 | +2.8 | +1.3 | +0.5 | −0.5 | −0.5 | −0.2 | +1.8 | +4.4 |
| 2 m rigid | LS1–MP2 | +2.3 | +1.1 | +0.4 | −0.5 | −0.5 | −0.1 | +1.8 | +4.7 |
| 2 m rigid | LS1–MP3 | +1.8 | +0.9 | +0.3 | −0.5 | −0.5 | −0.2 | +1.5 | +4.3 |
| 2 m rigid | LS2–MP1 | +2.1 | +0.9 | +0.3 | −0.6 | −0.7 | −0.6 | +1.2 | +3.6 |
| 2 m rigid | LS2–MP2 | +1.9 | +0.9 | +0.3 | −0.6 | −0.7 | −0.5 | +1.0 | +3.6 |
| 2 m rigid | LS2–MP3 | +1.4 | +0.8 | +0.4 | −0.5 | −0.6 | −0.5 | +0.8 | +3.3 |
| 2 m rigid | LS3–MP1 | +1.8 | +0.9 | +0.3 | −0.5 | −0.5 | −0.3 | +1.4 | +3.9 |
| 2 m rigid | LS3–MP2 | +1.4 | +0.8 | +0.4 | −0.5 | −0.5 | −0.3 | +1.1 | +3.5 |
| 2 m rigid | LS3–MP3 | +1.4 | +0.8 | +0.4 | −0.5 | −0.5 | −0.3 | +0.9 | +3.3 |
| 2 m rigid | LS4–MP4 | −4.1 | −5.2 | −5.6 | −6.0 | −4.9 | −4.5 | −3.4 | −0.7 |
| 2 m rigid | LS4–MP5 | −13.7 | −15.1 | −15.5 | −12.0 | −6.6 | −6.1 | −3.8 | −2.5 |
| 2 m rigid | LS5–MP4 | +4.4 | +3.9 | +3.6 | +2.7 | +1.9 | +0.8 | +0.1 | +1.3 |
| 2 m rigid | LS5–MP5 | −4.7 | −3.5 | −0.7 | +5.8 | −8.8 | −6.3 | −1.1 | −1.4 |
| 2 m rigid | LS6–MP4 | +1.0 | +1.2 | +1.0 | 0.0 | −1.3 | −1.7 | 0.0 | +2.0 |
| 2 m rigid | LS6–MP5 | +5.6 | +3.4 | +1.8 | −0.4 | −1.2 | 0.0 | +0.3 | +1.6 |
| 2 m absorbing | LS1–MP1 | +1.9 | +0.5 | −0.2 | −1.2 | −1.9 | −2.9 | −2.3 | −0.2 |
| 2 m absorbing | LS2–MP2 | +1.8 | +0.8 | +0.2 | −0.6 | −0.9 | −1.0 | +0.2 | +2.6 |
| 2 m absorbing | LS3–MP3 | +1.9 | +1.2 | +0.7 | −0.3 | −0.2 | +0.3 | +1.7 | +4.1 |

### Reflection

![Reflection](results/figures/RS2_reflection.png)

Difference (dB):

| Plate | Pair | 63 | 125 | 250 | 500 | 1k | 2k | 4k | 8k |
|---|---|---|---|---|---|---|---|---|---|
| 1 m rigid | LS1–MP1 | +2.1 | +4.5 | +7.3 | +3.7 | −2.7 | −5.4 | −1.8 | +1.5 |
| 1 m rigid | LS1–MP2 | −6.0 | −7.0 | −10.8 | −18.7 | −17.0 | −15.7 | −20.3 | −62.1 |
| 1 m rigid | LS1–MP3 | +5.8 | −0.3 | −8.7 | −19.9 | −13.3 | −5.0 | −11.5 | −54.6 |
| 1 m rigid | LS2–MP1 | −7.0 | −7.6 | −10.6 | −18.8 | −15.2 | −14.5 | −22.0 | −68.5 |
| 1 m rigid | LS2–MP2 | +18.3 | +13.3 | +8.4 | +2.9 | −2.2 | −4.7 | −2.4 | +0.8 |
| 1 m rigid | LS2–MP3 | −20.0 | −14.4 | −4.1 | −13.7 | −27.9 | −35.4 | −46.0 | −61.2 |
| 1 m rigid | LS3–MP1 | +3.9 | −2.5 | −11.4 | −23.8 | −22.9 | −32.8 | −39.7 | −57.5 |
| 1 m rigid | LS3–MP2 | −13.8 | −11.8 | −7.5 | −19.0 | −29.0 | −33.2 | −45.0 | −62.4 |
| 1 m rigid | LS3–MP3 | −6.3 | −0.1 | +8.8 | +10.4 | +0.3 | −2.3 | −0.5 | +0.9 |
| 1 m absorbing | LS1–MP1 | +1.5 | +3.3 | +6.6 | +3.3 | −2.7 | −4.4 | −0.7 | −0.2 |
| 1 m absorbing | LS2–MP2 | +12.2 | +8.9 | +5.8 | +2.9 | −1.6 | −3.0 | −2.6 | −0.4 |
| 1 m absorbing | LS3–MP3 | −12.2 | −4.6 | +6.0 | +15.7 | +1.0 | −0.2 | −2.4 | −3.6 |
| 2 m rigid | LS1–MP1 | −8.6 | −5.7 | −2.9 | −3.6 | −1.9 | −1.2 | −0.1 | +1.8 |
| 2 m rigid | LS1–MP2 | −2.7 | −0.9 | +1.8 | +1.3 | +2.6 | −1.0 | −1.1 | +1.0 |
| 2 m rigid | LS1–MP3 | +0.4 | −6.0 | −14.0 | −23.5 | −13.4 | −5.4 | −4.7 | +1.9 |
| 2 m rigid | LS2–MP1 | −3.6 | −1.7 | +0.9 | −0.4 | −0.3 | −2.0 | −3.0 | +0.6 |
| 2 m rigid | LS2–MP2 | −4.6 | −4.2 | −3.9 | −4.7 | −3.2 | −0.5 | −1.7 | +1.6 |
| 2 m rigid | LS2–MP3 | +0.7 | −0.4 | +0.2 | +2.9 | +6.8 | +4.2 | +4.4 | +6.4 |
| 2 m rigid | LS3–MP1 | −0.2 | −6.6 | −15.5 | −22.9 | −20.7 | −30.8 | −13.4 | +2.7 |
| 2 m rigid | LS3–MP2 | +2.4 | −0.2 | −0.8 | +0.5 | +4.0 | +1.6 | +1.5 | +1.6 |
| 2 m rigid | LS3–MP3 | +5.2 | +3.6 | +2.0 | −1.3 | −3.0 | −3.5 | −0.4 | +0.8 |
| 2 m absorbing | LS1–MP1 | −5.4 | −3.7 | −1.9 | −3.4 | −2.3 | −2.1 | +1.1 | +0.9 |
| 2 m absorbing | LS2–MP2 | −1.0 | −2.3 | −3.6 | −4.4 | −3.5 | −1.2 | −1.0 | −1.0 |
| 2 m absorbing | LS3–MP3 | −2.5 | −2.7 | −1.2 | −0.4 | −2.7 | −2.8 | −0.5 | −1.4 |

### Absorber

Reflection minus direct sound, absorbing plate minus rigid plate (dB):

| Plate | Pair |  | 63 | 125 | 250 | 500 | 1k | 2k | 4k | 8k |
|---|---|---|---|---|---|---|---|---|---|---|
| 1 m | LS1–MP1 | Measured | +1.0 | +0.5 | −1.2 | −2.5 | −6.1 | −10.8 | −9.9 | −6.3 |
| 1 m | LS1–MP1 | PachyTusk | +0.7 | −0.5 | −1.7 | −2.7 | −5.9 | −9.4 | −8.1 | −6.9 |
| 1 m | LS2–MP2 | Measured | +7.3 | +4.5 | +1.4 | −2.1 | −6.1 | −11.7 | −9.3 | −6.6 |
| 1 m | LS2–MP2 | PachyTusk | +0.7 | −0.2 | −1.4 | −2.3 | −6.0 | −10.9 | −10.7 | −8.8 |
| 1 m | LS3–MP3 | Measured | −1.4 | −1.3 | −1.0 | −7.8 | −7.9 | −18.1 | −14.1 | −7.6 |
| 1 m | LS3–MP3 | PachyTusk | −7.7 | −6.1 | −3.9 | −2.5 | −7.1 | −15.9 | −15.9 | −11.9 |
| 2 m | LS1–MP1 | Measured | −3.4 | −3.4 | −3.4 | −3.3 | −6.4 | −11.4 | −13.4 | −10.4 |
| 2 m | LS1–MP1 | PachyTusk | +0.8 | −0.7 | −1.8 | −2.5 | −5.5 | −9.5 | −8.0 | −6.7 |
| 2 m | LS2–MP2 | Measured | −2.8 | −2.0 | −1.7 | −2.8 | −6.1 | −11.2 | −11.3 | −7.7 |
| 2 m | LS2–MP2 | PachyTusk | +1.0 | −0.1 | −1.4 | −2.4 | −6.2 | −11.4 | −9.8 | −9.3 |
| 2 m | LS3–MP3 | Measured | +2.7 | +2.2 | +0.5 | −2.9 | −7.1 | −15.8 | −14.9 | −8.9 |
| 2 m | LS3–MP3 | PachyTusk | −5.6 | −4.5 | −3.0 | −2.2 | −7.1 | −15.8 | −15.8 | −12.0 |

### Whole response, 0–30 ms

![Whole response](results/figures/RS2_total.png)

Difference (dB):

| Plate | Pair | 63 | 125 | 250 | 500 | 1k | 2k | 4k | 8k |
|---|---|---|---|---|---|---|---|---|---|
| 1 m rigid | LS1–MP1 | +3.8 | −0.7 | +0.1 | −0.5 | −1.7 | −3.7 | −1.0 | +1.8 |
| 1 m rigid | LS1–MP2 | +1.9 | −1.8 | −0.7 | −1.7 | −1.4 | −2.1 | −0.5 | +1.8 |
| 1 m rigid | LS1–MP3 | +1.5 | −1.3 | −1.1 | −1.1 | −1.1 | −1.3 | −0.3 | +2.0 |
| 1 m rigid | LS2–MP1 | +1.9 | −1.9 | −0.7 | −1.9 | −1.6 | −2.4 | −0.9 | +1.2 |
| 1 m rigid | LS2–MP2 | −4.0 | +1.6 | +0.2 | −0.5 | −1.4 | −3.3 | −1.5 | +1.2 |
| 1 m rigid | LS2–MP3 | +2.6 | −1.2 | −1.2 | −1.5 | −1.7 | −1.8 | −0.6 | +1.8 |
| 1 m rigid | LS3–MP1 | +1.2 | −1.4 | −1.1 | −1.0 | −0.9 | −0.9 | +0.5 | +2.8 |
| 1 m rigid | LS3–MP2 | +2.6 | −1.2 | −1.1 | −1.6 | −1.7 | −1.4 | +0.1 | +2.4 |
| 1 m rigid | LS3–MP3 | +3.4 | −4.5 | +2.9 | +1.2 | −0.9 | −1.4 | −0.2 | +1.6 |
| 1 m rigid | LS4–MP4 | +1.2 | −0.2 | +0.2 | −0.7 | −1.4 | −0.3 | −0.2 | +1.4 |
| 1 m rigid | LS4–MP5 | −4.6 | −7.6 | −9.1 | −7.9 | −0.7 | −3.4 | +0.1 | +0.6 |
| 1 m rigid | LS5–MP4 | +1.1 | −0.2 | −0.3 | −1.9 | −0.3 | −0.9 | −0.4 | +1.3 |
| 1 m rigid | LS5–MP5 | −5.1 | −8.4 | −9.7 | −11.3 | −8.8 | −2.8 | +0.2 | −1.6 |
| 1 m rigid | LS6–MP4 | +0.8 | −0.9 | −1.0 | −1.0 | −0.7 | −0.8 | 0.0 | +2.1 |
| 1 m rigid | LS6–MP5 | −4.4 | −7.0 | −7.1 | −4.4 | +1.1 | −0.2 | +1.0 | +5.0 |
| 1 m absorbing | LS1–MP1 | +3.7 | −0.8 | −0.2 | −1.0 | −1.5 | −2.0 | −0.8 | +0.6 |
| 1 m absorbing | LS2–MP2 | −3.8 | +1.4 | −0.3 | −0.2 | −0.8 | −0.8 | +0.3 | +2.4 |
| 1 m absorbing | LS3–MP3 | +3.1 | −4.9 | +2.8 | −0.1 | −0.8 | −0.7 | −0.1 | +1.7 |
| 2 m rigid | LS1–MP1 | +3.3 | −0.9 | −1.7 | −2.9 | −0.7 | −0.6 | +0.7 | +2.9 |
| 2 m rigid | LS1–MP2 | +2.6 | −1.2 | −0.4 | −0.3 | +0.6 | −0.5 | +0.2 | +2.5 |
| 2 m rigid | LS1–MP3 | +2.0 | −1.4 | −2.0 | −1.2 | −0.5 | −0.3 | +1.3 | +4.2 |
| 2 m rigid | LS2–MP1 | +2.4 | −1.3 | −0.7 | −1.1 | −0.5 | −1.2 | −1.1 | +1.9 |
| 2 m rigid | LS2–MP2 | −3.6 | +1.5 | −2.8 | −3.7 | −1.6 | −0.4 | −0.5 | +2.5 |
| 2 m rigid | LS2–MP3 | −0.4 | −2.0 | −0.5 | −0.1 | +1.5 | +1.4 | +2.2 | +4.5 |
| 2 m rigid | LS3–MP1 | +1.8 | −1.1 | −2.2 | −1.2 | −0.6 | −0.5 | +1.1 | +3.9 |
| 2 m rigid | LS3–MP2 | −2.0 | −1.8 | −0.6 | −1.0 | +1.0 | +0.6 | +1.3 | +2.5 |
| 2 m rigid | LS3–MP3 | +3.5 | −4.4 | +2.3 | −3.2 | −1.7 | −2.1 | +0.2 | +2.0 |
| 2 m rigid | LS4–MP4 | −8.7 | −8.1 | −6.5 | −7.4 | −4.7 | −4.6 | −3.4 | −0.8 |
| 2 m rigid | LS4–MP5 | −9.8 | −15.1 | −15.1 | −11.3 | −5.3 | −6.4 | −3.2 | −4.0 |
| 2 m rigid | LS5–MP4 | +3.2 | +1.8 | +3.6 | +2.1 | +1.9 | +0.8 | +0.1 | +1.3 |
| 2 m rigid | LS5–MP5 | −7.8 | −11.5 | −10.3 | −1.4 | −9.0 | −5.9 | −1.5 | +0.4 |
| 2 m rigid | LS6–MP4 | +2.4 | +0.4 | +0.6 | −0.4 | −1.3 | −1.7 | 0.0 | +2.0 |
| 2 m rigid | LS6–MP5 | −5.5 | −7.1 | −1.0 | −0.9 | −2.1 | −1.9 | 0.0 | +0.6 |
| 2 m absorbing | LS1–MP1 | +3.1 | −1.1 | −1.9 | −2.6 | −1.7 | −2.8 | −2.0 | −0.1 |
| 2 m absorbing | LS2–MP2 | −3.2 | +1.3 | −2.9 | −2.5 | −1.1 | −1.0 | +0.1 | +2.0 |
| 2 m absorbing | LS3–MP3 | +2.4 | −5.5 | +2.2 | −2.5 | −0.4 | +0.4 | +1.6 | +3.6 |

### Reflection point near or beyond a plate edge

![Energy-time curves, reflection point near or beyond a plate edge](results/figures/RS2_edge_energy_time.png)

![Reflection, reflection point near or beyond a plate edge](results/figures/RS2_edge_reflection.png)

### Receivers behind the plate

![Energy-time curves, receivers behind the plate](results/figures/RS2_behind_energy_time.png)

![First arrival, receivers behind the plate](results/figures/RS2_behind_direct.png)

All values: [`RS2_results.csv`](results/RS2_results.csv).

## Files

| File | Content |
|---|---|
| `models/` | Grasshopper definitions used for these results: `RS2_Rigid.gh`, `RS2_Absorbing.gh` |
| `data/Genelec8020c_DIRS.json` | Loudspeaker directivity in `DIR-S` format (also stored in the `.gh` files) |
| `data/materials_octave.csv` | BRAS RS2 materials in octave bands |
| `results/RS2_results.csv` | Path types, delays and octave-band levels per plate and pair, measured and PachyTusk |
| `results/figures/` | Figures above |

Files derived from BRAS are licensed under CC BY-SA 4.0; see [`../DATA_LICENSE.md`](../DATA_LICENSE.md).
