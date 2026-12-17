# Validation

PachyTusk compared with measured impulse responses from BRAS, the Benchmark for Room Acoustical Simulation
([doi:10.14279/depositonce-6726.3](https://doi.org/10.14279/depositonce-6726.3)). Scenes are added one at a time.

| Scene | Content | Status |
|---|---|---|
| [RS1](BRAS_RS1) | Direct sound and one specular reflection from a rigid floor, an absorber and a diffuser | Results available |
| [RS2](BRAS_RS2) | Direct sound, reflection and diffraction at a finite plate: 1 m and 2 m, rigid and absorbing | Results available |
| RS5, RS6 | Diffraction around a barrier and a box | Not yet run |
| CR3 | Concert hall | Not yet run |

Each scene folder contains a results report (`README.md`) and the Grasshopper definitions used for it. Opening a
definition in Rhino 7 with the PachyTusk version named in the report and running it gives the simulated impulse
responses of the report. The measured impulse responses are in the BRAS download.

Files derived from BRAS are licensed under CC BY-SA 4.0; see [DATA_LICENSE.md](DATA_LICENSE.md).
