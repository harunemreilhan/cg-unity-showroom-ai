using UnityEngine;
using UnityEngine.InputSystem;

namespace ShowroomAI
{
    /// <summary>
    /// 3.1 Transformations Camera Controller (MacBook trackpad & mouse friendly):
    /// - [1] Free Walk (WASD + Arrow Keys / Right-Click Drag)
    /// - [2] De Casteljau Bezier Cinematic Tour
    /// - [3] / [P] Perspective <-> Orthographic Blueprint View
    /// - [B] Bonus: Manual LookAt built with raw Vector Cross/Dot Products vs Quaternion.LookRotation
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class ShowroomCameraController : MonoBehaviour
    {
        public enum Mode { FreeWalk, BezierTour, OrthoBlueprint }

        [Header("References")]
        [SerializeField] private Transform focusTarget;
        [SerializeField] private BezierCurve cameraRail;

        [Header("Movement & Look")]
        [SerializeField] private float walkSpeed = 4.6f;
        [SerializeField] private float arrowTurnSpeed = 75f;
        [SerializeField] private float mouseSensitivity = 0.18f;
        [SerializeField] private float railSpeed = 0.075f;
        [SerializeField] private float orthoSize = 3.6f;

        private Camera _cam;
        private Mode _mode = Mode.FreeWalk;
        private bool _useManualLookAt = true; // [B] Bonus manual dot/cross look-at active by default
        private bool _manualLookActive = false;
        private float _railT;
        private float _yaw;
        private float _pitch;
        private Vector3 _freeWalkSavedPos;

        public Mode CurrentMode => _mode;
        public bool IsOrthographic => _cam != null && _cam.orthographic;
        public bool UseManualLookAt => _useManualLookAt;

        private void Awake()
        {
            _cam = GetComponent<Camera>();
            _freeWalkSavedPos = transform.position;
            Vector3 e = transform.eulerAngles;
            _yaw = e.y;
            _pitch = e.x > 180f ? e.x - 360f : e.x;
        }

        private void Update()
        {
            if (ShowroomUIManager.IsMenuOpen) return;

            float dt = Time.deltaTime;

            if (Keyboard.current != null)
            {
                if (Keyboard.current.digit1Key.wasPressedThisFrame) SetMode(Mode.FreeWalk);
                if (Keyboard.current.digit2Key.wasPressedThisFrame) SetMode(Mode.BezierTour);
                if (Keyboard.current.digit3Key.wasPressedThisFrame || Keyboard.current.pKey.wasPressedThisFrame)
                    ToggleOrthographic();
                if (Keyboard.current.cKey.wasPressedThisFrame)
                    SetMode(_mode == Mode.BezierTour ? Mode.FreeWalk : Mode.BezierTour);

                // Runtime FOV / Zoom via [ and ]
                if (Keyboard.current.leftBracketKey.isPressed)  AdjustZoom(-25f * dt);
                if (Keyboard.current.rightBracketKey.isPressed) AdjustZoom( 25f * dt);

                if (_mode == Mode.FreeWalk)
                {
                    Vector3 move = Vector3.zero;
                    if (Keyboard.current.wKey.isPressed) move += transform.forward;
                    if (Keyboard.current.sKey.isPressed) move -= transform.forward;
                    if (Keyboard.current.dKey.isPressed) move += transform.right;
                    if (Keyboard.current.aKey.isPressed) move -= transform.right;

                    if (move.sqrMagnitude > 0.001f)
                    {
                        _manualLookActive = true;
                        move.y = 0f;
                        Vector3 p = transform.position + move.normalized * (walkSpeed * dt);
                        p.x = Mathf.Clamp(p.x, -7.2f, 7.2f);
                        p.z = Mathf.Clamp(p.z, -7.2f, 7.2f);
                        p.y = Mathf.Clamp(p.y, 1.3f, 4.0f);
                        transform.position = p;
                        _freeWalkSavedPos = p;
                    }

                    // MacBook trackpad-friendly arrow-key turning
                    float ky = 0f, kp = 0f;
                    if (Keyboard.current.leftArrowKey.isPressed)  ky -= 1f;
                    if (Keyboard.current.rightArrowKey.isPressed) ky += 1f;
                    if (Keyboard.current.upArrowKey.isPressed)    kp -= 1f;
                    if (Keyboard.current.downArrowKey.isPressed)  kp += 1f;
                    if (Mathf.Abs(ky) > 0.01f || Mathf.Abs(kp) > 0.01f)
                    {
                        _manualLookActive = true;
                        _yaw += ky * arrowTurnSpeed * dt;
                        _pitch = Mathf.Clamp(_pitch + kp * arrowTurnSpeed * 0.7f * dt, -50f, 60f);
                        Quaternion q = Quaternion.AngleAxis(_yaw, Vector3.up) * Quaternion.AngleAxis(_pitch, Vector3.right);
                        transform.rotation = Quaternion.Slerp(transform.rotation, q, dt * 14f);
                    }
                }
            }

            // Mouse right-click drag look in Free Walk
            if (_mode == Mode.FreeWalk && Mouse.current != null && Mouse.current.rightButton.isPressed)
            {
                _manualLookActive = true;
                Vector2 d = Mouse.current.delta.ReadValue();
                _yaw += d.x * mouseSensitivity;
                _pitch = Mathf.Clamp(_pitch - d.y * mouseSensitivity, -50f, 60f);
                Quaternion q = Quaternion.AngleAxis(_yaw, Vector3.up) * Quaternion.AngleAxis(_pitch, Vector3.right);
                transform.rotation = Quaternion.Slerp(transform.rotation, q, dt * 14f);
            }

            if (_mode == Mode.BezierTour && cameraRail != null)
            {
                _railT = (_railT + railSpeed * dt) % 1f;
                Vector3 railPos = cameraRail.EvaluateWorld(_railT);
                transform.position = Vector3.Lerp(transform.position, railPos, dt * 7f);
                OrientTowardTarget(dt);
            }
            else if (_mode == Mode.OrthoBlueprint)
            {
                Vector3 bpPos = new Vector3(0f, 2.2f, -7.2f);
                transform.position = Vector3.Lerp(transform.position, bpPos, dt * 6f);
                OrientTowardTarget(dt);
            }
            else if (!_manualLookActive)
            {
                OrientTowardTarget(dt);
            }
        }

        private void OrientTowardTarget(float dt)
        {
            if (focusTarget == null) return;
            Vector3 toTarget = focusTarget.position + new Vector3(0f, 0.55f, 0f) - transform.position;
            if (toTarget.sqrMagnitude < 0.0001f) return;

            Quaternion targetRot = _useManualLookAt
                ? ComputeManualLookAtQuaternion(toTarget, Vector3.up)
                : Quaternion.LookRotation(toTarget.normalized, Vector3.up);

            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, dt * 6f);
            Vector3 e = transform.eulerAngles;
            _yaw = e.y;
            _pitch = e.x > 180f ? e.x - 360f : e.x;
        }

