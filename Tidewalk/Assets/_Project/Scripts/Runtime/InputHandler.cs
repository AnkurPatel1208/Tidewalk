using System;
using System.Collections.Generic;
using Tidewalk.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Tidewalk.Runtime
{
    /// <summary>
    /// Wraps Unity's new Input System (TidewalkInputActions.inputactions).
    /// Handles tap-to-raycast tiles (ignoring clicks over UI), drag threshold,
    /// and keyboard shortcuts (W/E/Up, S/Q/Down, R, H, Esc) for Editor testing.
    /// Zero per-frame heap allocations.
    /// </summary>
    public class InputHandler : MonoBehaviour
    {
        [SerializeField] private InputActionAsset inputActions;
        [SerializeField] private Camera raycastCamera;
        [SerializeField] private LayerMask tileLayerMask = ~0;
        [SerializeField] private float tapMaxDragPixels = 28f;

        private InputAction _tapPosAction;
        private InputAction _tapPressAction;
        private InputAction _waterUpAction;
        private InputAction _waterDownAction;
        private InputAction _restartAction;
        private InputAction _hintAction;
        private InputAction _pauseAction;

        private Vector2 _pressStartPos;
        private bool _pointerDownOnWorld;
        private bool _isEnabled = true;

        private readonly List<RaycastResult> _uiHits = new List<RaycastResult>(8);
        private PointerEventData _pointerEventData;

        public event Action<GridCoord> OnTileTapped;
        public event Action<int> OnWaterStepKey;
        public event Action OnRestartPressed;
        public event Action OnHintPressed;
        public event Action OnPausePressed;

        public void Configure(InputActionAsset actions, Camera cam)
        {
            inputActions = actions;
            raycastCamera = cam;
        }

        public void SetGameplayEnabled(bool enabled)
        {
            _isEnabled = enabled;
            if (!enabled) _pointerDownOnWorld = false;
        }

        private void Awake()
        {
            if (raycastCamera == null)
                raycastCamera = Camera.main;

            BindActions();
        }

        private void OnEnable()
        {
            if (_tapPosAction == null) BindActions();
            inputActions?.FindActionMap("Gameplay")?.Enable();

            if (_tapPressAction != null)
            {
                _tapPressAction.started += HandlePressStarted;
                _tapPressAction.canceled += HandlePressCanceled;
            }
            if (_waterUpAction != null) _waterUpAction.performed += HandleWaterUp;
            if (_waterDownAction != null) _waterDownAction.performed += HandleWaterDown;
            if (_restartAction != null) _restartAction.performed += HandleRestart;
            if (_hintAction != null) _hintAction.performed += HandleHint;
            if (_pauseAction != null) _pauseAction.performed += HandlePause;
        }

        private void OnDisable()
        {
            if (_tapPressAction != null)
            {
                _tapPressAction.started -= HandlePressStarted;
                _tapPressAction.canceled -= HandlePressCanceled;
            }
            if (_waterUpAction != null) _waterUpAction.performed -= HandleWaterUp;
            if (_waterDownAction != null) _waterDownAction.performed -= HandleWaterDown;
            if (_restartAction != null) _restartAction.performed -= HandleRestart;
            if (_hintAction != null) _hintAction.performed -= HandleHint;
            if (_pauseAction != null) _pauseAction.performed -= HandlePause;

            inputActions?.FindActionMap("Gameplay")?.Disable();
        }

        private void BindActions()
        {
            if (inputActions == null) return;
            var map = inputActions.FindActionMap("Gameplay", throwIfNotFound: false);
            if (map == null) return;

            _tapPosAction = map.FindAction("TapPosition", false);
            _tapPressAction = map.FindAction("TapPress", false);
            _waterUpAction = map.FindAction("WaterUp", false);
            _waterDownAction = map.FindAction("WaterDown", false);
            _restartAction = map.FindAction("Restart", false);
            _hintAction = map.FindAction("Hint", false);
            _pauseAction = map.FindAction("Pause", false);
        }

        private void HandlePressStarted(InputAction.CallbackContext ctx)
        {
            if (!_isEnabled || _tapPosAction == null) return;

            _pressStartPos = _tapPosAction.ReadValue<Vector2>();
            _pointerDownOnWorld = !IsScreenPointOverUI(_pressStartPos);
        }

        private void HandlePressCanceled(InputAction.CallbackContext ctx)
        {
            if (!_isEnabled || !_pointerDownOnWorld || _tapPosAction == null)
            {
                _pointerDownOnWorld = false;
                return;
            }

            _pointerDownOnWorld = false;
            Vector2 endPos = _tapPosAction.ReadValue<Vector2>();
            if ((endPos - _pressStartPos).sqrMagnitude > tapMaxDragPixels * tapMaxDragPixels)
                return;

            TryRaycastTile(endPos);
        }

        private void TryRaycastTile(Vector2 screenPos)
        {
            if (raycastCamera == null)
                raycastCamera = Camera.main;
            if (raycastCamera == null) return;

            Ray ray = raycastCamera.ScreenPointToRay(screenPos);
            if (Physics.Raycast(ray, out RaycastHit hit, 150f, tileLayerMask))
            {
                TileView tile = hit.collider.GetComponentInParent<TileView>();
                if (tile != null)
                {
                    OnTileTapped?.Invoke(tile.Coord);
                }
            }
        }

        private bool IsScreenPointOverUI(Vector2 screenPos)
        {
            EventSystem es = EventSystem.current;
            if (es == null) return false;

            if (_pointerEventData == null)
                _pointerEventData = new PointerEventData(es);

            _pointerEventData.position = screenPos;
            _uiHits.Clear();
            es.RaycastAll(_pointerEventData, _uiHits);
            return _uiHits.Count > 0;
        }

        private void HandleWaterUp(InputAction.CallbackContext ctx)
        {
            if (_isEnabled) OnWaterStepKey?.Invoke(1);
        }

        private void HandleWaterDown(InputAction.CallbackContext ctx)
        {
            if (_isEnabled) OnWaterStepKey?.Invoke(-1);
        }

        private void HandleRestart(InputAction.CallbackContext ctx)
        {
            if (_isEnabled) OnRestartPressed?.Invoke();
        }

        private void HandleHint(InputAction.CallbackContext ctx)
        {
            if (_isEnabled) OnHintPressed?.Invoke();
        }

        private void HandlePause(InputAction.CallbackContext ctx)
        {
            OnPausePressed?.Invoke();
        }
    }
}
