# BRAS RS1: results

PachyTusk 1.0.0 compared with the measured impulse responses of BRAS scene RS1: the rigid floor, the absorber and
the diffuser.

## 1. BRAS scene description

From the BRAS documentation and scene data, version 3
([doi:10.14279/depositonce-6726.3](https://doi.org/10.14279/depositonce-6726.3)):

| | |
|---|---|
| Scene | RS1, simple reflection (infinite plate), p. 16 |
| Description | Simple reflection on three surfaces: the hard floor of a hemi-anechoic chamber, a RockFon absorber and an MDF diffuser. Three loudspeaker positions and angles (30°, 45°, 60°) and three microphone positions. |
| Diffuser | 33 MDF profiles, 120 mm wide and alternately 240 mm and 120 mm high, 3992 mm × 4140 mm (scene data, `Geometry/Additional descriptions/scene1_SceneDescription_MDF_Diffusor.png`) |
| Room | Hemi-anechoic chamber, RWTH Aachen, V = 296 m³, f_low = 100 Hz |
| Conditions | 20.3 °C, 41.5 % relative humidity |
| Source | Genelec 8020c |
| Receiver | Omnidirectional microphone |
| Level calibration | RIRs in Pa; 80 dB at 1 kHz, 2 m in front of the loudspeaker (p. 3) |
| Positioning | Differences of up to 2.3 cm (1.6 cm on average) between acoustic and geometric positions for RS1 and RS5–7 together (section 3.1) |
| Floor tiles | Estimated random-incidence absorption coefficients (Table 5) |
| Absorber and diffuser | Angle-dependent absorption coefficients for 30°, 45° and 60°, obtained from the RS1 impulse responses by windowing the reflection and dividing by the rigid floor (section 3.2.1). Valid from 300 Hz (absorber) and 500 Hz (diffuser) to 15 kHz; values outside this range were extrapolated or taken from similar materials (Table 5, section 3.2.1). The scattering coefficient of the diffuser is to be defined by the user (section 3.2.2). |

## 2. What the scene addresses

Each impulse response contains the direct sound and one specular reflection from the floor. The scene addresses
the arrival times, the level of the direct sound (source directivity, distance, air attenuation) and the level of
the reflection, which includes the absorption of the floor, at reflection angles of 30°, 45° and 60°. The
absorption coefficients of the absorber and the diffuser were derived by BRAS from these impulse responses.

## 3. Simulation

| | |
|---|---|
| Source | Genelec 8020c from the BRAS directivity data (front-pole, 1° resolution), converted to `DIR-S` ([`Genelec8020c_DIRS.json`](data/Genelec8020c_DIRS.json)): 12 × 12 divisions (7.5°); octave-band power is the bandwidth-weighted mean of the three third-octave bands; levels relative to the on-axis 1 kHz third-octave value; gain 66.02 dB (80 dB at 2 m, moved to 10 m); aimed at the reflection point |
| Receiver | Omnidirectional |
| Settings | 20.3 °C, 41.5 %, 16 turns, cut-off time 1 s, random seed 916 |
| Materials | BRAS third-octave values averaged to octave bands ([`materials_octave.csv`](data/materials_octave.csv)), entered with two decimals |

| Floor | Geometry | Pairs | File |
|---|---|---|---|
| Rigid | The floor, `Tiles`, at z = 0 | All nine, in one run | [`RS1_Rigid.gh`](models/RS1_Rigid.gh) |
| Absorbing | The floor, `Tiles`, and the absorber, `RockFon`, a box with its top at z = 0.02 m | LS1–MP1, LS2–MP2, LS3–MP3, one run each | [`RS1_Absorbing.gh`](models/RS1_Absorbing.gh) |
| Diffuse | The floor, `Tiles`, and the diffuser, `MDF`, a box with its top at z = 0.24 m (the height of the higher profiles) | LS1–MP1, LS2–MP2, LS3–MP3, one run each | [`RS1_Diffuse.gh`](models/RS1_Diffuse.gh) |

Positions (m) and loudspeaker orientation (yaw, pitch, roll in degrees):

| | x | y | z, Rigid | z, Absorbing | z, Diffuse | Orientation |
|---|---|---|---|---|---|---|
| LS1 | 2.902 | 2.985 | 1.500 | 1.520 | 1.740 | −90, −30, 0 |
| LS2 | 3.379 | 2.985 | 2.121 | 2.141 | 2.361 | −90, −45, 0 |
| LS3 | 4.000 | 2.985 | 2.598 | 2.618 | 2.838 | −90, −60, 0 |
| MP1 | 8.098 | 2.985 | 1.500 | 1.520 | 1.740 | |
| MP2 | 7.621 | 2.985 | 2.121 | 2.141 | 2.361 | |
| MP3 | 7.000 | 2.985 | 2.598 | 2.618 | 2.838 | |

Materials as entered:

| Material | | 63 | 125 | 250 | 500 | 1k | 2k | 4k | 8k |
|---|---|---|---|---|---|---|---|---|---|
| `Tiles` | Absorption | 0.01 | 0.01 | 0.01 | 0.02 | 0.02 | 0.03 | 0.03 | 0.03 |
| | Scattering | 0.05 | 0.05 | 0.05 | 0.06 | 0.09 | 0.12 | 0.17 | 0.24 |
| `RockFon`, LS1–MP1 (60°) | Absorption | 0.02 | 0.05 | 0.13 | 0.51 | 0.86 | 0.98 | 0.98 | 0.93 |
| `RockFon`, LS2–MP2 (45°) | Absorption | 0.02 | 0.01 | 0.18 | 0.51 | 0.76 | 0.93 | 0.92 | 0.86 |
| `RockFon`, LS3–MP3 (30°) | Absorption | 0.03 | 0.12 | 0.24 | 0.46 | 0.74 | 0.90 | 0.87 | 0.78 |
| `RockFon`, all runs | Scattering | 0.05 | 0.05 | 0.05 | 0.05 | 0.06 | 0.09 | 0.12 | 0.17 |
| `MDF`, LS1–MP1 (60°) | Absorption | 0.03 | 0.07 | 0.06 | 0.08 | 0.47 | 0.76 | 0.68 | 0.68 |
| `MDF`, LS2–MP2 (45°) | Absorption | 0.02 | 0.05 | 0.18 | 0.53 | 0.52 | 0.72 | 0.62 | 0.63 |
| `MDF`, LS3–MP3 (30°) | Absorption | 0.03 | 0.03 | 0.08 | 0.15 | 0.41 | 0.54 | 0.72 | 0.73 |
| `MDF`, all runs | Scattering | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 |

To run it, open a file in Rhino 7 with PachyTusk 1.0.0 and set the output folder (default `C:\PachyTusk\RS1_Rigid`,
`RS1_Absorbing` or `RS1_Diffuse`) in the output-path panel and in the result-path panels. Then set the `Run` toggle
of `SIM` to true, then those of the `IR` components.

- Rigid: one run gives nine WAVs, `S01_R01_6ch.wav` to `S03_R03_6ch.wav` (S = LS1–LS3, R = MP1–MP3).
- Absorbing and Diffuse: one run per pair. For each run, connect the source and receiver of the pair to `SIM`,
  the absorption coefficients of its angle to the material, and set the pitch of the loudspeaker. With one source
  and one receiver connected, PachyTusk names the result `S01_R01`; the results of LS2–MP2 and LS3–MP3 were
  renamed `S02_R02` and `S03_R03`.

The measured RIRs are `RS1_RIR_<floor>_LS*_MP*.wav` in the BRAS download.

## 4. Comparison

- Measured RIRs in Pa at 44.1 kHz; simulated WAVs (channel 1) in units of 20 µPa at 48 kHz.
- Geometric arrival times use the speed of sound of the simulation (344.07 m/s at 20.3 °C, 41.5 %).
- Time alignment of the measured RIRs (their input-to-output latency was removed by BRAS, section 3.4.1): the
  direct sound is located within ±1.2 ms of its geometric arrival time and the time axis is shifted to match it.
- Arrival times: maximum of the Hilbert envelope within ±0.6 ms of the geometric arrival time, after 8×
  band-limited upsampling.
- Direct sound and reflection: each cut from 1.0 ms before to 1.5 ms after its peak, with 0.3 ms raised-cosine
  tapers inside the cut. The end of the direct-sound cut and the start of the reflection cut are each limited to
  half the gap between the two peaks minus 0.05 ms from their own peak. In these data this shortens only the
  direct-sound cut of LS1–MP1 (to 1.12–1.15 ms after the peak).
- Whole response: 0 to 30 ms of each file, faded out with a raised cosine over the last 2 ms.
- Octave-band energy: spectrum of the cut signal with a 2¹⁷-point FFT, energy summed over
  f_c/√2 ≤ f < f_c·√2, in dB re (20 µPa)²·s. Energy-time curves: squared pressure, 0.2 ms moving average, in
  dB re (20 µPa)².
- Differences are PachyTusk minus measured.
- Figures show the three pairs simulated for every floor (rows: floor; columns: pair). The band axis is logarithmic in
  frequency; hatching covers the frequencies below f_low (100 Hz) and, for the reflection and the whole response,
  below the lower limit of the absorption data (300 Hz absorber, 500 Hz diffuser). The tables list every simulated pair.

## 5. Results

### Energy-time curves

![Energy-time curves](results/figures/RS1_energy_time.png)

### Delay between reflection and direct sound

| Floor | Pair | Measured (ms) | PachyTusk (ms) | Difference (ms) |
|---|---|---|---|---|
| Rigid | LS1–MP1 | 2.395 | 2.336 | −0.059 |
| Rigid | LS1–MP2 | 3.557 | 3.458 | −0.099 |
| Rigid | LS1–MP3 | 4.643 | 4.521 | −0.122 |
| Rigid | LS2–MP1 | 3.501 | 3.461 | −0.040 |
| Rigid | LS2–MP2 | 5.196 | 5.107 | −0.089 |
| Rigid | LS2–MP3 | 6.797 | 6.669 | −0.128 |
| Rigid | LS3–MP1 | 4.555 | 4.521 | −0.034 |
| Rigid | LS3–MP2 | 6.740 | 6.672 | −0.068 |
| Rigid | LS3–MP3 | 8.827 | 8.714 | −0.113 |
| Absorbing | LS1–MP1 | 2.375 | 2.331 | −0.045 |
| Absorbing | LS2–MP2 | 5.167 | 5.099 | −0.068 |
| Absorbing | LS3–MP3 | 8.767 | 8.711 | −0.056 |
| Diffuse | LS1–MP1 | 2.358 | 2.333 | −0.025 |
| Diffuse | LS2–MP2 | 5.187 | 5.104 | −0.083 |
| Diffuse | LS3–MP3 | 8.705 | 8.711 | +0.006 |

### Direct sound

![Direct sound](results/figures/RS1_direct.png)

Difference (dB):

| Floor | Pair | 63 | 125 | 250 | 500 | 1k | 2k | 4k | 8k |
|---|---|---|---|---|---|---|---|---|---|
| Rigid | LS1–MP1 | +6.3 | +5.2 | +3.7 | +2.0 | −0.8 | +0.2 | +1.3 | +0.3 |
| Rigid | LS1–MP2 | +5.0 | +2.9 | +1.8 | +0.5 | 0.0 | −0.1 | +1.4 | +0.3 |
| Rigid | LS1–MP3 | +6.5 | +3.6 | +2.1 | +0.5 | −0.1 | −0.1 | +1.2 | +0.5 |
| Rigid | LS2–MP1 | +4.7 | +2.7 | +1.6 | +0.4 | −0.1 | −0.7 | +0.9 | 0.0 |
| Rigid | LS2–MP2 | +5.8 | +3.2 | +1.9 | +0.4 | −0.2 | −0.6 | +0.9 | −0.1 |
| Rigid | LS2–MP3 | +5.9 | +3.3 | +2.0 | +0.5 | −0.3 | −0.5 | +0.8 | 0.0 |
| Rigid | LS3–MP1 | +4.0 | +2.4 | +1.6 | +0.4 | −0.2 | −0.5 | +1.1 | +0.2 |
| Rigid | LS3–MP2 | +5.6 | +3.2 | +1.9 | +0.4 | −0.3 | −0.4 | +0.7 | 0.0 |
| Rigid | LS3–MP3 | +7.8 | +4.3 | +2.5 | +0.5 | −0.4 | −0.2 | +0.5 | −0.2 |
| Absorbing | LS1–MP1 | +6.5 | +5.3 | +3.8 | +2.0 | −0.8 | −0.1 | +0.8 | +0.2 |
| Absorbing | LS2–MP2 | +6.0 | +3.4 | +2.0 | +0.6 | −0.1 | −0.4 | +1.1 | +0.1 |
| Absorbing | LS3–MP3 | +7.4 | +4.1 | +2.3 | +0.5 | −0.3 | −0.3 | +0.7 | −0.1 |
| Diffuse | LS1–MP1 | +5.9 | +5.0 | +3.7 | +2.2 | −0.7 | 0.0 | +0.8 | +0.2 |
| Diffuse | LS2–MP2 | +5.7 | +3.3 | +2.1 | +0.6 | 0.0 | −0.3 | +1.2 | +0.3 |
| Diffuse | LS3–MP3 | +7.3 | +4.1 | +2.3 | +0.5 | −0.3 | −0.4 | +0.6 | −0.3 |

### Reflection

![Reflection](results/figures/RS1_reflection.png)

Difference (dB):

| Floor | Pair | 63 | 125 | 250 | 500 | 1k | 2k | 4k | 8k |
|---|---|---|---|---|---|---|---|---|---|
| Rigid | LS1–MP1 | +8.9 | +6.9 | +3.2 | +1.2 | +0.5 | 0.0 | −1.3 | −0.4 |
| Rigid | LS1–MP2 | −6.0 | −4.1 | −2.4 | −0.6 | −0.3 | −1.5 | +0.4 | −1.6 |
| Rigid | LS1–MP3 | −6.0 | −3.7 | −2.0 | 0.0 | +0.1 | −0.9 | −1.4 | −1.0 |
| Rigid | LS2–MP1 | −6.5 | −3.6 | −1.7 | −0.5 | −0.8 | +0.4 | +0.4 | +0.8 |
| Rigid | LS2–MP2 | −4.2 | −3.2 | −2.4 | −1.6 | −0.7 | 0.0 | −0.9 | +0.9 |
| Rigid | LS2–MP3 | +6.2 | +2.4 | +0.6 | +0.3 | +1.1 | +0.4 | +0.1 | +1.5 |
| Rigid | LS3–MP1 | +0.4 | −0.8 | −1.3 | 0.0 | −0.8 | +0.2 | −0.9 | +0.6 |
| Rigid | LS3–MP2 | +8.4 | +3.4 | +0.2 | −1.0 | −3.0 | −1.4 | −0.3 | +0.8 |
| Rigid | LS3–MP3 | −0.2 | +0.7 | +1.5 | −0.2 | −2.5 | −0.4 | −0.2 | +0.9 |
| Absorbing | LS1–MP1 | +14.9 | +6.6 | −0.4 | +1.6 | +0.7 | +1.6 | +2.2 | −0.8 |
| Absorbing | LS2–MP2 | −4.8 | −4.3 | −2.9 | −0.4 | −0.4 | +0.2 | +0.4 | +1.3 |
| Absorbing | LS3–MP3 | +0.6 | +1.9 | +2.8 | +0.3 | −0.7 | +0.9 | +0.7 | −0.6 |
| Diffuse | LS1–MP1 | −1.9 | −3.0 | −0.7 | +5.3 | +0.4 | +0.9 | −0.3 | −0.1 |
| Diffuse | LS2–MP2 | −5.5 | −3.6 | +1.7 | +8.9 | −1.2 | +1.6 | −0.1 | +0.4 |
| Diffuse | LS3–MP3 | +17.0 | +23.2 | +20.4 | +15.0 | −0.8 | +1.7 | +0.9 | +0.9 |

### Whole response, 0–30 ms

![Whole response](results/figures/RS1_total.png)

Difference (dB):

| Floor | Pair | 63 | 125 | 250 | 500 | 1k | 2k | 4k | 8k |
|---|---|---|---|---|---|---|---|---|---|
| Rigid | LS1–MP1 | +2.5 | −0.1 | −0.4 | +0.1 | +0.4 | 0.0 | −0.3 | 0.0 |
| Rigid | LS1–MP2 | +1.0 | −1.5 | 0.0 | −0.4 | +0.2 | −0.9 | +0.9 | −0.4 |
| Rigid | LS1–MP3 | +4.3 | −0.8 | 0.0 | +0.2 | −0.1 | −0.4 | 0.0 | −0.1 |
| Rigid | LS2–MP1 | +1.7 | −1.2 | −0.1 | −0.8 | 0.0 | −0.1 | +0.6 | +0.6 |
| Rigid | LS2–MP2 | +5.8 | 0.0 | −0.5 | −0.6 | −0.3 | −0.2 | −0.2 | +0.6 |
| Rigid | LS2–MP3 | −0.8 | +0.2 | 0.0 | +0.1 | +0.5 | +0.1 | +0.6 | +1.0 |
| Rigid | LS3–MP1 | −0.4 | +1.8 | −0.6 | 0.0 | −0.3 | 0.0 | 0.0 | +0.6 |
| Rigid | LS3–MP2 | +2.0 | +0.1 | +0.1 | −0.3 | −1.1 | −0.7 | +0.1 | +0.8 |
| Rigid | LS3–MP3 | −2.6 | −0.9 | +0.4 | 0.0 | −0.8 | −0.3 | +0.2 | +0.6 |
| Absorbing | LS1–MP1 | +2.7 | −0.1 | −0.8 | +0.2 | +0.2 | −0.2 | +0.9 | +0.1 |
| Absorbing | LS2–MP2 | +6.5 | −0.9 | +0.1 | −0.4 | +0.1 | −0.2 | +1.1 | +0.6 |
| Absorbing | LS3–MP3 | −2.2 | −0.7 | +0.1 | +0.2 | 0.0 | 0.0 | +1.0 | −0.1 |
| Diffuse | LS1–MP1 | +4.5 | +0.8 | −2.7 | −1.2 | +0.5 | −0.5 | +0.2 | −0.1 |
| Diffuse | LS2–MP2 | +1.6 | −0.8 | −0.9 | −0.7 | −0.1 | −0.1 | +0.1 | +0.5 |
| Diffuse | LS3–MP3 | −0.3 | −0.6 | 0.0 | +0.2 | −0.7 | −0.7 | +0.6 | 0.0 |

All values: [`RS1_results.csv`](results/RS1_results.csv).

## Files

| File | Content |
|---|---|
| `models/` | Grasshopper definitions used for these results: `RS1_Rigid.gh`, `RS1_Absorbing.gh`, `RS1_Diffuse.gh` |
| `data/Genelec8020c_DIRS.json` | Loudspeaker directivity in `DIR-S` format (also stored in the `.gh` files) |
| `data/materials_octave.csv` | BRAS RS1 materials in octave bands |
| `results/RS1_results.csv` | Delays and octave-band levels per floor and pair, measured and PachyTusk |
| `results/figures/` | Figures above |

Files derived from BRAS are licensed under CC BY-SA 4.0; see [`../DATA_LICENSE.md`](../DATA_LICENSE.md).