        /// <summary>
        /// [B] Bonus 3.1: Manual Look-At orientation computed from scratch using Vector Cross & Dot products
        /// (builds an orthonormal right/up/forward basis and converts the 3x3 rotation matrix to a Quaternion).
        /// </summary>
        public static Quaternion ComputeManualLookAtQuaternion(Vector3 forwardDir, Vector3 worldUp)
        {
            Vector3 f = forwardDir.normalized;
            Vector3 upRef = Mathf.Abs(Vector3.Dot(f, worldUp)) > 0.99f ? Vector3.right : worldUp;
            Vector3 r = Vector3.Cross(upRef, f).normalized;
            Vector3 u = Vector3.Cross(f, r).normalized;

            Matrix4x4 m = Matrix4x4.identity;
            m.SetColumn(0, new Vector4(r.x, r.y, r.z, 0f));
            m.SetColumn(1, new Vector4(u.x, u.y, u.z, 0f));
            m.SetColumn(2, new Vector4(f.x, f.y, f.z, 0f));
            return m.rotation;
        }

        public void SetMode(Mode newMode)
        {
            _mode = newMode;
            if (newMode == Mode.OrthoBlueprint)
            {
                _cam.orthographic = true;
                _cam.orthographicSize = orthoSize;
            }
            else
            {
                _cam.orthographic = false;
                if (newMode == Mode.FreeWalk)
                {
                    _manualLookActive = false;
                    transform.position = _freeWalkSavedPos;
                }
            }
        }

        public void ToggleOrthographic()
        {
            if (_cam.orthographic) SetMode(Mode.FreeWalk);
            else SetMode(Mode.OrthoBlueprint);
        }

        public void ToggleLookAtImplementation()
        {
            _useManualLookAt = !_useManualLookAt;
        }

        private void AdjustZoom(float delta)
        {
            if (_cam.orthographic)
                _cam.orthographicSize = Mathf.Clamp(_cam.orthographicSize + delta * 0.1f, 1.8f, 9f);
            else
                _cam.fieldOfView = Mathf.Clamp(_cam.fieldOfView + delta, 30f, 80f);
        }
    }
}
