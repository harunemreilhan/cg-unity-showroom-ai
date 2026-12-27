using UnityEngine;
using UnityEngine.InputSystem;

namespace ShowroomAI
{
    /// <summary>
    /// 3.5 Rendering (Physics.Raycast interaction) + 3.4 Shader switching:
    /// - Left-click car/badge: cycle paint colors or toggle shaders
    /// - [V] Cycle metallic paint colors
    /// - [H] Toggle HologramScanline shader
    /// - [X] Toggle animated DissolveTransition shader
    /// - [B] Cycle Flat / Gouraud / Per-Pixel shading mode on CarPaintMaster
    /// </summary>
    public class ShowroomRaycaster : MonoBehaviour
    {
        public enum VisualMode { CarPaint, Hologram, Dissolve }

        [Header("Materials")]
        [SerializeField] private Material carPaintMat;
        [SerializeField] private Material hologramMat;
        [SerializeField] private Material dissolveMat;

        [Header("Targets")]
        [SerializeField] private Renderer[] paintableRenderers;
        [SerializeField] private TurntableController turntable;
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioClip clickClip;

        private readonly Color[] _palette = new Color[]
        {
            new Color(0.08f, 0.28f, 0.78f, 1f), // Monaco Sapphire
            new Color(0.78f, 0.08f, 0.10f, 1f), // Rosso Corsa
            new Color(0.92f, 0.68f, 0.08f, 1f), // Modena Gold
            new Color(0.08f, 0.50f, 0.32f, 1f), // Emerald Green
            new Color(0.86f, 0.89f, 0.94f, 1f)  // Titanium Silver
        };
        private readonly string[] _paintNames = { "Monaco Sapphire", "Rosso Corsa", "Modena Gold", "Emerald Green", "Titanium Silver" };
        private readonly string[] _shadingNames = { "Per-Pixel Blinn-Phong", "Gouraud (Per-Vertex)", "Flat (Faceted)" };

        private int _paintIdx;
        private int _shadingIdx;
        private VisualMode _visualMode = VisualMode.CarPaint;
        private float _dissolveT;
        private string _lastFeedback = "Click car, doors, kiosks, or physics sphere (Physics.Raycast)";

        public string CurrentPaintName => _paintNames[_paintIdx];
        public string CurrentShadingName => _visualMode == VisualMode.Hologram ? "HologramScanline" : (_visualMode == VisualMode.Dissolve ? "DissolveTransition" : _shadingNames[_shadingIdx]);
        public VisualMode CurrentVisualMode => _visualMode;
        public string LastFeedback => _lastFeedback;

        private void Update()
        {
            if (ShowroomUIManager.IsMenuOpen) return;

            if (_visualMode == VisualMode.Dissolve && dissolveMat != null)
            {
                _dissolveT += Time.deltaTime * 0.45f;
                float pingPong = Mathf.PingPong(_dissolveT, 0.72f);
                dissolveMat.SetFloat("_DissolveAmount", pingPong);
            }

            if (Keyboard.current != null)
            {
                if (Keyboard.current.vKey.wasPressedThisFrame) CyclePaintColor();
                if (Keyboard.current.hKey.wasPressedThisFrame) ToggleHologram();
                if (Keyboard.current.xKey.wasPressedThisFrame) ToggleDissolve();
            }

            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                Camera cam = Camera.main;
                if (cam == null) return;
                Vector2 pos = Mouse.current.position.ReadValue();
                if (pos.y < 64f || pos.y > Screen.height - 46f) return;

                Ray ray = cam.ScreenPointToRay(pos);
                if (Physics.Raycast(ray, out RaycastHit hit, 100f))
                {
                    HandleHit(hit);
                }
            }
        }

        private void HandleHit(RaycastHit hit)
        {
            PlayClick();
            string n = hit.collider.gameObject.name;

            if (n.Contains("Door"))
            {
                if (turntable != null) turntable.ToggleDoors();
                _lastFeedback = $"Raycast '{n}' -> Butterfly Doors: {(turntable != null && turntable.DoorsOpen ? "OPEN" : "CLOSED")}";
            }
            else if (n.Contains("Supercar") || n.Contains("FloatingEmblem"))
            {
                ToggleHologram();
                _lastFeedback = $"Raycast '{n}' -> Mode: {CurrentShadingName}";
            }
            else if (n.Contains("Kiosk") || n.Contains("Podium"))
            {
                CyclePaintColor();
                _lastFeedback = $"Raycast '{n}' -> Paint: {CurrentPaintName}";
            }
            else if (n.Contains("PhysicsBall"))
            {
                if (hit.collider.attachedRigidbody != null)
                    hit.collider.attachedRigidbody.AddForce(new Vector3(3.2f, 2.5f, 0f), ForceMode.Impulse);
                _lastFeedback = "Raycast 'PhysicsBall' -> Applied impulse force!";
            }
            else
            {
                _lastFeedback = $"Raycast hit '{n}'";
            }
        }

        public void CyclePaintColor()
        {
            _paintIdx = (_paintIdx + 1) % _palette.Length;
            Color c = _palette[_paintIdx];
            if (carPaintMat != null) carPaintMat.SetColor("_BaseColor", c);
            if (dissolveMat != null) dissolveMat.SetColor("_BaseColor", c);
            SetVisualMode(VisualMode.CarPaint);
            _lastFeedback = $"Paint changed to {CurrentPaintName}";
        }

        public void ToggleHologram()
        {
            SetVisualMode(_visualMode == VisualMode.Hologram ? VisualMode.CarPaint : VisualMode.Hologram);
        }

        public void ToggleDissolve()
        {
            _dissolveT = 0f;
            SetVisualMode(_visualMode == VisualMode.Dissolve ? VisualMode.CarPaint : VisualMode.Dissolve);
        }

        public void CycleShadingMode()
        {
            _shadingIdx = (_shadingIdx + 1) % 3;
            if (carPaintMat != null) carPaintMat.SetFloat("_ShadingMode", _shadingIdx);
            SetVisualMode(VisualMode.CarPaint);
            _lastFeedback = $"Shading Mode: {_shadingNames[_shadingIdx]}";
        }

        private void SetVisualMode(VisualMode mode)
        {
            _visualMode = mode;
            Material target = mode == VisualMode.Hologram ? hologramMat : (mode == VisualMode.Dissolve ? dissolveMat : carPaintMat);
            if (target != null && paintableRenderers != null)
            {
                foreach (Renderer r in paintableRenderers)
                    if (r != null) r.sharedMaterial = target;
            }
            PlayClick();
        }

        private void PlayClick()
        {
            if (sfxSource != null && clickClip != null) sfxSource.PlayOneShot(clickClip, 0.7f);
        }
    }
}
