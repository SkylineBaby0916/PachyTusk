# Methods

This document describes the models and algorithms PachyTusk uses, with their references. Code blocks are named
by their ID in the source (for example `DRS-05`); the ID is in the comment line above each block.

PachyTusk is a hybrid geometrical-acoustics model in the line of Vorländer (1989) and Pachyderm Acoustic
(van der Harten, 2013): direct sound, image sources for low-order specular reflections, and ray tracing for
everything else. Results are computed in eight octave bands and stored per source and receiver pair, with
arrival and departure directions; directivity is applied afterwards, during synthesis.

## 1. Air

- **Band frequencies.** Exact base-10 octave mid-band frequencies fm = 1000 · G^(b − 4), G = 10^(3/10),
  b = 0..7 (63 Hz to 8 kHz; IEC 61260-1:2014). All frequency-dependent parts use these values (`RES-01`,
  `AIR-04`).
- **Sound speed.** Cramer (1993), eq. (15) with Table III, from temperature, static pressure (101.325 kPa),
  humidity, and 400 ppm CO2; the water vapour mole fraction follows Cramer's appendix, eqs. (A1)–(A3)
  (`AIR-03`). The formula holds from 0 to 30 °C, which is the accepted temperature range (`RES-25`).
- **Air absorption.** ISO 9613-1:1993 pure-tone attenuation evaluated at the exact mid-band frequencies
  (`AIR-06`, `AIR-08`). Relative humidity is accepted from 10 to 100 %.

## 2. Geometry

- Surfaces must be planar. GEO refuses a model with a face whose principal curvature exceeds 0.01 1/m at a
  sample point, and lists the curved faces in its geometry check.
- Breps are meshed into polygons. If meshing a face fails, that face alone is retried with a halved minimum
  edge length, up to 30 times (`GH-23`).
- Vertex coordinates are kept as modelled. Points closer than 0.001 m are treated as the same point only when
  shared edges are built; no vertex is moved (`GMT-45`).
- A model is limited to 100,000 polygons. Above that, the mesh edge lengths are multiplied by 1.5 and the model
  is meshed again; SIM warns when several merged GEO outputs exceed the limit.
- Rays are intersected with the polygons through a voxel grid (Amanatides & Woo, 1987); polygons are assigned
  to voxels with a triangle–box overlap test (Akenine-Möller, 2001).

## 3. Source and random numbers

- The source emits from an 80-triangle geodesic sphere. Primary ray k belongs to triangle k mod 80. Its
  direction is drawn uniformly on the spherical triangle (Arvo, 1995), and its energy is weighted by
  w_k = (Ω_k / 4π)(N / n_k), where Ω_k is the solid angle of the triangle, N the number of primary rays, and
  n_k the number of rays in that triangle (`EMI-04` to `EMI-06`). The emitted power is therefore uniform over
  the sphere for any ray count.
- The ray count is a number of turns times 80, with at least 16 turns.
- Every primary ray has its own random number generator, seeded with SplitMix64 (Steele et al., 2014) from a
  master seed and the ray index (`RAY-23`). The master seed is written into the result, so any simulation can
  be repeated exactly, independent of thread scheduling.

## 4. Direct sound and barrier diffraction

- The direct path is tested for occlusion with one ray from source to receiver (`DRS-04`).
- When it is occluded, the diffraction path runs over the edges of the obstructing surfaces as a taut string:
  the upper convex hull of the source, the candidate edge points, and the receiver (`DRS-05`). Arrival time,
  departure direction, and arrival direction follow this path.
- Paths over one edge and paths over several edges are both searched, and the shortest valid path is used.
  A path is valid when every segment is unobstructed and the path can bend around each of its edges through
  air: the arc of radius 1 mm around the edge, from the direction of the previous path point to that of the
  next one on the outside of the bend, must not cross a surface (`DRS-08`, `DRS-09`). A path that does not
  bend at an edge (the line through it just touches the edge) may pass on either side. An edge where a
  surface meets another one, such as the foot of a partition standing on the floor or the joint between two
  floor polygons, therefore carries no path; nor does a gap narrower than 1 mm beside an edge, the geometric
  tolerance used throughout the model. An edge point that fails this test is removed and the convex hull
  recomputed (`DRS-10`). With no valid path, the receiver gets no direct sound.
