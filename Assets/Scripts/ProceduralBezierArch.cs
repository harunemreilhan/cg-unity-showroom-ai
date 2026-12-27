using UnityEngine;

namespace ShowroomAI
{
    /// <summary>
    /// 3.2 Modeling: Procedural 3D architectural neon arch swept along a BezierCurve using Unity's Mesh API
    /// (explicitly builds vertices, outward normals, seamless UVs, and clockwise-wound triangles).
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(BezierCurve))]
    public class ProceduralBezierArch : MonoBehaviour
    {
        [Range(6, 96)] [SerializeField] private int lengthSegments = 40;
        [Range(3, 24)] [SerializeField] private int radialSegments = 12;
        [SerializeField] private float radius = 0.09f;

        private Mesh _mesh;

        private void OnEnable() => GenerateMesh();
        private void OnValidate() => GenerateMesh();

        public void GenerateMesh()
        {
            BezierCurve curve = GetComponent<BezierCurve>();
            if (curve == null || curve.controlPoints == null || curve.controlPoints.Length < 2) return;

            int rings = lengthSegments + 1;
            int vertsPerRing = radialSegments + 1;
            Vector3[] vertices = new Vector3[rings * vertsPerRing];
            Vector3[] normals = new Vector3[vertices.Length];
            Vector2[] uvs = new Vector2[vertices.Length];
            int[] triangles = new int[lengthSegments * radialSegments * 6];

            for (int i = 0; i < rings; i++)
            {
                float t = (float)i / lengthSegments;
                Vector3 center = curve.EvaluateLocal(t);
                Vector3 tangent = curve.EvaluateTangentLocal(t);
                Vector3 refUp = Mathf.Abs(Vector3.Dot(tangent, Vector3.up)) > 0.95f ? Vector3.right : Vector3.up;
                Vector3 binormal = Vector3.Cross(refUp, tangent).normalized;
                Vector3 normal = Vector3.Cross(tangent, binormal).normalized;

                for (int j = 0; j < vertsPerRing; j++)
                {
                    float u = (float)j / radialSegments;
                    float ang = u * Mathf.PI * 2f;
                    Vector3 radial = Mathf.Cos(ang) * binormal + Mathf.Sin(ang) * normal;
                    int idx = i * vertsPerRing + j;
                    vertices[idx] = center + radial * radius;
                    normals[idx] = radial.normalized;
                    uvs[idx] = new Vector2(u, t * 8f);
                }
            }

            int ti = 0;
            for (int i = 0; i < lengthSegments; i++)
            {
                int rowA = i * vertsPerRing;
                int rowB = (i + 1) * vertsPerRing;
                for (int j = 0; j < radialSegments; j++)
                {
                    int a = rowA + j, b = rowA + j + 1, c = rowB + j, d = rowB + j + 1;
                    triangles[ti++] = a; triangles[ti++] = b; triangles[ti++] = c;
                    triangles[ti++] = b; triangles[ti++] = d; triangles[ti++] = c;
                }
            }

            if (_mesh == null) _mesh = new Mesh { name = "ProceduralBezierArch" };
            else _mesh.Clear();

            _mesh.vertices = vertices;
            _mesh.normals = normals;
            _mesh.uv = uvs;
            _mesh.triangles = triangles;
            _mesh.RecalculateBounds();
            GetComponent<MeshFilter>().sharedMesh = _mesh;
        }
    }
}
