# Changelog

## Unreleased

- Ray tracing: the first (broadband) loop stops at the cut-off time like the other two. A closed room with every
  absorption and scattering coefficient 0 no longer runs forever. With a cut-off shorter than the early decay the
  random stream changes; results agree statistically with 1.0.0.
- Direct sound: an occluded receiver with no diffraction path gets no direct sound instead of stopping the
  simulation with an error.
- Diffraction: a path must be able to bend around each of its edges through air, so no path runs under a
  partition or a body standing on the floor or along the joint of two floor polygons; a path that does not bend
  at an edge (the line just touches it) may pass on either side. Every segment of a multi-edge path is checked
  for occlusion; single-edge and multi-edge paths are both searched and the shortest is used. Changes the direct
  sound of occluded receivers whose 1.0.0 path used such an edge or stopped at a longer single-edge path.

## 1.0.0

First public release.

- Grasshopper plug-in for Rhinoceros 7 (Windows, .NET Framework 4.8).
- Simulation: direct sound with barrier diffraction, image sources up to third order, ray tracing with Lambert
  scattering, in eight octave bands from 63 Hz to 8 kHz.
- Directional results (`.tusk`): arrival and departure directions per source and receiver pair.
- Synthesis: multichannel WAV impulse responses with source and receiver directivity applied after the
  simulation; directivity editor with presets and JSON import and export.
- Noise report with jackknife standard errors of EDT, T30, C80, and G.