- The barrier attenuation is Kurze & Anderson (1971), eq. (19):
  ΔL = 5 dB + 20 lg(x / tanh x), x = √(2πN), N = 2δ / λ, with x / tanh x = 1 as x → 0.
  For one edge, δ is the path difference over that edge. For several edges, δ is taken from Maekawa's (1968)
  equivalent thin screen: the lines from the source through the first edge and from the receiver through the
  last edge meet at a point O, and δ = SO + OR − SR. Spherical spreading uses the length of the diffraction
  path.
- Occlusion tests ignore hits within 1 mm of the segment ends, so that a ray starting on an edge does not hit
  its own surface (`DRS-06`).

## 5. Image sources

- First-order image sources are found exhaustively (`IMG-03`, `IMG-04`).
- Second- and third-order reflection sequences are found by tracing rays and recording the surface sequences
  of rays that pass a receiver (`IMG-18`); each sequence is then checked exactly by mirroring the source and
  testing every leg for occlusion (`IMG-05`, `IMG-11` to `IMG-14`).
- Each image source carries spherical spreading, air absorption, and a factor (1 − α)(1 − s) per reflection,
  where α is the absorption coefficient and s the scattering coefficient (`IMG-20`).

## 6. Ray tracing

- Ray tracing follows Krokstad et al. (1968). Each primary ray is traced in three stages (`RAY-28`, `RAY-29`):
  1. a broadband ray carrying all eight bands, until its energy in the slowest-decaying band has dropped by
     20 dB;
  2. single-band rays, until each has dropped by 45 dB;
  3. a single-band tail without further splitting, until it has dropped by 90 dB or reaches the cutoff time
     (3 s by default).
- At each reflection the energy is multiplied by (1 − α) (`RAY-20`).
- **Scattering coefficient.** s is the fraction of the reflected energy that is scattered (Vorländer &
  Mommertz, 2000; ISO 17497-1:2004). In stage 1, each band splits at every reflection into a specular part
  with energy (1 − s) and a scattered part with energy s (`RAY-16`). In stage 2, each reflection is either
  specular, scattered, or split into both: with u uniform on [0, 1) and w = 0.8 s(1 − s), the ray reflects
  specularly if u > c2 = s + w(1 − s), splits if c0 < u ≤ c2 with c0 = s(1 − w), and scatters otherwise. The
  expected scattered fraction is c0 + (c2 − c0) s = s (`RAY-18`). In stage 3, each reflection is scattered with
  probability s (`RAY-17`).
- **Scattered directions** follow Lambert's cosine law (Lambert, 1760; Kuttruff, 2016): the probability density
  is cos θ / π over the hemisphere, sampled as θ = arccos √u.
- **No double counting.** Each ray counts its reflections. A ray that has never been scattered and has been
  reflected at most three times is not recorded at receivers, because the image sources already contain that
  path. Energy that has been scattered is always recorded (`RAY-30`, `RAY-31`).

## 7. Receivers and directional recording

- A receiver is a sphere of radius r = 1 m. A ray crossing it contributes E · L / V, where L is the chord
  length inside the sphere and V = 4/3 π r³ (Vorländer, 2008; Lehnert, 1993) (`RCV-03`, `RCV-04`, `RCV-17`).
- Every recorded arrival keeps its band energy, arrival time, arrival direction at the receiver, and departure
  direction at the source.
- Arrivals up to 80 ms after the geometric direct-sound time d / c are stored one by one with their exact
  directions (`RCV-07`).
- Later energy is accumulated in 5 ms time bins × arrival direction × departure direction × band. Arrival
  directions use a HEALPix grid with Nside = 4 (192 equal-area cells) and departure directions Nside = 1
  (12 cells) (Górski et al., 2005), RING scheme (`RCV-09` to `RCV-13`).

