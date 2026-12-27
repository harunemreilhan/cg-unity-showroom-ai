using System.Collections.Generic;
using UnityEngine;

namespace ShowroomAI
{
    /// <summary>
    /// 3.6 Physics Trigger Event (OnTriggerEnter / OnTriggerExit):
    /// Opens the non-linear keyframe-animated sliding glass entrance door whenever
    /// the ShowroomHost or PhysicsBall enters the doorway sensor zone.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class EntranceDoorTrigger : MonoBehaviour
    {
        [SerializeField] private Animator doorAnimator;
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioClip doorClip;

        private readonly HashSet<Collider> _inside = new HashSet<Collider>();

        private void Awake()
        {
            GetComponent<BoxCollider>().isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.attachedRigidbody == null) return;
            bool wasEmpty = _inside.Count == 0;
            _inside.Add(other);
            if (doorAnimator != null) doorAnimator.SetBool("IsOpen", true);
            if (wasEmpty && sfxSource != null && doorClip != null) sfxSource.PlayOneShot(doorClip, 0.55f);
        }

        private void OnTriggerExit(Collider other)
        {
            _inside.Remove(other);
            if (doorAnimator != null && _inside.Count == 0)
                doorAnimator.SetBool("IsOpen", false);
        }
    }
}
