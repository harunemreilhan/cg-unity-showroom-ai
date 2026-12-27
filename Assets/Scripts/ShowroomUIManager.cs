using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace ShowroomAI
{
    /// <summary>
    /// 3.7 Interaction & UI + 3.5 [B] Bonus Debug Menu:
    /// - Luxury dark-glass Start Screen with Controls & Instructions
    /// - [Esc] Pause Menu (Resume, Restart, Quit)
    /// - Top status bar + bottom quick-action showroom bar
    /// - [F1] Graphics Debug Panel: FPS + ms, Shadows ON/OFF, Post-Processing ON/OFF,
    ///   Shading Mode (Per-Pixel / Gouraud / Flat), LookAt Mode (Manual Dot/Cross vs Quaternion)
    /// </summary>
    public class ShowroomUIManager : MonoBehaviour
    {
        [SerializeField] private ShowroomCameraController cameraController;
        [SerializeField] private ShowroomRaycaster raycaster;
        [SerializeField] private TurntableController turntable;
        [SerializeField] private Light mainDirectionalLight;
        [SerializeField] private Volume postProcessVolume;

        public static bool IsMenuOpen { get; private set; }

        private bool _started;
        private bool _paused;
        private bool _showDebug = true;
        private bool _shadowsOn = true;
        private bool _postProcessOn = true;
        private float _fps = 60f;
        private float _frameMs = 16.6f;

        private GUIStyle _panel, _title, _sub, _body, _btn, _btnRed, _btnCyan, _hud;
        private Texture2D _bgDark, _bgBlue, _bgRed, _bgCyan;

        private void Start()
        {
            _started = false;
            _paused = false;
            IsMenuOpen = true;
            Time.timeScale = 0f;
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
            IsMenuOpen = false;
            if (_bgDark) Destroy(_bgDark);
            if (_bgBlue) Destroy(_bgBlue);
            if (_bgRed)  Destroy(_bgRed);
            if (_bgCyan) Destroy(_bgCyan);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (dt > 0.0001f)
            {
                _fps = Mathf.Lerp(_fps, 1f / dt, 0.08f);
                _frameMs = Mathf.Lerp(_frameMs, dt * 1000f, 0.08f);
            }

            if (Keyboard.current == null) return;
            if (Keyboard.current.escapeKey.wasPressedThisFrame && _started) SetPaused(!_paused);
            if (Keyboard.current.f1Key.wasPressedThisFrame && _started) _showDebug = !_showDebug;
        }

        private void SetPaused(bool p)
        {
            _paused = p;
            IsMenuOpen = !_started || _paused;
            Time.timeScale = IsMenuOpen ? 0f : 1f;
        }

        private static Texture2D Solid(Color c) { var t = new Texture2D(1, 1); t.SetPixel(0, 0, c); t.Apply(); return t; }

        private void EnsureStyles()
        {
            if (_panel != null) return;
            _bgDark = Solid(new Color(0.05f, 0.08f, 0.14f, 0.90f));
            _bgBlue = Solid(new Color(0.14f, 0.28f, 0.48f, 0.95f));
            _bgRed  = Solid(new Color(0.68f, 0.12f, 0.16f, 0.95f));
            _bgCyan = Solid(new Color(0.08f, 0.48f, 0.68f, 0.95f));

            _panel = new GUIStyle(GUI.skin.box) { normal = { background = _bgDark, textColor = Color.white }, padding = new RectOffset(16, 16, 14, 14) };
            _title = new GUIStyle(GUI.skin.label) { fontSize = 24, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };
            _sub   = new GUIStyle(GUI.skin.label) { fontSize = 12, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = new Color(0.25f, 0.88f, 1f) } };
            _body  = new GUIStyle(GUI.skin.label) { fontSize = 12, wordWrap = true, normal = { textColor = new Color(0.86f, 0.92f, 0.98f) } };
            _hud   = new GUIStyle(GUI.skin.box)   { fontSize = 12, alignment = TextAnchor.MiddleLeft, padding = new RectOffset(10, 10, 4, 4), normal = { background = _bgDark, textColor = Color.white } };

            _btn     = new GUIStyle(GUI.skin.button) { fontSize = 12, fontStyle = FontStyle.Bold, normal = { background = _bgBlue, textColor = Color.white }, hover = { background = _bgCyan, textColor = Color.white } };
            _btnRed  = new GUIStyle(_btn) { normal = { background = _bgRed, textColor = Color.white } };
            _btnCyan = new GUIStyle(_btn) { normal = { background = _bgCyan, textColor = Color.white } };
        }

        private void OnGUI()
        {
            EnsureStyles();
            if (!_started) { DrawStartScreen(); return; }
            if (_paused)   { DrawPauseMenu();   return; }
            DrawLiveHUD();
        }

        private void DrawStartScreen()
        {
            float w = 560f, h = 420f;
            GUILayout.BeginArea(new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h), _panel);
            GUILayout.Label("APEX GT-V12 · LUXURY 3D CAR SHOWROOM", _title);
            GUILayout.Label("AI-Built Computer Graphics Showcase · Unity 6 URP · WebGL", _sub);
            GUILayout.Space(12);
            GUILayout.Label(
                "CONTROLS & INTERACTIVE FEATURES:\n" +
                "• [W/A/S/D] + [Arrow Keys] (or Right-Click Drag) — Walk & look freely\n" +
                "• [1] Free Walk   ·   [2] / [C] De Casteljau Bezier Tour   ·   [3] / [P] Ortho View\n" +
                "• [Left Click] — Physics.Raycast (Car, Butterfly Doors, Kiosks, Physics Ball)\n" +
                "• [V] Paint Color   ·   [H] Hologram Shader   ·   [X] Dissolve Shader\n" +
                "• [O] Butterfly Doors   ·   [L] Hydraulic Lift   ·   [F] Headlights   ·   [R] Turntable\n" +
                "• [Space] Launch Physics Ball (triggers Automatic Glass Door)\n" +
                "• [F1] Graphics Debug (FPS, Shadows, Post-Process, Per-Pixel/Gouraud/Flat, LookAt)\n" +
                "• [Esc] Pause / Restart / Quit", _body);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("ENTER SHOWROOM", _btnCyan, GUILayout.Height(42)))
            {
                _started = true;
                SetPaused(false);
            }
            GUILayout.EndArea();
        }

        private void DrawPauseMenu()
        {
            float w = 360f, h = 260f;
            GUILayout.BeginArea(new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h), _panel);
            GUILayout.Label("Showroom Paused", _title);
            GUILayout.Space(14);
            if (GUILayout.Button("Resume", _btnCyan, GUILayout.Height(36))) SetPaused(false);
            GUILayout.Space(8);
            if (GUILayout.Button("Restart Scene", _btn, GUILayout.Height(36)))
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            }
            GUILayout.Space(8);
            if (GUILayout.Button("Quit Application", _btnRed, GUILayout.Height(36))) Application.Quit();
            GUILayout.EndArea();
        }

        private void DrawLiveHUD()
        {
            string camMode = cameraController != null ? $"{cameraController.CurrentMode} ({(cameraController.IsOrthographic ? "Orthographic" : "Perspective")})" : "FreeWalk";
            string paint = raycaster != null ? raycaster.CurrentPaintName : "Monaco Sapphire";
            string shader = raycaster != null ? raycaster.CurrentShadingName : "Per-Pixel Blinn-Phong";
            string info = $"Camera: {camMode}  |  Paint: {paint}  |  Shader: {shader}";
            GUI.Box(new Rect(10, 8, Screen.width - 130, 28), info, _hud);

            if (GUI.Button(new Rect(Screen.width - 112, 8, 102, 28), "MENU [ESC]", _btnRed))
                SetPaused(true);

            // [B] Bonus Graphics Debug Panel (Top-Right)
            if (_showDebug)
            {
                GUILayout.BeginArea(new Rect(Screen.width - 252, 44, 242, 198), _panel);
                GUILayout.Label($"GRAPHICS DEBUG [F1]\nFPS: {Mathf.RoundToInt(_fps)} ({_frameMs:F1} ms)", _sub);
                GUILayout.Space(6);
                if (GUILayout.Button($"Shadows: {(_shadowsOn ? "ON" : "OFF")}", _btn, GUILayout.Height(26)))
                {
                    _shadowsOn = !_shadowsOn;
                    if (mainDirectionalLight != null) mainDirectionalLight.shadows = _shadowsOn ? LightShadows.Soft : LightShadows.None;
                }
                GUILayout.Space(4);
                if (GUILayout.Button($"Post-Processing: {(_postProcessOn ? "ON" : "OFF")}", _btn, GUILayout.Height(26)))
                {
                    _postProcessOn = !_postProcessOn;
                    if (postProcessVolume != null) postProcessVolume.enabled = _postProcessOn;
                }
                GUILayout.Space(4);
                if (GUILayout.Button($"Shading: {(raycaster != null ? raycaster.CurrentShadingName : "Per-Pixel")}", _btnCyan, GUILayout.Height(26)) && raycaster != null)
                    raycaster.CycleShadingMode();
                GUILayout.Space(4);
                string lookLabel = (cameraController != null && cameraController.UseManualLookAt) ? "LookAt: Manual Dot/Cross" : "LookAt: Quaternion.LookRot";
                if (GUILayout.Button(lookLabel, _btn, GUILayout.Height(26)) && cameraController != null)
                    cameraController.ToggleLookAtImplementation();
                GUILayout.EndArea();
            }

            // Bottom Showroom Action Bar
            float bw = Mathf.Min(Screen.width - 20f, 920f);
            GUILayout.BeginArea(new Rect((Screen.width - bw) * 0.5f, Screen.height - 44f, bw, 36f));
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("[1] Free Walk", _btn, GUILayout.Height(30)) && cameraController) cameraController.SetMode(ShowroomCameraController.Mode.FreeWalk);
            if (GUILayout.Button("[2] Bezier Tour", _btn, GUILayout.Height(30)) && cameraController) cameraController.SetMode(ShowroomCameraController.Mode.BezierTour);
            if (GUILayout.Button("[3] Ortho View", _btn, GUILayout.Height(30)) && cameraController) cameraController.ToggleOrthographic();
            if (GUILayout.Button("[V] Paint", _btnRed, GUILayout.Height(30)) && raycaster) raycaster.CyclePaintColor();
            if (GUILayout.Button("[H] Hologram", _btnCyan, GUILayout.Height(30)) && raycaster) raycaster.ToggleHologram();
            if (GUILayout.Button("[X] Dissolve", _btn, GUILayout.Height(30)) && raycaster) raycaster.ToggleDissolve();
            if (GUILayout.Button("[O] Doors", _btn, GUILayout.Height(30)) && turntable) turntable.ToggleDoors();
            if (GUILayout.Button("[L] Lift", _btn, GUILayout.Height(30)) && turntable) turntable.ToggleLift();
            if (GUILayout.Button("[F] Lights", _btn, GUILayout.Height(30)) && turntable) turntable.ToggleHeadlights();
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }
    }
}
