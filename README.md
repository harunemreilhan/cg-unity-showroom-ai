# APEX GT-V12 Luxury 3D Car Showroom (AI Showcase Edition)

**Course:** Computer Graphics · Winter Semester 2026/27 (International Balkan University)  
**Lecturer:** Asst. Amra Abazi  
**Project Type:** Interactive Application / Scene  

### Team Members
- **Harun Emre Ilhan** — `1008182`
- **Muhammet Cagri Ozatli** — `1006792`

> **Note:** This repository (`cg-unity-showroom-ai`) is our **100% AI-built showcase edition** demonstrating all mandatory `[M]` requirements plus 5 `[B]` bonus features, created alongside our manual team project (`cg-unity-ilhan-ozatli`) for transparent comparison and demonstration.

---

## Links
- **Live WebGL Version:** [https://harunemreilhan.github.io/cg-unity-showroom-ai/](https://harunemreilhan.github.io/cg-unity-showroom-ai/)
- **GitHub Release (`v1.0` — macOS Desktop Build):** [https://github.com/harunemreilhan/cg-unity-showroom-ai/releases/tag/v1.0](https://github.com/harunemreilhan/cg-unity-showroom-ai/releases/tag/v1.0)
- **Presentation Slides (`/docs`):** [docs/Presentation_Slides_AI_Showroom.pdf](docs/Presentation_Slides_AI_Showroom.pdf)

---

## Description
An interactive luxury 3D Car Showroom built with **Unity 6 (`6000.6.6f1`, URP 17, Linear Color Space)** and deployed to **WebGL** via GitHub Pages. Visitors explore an enclosed modern automotive gallery showcasing our custom Blender-modeled **APEX GT-V12 Supercar** on a hydraulic rotating turntable podium with butterfly doors, hierarchical steering/spinning 5-spoke wheels, digital spec kiosks, GPU-displaced waving showroom banners, a procedural De Casteljau Bézier neon ceiling arch, an animated procedural neon LED rear wall, a live Render Texture security camera monitor, a rigged patrolling showroom host with a 1D Animator Blend Tree (`Idle → Walk → Run`), a non-linear keyframe automatic sliding glass entrance door triggered by physics, and 4 custom URP HLSL shaders (including live Per-Pixel / Gouraud / Flat shading comparison, Hologram, and Dissolve).

---

## Screenshots & Animated Demo

![Animated Showroom Demo](docs/media/demo.gif)

| Hero Perspective View & Live Security Monitor | Hologram Scanline Shader (`[H]`) | Orthographic Technical Blueprint (`[P]`) |
| :---: | :---: | :---: |
| ![Showroom Hero](docs/media/01_showroom_hero.png) | ![Hologram Shader](docs/media/02_hologram_shader.png) | ![Orthographic Blueprint](docs/media/03_orthographic_blueprint.png) |

---

## Controls
- **`W / A / S / D` + `Arrow Keys`** (or **`Right-Click Drag`**) — Free Walk & look around (MacBook trackpad friendly)
- **`1` / `2` (`C`) / `3` (`P`)** — Switch between **Free Walk**, **De Casteljau Bézier Tour**, and **Orthographic Blueprint**
- **`[` / `]`** — Adjust camera FOV (Perspective) or Orthographic Size at runtime
- **`Left Click`** — `Physics.Raycast` interact (Car/Emblem toggles Hologram; Doors toggle Butterfly Doors; Kiosks/Podium cycle paint; Physics Ball launches)
- **`V` / `H` / `X`** — Cycle Metallic Paint Colors / Toggle **Hologram** Shader / Toggle **Dissolve** Shader
- **`O` / `L` / `F` / `R`** — Toggle **Butterfly Doors** / **Hydraulic Lift** / **Headlights** / **Turntable Rotation**
- **`Space`** — Launch dynamic `PhysicsBall` toward entrance door sensor
- **`F1`** — Toggle `[B]` **Graphics Debug Panel** (Live FPS + ms, Shadows ON/OFF, Post-Processing ON/OFF, **Per-Pixel / Gouraud / Flat** Shading, **Manual Dot/Cross** vs `Quaternion.LookRotation`)
- **`Esc`** — Pause Menu (Resume, Restart Scene, Quit)

---

## Complete Topic Mapping (`[M]` Mandatory + `[B]` Bonus)

| Topic | Req | Location (Scene / GameObject / Script / Shader) | Explanation |
| :--- | :--- | :--- | :--- |
| **3.1 Transformations** | `[M]` | `ShowroomAI.unity` (`Turntable → LiftPlatform → ApexSupercar → WheelHub_FL/FR → Wheel_FL/FR`) | Multi-level hierarchy separating local steering/spin & butterfly doors from world turntable rotation |
| **3.1 Transformations** | `[M]` | `Assets/Scripts/TurntableController.cs` (`FloatingEmblem`) | Frame-rate independent move, rotate, and scale every frame using `Time.deltaTime` |
| **3.1 Transformations** | `[M]` | `TurntableController.cs`, `ShowroomCameraController.cs` | `Quaternion.AngleAxis`, `Quaternion.Slerp`, `Quaternion.LookRotation` avoiding gimbal lock |
| **3.1 Transformations** | `[M]` | `ShowroomCameraController.cs` (`Main Camera`) | Runtime **Perspective ↔ Orthographic** toggle (`P`/`3`) + runtime FOV (`[`/`]`) |
| **3.1 Transformations** | `[M]` | `README.md` (Graphics Notes below) | Full Model → View → Projection (MVP) chain explanation |
| **3.1 Transformations** | `[B]` | `Assets/Shaders/FlagWindDisplacement.shader` (`ShowroomFlag_*`) | Custom GPU vertex-displacement wind shader rippling subdivided showroom banners |
| **3.1 Transformations** | `[B]` | `ShowroomCameraController.cs` (`ComputeManualLookAtQuaternion`) | Manual Look-At orientation computed from raw Vector Cross & Dot products (toggleable in `[F1]`) |
| **3.2 Modeling** | `[M]` | `Sources/Blender/ApexSupercar.blend`, `LuxuryShowroomPodium.blend`, `ShowroomHost.blend`, `ShowroomFlag.blend` | 4 custom UV-unwrapped Blender models (`.blend` + `.fbx`) with smooth normals & clean topology |
| **3.2 Modeling** | `[M]` | `Assets/Scripts/ProceduralBezierArch.cs` (`ProceduralCeilingArch`) | Code-generated curved tube via Unity `Mesh` API (`vertices`, `normals`, `uv`, `triangles`) |
| **3.2 Modeling** | `[M]` | `Assets/Scripts/BezierCurve.cs` (`CameraRail`, `ProceduralCeilingArch`) | Custom De Casteljau Bézier evaluation used for both camera rail and procedural arch |
| **3.3 Texture Mapping** | `[M]` | `ApexSupercar.blend`, `LuxuryShowroomPodium.blend`, `ShowroomFlag.blend` | Clean non-overlapping UVs on all visible custom Blender surfaces |
| **3.3 Texture Mapping** | `[M]` | `FloorPBRMat.mat` (`Tiles074`), `MetalPBRMat.mat` (`Metal032`) | Multi-map PBR materials (Albedo, NormalGL, Metallic/Smoothness) from ambientCG (CC0) |
| **3.3 Texture Mapping** | `[M]` | `ShowroomFloor` (8×8 tiling), `AnimatedLEDWall` (`ProceduralLEDWall.cs`) | Deliberate floor tiling + animated scrolling UV offset on rear digital LED wall |
| **3.3 Texture Mapping** | `[M]` | `Assets/Scripts/ProceduralLEDWall.cs` | 512×256 procedural neon sine-wave & grid `Texture2D` generated in C# |
| **3.3 Texture Mapping** | `[M]` | `ShowroomSkyMat.mat` (`studio_small_09_1k.hdr`) | 360° Panoramic HDRI skybox (Poly Haven CC0) with Trilinear filtering & mipmaps |
| **3.3 Texture Mapping** | `[B]` | `SecurityCamera` → `SecurityCamRT.renderTexture` → `SecurityMonitor_Screen` | Live Render Texture security camera feed displayed on wall-mounted showroom monitor |
| **3.4 Shading** | `[M]` | `CarPaintMaster.shader`, `HologramScanline.shader`, `DissolveTransition.shader`, `FlagWindDisplacement.shader` | 4 hand-written URP HLSL shaders (SRP Batcher compatible) |
| **3.4 Shading** | `[M]` | `Assets/Shaders/CarPaintMaster.shader` (`CarPaintMasterMat.mat`) | Custom lighting model: Ambient + Lambert diffuse (`N·L`) + Blinn-Phong specular (`N·H`) + Fresnel rim (`1 - N·V`) |
| **3.4 Shading** | `[M]` | `CarPaintMaster.shader`, `FloorPBRMat.mat`, `MetalPBRMat.mat` | Tangent-space TBN normal mapping on car paint, podium, and tiled floor |
| **3.4 Shading** | `[M]` | `GlassMat.mat`, `HologramMat.mat`, `NeonCyan.mat`, `KioskSpecUIMat.mat` | Transparent glass canopy/door, transparent hologram, emissive LED bars/headlights/kiosks |
| **3.4 Shading** | `[B]` | `CarPaintMaster.shader` (`_ShadingMode` via `[F1]` Debug Panel) | Live in-game toggle between **Per-Pixel Blinn-Phong**, **Gouraud (Per-Vertex)**, and **Flat (ddx/ddy)** shading |
| **3.5 Rendering** | `[M]` | `ShowroomLighting` (`Directional`, `HeroSpot_*`, `StudioPoint_*`) | 3 light types with bias-tuned soft real-time shadows (no acne or Peter Panning) |
| **3.5 Rendering** | `[M]` | `ShowroomReflectionProbe`, `ShowroomLightProbes` | Box-projected Reflection Probe + 18-probe Light Probe Group + static GI flags |
| **3.5 Rendering** | `[M]` | `Global Volume` (`ShowroomPostProcess.asset`), `Main Camera` (FXAA) | Linear Color Space, FXAA, ACES Tonemapping, Bloom, Vignette |
| **3.5 Rendering** | `[M]` | `Assets/Scripts/ShowroomRaycaster.cs` | `Physics.Raycast` left-click selection & interaction on car, doors, kiosks, physics ball |
| **3.5 Rendering** | `[M]` | `ShowroomAI.unity`, `docs/` WebGL build | Frustum/Occlusion culling, SRP Batcher, smooth ≥ 30–60 FPS in WebGL |
| **3.5 Rendering** | `[B]` | `Assets/Scripts/ShowroomUIManager.cs` (`[F1]` Debug Panel) | Live FPS + ms, Shadows ON/OFF, Post-Processing ON/OFF, Shading & LookAt toggles |
| **3.6 Animation & Sim** | `[M]` | `EntranceDoor_Open.anim`, `EntranceDoor.controller` | Non-linear Ease-In/Ease-Out keyframe sliding glass door animation |
| **3.6 Animation & Sim** | `[M]` | `ShowroomHost.fbx`, `ShowroomHost.controller`, `ShowroomHostPatrol.cs` | Rigged 7-bone character (`SkinnedMeshRenderer`) + 1D Blend Tree (`Idle → Walk → Run`) |
| **3.6 Animation & Sim** | `[M]` | `PhysicsBall` (`PhysicsDemoBall.cs`), `EntranceDoorSensor` (`EntranceDoorTrigger.cs`) | Dynamic `Rigidbody` + gravity + impulse (`Space`), `OnCollisionEnter`, and `OnTriggerEnter` |
| **3.6 Animation & Sim** | `[M]` | `ShowroomDustParticles` | Floating cyan spotlight dust particle system |
| **3.7 Interaction** | `[M]` | All scripts (`UnityEngine.InputSystem`) | Full keyboard & mouse controls via Unity Input System |
| **3.7 Interaction** | `[M]` | `Assets/Scripts/ShowroomUIManager.cs` | Start Screen with Controls guide, `Esc` Pause Menu (Resume, Restart, Quit), HUD bar |
| **3.7 Interaction** | `[M]` | `ShowroomAudio` (`ShowroomLounge.wav`, `ClickSFX`, `DoorSFX`, `HydraulicSFX`) | Looping ambient lounge music + interaction/door/hydraulic SFX |

---

## Graphics Notes
- **MVP Chain (`3.1`):** Vertices start in Object Space → **Model** matrix composes the transform hierarchy into World Space → **View** matrix ($M_{\text{camera}}^{-1}$) moves them into Camera Space → **Projection** matrix (Perspective frustum or Orthographic box) maps them into Clip Space (`GetVertexPositionInputs` in HLSL).
- **Quaternions vs. Gimbal Lock (`3.1`):** Sequential Euler rotations collapse 1 degree of freedom at ±90° (*gimbal lock*). `Quaternion.AngleAxis`, `Quaternion.Slerp`, and our manual dot/cross basis rotation matrix avoid gimbal lock and give constant angular velocity.
- **Texture Filtering & Mipmaps (`3.3`):** All textures and the HDRI skybox use **Trilinear filtering** with **mipmaps enabled** to prevent distant/grazing-angle aliasing while smoothly blending adjacent mip levels.

---

## How to Run
- **Unity Version:** Unity 6 (`6000.6.6f1`) · **Render Pipeline:** URP 17 · **Color Space:** Linear
- **Main Scene:** `Assets/Scenes/ShowroomAI.unity`
- **Automated Rebuild:** Menu `ShowroomAIBuilder` or Unity CLI batchmode.

---

## Credits & Licenses
- **Panoramic HDRI (`studio_small_09_1k.hdr`):** Poly Haven — CC0 1.0 ([polyhaven.com](https://polyhaven.com/a/studio_small_09))
- **PBR Floor Tiles (`Tiles074`) & Metal (`Metal032`):** ambientCG — CC0 1.0 ([ambientcg.com](https://ambientcg.com))
- **3D Models (`ApexSupercar`, `LuxuryShowroomPodium`, `ShowroomHost`, `ShowroomFlag`) & Audio (`.wav`):** Procedurally/programmatically created in Blender & Python for this project (CC0).

---

## AI-Tool Disclosure
This showcase repository (`cg-unity-showroom-ai`) was **built end-to-end with AI assistance (Antigravity / Gemini)** as an independent second AI-generated showcase version alongside our primary student-built team repository (`cg-unity-ilhan-ozatli`).
