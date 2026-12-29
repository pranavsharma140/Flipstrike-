using UnityEngine;
using UnityEngine.UI;

namespace FlipStrike
{
    /// <summary>
    /// Drives real-time expanding click/target ripples and celebratory hit flashes
    /// on the custom FlipStrike/SportyWater shader.
    /// </summary>
    public class WaterController : MonoBehaviour
    {
        private const int MaxRipples = 8;

        [SerializeField] private RawImage waterRawImage;
        [SerializeField] private RectTransform playfieldRect;

        private Material _runtimeMat;
        private readonly Vector4[] _ripples = new Vector4[MaxRipples];
        private int _nextIndex;
        private float _flashAlpha;
        private Color _flashColor = new Color(1f, 0.85f, 0.30f, 1f);

        private static readonly int[] RippleIds =
        {
            Shader.PropertyToID("_Ripple0"),
            Shader.PropertyToID("_Ripple1"),
            Shader.PropertyToID("_Ripple2"),
            Shader.PropertyToID("_Ripple3"),
            Shader.PropertyToID("_Ripple4"),
            Shader.PropertyToID("_Ripple5"),
            Shader.PropertyToID("_Ripple6"),
            Shader.PropertyToID("_Ripple7")
        };

        private static readonly int AspectId = Shader.PropertyToID("_Aspect");
        private static readonly int HitFlashId = Shader.PropertyToID("_HitFlash");

        private void Awake()
        {
            for (int i = 0; i < MaxRipples; i++)
            {
                _ripples[i] = new Vector4(0.5f, 0.5f, -10f, 0f);
            }

            if (waterRawImage != null && waterRawImage.material != null)
            {
                _runtimeMat = new Material(waterRawImage.material);
                waterRawImage.material = _runtimeMat;
            }
        }

        private void OnDestroy()
        {
            if (_runtimeMat != null)
            {
                Destroy(_runtimeMat);
            }
        }

        private void Update()
        {
            if (_runtimeMat == null) return;

            float aspect = Screen.height > 0 ? (float)Screen.width / Screen.height : (16f / 9f);
            _runtimeMat.SetFloat(AspectId, aspect);

            float dt = Time.deltaTime;
            for (int i = 0; i < MaxRipples; i++)
            {
                if (_ripples[i].z >= 0f)
                {
                    _ripples[i].z += dt;
                    if (_ripples[i].z > 1.85f)
                    {
                        _ripples[i].z = -10f;
                    }
                }
                _runtimeMat.SetVector(RippleIds[i], _ripples[i]);
            }

            if (_flashAlpha > 0f)
            {
                _flashAlpha = Mathf.MoveTowards(_flashAlpha, 0f, dt * 1.65f);
            }
            _runtimeMat.SetColor(HitFlashId, new Color(_flashColor.r, _flashColor.g, _flashColor.b, _flashAlpha));
        }

        public void SpawnRippleLocal(Vector2 localPos, float strength)
        {
            if (playfieldRect == null) return;
            Rect rect = playfieldRect.rect;
            if (rect.width <= 0.001f || rect.height <= 0.001f) return;

            float u = Mathf.Clamp01((localPos.x - rect.xMin) / rect.width);
            float v = Mathf.Clamp01((localPos.y - rect.yMin) / rect.height);
            SpawnRippleUV(new Vector2(u, v), strength);
        }

        public void SpawnRippleUV(Vector2 uv, float strength)
        {
            _ripples[_nextIndex] = new Vector4(uv.x, uv.y, 0f, strength);
            _nextIndex = (_nextIndex + 1) % MaxRipples;
        }

        public void TriggerHitFlash(Color color, float alpha = 0.22f)
        {
            _flashColor = color;
            _flashAlpha = alpha;
        }
    }
}
