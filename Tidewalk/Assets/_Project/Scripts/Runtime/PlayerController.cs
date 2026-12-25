using System;
using System.Collections.Generic;
using Tidewalk.Core;
using UnityEngine;

namespace Tidewalk.Runtime
{
    /// <summary>
    /// Bridges GridModel rules and PlayerView animations:
    /// runs zero-allocation BFS pathfinding, steps sequentially across tiles,
    /// locks water while walking, and rides bobbing floating rafts in LateUpdate.
    /// </summary>
    public class PlayerController : MonoBehaviour
    {
        private GridModel _model;
        private LevelVisualBuilder _visuals;
        private PlayerView _view;

        private readonly List<GridCoord> _pathBuffer = new List<GridCoord>(64);
        private int _pathIndex;
        private bool _isWalkingPath;
        private bool _hasPendingTarget;
        private GridCoord _pendingTarget;
        private RaftView _standingRaft;

        public bool IsWalking => _isWalkingPath;

        public event Action<GridCoord> OnStepCompleted;
        public event Action OnWalkStarted;
        public event Action OnWalkFinished;
        public event Action OnReachedGoal;
        public event Action<int> OnAutoWaterChanged; // TideSteps auto-shift notification
        public event Action OnMechanicStateChanged;  // Switch/Gate/Fragile visual sync

        public void Bind(GridModel model, LevelVisualBuilder visuals, PlayerView view)
        {
            _model = model;
            _visuals = visuals;
            _view = view;
            _pathBuffer.Clear();
            _pathIndex = 0;
            _isWalkingPath = false;
            _hasPendingTarget = false;
            RefreshStandingRaft();
        }

        public bool TryCommandMove(GridCoord target)
        {
            if (_model == null || _view == null || _model.HasWon)
                return false;

            if (_isWalkingPath)
            {
                // Buffer the player's latest tap to re-path cleanly at the next tile boundary.
                _hasPendingTarget = true;
                _pendingTarget = target;
                return _model.IsWalkable(target);
            }

            if (target == _model.PlayerPos)
                return false;

            if (!_model.FindPath(target, _pathBuffer))
                return false;

            _pathIndex = 0;
            _isWalkingPath = true;
            _standingRaft = null;
            _model.SetWalking(true);
            OnWalkStarted?.Invoke();
            AdvanceNextStep();
            return true;
        }

        public void CancelWalk()
        {
            _pathBuffer.Clear();
            _pathIndex = 0;
            _isWalkingPath = false;
            _hasPendingTarget = false;
            _model?.SetWalking(false);
            RefreshStandingRaft();
        }

        public void PlayFloodWarningShake()
        {
            _view?.PlayFloodWarningShake();
        }

        private void AdvanceNextStep()
        {
            if (_model == null || _view == null || _pathIndex >= _pathBuffer.Count)
            {
                FinishWalk();
                return;
            }

            GridCoord nextCoord = _pathBuffer[_pathIndex++];
            int waterBefore = _model.WaterLevel;
            uint gatesBefore = _model.GateOpenMask;
            ulong fragileBefore = _model.BrokenFragileMask;

            MoveResult res = _model.TryStepTo(nextCoord);
            if (!res.Success)
            {
                FinishWalk();
                return;
            }

            bool waterChanged = _model.WaterLevel != waterBefore;
            bool mechanicChanged = _model.GateOpenMask != gatesBefore || _model.BrokenFragileMask != fragileBefore;

            int targetTop = _model.GetTopHeight(nextCoord);
            Vector3 targetWorld = LevelMetrics.GetCellTopWorldPos(nextCoord, targetTop, _model.Width, _model.Height);

            // If stepping onto a raft, aim at its actual world Y (handles inverted & bobbing rafts cleanly).
            if (_visuals != null && _visuals.TryGetRaftView(nextCoord, out RaftView raft))
                targetWorld.y = raft.CurrentTopY;

            _view.PlayStep(targetWorld, () =>
            {
                OnStepCompleted?.Invoke(nextCoord);
                if (mechanicChanged) OnMechanicStateChanged?.Invoke();
                if (waterChanged) OnAutoWaterChanged?.Invoke(_model.WaterLevel);

                if (res.ReachedGoal)
                {
                    _isWalkingPath = false;
                    _hasPendingTarget = false;
                    _model.SetWalking(false);
                    RefreshStandingRaft();
                    _view.PlayWinHop(() => OnReachedGoal?.Invoke());
                    OnWalkFinished?.Invoke();
                    return;
                }

                // If player tapped a new tile mid-walk, re-path from here immediately.
                if (_hasPendingTarget)
                {
                    _hasPendingTarget = false;
                    GridCoord newTarget = _pendingTarget;
                    if (_model.FindPath(newTarget, _pathBuffer))
                    {
                        _pathIndex = 0;
                        AdvanceNextStep();
                        return;
                    }
                }

                AdvanceNextStep();
            });
        }

        private void FinishWalk()
        {
            _isWalkingPath = false;
            _hasPendingTarget = false;
            _model?.SetWalking(false);
            RefreshStandingRaft();
            OnWalkFinished?.Invoke();
        }

        public void RefreshStandingRaft()
        {
            _standingRaft = null;
            if (_model == null || _visuals == null) return;
            if (_visuals.TryGetRaftView(_model.PlayerPos, out RaftView raft))
                _standingRaft = raft;
        }

        private void LateUpdate()
        {
            if (_isWalkingPath || _standingRaft == null || _view == null)
                return;

            // Keep the traveler smoothly riding the floating raft deck (even during bobbing & water tweens).
            Transform bobChild = _standingRaft.transform.childCount > 0
                ? _standingRaft.transform.GetChild(0)
                : _standingRaft.transform;
            _view.FollowRaftHeight(bobChild.position.y);
        }
    }
}
