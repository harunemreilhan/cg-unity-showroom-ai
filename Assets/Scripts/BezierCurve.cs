using UnityEngine;

namespace ShowroomAI
{
    /// <summary>
    /// 3.2 Modeling: Custom arbitrary-degree Bezier curve evaluated via De Casteljau's algorithm.
    /// Used both for the cinematic camera rail and for generating the procedural ceiling arch mesh.
    /// </summary>
    public class BezierCurve : MonoBehaviour
    {
        public Vector3[] controlPoints = new Vector3[]
        {
            new Vector3(-5.8f, 2.3f, -5.2f),
            new Vector3(-6.2f, 2.9f,  5.0f),
            new Vector3( 6.2f, 2.9f,  5.0f),
            new Vector3( 5.8f, 2.3f, -5.2f)
        };

        public Vector3 EvaluateLocal(float t)
        {
            if (controlPoints == null || controlPoints.Length == 0) return Vector3.zero;
            t = Mathf.Clamp01(t);
            Vector3[] pts = (Vector3[])controlPoints.Clone();
            for (int level = pts.Length - 1; level > 0; level--)
            {
                for (int i = 0; i < level; i++)
                    pts[i] = Vector3.Lerp(pts[i], pts[i + 1], t);
            }
            return pts[0];
        }

        public Vector3 EvaluateWorld(float t) => transform.TransformPoint(EvaluateLocal(t));

        public Vector3 EvaluateTangentLocal(float t)
        {
            Vector3 p0 = EvaluateLocal(t - 0.001f);
            Vector3 p1 = EvaluateLocal(t + 0.001f);
            Vector3 d = p1 - p0;
            return d.sqrMagnitude > 1e-8f ? d.normalized : Vector3.forward;
        }

        private void OnDrawGizmos()
        {
            if (controlPoints == null || controlPoints.Length < 2) return;
            Gizmos.color = Color.yellow;
            for (int i = 0; i < controlPoints.Length; i++)
                Gizmos.DrawSphere(transform.TransformPoint(controlPoints[i]), 0.14f);

            Gizmos.color = Color.cyan;
            Vector3 prev = EvaluateWorld(0f);
            for (int i = 1; i <= 36; i++)
            {
                Vector3 curr = EvaluateWorld(i / 36f);
                Gizmos.DrawLine(prev, curr);
                prev = curr;
            }
        }
    }
}
