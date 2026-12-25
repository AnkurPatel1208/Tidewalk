using DG.Tweening;
using Unity.Cinemachine;
using UnityEngine;

namespace Tidewalk.Runtime
{
    /// <summary>
    /// Wraps a Cinemachine 3 orthographic isometric camera (35.264 deg pitch, 45 deg yaw).
    /// Handles dynamic framing for 3x3..8x8 grids on portrait phones/tablets,
    /// gentle idle sway, smooth start zoom-in, win zoom-out, and water-change nudge.
    /// </summary>
    public class IsometricCameraController : MonoBehaviour
    {
        [SerializeField] private CinemachineCamera virtualCamera;
        [SerializeField] private Transform swayPivot;
        [SerializeField] private float orthoPadding = 1.35f;
        [SerializeField] private float distance = 26f;

        [Header("Idle Sway")]
        [SerializeField] private float swayAngleY = 1.3f;
        [SerializeField] private float swayAngleX = 0.55f;
        [SerializeField] private float swaySpeed = 0.32f;

        [Header("Transitions")]
        [SerializeField] private float startZoomOffset = 1.4f;
        [SerializeField] private float winZoomOffset = 1.1f;
        [SerializeField] private float transitionDuration = 0.9f;

        private const float IsometricPitch = 35.264f;
        private const float IsometricYaw = 45.0f;

        private float _targetOrthoSize = 5.5f;
        private float _currentOrthoSize = 5.5f;
        private Tween _zoomTween;
        private Tween _nudgeTween;
        private Vector3 _basePivotPos;
        private bool _enableSway = true;

        public CinemachineCamera VirtualCamera => virtualCamera;
        public float TargetOrthoSize => _targetOrthoSize;

        private void Awake()
        {
            if (swayPivot == null)
                swayPivot = transform;
            _basePivotPos = swayPivot.position;
        }

        private void OnDestroy()
        {
            _zoomTween?.Kill();
            _nudgeTween?.Kill();
        }

        public void FrameGrid(int width, int height, bool animateZoomIn = true)
        {
            Bounds bounds = LevelMetrics.ComputeLevelBounds(width, height);
            _basePivotPos = bounds.center;
            swayPivot.position = _basePivotPos;
            swayPivot.rotation = Quaternion.Euler(IsometricPitch, IsometricYaw, 0f);

            if (virtualCamera != null)
            {
                virtualCamera.transform.localPosition = new Vector3(0f, 0f, -distance);
                virtualCamera.transform.localRotation = Quaternion.identity;
            }

            float aspect = Mathf.Max(0.45f, Screen.width / Mathf.Max(1f, (float)Screen.height));
            // Isometric diagonal span of width x height grid.
            float isoSpanX = (width + height) * 0.7071f * LevelMetrics.TileSize;
            float isoSpanY = (width + height) * 0.4082f * LevelMetrics.TileSize + LevelMetrics.HeightUnit * 4.5f;

            float sizeForHeight = isoSpanY * 0.5f + orthoPadding;
            float sizeForWidth = (isoSpanX * 0.5f + orthoPadding * 1.1f) / aspect;
            _targetOrthoSize = Mathf.Max(3.6f, Mathf.Max(sizeForHeight, sizeForWidth));

            _zoomTween?.Kill();
            if (animateZoomIn)
            {
                SetOrthoSize(_targetOrthoSize + startZoomOffset);
                _zoomTween = DOVirtual.Float(_currentOrthoSize, _targetOrthoSize, transitionDuration, SetOrthoSize)
                    .SetEase(Ease.OutCubic);
            }
            else
            {
                SetOrthoSize(_targetOrthoSize);
            }
        }

        public void PlayWinZoomOut()
        {
            _zoomTween?.Kill();
            _zoomTween = DOVirtual.Float(_currentOrthoSize, _targetOrthoSize + winZoomOffset, 1.1f, SetOrthoSize)
                .SetEase(Ease.InOutSine);
        }

        public void PlayWaterNudge(int directionSign)
        {
            if (swayPivot == null) return;
            _nudgeTween?.Kill();
            float offset = Mathf.Clamp(directionSign, -1, 1) * 0.08f;
            _nudgeTween = DOVirtual.Float(0f, 1f, 0.34f, t =>
            {
                float wave = Mathf.Sin(t * Mathf.PI);
                swayPivot.position = _basePivotPos + Vector3.up * (offset * wave);
            }).SetEase(Ease.OutQuad).OnComplete(() => swayPivot.position = _basePivotPos);
        }

        public void SetSwayEnabled(bool enabled) => _enableSway = enabled;

        private void SetOrthoSize(float size)
        {
            _currentOrthoSize = size;
            if (virtualCamera == null) return;

            var lens = virtualCamera.Lens;
            lens.ModeOverride = LensSettings.OverrideModes.Orthographic;
            lens.OrthographicSize = size;
            lens.NearClipPlane = 0.1f;
            lens.FarClipPlane = 120f;
            virtualCamera.Lens = lens;
        }

        private void Update()
        {
            if (!_enableSway || swayPivot == null)
                return;

            float t = Time.time * swaySpeed;
            float dx = Mathf.Sin(t * 0.85f) * swayAngleX;
            float dy = Mathf.Sin(t) * swayAngleY;
            swayPivot.rotation = Quaternion.Euler(IsometricPitch + dx, IsometricYaw + dy, 0f);
        }
    }
}
