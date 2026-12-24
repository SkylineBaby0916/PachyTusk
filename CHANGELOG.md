# Changelog

## Unreleased

- Ray tracing: the first (broadband) loop stops at the cut-off time like the other two. A closed room with every
  absorption and scattering coefficient 0 no longer runs forever. With a cut-off shorter than the early decay the
  random stream changes; results agree statistically with 1.0.0.
- Direct sound: an occluded receiver with no diffraction path gets no direct sound instead of stopping the
  simulation with an error.

## 1.0.0

First public release.

- Grasshopper plug-in for Rhinoceros 7 (Windows, .NET Framework 4.8).
- Simulation: direct sound with barrier diffraction, image sources up to third order, ray tracing with Lambert
  scattering, in eight octave bands from 63 Hz to 8 kHz.
- Directional results (`.tusk`): arrival and departure directions per source and receiver pair.
- Synthesis: multichannel WAV impulse responses with source and receiver directivity applied after the
  simulation; directivity editor with presets and JSON import and export.
- Noise report with jackknife standard errors of EDT, T30, C80, and G.
