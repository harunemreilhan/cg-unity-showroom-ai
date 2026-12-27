using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ShowroomAI.Editor
{
    /// <summary>
    /// End-to-end automated Unity 6 URP builder for the AI-Built Luxury 3D Car Showroom.
    /// Constructs the entire scene, configures PBR textures (Trilinear + Mipmaps),
    /// Animator Blend Tree, non-linear keyframe sliding glass door, Render Texture security monitor,
    /// Reflection & Light Probes, Post-Processing, Particle Systems, captures real screenshots,
    /// and executes WebGL + macOS Release builds.
    /// </summary>
    public static class ShowroomAIBuilder
    {
        private const string ScenePath = "Assets/Scenes/ShowroomAI.unity";

        public static void BuildCompleteShowroomScene()
        {
            AssetDatabase.Refresh();
            Directory.CreateDirectory("Assets/Scenes");
            Directory.CreateDirectory("Assets/Materials");
            Directory.CreateDirectory("Assets/Animations");
            Directory.CreateDirectory("Assets/Profiles");
            Directory.CreateDirectory("Assets/RenderTextures");

            // 1. Configure Texture Import Settings (Trilinear + Mipmaps + NormalMap flag)
            ConfigureTextures();

            // 2. Create Materials
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            Material skyMat      = CreateSkyboxMaterial();
            Material floorMat    = CreateFloorPBRMaterial(urpLit);
            Material metalMat    = CreateMetalPBRMaterial(urpLit);
            Material wallMat     = CreateSolidLitMat("Assets/Materials/WallMat.mat", urpLit, new Color(0.18f, 0.21f, 0.27f), 0.14f, 0.36f);
            Material trimMat     = CreateSolidLitMat("Assets/Materials/TrimMat.mat", urpLit, new Color(0.12f, 0.15f, 0.20f), 0.72f, 0.78f);
            Material glassMat    = CreateGlassMaterial(urpLit);
            Material neonCyan    = CreateEmissiveMat("Assets/Materials/NeonCyan.mat", urpLit, new Color(0.15f, 0.88f, 1.0f), 2.8f);
            Material ceilingLed  = CreateEmissiveMat("Assets/Materials/CeilingWhiteLED.mat", urpLit, new Color(0.95f, 0.98f, 1.0f), 2.4f);
            Material ledWallMat  = CreateSolidLitMat("Assets/Materials/LEDWallMat.mat", urpLit, Color.white, 0.05f, 0.65f);
            Material kioskUiMat  = CreateKioskUIMaterial(urpLit);
            Material carPaintMat = CreateCustomMat("Assets/Materials/CarPaintMasterMat.mat", "ShowroomAI/CarPaintMaster");
            Material holoMat     = CreateCustomMat("Assets/Materials/HologramMat.mat", "ShowroomAI/HologramScanline");
            Material dissolveMat = CreateCustomMat("Assets/Materials/DissolveMat.mat", "ShowroomAI/DissolveTransition");
            Material flagMat     = CreateFlagMaterial();

            // Assign normal map to CarPaintMasterMat (subtle metal grain)
            Texture2D metalNorm = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/PBR/Metal032/Metal032_1K-PNG_NormalGL.png");
            if (carPaintMat != null && metalNorm != null)
            {
                carPaintMat.SetTexture("_BumpMap", metalNorm);
                carPaintMat.SetFloat("_BumpScale", 0.15f);
                EditorUtility.SetDirty(carPaintMat);
            }

            // 3. Create RenderTexture + Material for [B] Bonus Security Camera Monitor
            RenderTexture secRT = new RenderTexture(512, 288, 16, RenderTextureFormat.ARGB32) { name = "SecurityCamRT" };
            AssetDatabase.CreateAsset(secRT, "Assets/RenderTextures/SecurityCamRT.renderTexture");
            Material secMat = new Material(urpLit);
            secMat.SetColor("_BaseColor", Color.white);
            secMat.SetTexture("_BaseMap", secRT);
            secMat.EnableKeyword("_EMISSION");
            secMat.SetColor("_EmissionColor", Color.white * 1.1f);
            secMat.SetTexture("_EmissionMap", secRT);
            AssetDatabase.CreateAsset(secMat, "Assets/Materials/SecurityMonitorMat.mat");

            // 4. Create Animations (Host 1D Blend Tree + Non-Linear Sliding Entrance Door)
            AnimatorController hostCtrl = BuildHostBlendTree();
            AnimatorController doorCtrl = BuildSlidingDoorController();

            // 5. Create New Clean Scene
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.skybox = skyMat;
            RenderSettings.ambientMode = AmbientMode.Skybox;
            RenderSettings.ambientIntensity = 1.0f;

            // 6. Lighting: 3 Light Types (Directional + Point + Spot) with tuned Shadow Bias
            GameObject lightsRoot = new GameObject("ShowroomLighting");

            GameObject sunObj = new GameObject("Directional Light");
            sunObj.transform.SetParent(lightsRoot.transform);
            sunObj.transform.rotation = Quaternion.Euler(46f, -32f, 0f);
            Light sun = sunObj.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1.0f, 0.96f, 0.90f);
            sun.intensity = 1.15f;
            sun.shadows = LightShadows.Soft;
            sun.shadowBias = 0.04f;
            sun.shadowNormalBias = 0.35f;
            RenderSettings.sun = sun;

            void AddSpot(string n, Vector3 pos, Vector3 lookAt, float intensity, float angle, Color col, bool shadows)
            {
                GameObject o = new GameObject(n);
                o.transform.SetParent(lightsRoot.transform);
                o.transform.position = pos;
                o.transform.LookAt(lookAt);
                Light l = o.AddComponent<Light>();
                l.type = LightType.Spot;
                l.color = col;
                l.intensity = intensity;
                l.range = 16f;
                l.spotAngle = angle;
                l.innerSpotAngle = angle * 0.55f;
                l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
                l.shadowBias = 0.03f;
                l.shadowNormalBias = 0.3f;
            }
            AddSpot("HeroSpot_Front", new Vector3(-2.6f, 4.7f, -3.2f), new Vector3(0f, 0.7f, 0f), 42f, 52f, new Color(0.95f, 0.98f, 1.0f), true);
            AddSpot("HeroSpot_Rear",  new Vector3( 2.8f, 4.7f,  2.8f), new Vector3(0f, 0.7f, 0f), 36f, 54f, new Color(0.82f, 0.94f, 1.0f), true);
            AddSpot("KioskSpot_L",    new Vector3(-3.8f, 4.5f, -1.6f), new Vector3(-3.8f, 0.9f, -1.0f), 18f, 45f, Color.white, false);

            void AddPoint(string n, Vector3 pos, float intensity, Color col)
            {
                GameObject o = new GameObject(n);
                o.transform.SetParent(lightsRoot.transform);
                o.transform.position = pos;
                Light l = o.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = col;
                l.intensity = intensity;
                l.range = 18f;
                l.shadows = LightShadows.None;
            }
            AddPoint("StudioPoint_Left",  new Vector3(-4.8f, 4.2f, -2.5f), 12f, new Color(0.92f, 0.96f, 1.0f));
            AddPoint("StudioPoint_Right", new Vector3( 4.8f, 4.2f, -2.5f), 12f, new Color(1.0f, 0.95f, 0.90f));
            AddPoint("StudioPoint_Back",  new Vector3( 0.0f, 4.2f,  4.8f), 10f, new Color(0.85f, 0.94f, 1.0f));

            // Reflection Probe (Box Projection over hero car) + Light Probe Group
            GameObject rpObj = new GameObject("ShowroomReflectionProbe");
            rpObj.transform.SetParent(lightsRoot.transform);
            rpObj.transform.position = new Vector3(0f, 1.6f, 0f);
            ReflectionProbe rp = rpObj.AddComponent<ReflectionProbe>();
            rp.mode = ReflectionProbeMode.Realtime;
            rp.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            rp.boxProjection = true;
            rp.size = new Vector3(16f, 5.4f, 16f);
            rp.resolution = 256;

            GameObject lpObj = new GameObject("ShowroomLightProbes");
            lpObj.transform.SetParent(lightsRoot.transform);
            LightProbeGroup lpg = lpObj.AddComponent<LightProbeGroup>();
            List<Vector3> probes = new List<Vector3>();
            for (int ix = -1; ix <= 1; ix++)
                for (int iz = -1; iz <= 1; iz++)
                    for (int iy = 0; iy <= 1; iy++)
                        probes.Add(new Vector3(ix * 4.5f, 0.8f + iy * 2.4f, iz * 4.5f));
            lpg.probePositions = probes.ToArray();

            // 7. Post-Processing Global Volume (ACES Tonemapping + Bloom + Vignette)
            VolumeProfile ppProfile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(ppProfile, "Assets/Profiles/ShowroomPostProcess.asset");
            var tonemap = ppProfile.Add<Tonemapping>(true);
            tonemap.mode.Override(TonemappingMode.ACES);
            var bloom = ppProfile.Add<Bloom>(true);
            bloom.threshold.Override(0.95f);
            bloom.intensity.Override(0.55f);
            var vig = ppProfile.Add<Vignette>(true);
            vig.intensity.Override(0.22f);
            EditorUtility.SetDirty(ppProfile);

            GameObject volObj = new GameObject("Global Volume");
            Volume vol = volObj.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = ppProfile;

            // 8. Luxury Enclosed Architecture (16m x 16m x 5.2m) + Framed Right Entrance Doorway
            GameObject arch = new GameObject("ShowroomArchitecture");
            GameObject AddBox(string n, Vector3 pos, Vector3 scale, Material mat, Transform parent = null)
            {
                GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube);
                g.name = n;
                g.transform.SetParent(parent != null ? parent : arch.transform, false);
                g.transform.localPosition = pos;
                g.transform.localScale = scale;
                g.GetComponent<MeshRenderer>().sharedMaterial = mat;
                GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.ContributeGI | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
                return g;
            }

            // Tiled PBR Floor
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "ShowroomFloor";
            floor.transform.SetParent(arch.transform, false);
            floor.transform.position = Vector3.zero;
            floor.transform.localScale = new Vector3(1.65f, 1f, 1.65f);
            floor.GetComponent<MeshRenderer>().sharedMaterial = floorMat;
            GameObjectUtility.SetStaticEditorFlags(floor, StaticEditorFlags.ContributeGI | StaticEditorFlags.OccludeeStatic);

            // Walls + Panoramic Back Window + Framed Right Entrance Doorway
            AddBox("Wall_Left",         new Vector3(-8.0f, 2.6f,  0.0f), new Vector3(0.3f, 5.2f, 16.2f), wallMat);
            AddBox("Wall_Front",        new Vector3( 0.0f, 2.6f, -8.0f), new Vector3(16.2f, 5.2f, 0.3f), wallMat);
            AddBox("Wall_Back_Lower",   new Vector3( 0.0f, 0.65f, 8.0f), new Vector3(16.2f, 1.3f, 0.3f), wallMat);
            AddBox("Wall_Back_Upper",   new Vector3( 0.0f, 4.75f, 8.0f), new Vector3(16.2f, 0.9f, 0.3f), wallMat);
            AddBox("Wall_Back_PierL",   new Vector3(-6.4f, 2.6f,  8.0f), new Vector3(3.4f,  5.2f, 0.35f), wallMat);
            AddBox("Wall_Back_PierR",   new Vector3( 6.4f, 2.6f,  8.0f), new Vector3(3.4f,  5.2f, 0.35f), wallMat);
            AddBox("Wall_Right_Front",  new Vector3( 8.0f, 2.6f, -5.3f), new Vector3(0.3f,  5.2f, 5.6f),  wallMat);
            AddBox("Wall_Right_Back",   new Vector3( 8.0f, 2.6f,  4.1f), new Vector3(0.3f,  5.2f, 8.0f),  wallMat);
            AddBox("Wall_Right_Header", new Vector3( 8.0f, 4.0f, -1.2f), new Vector3(0.3f,  2.4f, 2.6f),  wallMat);
            AddBox("Ceiling_Main",      new Vector3( 0.0f, 5.2f,  0.0f), new Vector3(16.4f, 0.25f, 16.4f), wallMat);

            // Metallic Entrance Door Frame + Rail + Sensor Bar
            AddBox("DoorFrame_PostF",   new Vector3( 7.84f, 1.4f, -2.55f), new Vector3(0.28f, 2.85f, 0.14f), trimMat);
            AddBox("DoorFrame_PostB",   new Vector3( 7.84f, 1.4f,  0.15f), new Vector3(0.28f, 2.85f, 0.14f), trimMat);
            AddBox("DoorFrame_Rail",    new Vector3( 7.82f, 2.86f, -1.2f), new Vector3(0.32f, 0.16f, 3.4f),  trimMat);
            AddBox("DoorSensor_LED",    new Vector3( 7.66f, 2.86f, -1.2f), new Vector3(0.05f, 0.06f, 2.4f),  neonCyan);

            // Architectural Columns + Vertical Neon Strips
            foreach (float cx in new[] { -7.72f, 7.72f })
            {
                foreach (float cz in new[] { -4.6f, 4.6f })
                {
                    AddBox($"Column_{cx}_{cz}", new Vector3(cx, 2.6f, cz), new Vector3(0.36f, 5.2f, 0.46f), trimMat);
                    float ix = cx > 0 ? cx - 0.20f : cx + 0.20f;
                    AddBox($"ColumnLED_{cx}_{cz}", new Vector3(ix, 2.6f, cz), new Vector3(0.04f, 4.6f, 0.06f), neonCyan);
                }
            }

            // Overhead Studio LED Light Bars
            AddBox("CeilingLED_L", new Vector3(-3.4f, 5.05f, 0f), new Vector3(0.28f, 0.06f, 11.5f), ceilingLed);
            AddBox("CeilingLED_C", new Vector3( 0.0f, 5.05f, 0f), new Vector3(0.28f, 0.06f, 11.5f), ceilingLed);
            AddBox("CeilingLED_R", new Vector3( 3.4f, 5.05f, 0f), new Vector3(0.28f, 0.06f, 11.5f), ceilingLed);

            // Large Procedural + Animated UV Rear LED Wall Screen (3.3)
            AddBox("LEDWall_Frame", new Vector3(0f, 2.55f, 7.75f), new Vector3(6.6f, 2.3f, 0.14f), trimMat);
            GameObject ledScreen = GameObject.CreatePrimitive(PrimitiveType.Quad);
            ledScreen.name = "AnimatedLEDWall";
            ledScreen.transform.SetParent(arch.transform, false);
            ledScreen.transform.position = new Vector3(0f, 2.55f, 7.66f);
            ledScreen.transform.rotation = Quaternion.identity; // Faces -Z toward showroom camera!
            ledScreen.transform.localScale = new Vector3(6.2f, 2.0f, 1f);
            ledScreen.GetComponent<MeshRenderer>().sharedMaterial = ledWallMat;
            ledScreen.AddComponent<ProceduralLEDWall>();

            // Two Symmetric Digital Spec Kiosks (Left & Right of Podium)
            void AddKiosk(string kName, Vector3 pos, float rotY)
            {
                GameObject kRoot = new GameObject(kName);
                kRoot.transform.SetParent(arch.transform, false);
                kRoot.transform.position = pos;
                kRoot.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
                AddBox(kName + "_Base", new Vector3(0f, 0.04f, 0f), new Vector3(0.76f, 0.08f, 0.56f), trimMat, kRoot.transform);
                AddBox(kName + "_Post", new Vector3(0f, 0.54f, 0f), new Vector3(0.14f, 0.94f, 0.14f), trimMat, kRoot.transform);
                GameObject fr = AddBox(kName + "_Frame", new Vector3(0f, 1.06f, 0f), new Vector3(0.92f, 0.58f, 0.05f), trimMat, kRoot.transform);
                fr.transform.localRotation = Quaternion.Euler(35f, 0f, 0f);
                GameObject sc = GameObject.CreatePrimitive(PrimitiveType.Quad);
                sc.name = kName + "_Screen";
                sc.transform.SetParent(fr.transform, false);
                sc.transform.localPosition = new Vector3(0f, 0f, -0.58f);
                sc.transform.localScale = new Vector3(0.93f, 0.91f, 1f);
                sc.GetComponent<MeshRenderer>().sharedMaterial = kioskUiMat;
            }
            AddKiosk("LeftKiosk",  new Vector3(-3.8f, 0f, -1.2f),  24f);
            AddKiosk("RightKiosk", new Vector3( 3.8f, 0f, -1.2f), -24f);

            // [B] Bonus Render Texture Security Camera + Wall-Mounted Security Monitor (Left-Back)
            AddBox("SecurityDesk", new Vector3(-5.6f, 0.55f, 4.8f), new Vector3(2.2f, 1.1f, 0.7f), trimMat);
            AddBox("SecurityMonitor_Frame", new Vector3(-5.6f, 1.85f, 5.0f), new Vector3(2.1f, 1.25f, 0.1f), trimMat);
            GameObject secQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            secQuad.name = "SecurityMonitor_Screen";
            secQuad.transform.SetParent(arch.transform, false);
            secQuad.transform.position = new Vector3(-5.6f, 1.85f, 4.93f);
            secQuad.transform.rotation = Quaternion.identity; // Faces -Z toward showroom camera!
            secQuad.transform.localScale = new Vector3(1.94f, 1.10f, 1f);
            secQuad.GetComponent<MeshRenderer>().sharedMaterial = secMat;

            GameObject secCamObj = new GameObject("SecurityCamera");
            secCamObj.transform.SetParent(arch.transform, false);
            secCamObj.transform.position = new Vector3(6.8f, 4.3f, 6.2f);
            secCamObj.transform.LookAt(new Vector3(0f, 0.8f, 0f));
            Camera secCam = secCamObj.AddComponent<Camera>();
            secCam.targetTexture = secRT;
            secCam.fieldOfView = 55f;
            secCam.depth = -2;

            // [B] Bonus GPU Vertex-Displacement Showroom Banner Flags (Hanging vertically flanking the LED Wall)
            GameObject flagFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/ShowroomFlag.fbx");
            if (flagFbx != null)
            {
                foreach (float fx in new[] { -4.4f, 4.4f })
                {
                    AddBox($"FlagBar_{fx}", new Vector3(fx, 4.18f, 7.45f), new Vector3(1.18f, 0.07f, 0.07f), metalMat);
                    GameObject fl = (GameObject)PrefabUtility.InstantiatePrefab(flagFbx);
                    fl.name = $"ShowroomFlag_{fx}";
                    fl.transform.SetParent(arch.transform, false);
                    fl.transform.position = new Vector3(fx, 1.96f, 7.45f);
                    fl.transform.rotation = Quaternion.Euler(90f, 180f, 0f);
                    foreach (var r in fl.GetComponentsInChildren<Renderer>()) r.sharedMaterial = flagMat;
                }
            }

            // 9. Procedural Bezier Architectural Ceiling Neon Arch (3.2) + CameraRail (3.2)
            GameObject archObj = new GameObject("ProceduralCeilingArch");
            var archCurve = archObj.AddComponent<BezierCurve>();
            archCurve.controlPoints = new Vector3[]
            {
                new Vector3(-7.4f, 3.6f, -3.5f),
                new Vector3(-4.2f, 4.85f, 3.5f),
                new Vector3( 4.2f, 4.85f, 3.5f),
                new Vector3( 7.4f, 3.6f, -3.5f)
            };
            archObj.AddComponent<ProceduralBezierArch>().GenerateMesh();
            archObj.GetComponent<MeshRenderer>().sharedMaterial = neonCyan;

            GameObject railObj = new GameObject("CameraRail");
            var railCurve = railObj.AddComponent<BezierCurve>();
            railCurve.controlPoints = new Vector3[]
            {
                new Vector3(-5.8f, 2.2f, -5.2f),
                new Vector3(-6.0f, 2.8f,  4.8f),
                new Vector3( 6.0f, 2.8f,  4.8f),
                new Vector3( 5.8f, 2.2f, -5.2f)
            };

            // 10. Hero Turntable Hierarchy (3.1): Turntable -> LiftPlatform -> Podium + ApexSupercar
            GameObject turntableObj = new GameObject("Turntable");
            GameObject liftObj = new GameObject("LiftPlatform");
            liftObj.transform.SetParent(turntableObj.transform, false);

            GameObject podiumFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/LuxuryShowroomPodium.fbx");
            if (podiumFbx != null)
            {
                GameObject pod = (GameObject)PrefabUtility.InstantiatePrefab(podiumFbx);
                pod.name = "LuxuryPodium";
                pod.transform.SetParent(liftObj.transform, false);
                foreach (var r in pod.GetComponentsInChildren<Renderer>())
                {
                    if (r.name.Contains("Neon")) r.sharedMaterial = neonCyan;
                    else r.sharedMaterial = metalMat;
                }
                var pc = pod.AddComponent<BoxCollider>();
                pc.center = new Vector3(0f, 0.15f, 0f);
                pc.size = new Vector3(5.0f, 0.32f, 5.0f);
            }

            // Instantiate ApexSupercar inside LiftPlatform
            GameObject carFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/ApexSupercar.fbx");
            GameObject carObj = null;
            List<Renderer> paintRenderers = new List<Renderer>();
            List<Transform> frontHubs = new List<Transform>();
            List<Transform> allWheels = new List<Transform>();
            Transform doorL = null, doorR = null;
            Light[] headSpots = new Light[2];

            if (carFbx != null)
            {
                carObj = (GameObject)PrefabUtility.InstantiatePrefab(carFbx);
                carObj.name = "ApexSupercar";
                carObj.transform.SetParent(liftObj.transform, false);
                carObj.transform.localPosition = new Vector3(0f, 0.31f, 0f);
                carObj.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                carObj.transform.localScale = Vector3.one * 0.92f;

                var carCol = carObj.AddComponent<BoxCollider>();
                carCol.center = new Vector3(0f, 0.62f, 0f);
                carCol.size = new Vector3(2.0f, 1.15f, 4.4f);

                foreach (Transform t in carObj.GetComponentsInChildren<Transform>())
                {
                    if (t.name == "WheelHub_FL" || t.name == "WheelHub_FR") frontHubs.Add(t);
                    if (t.name.StartsWith("Wheel_")) allWheels.Add(t);
                    if (t.name == "DoorPivot_L") doorL = t;
                    if (t.name == "DoorPivot_R") doorR = t;
                    if (t.name == "Door_L" || t.name == "Door_R") t.gameObject.AddComponent<BoxCollider>();
                }

                foreach (Renderer r in carObj.GetComponentsInChildren<Renderer>())
                {
                    if (r.name.Contains("SupercarBody") || r.name.StartsWith("Door_"))
                    {
                        r.sharedMaterial = carPaintMat;
                        paintRenderers.Add(r);
                    }
                    else if (r.name.Contains("SupercarGlass"))
                    {
                        r.sharedMaterial = glassMat;
                    }
                }

                // Real-time Headlight Spot Lights attached to car nose
                for (int i = 0; i < 2; i++)
                {
                    GameObject hl = new GameObject(i == 0 ? "HeadlightBeam_L" : "HeadlightBeam_R");
                    hl.transform.SetParent(carObj.transform, false);
                    hl.transform.localPosition = new Vector3(i == 0 ? 0.62f : -0.62f, 0.50f, 2.08f);
                    hl.transform.localRotation = Quaternion.Euler(8f, 0f, 0f);
                    Light l = hl.AddComponent<Light>();
                    l.type = LightType.Spot;
                    l.color = new Color(0.95f, 0.98f, 1.0f);
                    l.intensity = 18f;
                    l.range = 10f;
                    l.spotAngle = 42f;
                    headSpots[i] = l;
                }
            }

            // Floating Shader Sample Emblem Sphere (Move + Rotate + Scale with Time.deltaTime)
            AddBox("EmblemPedestal", new Vector3(-3.8f, 0.42f, 1.4f), new Vector3(0.42f, 0.84f, 0.42f), trimMat);
            GameObject emblem = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            emblem.name = "FloatingEmblem";
            emblem.transform.position = new Vector3(-3.8f, 1.35f, 1.4f);
            emblem.transform.localScale = Vector3.one * 0.55f;
            emblem.GetComponent<MeshRenderer>().sharedMaterial = carPaintMat;
            paintRenderers.Add(emblem.GetComponent<Renderer>());

            // 11. Automatic Keyframe-Animated Sliding Glass Entrance Door + Trigger + PhysicsBall (3.6)
            GameObject doorRig = new GameObject("AnimatedEntranceDoor");
            doorRig.transform.position = new Vector3(7.82f, 0f, -1.2f);
            Animator doorAnim = doorRig.AddComponent<Animator>();
            doorAnim.runtimeAnimatorController = doorCtrl;

            GameObject doorPanel = GameObject.CreatePrimitive(PrimitiveType.Cube);
            doorPanel.name = "GlassDoorPanel";
            doorPanel.transform.SetParent(doorRig.transform, false);
            doorPanel.transform.localPosition = new Vector3(0f, 1.4f, 0f);
            doorPanel.transform.localScale = new Vector3(0.08f, 2.75f, 2.55f);
            doorPanel.GetComponent<MeshRenderer>().sharedMaterial = glassMat;

            GameObject doorTrigObj = new GameObject("EntranceDoorSensor");
            doorTrigObj.transform.SetParent(doorRig.transform, false);
            doorTrigObj.transform.localPosition = new Vector3(-1.1f, 1.2f, 0f);
            BoxCollider trigBox = doorTrigObj.AddComponent<BoxCollider>();
            trigBox.size = new Vector3(2.4f, 2.4f, 3.0f);
            trigBox.isTrigger = true;
            EntranceDoorTrigger doorTrigger = doorTrigObj.AddComponent<EntranceDoorTrigger>();

            GameObject ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ball.name = "PhysicsBall";
            ball.transform.position = new Vector3(5.2f, 0.55f, -1.2f);
            ball.transform.localScale = Vector3.one * 0.52f;
            ball.GetComponent<MeshRenderer>().sharedMaterial = metalMat;
            Rigidbody ballRb = ball.AddComponent<Rigidbody>();
            ballRb.mass = 1.5f;
            PhysicsDemoBall ballScript = ball.AddComponent<PhysicsDemoBall>();

            // 12. Rigged ShowroomHost + Animator 1D Blend Tree + Patrol (3.6)
            GameObject hostFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/ShowroomHost.fbx");
            if (hostFbx != null)
            {
                GameObject host = (GameObject)PrefabUtility.InstantiatePrefab(hostFbx);
                host.name = "ShowroomHost";
                host.transform.position = new Vector3(-5.0f, 0f, -3.5f);
                Animator hAnim = host.GetComponentInChildren<Animator>();
                if (hAnim == null) hAnim = host.AddComponent<Animator>();
                hAnim.runtimeAnimatorController = hostCtrl;
                hAnim.applyRootMotion = false;
                var patrol = host.AddComponent<ShowroomHostPatrol>();
                var hRb = host.AddComponent<Rigidbody>(); hRb.isKinematic = true;
                var hCap = host.AddComponent<CapsuleCollider>(); hCap.center = new Vector3(0, 0.9f, 0); hCap.height = 1.8f; hCap.radius = 0.3f;
                SerializedObject pSO = new SerializedObject(patrol);
                pSO.FindProperty("animator").objectReferenceValue = hAnim;
                pSO.ApplyModifiedPropertiesWithoutUndo();
            }

            // 13. Particle System (Floating Luxury Spotlight Dust Motes — 3.6)
            GameObject psObj = new GameObject("ShowroomDustParticles");
            psObj.transform.position = new Vector3(0f, 0.4f, 0f);
            ParticleSystem ps = psObj.AddComponent<ParticleSystem>();
            var mainPs = ps.main;
            mainPs.startLifetime = 6f;
            mainPs.startSpeed = 0.18f;
            mainPs.startSize = 0.055f;
            mainPs.startColor = new Color(0.55f, 0.92f, 1.0f, 0.75f);
            mainPs.maxParticles = 140;
            var em = ps.emission; em.rateOverTime = 22f;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(9f, 3.8f, 9f);
            var psRend = psObj.GetComponent<ParticleSystemRenderer>();
            psRend.sharedMaterial = neonCyan;

            // 14. Audio (3.7)
            GameObject audioObj = new GameObject("ShowroomAudio");
            AudioSource bgm = audioObj.AddComponent<AudioSource>();
            bgm.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/ShowroomLounge.wav");
            bgm.loop = true; bgm.playOnAwake = true; bgm.volume = 0.25f;
            AudioSource sfx = audioObj.AddComponent<AudioSource>();
            sfx.loop = false; sfx.playOnAwake = false; sfx.volume = 0.7f;

            AudioClip clickClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/ClickSFX.wav");
            AudioClip doorClip  = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/DoorSFX.wav");
            AudioClip hydClip   = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/HydraulicSFX.wav");

            // Wire door & ball audio
            SerializedObject dtSO = new SerializedObject(doorTrigger);
            dtSO.FindProperty("doorAnimator").objectReferenceValue = doorAnim;
            dtSO.FindProperty("sfxSource").objectReferenceValue = sfx;
            dtSO.FindProperty("doorClip").objectReferenceValue = doorClip;
            dtSO.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject bSO = new SerializedObject(ballScript);
            bSO.FindProperty("sfxSource").objectReferenceValue = sfx;
            bSO.FindProperty("hitClip").objectReferenceValue = clickClip;
            bSO.ApplyModifiedPropertiesWithoutUndo();

            // Wire TurntableController
            var turnCtrl = turntableObj.AddComponent<TurntableController>();
            SerializedObject tSO = new SerializedObject(turnCtrl);
            tSO.FindProperty("liftPlatform").objectReferenceValue = liftObj.transform;
            tSO.FindProperty("doorPivotLeft").objectReferenceValue = doorL;
            tSO.FindProperty("doorPivotRight").objectReferenceValue = doorR;
            tSO.FindProperty("floatingEmblem").objectReferenceValue = emblem.transform;
            tSO.FindProperty("sfxSource").objectReferenceValue = sfx;
            tSO.FindProperty("hydraulicClip").objectReferenceValue = hydClip;
            SetTransformArray(tSO.FindProperty("frontWheelHubs"), frontHubs);
            SetTransformArray(tSO.FindProperty("allWheels"), allWheels);
            var hlProp = tSO.FindProperty("headlightSpots");
            hlProp.arraySize = headSpots.Length;
            for (int i = 0; i < headSpots.Length; i++) hlProp.GetArrayElementAtIndex(i).objectReferenceValue = headSpots[i];
            tSO.ApplyModifiedPropertiesWithoutUndo();

            // 15. Main Camera (FXAA + Post-Processing + ShowroomCameraController)
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            camObj.transform.position = new Vector3(0f, 2.25f, -6.4f);
            camObj.transform.LookAt(new Vector3(0f, 0.85f, 0f));
            Camera mainCam = camObj.AddComponent<Camera>();
            mainCam.fieldOfView = 55f;
            mainCam.nearClipPlane = 0.2f;
            mainCam.farClipPlane = 120f;
            camObj.AddComponent<AudioListener>();
            var urpCam = camObj.AddComponent<UniversalAdditionalCameraData>();
            urpCam.renderPostProcessing = true;
            urpCam.antialiasing = AntialiasingMode.FastApproximateAntialiasing;

            var camCtrl = camObj.AddComponent<ShowroomCameraController>();
            SerializedObject cSO = new SerializedObject(camCtrl);
            cSO.FindProperty("focusTarget").objectReferenceValue = liftObj.transform;
            cSO.FindProperty("cameraRail").objectReferenceValue = railCurve;
            cSO.ApplyModifiedPropertiesWithoutUndo();

            // 16. Managers (ShowroomRaycaster + ShowroomUIManager)
            GameObject mgrObj = new GameObject("ShowroomManagers");
            var raycaster = mgrObj.AddComponent<ShowroomRaycaster>();
            var uiMgr = mgrObj.AddComponent<ShowroomUIManager>();

            SerializedObject rSO = new SerializedObject(raycaster);
            rSO.FindProperty("carPaintMat").objectReferenceValue = carPaintMat;
            rSO.FindProperty("hologramMat").objectReferenceValue = holoMat;
            rSO.FindProperty("dissolveMat").objectReferenceValue = dissolveMat;
            rSO.FindProperty("turntable").objectReferenceValue = turnCtrl;
            rSO.FindProperty("sfxSource").objectReferenceValue = sfx;
            rSO.FindProperty("clickClip").objectReferenceValue = clickClip;
            var prProp = rSO.FindProperty("paintableRenderers");
            prProp.arraySize = paintRenderers.Count;
            for (int i = 0; i < paintRenderers.Count; i++) prProp.GetArrayElementAtIndex(i).objectReferenceValue = paintRenderers[i];
            rSO.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject uSO = new SerializedObject(uiMgr);
            uSO.FindProperty("cameraController").objectReferenceValue = camCtrl;
            uSO.FindProperty("raycaster").objectReferenceValue = raycaster;
            uSO.FindProperty("turntable").objectReferenceValue = turnCtrl;
            uSO.FindProperty("mainDirectionalLight").objectReferenceValue = sun;
            uSO.FindProperty("postProcessVolume").objectReferenceValue = vol;
            uSO.ApplyModifiedPropertiesWithoutUndo();

            // 17. Save Scene & Register in Build Settings
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();

            // 18. Render Security Camera once & Capture 3 High-Res Showcase Screenshots into docs/media/!
            secCam.Render();
            CaptureShowcaseScreenshots(mainCam, carPaintMat, holoMat, paintRenderers);

            Debug.Log("ShowroomAIBuilder: Complete luxury showroom scene & screenshots built successfully!");
        }

        private static void CaptureShowcaseScreenshots(Camera cam, Material paintMat, Material holoMat, List<Renderer> targets)
        {
            Directory.CreateDirectory("docs/media");
            int w = 1280, h = 720;
            RenderTexture rt = new RenderTexture(w, h, 24);
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            cam.targetTexture = rt;

            void Snap(string file)
            {
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                tex.Apply();
                File.WriteAllBytes(file, tex.EncodeToPNG());
            }

            // Shot 1: Hero Perspective Showroom View (angled 3/4 view showing car, kiosks, flags, LED wall, security monitor & door)
            cam.orthographic = false;
            cam.transform.position = new Vector3(-2.6f, 2.2f, -5.8f);
            cam.transform.LookAt(new Vector3(0.4f, 0.95f, 0.5f));
            Snap("docs/media/01_showroom_hero.png");

            // Shot 2: Hologram Shader Mode
            foreach (var r in targets) if (r != null) r.sharedMaterial = holoMat;
            cam.transform.position = new Vector3(-3.6f, 2.1f, -4.6f);
            cam.transform.LookAt(new Vector3(0.2f, 0.85f, 0f));
            Snap("docs/media/02_hologram_shader.png");

            // Shot 3: Orthographic Technical Blueprint View (Rosso Corsa Red)
            paintMat.SetColor("_BaseColor", new Color(0.85f, 0.10f, 0.12f, 1f));
            foreach (var r in targets) if (r != null) r.sharedMaterial = paintMat;
            cam.orthographic = true;
            cam.orthographicSize = 3.2f;
            cam.transform.position = new Vector3(0f, 2.0f, -5.6f);
            cam.transform.LookAt(new Vector3(0f, 1.0f, 0f));
            Snap("docs/media/03_orthographic_blueprint.png");

            // Restore defaults (Monaco Sapphire, Perspective)
            paintMat.SetColor("_BaseColor", new Color(0.12f, 0.36f, 0.88f, 1f));
            cam.orthographic = false;
            cam.transform.position = new Vector3(0f, 2.25f, -6.2f);
            cam.transform.LookAt(new Vector3(0f, 0.85f, 0f));
            cam.targetTexture = null;
            RenderTexture.active = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
        }

        private static void ConfigureTextures()
        {
            string[] allGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Textures" });
            foreach (string g in allGuids)
            {
                string p = AssetDatabase.GUIDToAssetPath(g);
                if (AssetImporter.GetAtPath(p) is TextureImporter ti)
                {
                    ti.mipmapEnabled = true;
                    ti.filterMode = FilterMode.Trilinear;
                    if (p.Contains("NormalGL")) ti.textureType = TextureImporterType.NormalMap;
                    if (p.Contains("Skybox")) { ti.textureShape = TextureImporterShape.Texture2D; ti.npotScale = TextureImporterNPOTScale.None; }
                    ti.SaveAndReimport();
                }
            }
        }

        private static Material CreateSkyboxMaterial()
        {
            Material m = new Material(Shader.Find("Skybox/Panoramic"));
            Texture hdr = AssetDatabase.LoadAssetAtPath<Texture>("Assets/Textures/Skybox/studio_small_09_1k.hdr");
            m.SetTexture("_MainTex", hdr);
            m.SetFloat("_Exposure", 0.95f);
            AssetDatabase.CreateAsset(m, "Assets/Materials/ShowroomSkyMat.mat");
            return m;
        }

        private static Material CreateFloorPBRMaterial(Shader s)
        {
            Material m = new Material(s);
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/PBR/Tiles074/Tiles074_1K-PNG_Color.png"));
            m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/PBR/Tiles074/Tiles074_1K-PNG_NormalGL.png"));
            m.SetTextureScale("_BaseMap", new Vector2(8f, 8f));
            m.SetTextureScale("_BumpMap", new Vector2(8f, 8f));
            m.SetFloat("_Metallic", 0.12f);
            m.SetFloat("_Smoothness", 0.78f);
            AssetDatabase.CreateAsset(m, "Assets/Materials/FloorPBRMat.mat");
            return m;
        }

        private static Material CreateMetalPBRMaterial(Shader s)
        {
            Material m = new Material(s);
            m.SetColor("_BaseColor", new Color(0.55f, 0.58f, 0.64f));
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/PBR/Metal032/Metal032_1K-PNG_Color.png"));
            m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/PBR/Metal032/Metal032_1K-PNG_NormalGL.png"));
            m.SetFloat("_Metallic", 0.85f);
            m.SetFloat("_Smoothness", 0.72f);
            AssetDatabase.CreateAsset(m, "Assets/Materials/MetalPBRMat.mat");
            return m;
        }

        private static Material CreateSolidLitMat(string path, Shader s, Color col, float met, float smooth)
        {
            Material m = new Material(s);
            m.SetColor("_BaseColor", col);
            m.SetFloat("_Metallic", met);
            m.SetFloat("_Smoothness", smooth);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        private static Material CreateEmissiveMat(string path, Shader s, Color col, float intensity)
        {
            Material m = new Material(s);
            m.SetColor("_BaseColor", col);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", col * intensity);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        private static Material CreateGlassMaterial(Shader s)
        {
            Material m = new Material(s);
            m.SetFloat("_Surface", 1f); // Transparent
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.renderQueue = (int)RenderQueue.Transparent;
            m.SetColor("_BaseColor", new Color(0.72f, 0.88f, 0.96f, 0.28f));
            m.SetFloat("_Smoothness", 0.95f);
            AssetDatabase.CreateAsset(m, "Assets/Materials/GlassMat.mat");
            return m;
        }

        private static Material CreateKioskUIMaterial(Shader s)
        {
            Material m = new Material(s);
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/KioskSpecUI.png");
            m.SetColor("_BaseColor", Color.white);
            m.SetTexture("_BaseMap", tex);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", Color.white * 1.15f);
            m.SetTexture("_EmissionMap", tex);
            AssetDatabase.CreateAsset(m, "Assets/Materials/KioskSpecUIMat.mat");
            return m;
        }

        private static Material CreateCustomMat(string path, string shaderName)
        {
            Material m = new Material(Shader.Find(shaderName));
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        private static Material CreateFlagMaterial()
        {
            Material m = new Material(Shader.Find("ShowroomAI/FlagWindDisplacement"));
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/FlagBanner.png"));
            AssetDatabase.CreateAsset(m, "Assets/Materials/FlagWindMat.mat");
            return m;
        }

        private static AnimatorController BuildHostBlendTree()
        {
            string fbxPath = "Assets/Models/ShowroomHost.fbx";
            if (AssetImporter.GetAtPath(fbxPath) is ModelImporter mi)
            {
                var clips = mi.defaultClipAnimations;
                for (int i = 0; i < clips.Length; i++) clips[i].loopTime = true;
                mi.clipAnimations = clips;
                mi.SaveAndReimport();
            }

            string ctrlPath = "Assets/Animations/ShowroomHost.controller";
            AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
            ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
            AnimatorState st = ctrl.CreateBlendTreeInController("LocomotionBlendTree", out BlendTree bt, 0);
            bt.blendParameter = "Speed";
            bt.blendType = BlendTreeType.Simple1D;
            ctrl.layers[0].stateMachine.defaultState = st;

            Object[] sub = AssetDatabase.LoadAllAssetsAtPath(fbxPath);
            var idle = sub.OfType<AnimationClip>().FirstOrDefault(c => c.name.ToLower().Contains("idle"));
            var walk = sub.OfType<AnimationClip>().FirstOrDefault(c => c.name.ToLower().Contains("walk"));
            var run  = sub.OfType<AnimationClip>().FirstOrDefault(c => c.name.ToLower().Contains("run"));
            if (idle) bt.AddChild(idle, 0.0f);
            if (walk) bt.AddChild(walk, 0.5f);
            if (run)  bt.AddChild(run,  1.0f);
            EditorUtility.SetDirty(ctrl);
            return ctrl;
        }

        private static AnimatorController BuildSlidingDoorController()
        {
            // Non-linear ease-in/ease-out keyframe animation clip (3.6 [M])
            AnimationClip closedClip = new AnimationClip { name = "DoorClosed" };
            AnimationCurve cClosed = new AnimationCurve(new Keyframe(0f, 0f, 0f, 0f), new Keyframe(0.5f, 0f, 0f, 0f));
            closedClip.SetCurve("GlassDoorPanel", typeof(Transform), "localPosition.z", cClosed);
            AssetDatabase.CreateAsset(closedClip, "Assets/Animations/EntranceDoor_Closed.anim");

            AnimationClip openClip = new AnimationClip { name = "DoorOpen" };
            // Smooth S-curve non-linear easing (zero tangents at endpoints -> Ease-In / Ease-Out)
            Keyframe k0 = new Keyframe(0.0f, 0.0f, 0f, 0f);
            Keyframe k1 = new Keyframe(1.0f, 2.35f, 0f, 0f);
            AnimationCurve cOpen = new AnimationCurve(k0, k1);
            openClip.SetCurve("GlassDoorPanel", typeof(Transform), "localPosition.z", cOpen);
            AssetDatabase.CreateAsset(openClip, "Assets/Animations/EntranceDoor_Open.anim");

            AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath("Assets/Animations/EntranceDoor.controller");
            ctrl.AddParameter("IsOpen", AnimatorControllerParameterType.Bool);
            var sm = ctrl.layers[0].stateMachine;
            var sClosed = sm.AddState("Closed"); sClosed.motion = closedClip; sm.defaultState = sClosed;
            var sOpen   = sm.AddState("Open");   sOpen.motion   = openClip;

            var t1 = sClosed.AddTransition(sOpen); t1.AddCondition(AnimatorConditionMode.If, 0, "IsOpen"); t1.hasExitTime = false; t1.duration = 0.25f;
            var t2 = sOpen.AddTransition(sClosed); t2.AddCondition(AnimatorConditionMode.IfNot, 0, "IsOpen"); t2.hasExitTime = false; t2.duration = 0.35f;
            EditorUtility.SetDirty(ctrl);
            return ctrl;
        }

        private static void SetTransformArray(SerializedProperty prop, List<Transform> list)
        {
            prop.arraySize = list.Count;
            for (int i = 0; i < list.Count; i++) prop.GetArrayElementAtIndex(i).objectReferenceValue = list[i];
        }

        public static void BuildWebGL()
        {
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;

            string outDir = "docs";
            if (Directory.Exists(Path.Combine(outDir, "Build"))) Directory.Delete(Path.Combine(outDir, "Build"), true);
            if (Directory.Exists(Path.Combine(outDir, "TemplateData"))) Directory.Delete(Path.Combine(outDir, "TemplateData"), true);
            if (File.Exists(Path.Combine(outDir, "index.html"))) File.Delete(Path.Combine(outDir, "index.html"));

            BuildReport r = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = outDir,
                target = BuildTarget.WebGL
            });
            if (r.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
            Debug.Log($"WebGL Build SUCCEEDED! Size: {r.summary.totalSize}");
        }

        public static void BuildMacDesktop()
        {
            Directory.CreateDirectory("Builds");
            string outPath = "Builds/ApexShowroomAI_macOS.app";
            if (Directory.Exists(outPath)) Directory.Delete(outPath, true);
            BuildReport r = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = outPath,
                target = BuildTarget.StandaloneOSX
            });
            if (r.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
            Debug.Log($"macOS Build SUCCEEDED! Size: {r.summary.totalSize}");
        }
    }
}
