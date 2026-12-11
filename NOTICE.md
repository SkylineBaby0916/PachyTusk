# Notice

PachyTusk computes directional impulse responses in Rhinoceros 7 / Grasshopper.
It is a derivative work of Pachyderm-Acoustic and Hare, and is distributed under the **GNU General Public License, version 3 or (at your option) any later version**. The full license text is in [`LICENSE`](LICENSE).

Copyright (C) 2026 SkylineBaby0916 (modifications and new code)

This program is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU General Public License for more details.

## Third-party components

| Component | Where | Copyright | License |
|---|---|---|---|
| Pachyderm-Acoustic (core acoustic algorithms and Rhino geometry conversion) | `src/Engine/Air/`, `src/Engine/DirectSound/`, `src/Engine/ImageSource/`, `src/Engine/RayTracing/` (except `SurfaceMaterial.cs`), `src/Engine/Source/`, `src/Engine/Receiver/ReceiverBank.cs`, `src/Engine/Receiver/ReceiverSphere.cs`, `src/Engine/Geometry/Scene.cs`, `src/Grasshopper/ModelBuilder.cs` | Copyright (c) 2008-2017, Arthur van der Harten; Copyright (c) 2008-2026, Open Research in Acoustical Science and Education, Inc. (a 501(c)3 nonprofit) | GPL v3 or later |
| Hare (accelerated multi-resolution ray-tracing geometry library) | `src/Engine/Geometry/` (except `Scene.cs`) | Copyright (c) 2008-2026, Open Research in Acoustical Science and Education, Inc. (a 501(c)3 nonprofit); Arthur van der Harten | GPL v3 or later |
| HEALPix `chealpix.c` (ang2pix / pix2ang ring scheme, ported to C#) | `src/Engine/Receiver/HealpixGrid.cs` | Copyright (C) 1997-2016 K. M. Gorski, E. Hivon, M. Reinecke, B. D. Wandelt, A. J. Banday, M. Bartelmann, R. Ansari, K. M. Ganga | GPL v2 or later (used here under GPL v3) |

All other files are new code by the PachyTusk author.

Rhinoceros, RhinoCommon, Eto, and Grasshopper (Robert McNeel & Associates) are required to run the plug-in and are treated as System Libraries in the sense of the GPL, as in the original Pachyderm-Acoustic license notice; they are not part of this distribution.

The engine (`PachyTusk.Engine.dll`) and Grasshopper plug-in (`PachyTusk.GH.gha`) have no third-party package dependencies beyond the .NET Framework and Rhino 7 system libraries.

All source files derived from Pachyderm-Acoustic, Hare, and HEALPix retain their original copyright and license headers and state that they were modified for PachyTusk in 2026.