## 8. Noise report

- The primary rays are divided into eight batches of whole turns. The standard error of each quantity is the
  delete-one jackknife estimate over the batches (Efron & Stein, 1981; Efron & Tibshirani, 1993)
  (`RES-09`, `RES-10`).
- After the simulation, the report gives EDT, T30, C80, and G per band for the omnidirectional response
  (ISO 3382-1:2009), with decay curves from Schroeder's backward integration (Schroeder, 1965) (`RES-11`). A
  standard error above half the just-noticeable difference of ISO 3382-1 is flagged (`RES-12`).
- After synthesis, the same estimate is given for G and C80 per output channel and band (`RES-05`).

## 9. Synthesis

- **Output.** One WAV file per simulation result, 48 kHz, 32-bit float, one channel per output direction
  (`SYN-44`).
- **Source directivity** is applied as an energy gain by departure direction: the exact direction for direct
  sound, image sources, and early arrivals; for late energy, the mean linear gain over each departure cell,
  averaged over 256 equal-area sub-cells (`SYN-35`). Gains between grid points are interpolated bilinearly in
  dB (`SYN-38`).
- **Receiver directivity** is a polar pattern symmetric about the microphone axis, given per band from 0 to
  180° (`SYN-19` to `SYN-22`). Each output channel is a microphone pointing in its own direction.
- **Deterministic paths** (direct sound and image sources): the band energies define a magnitude response
  through an octave filter bank whose band edges are fm · G^(∓1/2), with raised-cosine crossovers
  (`SYN-16` to `SYN-18`). The response is made minimum-phase with the real cepstrum (Oppenheim & Schafer,
  2010) and placed at the arrival time (`SYN-24`, `SYN-25`).
- **Early ray arrivals** are placed as pulses with random sign, weighted by the source and microphone gains of
  their exact directions.
- **Late energy** is rendered as Gaussian noise following the 5 ms energy envelope of each arrival cell and
  band (Kuttruff, 1993; Vorländer, 2008). The noise of one arrival cell is shared by all channels, each
  weighted by its microphone gain toward that cell, so the channels are correlated as in a real microphone
  array (`SYN-34`).
- **Level.** G is referred to the free-field energy of the same source at 10 m, W / (4π · 100) per band
  (ISO 3382-1:2009) (`RES-16`).

## 10. Directivity presets

- **Microphones**: first-order patterns g(θ) = a + (1 − a) cos θ, with a = 1 (omnidirectional),
  0.7 (subcardioid), 0.5 (cardioid), (√3 − 1)/2 (supercardioid), 0.25 (hypercardioid), and 0 (figure-8)
  (Eargle, 2004) (`SYN-10`, `SYN-20`).
- **Mouth**: a point source on a rigid sphere of radius 9 cm, evaluated as a Legendre series with spherical
  Hankel function derivatives at the exact mid-band frequencies and normalized on axis (`SYN-11`, `SYN-12`).
- Directivity can also be drawn in the editor or read from JSON.

## References

- Akenine-Möller, T. (2001). Fast 3D triangle-box overlap testing. *Journal of Graphics Tools, 6*(1), 29–33.
  https://doi.org/10.1080/10867651.2001.10487535
- Amanatides, J., & Woo, A. (1987). A fast voxel traversal algorithm for ray tracing. In *Eurographics '87*
  (pp. 3–10). https://doi.org/10.2312/egtp.19871000
- Arvo, J. (1995). Stratified sampling of spherical triangles. In *Proceedings of SIGGRAPH '95*
  (pp. 437–438). ACM. https://doi.org/10.1145/218380.218500
- Cramer, O. (1993). The variation of the specific heat ratio and the speed of sound in air with temperature,
  pressure, humidity, and CO2 concentration. *The Journal of the Acoustical Society of America, 93*(5),
  2510–2516. https://doi.org/10.1121/1.405827
- Eargle, J. (2004). *The microphone book* (2nd ed.). Focal Press.
- Efron, B., & Stein, C. (1981). The jackknife estimate of variance. *The Annals of Statistics, 9*(3),
  586–596. https://doi.org/10.1214/aos/1176345462
