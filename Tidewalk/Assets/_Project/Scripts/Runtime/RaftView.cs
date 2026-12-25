using DG.Tweening;
using Tidewalk.Core;
using UnityEngine;

namespace Tidewalk.Runtime
{
    /// <summary>
    /// Visual representation of a floating wooden raft.
    /// Zero per-frame allocations: gentle sinusoidal bob + slight roll/pitch tilt,
    /// and smooth DOTween elevation synced with WaterController (supports inverted linked rafts).
    /// </summary>
    public class RaftView : MonoBehaviour
    {
        [SerializeField] private Transform bobRoot;
        [SerializeField] private float bobAmplitude = 0.032f;
        [SerializeField] private float bobSpeed = 1.45f;
        [SerializeField] private float tiltDegrees = 2.0f;

        private Tween _moveTween;
        private float _phaseOffset;
        private float _baseY;
        private bool _isInverted;
        private GridCoord _coord;

        public GridCoord Coord => _coord;
        public bool IsInverted => _isInverted;
        public float CurrentTopY => _baseY;

        private void Awake()
        {
            if (bobRoot == null)
                bobRoot = transform;
        }

        private void OnDestroy()
        {
            _moveTween?.Kill();
        }

        public void Initialize(GridCoord coord, bool isInverted, Vector3 worldXZ, int waterLevel)
        {
            _coord = coord;
            _isInverted = isInverted;
            _phaseOffset = (coord.x * 1.7f + coord.y * 2.3f);

            float targetY = ComputeTopY(waterLevel);
            _baseY = targetY;
            transform.position = new Vector3(worldXZ.x, targetY, worldXZ.z);
        }

        public float ComputeTopY(int waterLevel)
        {
            int h = _isInverted
                ? (GridConstants.MaxWaterLevel - waterLevel) + 1
                : waterLevel + 1;
            return LevelMetrics.GetSurfaceY(h);
        }

        public void SyncWaterLevelImmediate(int waterLevel)
        {
            _moveTween?.Kill();
            _baseY = ComputeTopY(waterLevel);
            Vector3 p = transform.position;
            p.y = _baseY;
            transform.position = p;
        }

        public void AnimateToWaterLevel(int waterLevel, float duration, Ease ease = Ease.InOutSine)
        {
            _moveTween?.Kill();
            float targetY = ComputeTopY(waterLevel);
            if (duration <= 0.001f)
            {
                SyncWaterLevelImmediate(waterLevel);
                return;
            }

            _moveTween = DOVirtual.Float(_baseY, targetY, duration, y =>
            {
                _baseY = y;
                Vector3 p = transform.position;
                p.y = y;
                transform.position = p;
            }).SetEase(ease);
        }

        public void AnimateToWorldXZ(Vector3 targetXZ, float duration, Ease ease = Ease.InOutCubic)
        {
            transform.DOMoveX(targetXZ.x, duration).SetEase(ease);
            transform.DOMoveZ(targetXZ.z, duration).SetEase(ease);
        }

        private void Update()
        {
            if (bobRoot == null || bobRoot == transform)
                return;

            float t = Time.time * bobSpeed + _phaseOffset;
            float bobY = Mathf.Sin(t) * bobAmplitude;
            bobRoot.localPosition = new Vector3(0f, bobY, 0f);
            float tiltX = Mathf.Sin(t * 0.85f) * tiltDegrees;
            float tiltZ = Mathf.Cos(t * 0.72f) * tiltDegrees;
            bobRoot.localRotation = Quaternion.Euler(tiltX, 0f, tiltZ);
        }
    }
}
