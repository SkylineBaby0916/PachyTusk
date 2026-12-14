# PachyTusk

PachyTusk is built on [Pachyderm Acoustic](https://github.com/PachydermAcoustic) by Arthur van der Harten.
It is a Grasshopper plug-in for Rhinoceros 7 that computes multichannel directional room impulse responses
with geometrical acoustics.

One simulation records, for every source and receiver pair, the direction each sound arrival comes from and the
direction it left the source in. Source and receiver directivity are applied afterwards, during synthesis, so one
simulation can be rendered with any source directivity, microphone pattern, and channel layout without tracing
rays again.

## Features

- Direct sound with barrier diffraction, image sources up to third order, and ray tracing with Lambert scattering.
- Eight octave bands, 63 Hz to 8 kHz.
- Arrival and departure directions stored on HEALPix grids, with the exact direction kept for early arrivals.
- Source directivity and receiver directivity drawn in an editor or read from JSON, with presets.
- Multichannel WAV output (48 kHz, 32-bit float), one channel per output direction.
- A noise report with standard errors of EDT, T30, C80, and G, from eight batches of rays.

The methods and their references are described in [METHODS.md](METHODS.md).

## Requirements

- Windows with Rhinoceros 7 and Grasshopper.
- To build from source: the .NET SDK (6.0 or later) with the .NET Framework 4.8 targeting pack.

## Installation

Download the zip from the GitHub release, unblock it (file Properties, Unblock), and copy `PachyTusk.GH.gha` and
`PachyTusk.Engine.dll` into the Grasshopper Libraries folder (Grasshopper: File, Special Folders, Components
Folder). Restart Rhino.

## Building from source

```powershell
powershell -ExecutionPolicy Bypass -File scripts\Make-Deploy.ps1
```

The script builds the plug-in in Release and copies the two files into `deploy\PachyTusk\`. If Rhino 7 is not
installed in `C:\Program Files\Rhino 7`, pass its folder:

```powershell
powershell -ExecutionPolicy Bypass -File scripts\Make-Deploy.ps1 -RhinoDir "D:\Program Files\Rhino 7"
```

## Components

| Nickname | Name | Group | Description |
|---|---|---|---|
| SET | Settings | Simulation | Simulation and environment settings. |
| BAND | Band table | Simulation | Octave band values (63 Hz to 8 kHz). |
| MAT | Material | Simulation | Material from absorption and scattering coefficients. |
| GEO | Geometry | Simulation | Room geometry with one material. |
| SRC | Source | Simulation | Source positions, numbered S01, S02, ... in order. |
| REC | Receiver | Simulation | Receiver positions, numbered R01, R02, ... in order. |
| SIM | Simulation | Simulation | Run the simulation and save one result (.tusk) per source and receiver pair. |
| READ | Read simulation result | Synthesis | Read a simulation result (.tusk). |
| DIR-S | Source directivity | Synthesis | Source directivity, drawn in the editor (double-click). |
| DIR-R | Receiver directivity | Synthesis | Receiver directivity and channels, drawn in the editor (double-click). |
| IR | Impulse response synthesis | Synthesis | Synthesize one WAV per simulation result. |

## Validation

Validation against the measured impulse responses of the BRAS database (Aspöck et al.,
[doi:10.14279/depositonce-6726.3](https://doi.org/10.14279/depositonce-6726.3)) is in progress. Results are
added scene by scene in [validation](validation).

## Limitations

- Planar surfaces only. Curved surfaces are refused by GEO and must be faceted by the user.
- Geometrical acoustics: results are least reliable at low frequencies, where wave effects dominate.
- Receivers are spheres of 1 m radius.

## License

PachyTusk is free software under the GNU General Public License, version 3 or later. See [LICENSE](LICENSE) and
[NOTICE.md](NOTICE.md) for the copyright of the code it derives from.
