using System;
using DG.Tweening;
using Tidewalk.Core;
using UnityEngine;

namespace Tidewalk.Runtime
{
    /// <summary>
    /// Controls the water plane elevation and global _TidewalkWaterHeight shader property
    /// so stone caustics, wet darkening, foam lines, and rafts stay tightly synchronized.
    /// </summary>
    public class WaterController : MonoBehaviour
    {
        [SerializeField] private Transform waterPlane;
        [SerializeField] private float tweenDuration = 0.55f;
        [SerializeField] private Ease tweenEase = Ease.InOutSine;

        private Tween _waterTween;
        private Tween _rippleTween;
        private Renderer _waterRenderer;
        private MaterialPropertyBlock _mpb;
        private int _waterLevel;
        private float _currentSurfaceY;
        private static readonly int RipplePulseId = Shader.PropertyToID("_RipplePulse");

        public int WaterLevel => _waterLevel;
        public float CurrentSurfaceY => _currentSurfaceY;
        public float TweenDuration => tweenDuration;

        public event Action<int, float> OnWaterLevelChanged;
        public event Action<float> OnWaterVisualYUpdated;

        private void Awake()
        {
            if (waterPlane == null)
                waterPlane = transform;
            _waterRenderer = waterPlane.GetComponent<Renderer>();
            _mpb = new MaterialPropertyBlock();
        }

        private void OnDestroy()
        {
            _waterTween?.Kill();
            _rippleTween?.Kill();
        }

        public void SetWaterLevelImmediate(int waterLevel)
        {
            _waterTween?.Kill();
            _waterLevel = Mathf.Clamp(waterLevel, GridConstants.MinWaterLevel, GridConstants.MaxWaterLevel);
            ApplySurfaceY(LevelMetrics.GetWaterSurfaceY(_waterLevel));
            OnWaterLevelChanged?.Invoke(_waterLevel, tweenDuration);
        }

        public void AnimateToWaterLevel(int targetLevel, float durationOverride = -1f, Action onComplete = null)
        {
            targetLevel = Mathf.Clamp(targetLevel, GridConstants.MinWaterLevel, GridConstants.MaxWaterLevel);
            _waterTween?.Kill();

            int previousLevel = _waterLevel;
            _waterLevel = targetLevel;

            float targetY = LevelMetrics.GetWaterSurfaceY(targetLevel);
            float duration = durationOverride >= 0f
                ? durationOverride
                : tweenDuration * Mathf.Lerp(0.85f, 1.35f, Mathf.Abs(targetLevel - previousLevel) / 3f);

            OnWaterLevelChanged?.Invoke(_waterLevel, duration);

            if (duration <= 0.001f)
            {
                ApplySurfaceY(targetY);
                onComplete?.Invoke();
                return;
            }

            _rippleTween?.Kill();
            _rippleTween = DOVirtual.Float(0f, 1f, Mathf.Max(0.45f, duration + 0.35f), t =>
            {
                ApplyRipplePulse(Mathf.Sin(t * Mathf.PI));
            }).SetEase(Ease.OutQuad).OnComplete(() => ApplyRipplePulse(0f));

            _waterTween = DOVirtual.Float(_currentSurfaceY, targetY, duration, ApplySurfaceY)
                .SetEase(tweenEase)
                .OnComplete(() => onComplete?.Invoke());
        }

        private void ApplyRipplePulse(float pulse)
        {
            if (_waterRenderer == null) return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            _waterRenderer.GetPropertyBlock(_mpb);
            _mpb.SetFloat(RipplePulseId, pulse);
            _waterRenderer.SetPropertyBlock(_mpb);
        }

        private void ApplySurfaceY(float y)
        {
            _currentSurfaceY = y;
            if (waterPlane != null)
            {
                Vector3 p = waterPlane.position;
                p.y = y;
                waterPlane.position = p;
            }

            Shader.SetGlobalFloat(LevelMetrics.GlobalWaterHeightId, y);
            OnWaterVisualYUpdated?.Invoke(y);
        }
    }
}
