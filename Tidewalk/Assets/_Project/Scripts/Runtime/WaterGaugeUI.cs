using System;
using DG.Tweening;
using Tidewalk.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Tidewalk.Runtime
{
    /// <summary>
    /// Minimal vertical glass-tube water gauge HUD:
    /// animated translucent teal fill, 4 snap marks (0..3), locked range dimming,
    /// tap-or-drag snapping, and gentle deny shake on invalid water changes.
    /// </summary>
    public class WaterGaugeUI : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private RectTransform tubeArea;
        [SerializeField] private RectTransform fillRect;
        [SerializeField] private RectTransform handleRect;
        [SerializeField] private RectTransform shakeTarget;
        [SerializeField] private Image fillImage;
        [SerializeField] private Image[] snapMarks = new Image[4];
        [SerializeField] private Image handleImage;

        [Header("Styling")]
        [SerializeField] private Color activeMarkColor = new Color(1f, 1f, 1f, 0.9f);
        [SerializeField] private Color lockedMarkColor = new Color(0.55f, 0.58f, 0.65f, 0.25f);
        [SerializeField] private Color fillColorLow = new Color(0.32f, 0.72f, 0.76f, 0.78f);
        [SerializeField] private Color fillColorHigh = new Color(0.45f, 0.88f, 0.86f, 0.88f);

        private int _minWater = GridConstants.MinWaterLevel;
        private int _maxWater = GridConstants.MaxWaterLevel;
        private int _currentWater;
        private int _lastDragTarget = -1;
        private Tween _fillTween;
        private Tween _handleTween;
        private Tween _hintTween;
        private Vector2 _restPos;
        private bool _hasRestPos;

        public event Action<int> OnWaterTargetSelected;

        private void Awake()
        {
            if (shakeTarget == null)
                shakeTarget = GetComponent<RectTransform>();
            if (shakeTarget != null)
            {
                _restPos = shakeTarget.anchoredPosition;
                _hasRestPos = true;
            }
        }

        private void OnDestroy()
        {
            _fillTween?.Kill();
            _handleTween?.Kill();
            _hintTween?.Kill();
        }

        /// <summary>
        /// Pulses a warm gold highlight on a specific snap mark (0..3) for solver hints.
        /// </summary>
        public void PulseHintMark(int targetWaterLevel)
        {
            if (snapMarks == null) return;
            int idx = Mathf.Clamp(targetWaterLevel, 0, snapMarks.Length - 1);
            Image mark = snapMarks[idx];
            if (mark == null) return;

            _hintTween?.Kill();
            Color baseCol = (idx >= _minWater && idx <= _maxWater) ? activeMarkColor : lockedMarkColor;
            Color goldCol = new Color(1.0f, 0.86f, 0.36f, 1.0f);
            RectTransform rt = mark.rectTransform;

            _hintTween = DOVirtual.Float(0f, 1f, 1.8f, t =>
            {
                float wave = Mathf.Abs(Mathf.Sin(t * Mathf.PI * 3f));
                mark.color = Color.Lerp(baseCol, goldCol, wave);
                rt.localScale = new Vector3(1f + wave * 0.35f, 1f + wave * 1.4f, 1f);
            }).OnComplete(() =>
            {
                mark.color = baseCol;
                rt.localScale = Vector3.one;
            });
        }

        public void ConfigureReferences(
            RectTransform tube,
            RectTransform fill,
            RectTransform handle,
            RectTransform shake,
            Image fillImg,
            Image[] marks,
            Image handleImg)
        {
            tubeArea = tube;
            fillRect = fill;
            handleRect = handle;
            shakeTarget = shake;
            fillImage = fillImg;
            snapMarks = marks;
            handleImage = handleImg;
            if (shakeTarget != null)
            {
                _restPos = shakeTarget.anchoredPosition;
                _hasRestPos = true;
            }
        }

        public void SetRangeAndLevel(int minWater, int maxWater, int waterLevel, bool immediate = false)
        {
            _minWater = Mathf.Clamp(minWater, GridConstants.MinWaterLevel, GridConstants.MaxWaterLevel);
            _maxWater = Mathf.Clamp(maxWater, _minWater, GridConstants.MaxWaterLevel);

            if (snapMarks != null)
            {
                for (int i = 0; i < snapMarks.Length; i++)
                {
                    if (snapMarks[i] == null) continue;
                    bool allowed = i >= _minWater && i <= _maxWater;
                    snapMarks[i].color = allowed ? activeMarkColor : lockedMarkColor;
                }
            }

            SetDisplayedLevel(waterLevel, immediate);
        }

        public void SetDisplayedLevel(int waterLevel, bool immediate = false)
        {
            _currentWater = Mathf.Clamp(waterLevel, GridConstants.MinWaterLevel, GridConstants.MaxWaterLevel);
            float targetNorm = NormalizedHeight(_currentWater);
            Color targetColor = Color.Lerp(fillColorLow, fillColorHigh, _currentWater / 3f);

            _fillTween?.Kill();
            _handleTween?.Kill();

            if (immediate)
            {
                ApplyNormalizedFill(targetNorm, targetColor);
                return;
            }

            float startNorm = fillRect != null ? fillRect.anchorMax.y : targetNorm;
            Color startColor = fillImage != null ? fillImage.color : targetColor;

            _fillTween = DOVirtual.Float(0f, 1f, 0.36f, t =>
            {
                float norm = Mathf.Lerp(startNorm, targetNorm, t);
                ApplyNormalizedFill(norm, Color.Lerp(startColor, targetColor, t));
            }).SetEase(Ease.OutCubic);
        }

        public void PlayDenyShake()
        {
            if (shakeTarget == null) return;
            if (!_hasRestPos)
            {
                _restPos = shakeTarget.anchoredPosition;
                _hasRestPos = true;
            }

            shakeTarget.DOKill();
            shakeTarget.anchoredPosition = _restPos;
            DOVirtual.Float(0f, 1f, 0.28f, t =>
            {
                float decay = 1f - t;
                float x = Mathf.Sin(t * Mathf.PI * 6f) * 10f * decay;
                shakeTarget.anchoredPosition = _restPos + new Vector2(x, 0f);
            }).OnComplete(() => shakeTarget.anchoredPosition = _restPos);

            if (handleImage != null)
            {
                Color warnCol = new Color(1f, 0.62f, 0.58f, 1f);
                handleImage.color = warnCol;
                DOVirtual.Float(0f, 1f, 0.32f, t =>
                {
                    handleImage.color = Color.Lerp(warnCol, Color.white, t);
                });
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _lastDragTarget = -1;
            HandlePointer(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            HandlePointer(eventData);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _lastDragTarget = -1;
        }

        private void HandlePointer(PointerEventData eventData)
        {
            if (tubeArea == null) return;

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    tubeArea, eventData.position, eventData.pressEventCamera, out Vector2 local))
                return;

            Rect r = tubeArea.rect;
            float norm = Mathf.InverseLerp(r.yMin, r.yMax, local.y);
            int snapped = Mathf.Clamp(Mathf.RoundToInt(norm * 3f), 0, 3);

            if (snapped == _lastDragTarget)
                return;

            _lastDragTarget = snapped;
            OnWaterTargetSelected?.Invoke(snapped);
        }

        private float NormalizedHeight(int level)
        {
            // Give level 0 a gentle 14% resting water bead so the glass tube never looks empty/dead.
            return Mathf.Lerp(0.14f, 0.94f, level / 3f);
        }

        private void ApplyNormalizedFill(float norm, Color col)
        {
            if (fillRect != null)
            {
                Vector2 max = fillRect.anchorMax;
                max.y = norm;
                fillRect.anchorMax = max;
            }

            if (handleRect != null)
            {
                handleRect.anchorMin = new Vector2(0.5f, norm);
                handleRect.anchorMax = new Vector2(0.5f, norm);
                handleRect.anchoredPosition = Vector2.zero;
            }

            if (fillImage != null)
                fillImage.color = col;
        }
    }
}
