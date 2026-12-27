using UnityEngine;

namespace ShowroomAI
{
    /// <summary>
    /// 3.3 Texture Mapping:
    /// - Generates a procedural neon sine-wave & grid Texture2D from C# code
    /// - Animates its UV offset every frame for a live luxury showroom digital wall
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(Renderer))]
    public class ProceduralLEDWall : MonoBehaviour
    {
        [SerializeField] private Vector2 scrollSpeed = new Vector2(0.14f, 0f);
        private Texture2D _tex;
        private Material _mat;
        private Vector2 _offset;

        private void OnEnable()
        {
            BuildTexture();
        }

        private void BuildTexture()
        {
            if (_tex != null) return;
            const int w = 512, h = 256;
            _tex = new Texture2D(w, h, TextureFormat.RGBA32, true)
            {
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear
            };

            Color bg = new Color(0.04f, 0.06f, 0.11f, 1f);
            Color gridCol = new Color(0.09f, 0.14f, 0.24f, 1f);
            Color cyan = new Color(0.12f, 0.88f, 1.0f, 1f);
            Color crimson = new Color(0.95f, 0.18f, 0.35f, 1f);

            for (int y = 0; y < h; y++)
            {
                float ny = (float)y / h;
                for (int x = 0; x < w; x++)
                {
                    float nx = (float)x / w;
                    Color c = (x % 32 == 0 || y % 32 == 0) ? gridCol : bg;

                    float w1 = 0.5f + 0.28f * Mathf.Sin(nx * Mathf.PI * 4f);
                    float w2 = 0.5f + 0.22f * Mathf.Sin(nx * Mathf.PI * 6f + 1.4f);
                    float d1 = Mathf.Abs(ny - w1);
                    float d2 = Mathf.Abs(ny - w2);

                    if (d1 < 0.045f) c = Color.Lerp(c, cyan, 1f - d1 / 0.045f);
                    if (d2 < 0.040f) c = Color.Lerp(c, crimson, 1f - d2 / 0.040f);
                    _tex.SetPixel(x, y, c);
                }
            }
            _tex.Apply(true);

            _mat = Application.isPlaying ? GetComponent<Renderer>().material : GetComponent<Renderer>().sharedMaterial;
            if (_mat == null) return;
            _mat.SetTexture("_BaseMap", _tex);
            if (_mat.HasProperty("_EmissionMap"))
            {
                _mat.EnableKeyword("_EMISSION");
                _mat.SetTexture("_EmissionMap", _tex);
                _mat.SetColor("_EmissionColor", Color.white * 1.5f);
            }
        }

        private void Update()
        {
            if (!Application.isPlaying || _mat == null) return;
            _offset += scrollSpeed * Time.deltaTime;
            _offset.x = Mathf.Repeat(_offset.x, 1f);
            _offset.y = Mathf.Repeat(_offset.y, 1f);
            _mat.SetTextureOffset("_BaseMap", _offset);
            if (_mat.HasProperty("_EmissionMap"))
                _mat.SetTextureOffset("_EmissionMap", _offset);
        }

        private void OnDestroy()
        {
            if (_tex != null) Destroy(_tex);
            if (_mat != null) Destroy(_mat);
        }
    }
}
