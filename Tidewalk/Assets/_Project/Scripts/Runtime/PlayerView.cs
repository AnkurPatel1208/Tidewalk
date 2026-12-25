using System;
using DG.Tweening;
using UnityEngine;

namespace Tidewalk.Runtime
{
    /// <summary>
    /// Stylized Monument-Valley traveler figure visual controller:
    /// gentle idle breathing, walk hop/bob arc, footstep callback for water ripples,
    /// and a celebratory happy hop on reaching the Goal door.
    /// </summary>
    public class PlayerView : MonoBehaviour
    {
        [SerializeField] private Transform bodyRoot;
        [SerializeField] private Transform scarfTail;
        [SerializeField] private Transform lanternOrb;
        [SerializeField] private float breatheSpeed = 1.8f;
        [SerializeField] private float breatheScale = 0.03f;
        [SerializeField] private float stepDuration = 0.24f;
        [SerializeField] private float stepHopHeight = 0.16f;

        private bool _isMoving;
        private Sequence _activeSequence;
        private Vector3 _baseScale = Vector3.one;
        private Vector3 _lanternBaseLocalPos;
        private bool _hasLanternPos;

        public bool IsMoving => _isMoving;

        public event Action<Vector3> OnFootstep;

        private void Awake()
        {
            if (bodyRoot == null)
                bodyRoot = transform;
            _baseScale = bodyRoot.localScale;
            if (lanternOrb != null)
            {
                _lanternBaseLocalPos = lanternOrb.localPosition;
                _hasLanternPos = true;
            }
        }

        private void OnDestroy()
        {
            _activeSequence?.Kill();
        }

        public void PlaceImmediate(Vector3 worldPos)
        {
            _activeSequence?.Kill();
            _isMoving = false;
            transform.position = worldPos;
            if (bodyRoot != null)
            {
                bodyRoot.localPosition = Vector3.zero;
                bodyRoot.localScale = _baseScale;
            }
        }

        public void FollowRaftHeight(float y)
        {
            Vector3 p = transform.position;
            p.y = y;
            transform.position = p;
        }

        public void PlayStep(Vector3 targetWorldPos, Action onStepComplete = null)
        {
            _activeSequence?.Kill();
            _isMoving = true;

            Vector3 dir = targetWorldPos - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.0001f)
            {
                Quaternion look = Quaternion.LookRotation(dir.normalized, Vector3.up);
                transform.DORotateQuaternion(look, stepDuration * 0.45f).SetEase(Ease.OutQuad);
            }

            _activeSequence = DOTween.Sequence();
            _activeSequence.Join(transform.DOMove(targetWorldPos, stepDuration).SetEase(Ease.InOutSine));
            if (bodyRoot != null && bodyRoot != transform)
            {
                _activeSequence.Join(bodyRoot.DOLocalMoveY(stepHopHeight, stepDuration * 0.48f).SetEase(Ease.OutQuad));
                _activeSequence.Insert(stepDuration * 0.48f, bodyRoot.DOLocalMoveY(0f, stepDuration * 0.52f).SetEase(Ease.InQuad));
                _activeSequence.Insert(0f, bodyRoot.DOScale(new Vector3(_baseScale.x * 0.94f, _baseScale.y * 1.07f, _baseScale.z * 0.94f), stepDuration * 0.35f));
                _activeSequence.Insert(stepDuration * 0.55f, bodyRoot.DOScale(_baseScale, stepDuration * 0.45f));
            }

            _activeSequence.OnComplete(() =>
            {
                _isMoving = false;
                OnFootstep?.Invoke(targetWorldPos);
                onStepComplete?.Invoke();
            });
        }

        public void PlayWinHop(Action onComplete = null)
        {
            _activeSequence?.Kill();
            _isMoving = true;

            _activeSequence = DOTween.Sequence();
            if (bodyRoot != null && bodyRoot != transform)
            {
                _activeSequence.Append(bodyRoot.DOLocalMoveY(0.36f, 0.24f).SetEase(Ease.OutQuad));
                _activeSequence.Join(bodyRoot.DOLocalRotate(new Vector3(0f, 360f, 0f), 0.48f, RotateMode.FastBeyond360).SetEase(Ease.InOutCubic));
                _activeSequence.Append(bodyRoot.DOLocalMoveY(0f, 0.24f).SetEase(Ease.InQuad));
                _activeSequence.Append(bodyRoot.DOLocalMoveY(0.18f, 0.16f).SetEase(Ease.OutQuad));
                _activeSequence.Append(bodyRoot.DOLocalMoveY(0f, 0.16f).SetEase(Ease.InQuad));
            }
            else
            {
                _activeSequence.Append(transform.DOMoveY(transform.position.y + 0.3f, 0.22f).SetLoops(2, LoopType.Yoyo));
            }

            _activeSequence.OnComplete(() =>
            {
                _isMoving = false;
                onComplete?.Invoke();
            });
        }

        public void PlayFloodWarningShake()
        {
            if (bodyRoot == null || _isMoving)
                return;

            bodyRoot.DOComplete();
            bodyRoot.DOShakePosition(0.28f, new Vector3(0.06f, 0f, 0.06f), 14, 90f, false, true);
        }

        private void Update()
        {
            float t = Time.time;

            if (scarfTail != null)
            {
                float swayX = Mathf.Sin(t * 2.2f) * (_isMoving ? 18f : 7f) + (_isMoving ? 14f : 0f);
                float swayY = Mathf.Cos(t * 1.6f) * 8f;
                scarfTail.localRotation = Quaternion.Euler(swayX, swayY, 0f);
            }

            if (lanternOrb != null && _hasLanternPos)
            {
                float bob = Mathf.Sin(t * 2.4f) * 0.018f;
                lanternOrb.localPosition = _lanternBaseLocalPos + new Vector3(0f, bob, 0f);
            }

            if (_isMoving || bodyRoot == null)
                return;

            float pulse = Mathf.Sin(t * breatheSpeed) * breatheScale;
            bodyRoot.localScale = new Vector3(_baseScale.x - pulse * 0.35f, _baseScale.y + pulse, _baseScale.z - pulse * 0.35f);
        }
    }
}
