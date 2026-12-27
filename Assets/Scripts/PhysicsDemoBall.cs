using UnityEngine;
using UnityEngine.InputSystem;

namespace ShowroomAI
{
    /// <summary>
    /// 3.6 Physics Simulation:
    /// Dynamic Rigidbody sphere affected by gravity; pressing [Space] applies an Impulse
    /// force toward the entrance door, firing OnCollisionEnter and EntranceDoorTrigger.OnTriggerEnter.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class PhysicsDemoBall : MonoBehaviour
    {
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioClip hitClip;

        private Rigidbody _rb;
        private Vector3 _startPos;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _startPos = transform.position;
        }

        private void Update()
        {
            if (ShowroomUIManager.IsMenuOpen) return;
            if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
            {
                // Reset near entrance if rolled far away, then launch toward doorway sensor
                if (Vector3.Distance(transform.position, _startPos) > 6f)
                {
                    transform.position = _startPos + Vector3.up * 0.4f;
                    _rb.linearVelocity = Vector3.zero;
                    _rb.angularVelocity = Vector3.zero;
                }
                _rb.AddForce(new Vector3(3.4f, 2.4f, 0f), ForceMode.Impulse);
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (collision.relativeVelocity.magnitude > 1.2f && sfxSource != null && hitClip != null)
            {
                sfxSource.PlayOneShot(hitClip, 0.35f);
            }
        }
    }
}
