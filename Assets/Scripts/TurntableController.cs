using UnityEngine;
using UnityEngine.InputSystem;

namespace ShowroomAI
{
    /// <summary>
    /// 3.1 Transformations:
    /// - Drives 4-level hierarchy: Turntable -> ApexSupercar -> WheelHub_FL/FR -> Wheel_FL/FR
    /// - Moves, rotates, and scales FloatingEmblem every frame using Time.deltaTime
    /// - Smooth Quaternion.Slerp butterfly doors ([O]), hydraulic lift ([L]), headlights ([F]), turntable ([R])
    /// </summary>
    public class TurntableController : MonoBehaviour
    {
        [Header("Turntable & Hydraulic Lift")]
        [SerializeField] private float rotationSpeed = 14f;
        [SerializeField] private bool isRotating = true;
        [SerializeField] private Transform liftPlatform;
        [SerializeField] private float liftHeight = 0.65f;
        [SerializeField] private float liftSpeed = 2.5f;

        [Header("Hierarchical Wheels (Child -> Grandchild)")]
        [SerializeField] private Transform[] frontWheelHubs;
        [SerializeField] private Transform[] allWheels;
        [SerializeField] private float maxSteerAngle = 20f;
        [SerializeField] private float wheelSpinSpeed = 85f;

        [Header("Butterfly Doors (Quaternion.Slerp)")]
        [SerializeField] private Transform doorPivotLeft;
        [SerializeField] private Transform doorPivotRight;
        [SerializeField] private float doorOpenAngle = 52f;
        [SerializeField] private float doorSlerpSpeed = 4.5f;

        [Header("Headlights & Scripted Move/Rotate/Scale Emblem")]
        [SerializeField] private Light[] headlightSpots;
        [SerializeField] private Transform floatingEmblem;
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioClip hydraulicClip;

        private bool _doorsOpen;
        private bool _liftRaised;
        private bool _headlightsOn = true;
        private Quaternion _leftClosed, _rightClosed;
        private Vector3 _liftBasePos;
        private Vector3 _emblemBasePos, _emblemBaseScale;
        private float _time;

        public bool IsRotating => isRotating;
        public bool DoorsOpen => _doorsOpen;
        public bool LiftRaised => _liftRaised;
        public bool HeadlightsOn => _headlightsOn;

        private void Start()
        {
            if (doorPivotLeft != null) _leftClosed = doorPivotLeft.localRotation;
            if (doorPivotRight != null) _rightClosed = doorPivotRight.localRotation;
            if (liftPlatform != null) _liftBasePos = liftPlatform.localPosition;
            if (floatingEmblem != null)
            {
                _emblemBasePos = floatingEmblem.localPosition;
                _emblemBaseScale = floatingEmblem.localScale;
            }
        }

        private void Update()
        {
            if (ShowroomUIManager.IsMenuOpen) return;

            if (Keyboard.current != null)
            {
                if (Keyboard.current.rKey.wasPressedThisFrame) ToggleRotation();
                if (Keyboard.current.oKey.wasPressedThisFrame) ToggleDoors();
                if (Keyboard.current.lKey.wasPressedThisFrame) ToggleLift();
                if (Keyboard.current.fKey.wasPressedThisFrame) ToggleHeadlights();
            }

            float dt = Time.deltaTime;
            _time += dt;

            // 1. Turntable Quaternion rotation
            if (isRotating)
            {
                transform.localRotation = Quaternion.AngleAxis(rotationSpeed * dt, Vector3.up) * transform.localRotation;
            }

            // 2. Hierarchical steering (Child) + wheel spin (Grandchild)
            float steer = Mathf.Sin(_time * 0.7f) * maxSteerAngle;
            Quaternion targetSteer = Quaternion.AngleAxis(steer, Vector3.up);
            if (frontWheelHubs != null)
            {
                foreach (Transform hub in frontWheelHubs)
                    if (hub != null) hub.localRotation = Quaternion.Slerp(hub.localRotation, targetSteer, dt * 5f);
            }
            if (allWheels != null)
            {
                Quaternion spinDelta = Quaternion.AngleAxis(wheelSpinSpeed * dt, Vector3.right);
                foreach (Transform w in allWheels)
                    if (w != null) w.localRotation *= spinDelta;
            }

            // 3. Butterfly doors via Quaternion.Slerp (no gimbal lock)
            if (doorPivotLeft != null)
            {
                Quaternion targetL = _doorsOpen
                    ? _leftClosed * Quaternion.AngleAxis(-doorOpenAngle, new Vector3(0.35f, 0.25f, 1f).normalized)
                    : _leftClosed;
                doorPivotLeft.localRotation = Quaternion.Slerp(doorPivotLeft.localRotation, targetL, dt * doorSlerpSpeed);
            }
            if (doorPivotRight != null)
            {
                Quaternion targetR = _doorsOpen
                    ? _rightClosed * Quaternion.AngleAxis(doorOpenAngle, new Vector3(-0.35f, 0.25f, 1f).normalized)
                    : _rightClosed;
                doorPivotRight.localRotation = Quaternion.Slerp(doorPivotRight.localRotation, targetR, dt * doorSlerpSpeed);
            }

            // 4. Hydraulic lift smooth vertical motion
            if (liftPlatform != null)
            {
                Vector3 targetLift = _liftBasePos + new Vector3(0f, _liftRaised ? liftHeight : 0f, 0f);
                liftPlatform.localPosition = Vector3.Lerp(liftPlatform.localPosition, targetLift, dt * liftSpeed);
            }

            // 5. Floating emblem: Move + Rotate + Scale every frame with Time.deltaTime
            if (floatingEmblem != null)
            {
                float wave = Mathf.Sin(_time * 2.2f);
                floatingEmblem.localPosition = _emblemBasePos + new Vector3(0f, wave * 0.09f, 0f);
                floatingEmblem.localRotation = Quaternion.AngleAxis(50f * dt, Vector3.up) * floatingEmblem.localRotation;
                floatingEmblem.localScale = _emblemBaseScale * (1f + wave * 0.08f);
            }
        }

        public void ToggleRotation() => isRotating = !isRotating;
        public void ToggleDoors() => _doorsOpen = !_doorsOpen;
        public void ToggleLift()
        {
            _liftRaised = !_liftRaised;
            if (sfxSource != null && hydraulicClip != null) sfxSource.PlayOneShot(hydraulicClip, 0.6f);
        }
        public void ToggleHeadlights()
        {
            _headlightsOn = !_headlightsOn;
            if (headlightSpots != null)
                foreach (Light l in headlightSpots)
                    if (l != null) l.enabled = _headlightsOn;
        }
    }
}