- Efron, B., & Tibshirani, R. J. (1993). *An introduction to the bootstrap*. Chapman & Hall.
  https://doi.org/10.1007/978-1-4899-4541-9
- Górski, K. M., Hivon, E., Banday, A. J., Wandelt, B. D., Hansen, F. K., Reinecke, M., & Bartelmann, M.
  (2005). HEALPix: A framework for high-resolution discretization and fast analysis of data distributed on the
  sphere. *The Astrophysical Journal, 622*(2), 759–771. https://doi.org/10.1086/427976
- IEC 61260-1:2014. *Electroacoustics — Octave-band and fractional-octave-band filters — Part 1:
  Specifications.*
- ISO 3382-1:2009. *Acoustics — Measurement of room acoustic parameters — Part 1: Performance spaces.*
- ISO 9613-1:1993. *Acoustics — Attenuation of sound during propagation outdoors — Part 1: Calculation of the
  absorption of sound by the atmosphere.*
- ISO 17497-1:2004. *Acoustics — Sound-scattering properties of surfaces — Part 1: Measurement of the
  random-incidence scattering coefficient in a reverberation room.*
- Krokstad, A., Strøm, S., & Sørsdal, S. (1968). Calculating the acoustical room response by the use of a ray
  tracing technique. *Journal of Sound and Vibration, 8*(1), 118–125.
  https://doi.org/10.1016/0022-460X(68)90198-3
- Kurze, U. J., & Anderson, G. S. (1971). Sound attenuation by barriers. *Applied Acoustics, 4*(1), 35–53.
  https://doi.org/10.1016/0003-682X(71)90024-7
- Kuttruff, K. H. (1993). Auralization of impulse responses modeled on the basis of ray-tracing results.
  *Journal of the Audio Engineering Society, 41*(11), 876–880.
- Kuttruff, H. (2016). *Room acoustics* (6th ed.). CRC Press. https://doi.org/10.1201/9781315372150
- Lambert, J. H. (1760). *Photometria sive de mensura et gradibus luminis, colorum et umbrae*. Eberhard Klett.
- Lehnert, H. (1993). Systematic errors of the ray-tracing algorithm. *Applied Acoustics, 38*(2–4), 207–221.
  https://doi.org/10.1016/0003-682X(93)90052-8
- Maekawa, Z. (1968). Noise reduction by screens. *Applied Acoustics, 1*(3), 157–173.
  https://doi.org/10.1016/0003-682X(68)90020-0
- Oppenheim, A. V., & Schafer, R. W. (2010). *Discrete-time signal processing* (3rd ed.). Pearson.
- Schroeder, M. R. (1965). New method of measuring reverberation time. *The Journal of the Acoustical Society
  of America, 37*(3), 409–412. https://doi.org/10.1121/1.1909343
- Steele, G. L., Jr., Lea, D., & Flood, C. H. (2014). Fast splittable pseudorandom number generators. In
  *Proceedings of OOPSLA '14* (pp. 453–472). ACM. https://doi.org/10.1145/2660193.2660195
- van der Harten, A. (2013). Pachyderm Acoustical Simulation: Towards open-source sound analysis.
  *Architectural Design, 83*(2), 138–139. https://doi.org/10.1002/ad.1570
- Vorländer, M. (1989). Simulation of the transient and steady-state sound propagation in rooms using a new
  combined ray-tracing/image-source algorithm. *The Journal of the Acoustical Society of America, 86*(1),
  172–178. https://doi.org/10.1121/1.398336
- Vorländer, M. (2008). *Auralization: Fundamentals of acoustics, modelling, simulation, algorithms and
  acoustic virtual reality*. Springer. https://doi.org/10.1007/978-3-540-48830-9
- Vorländer, M., & Mommertz, E. (2000). Definition and measurement of random-incidence scattering
  coefficients. *Applied Acoustics, 60*(2), 187–199. https://doi.org/10.1016/S0003-682X(99)00056-0
