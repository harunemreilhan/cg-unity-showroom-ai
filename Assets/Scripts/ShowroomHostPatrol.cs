using UnityEngine;

namespace ShowroomAI
{
    /// <summary>
    /// 3.6 Animation & Simulation:
    /// Drives the rigged ShowroomHost character along patrol waypoints and smoothly blends
    /// the Animator 1D Blend Tree ("Speed": 0.0 Idle -> 0.5 Walk -> 1.0 Run).
    /// </summary>
    public class ShowroomHostPatrol : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [SerializeField] private Vector3[] waypoints = new Vector3[]
        {
            new Vector3(-5.0f, 0f, -3.5f),
            new Vector3(-5.0f, 0f,  4.0f),
            new Vector3( 5.2f, 0f,  4.0f),
            new Vector3( 6.6f, 0f, -1.2f), // Approaches framed sliding entrance door to trigger it!
            new Vector3( 4.6f, 0f, -3.5f)
        };
        [SerializeField] private float walkSpeed = 1.45f;
        [SerializeField] private float runSpeed = 2.9f;
        [SerializeField] private float idlePause = 2.2f;

        private int _idx;
        private float _pause;
        private float _blendSpeed;

        private void Awake()
        {
            if (animator == null) animator = GetComponentInChildren<Animator>();
        }

        private void Update()
        {
            if (waypoints == null || waypoints.Length == 0) return;

            float targetBlend = 0f;
            if (_pause > 0f)
            {
                _pause -= Time.deltaTime;
                targetBlend = 0f;
            }
            else
            {
                Vector3 target = waypoints[_idx];
                Vector3 to = target - transform.position;
                to.y = 0f;
                float dist = to.magnitude;
                if (dist < 0.25f)
                {
                    _idx = (_idx + 1) % waypoints.Length;
                    _pause = idlePause;
                }
                else
                {
                    bool running = dist > 4.2f;
                    float spd = running ? runSpeed : walkSpeed;
                    targetBlend = running ? 1.0f : 0.5f;
                    Vector3 dir = to.normalized;
                    transform.position += dir * (spd * Time.deltaTime);
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir, Vector3.up), Time.deltaTime * 6f);
                }
            }

            _blendSpeed = Mathf.Lerp(_blendSpeed, targetBlend, Time.deltaTime * 5f);
            if (animator != null) animator.SetFloat("Speed", _blendSpeed);
        }
    }
}
