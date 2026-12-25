using DG.Tweening;
using UnityEngine;

namespace Tidewalk.Runtime
{
    /// <summary>
    /// Subtle ground ring indicator pulsing on tapped tiles (reachable vs unreachable feedback).
    /// Reusable single-instance pool with zero allocations per tap.
    /// </summary>
    public class TapRippleIndicator : MonoBehaviour
    {
        [SerializeField] private MeshRenderer ringRenderer;
        [SerializeField] private Color reachableColor = new Color(1.0f, 0.94f, 0.78f, 0.85f);
        [SerializeField] private Color blockedColor = new Color(0.95f, 0.56f, 0.52f, 0.65f);

        private MaterialPropertyBlock _mpb;
        private Sequence _seq;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            _seq?.Kill();
        }

        public void Show(Vector3 worldPos, bool reachable)
        {
            _seq?.Kill();
            transform.position = worldPos + Vector3.up * 0.025f;
            transform.localScale = Vector3.one * 0.28f;
            gameObject.SetActive(true);

            Color c = reachable ? reachableColor : blockedColor;
            SetColor(c);

            float targetScale = reachable ? 0.96f : 0.62f;
            float duration = reachable ? 0.42f : 0.28f;

            _seq = DOTween.Sequence();
            _seq.Join(transform.DOScale(targetScale, duration).SetEase(Ease.OutCubic));
            _seq.Join(DOVirtual.Float(c.a, 0f, duration, a =>
            {
                Color faded = c;
                faded.a = a;
                SetColor(faded);
            }).SetEase(Ease.InQuad));
            _seq.OnComplete(() => gameObject.SetActive(false));
        }

        private void SetColor(Color c)
        {
            if (ringRenderer == null) return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            ringRenderer.GetPropertyBlock(_mpb);
            _mpb.SetColor(BaseColorId, c);
            _mpb.SetColor(ColorId, c);
            ringRenderer.SetPropertyBlock(_mpb);
        }
    }
}
