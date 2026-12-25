using System.Collections.Generic;
using NUnit.Framework;
using Tidewalk.Core;
using UnityEngine;

namespace Tidewalk.Tests.EditMode
{
    [TestFixture]
    public class GridModelTests
    {
        private static LevelData MakeLineLevel(int width, int startWater = 0)
        {
            LevelData level = LevelData.CreateEmpty(width, 1, "test_line");
            level.startWater = startWater;
            level.SetCell(0, 0, CellData.Start(GridConstants.DefaultAnchorHeight));
            level.SetCell(width - 1, 0, CellData.Goal(GridConstants.DefaultAnchorHeight));
            return level;
        }

        private static LevelData MakeRaftLiftPuzzle()
        {
            // Flush-only (MaxStepHeightDiff = 0):
            // 5x1: Start(h=2) -- Raft -- Stone(h=3) -- Raft -- Goal(h=4), startWater = 1
            // At w=1: Start=2, Raft1=2 (flush OK), Stone=3 (blocked!)
            // At w=2: Raft1=3 (flush OK, Start flooded!), Stone=3, Raft2=3 (flush OK)
            // At w=3: Raft2=4 (flush OK), Goal=4 (flush OK) -> WIN
            LevelData level = LevelData.CreateEmpty(5, 1, "test_raft_lift");
            level.startWater = 1;
            level.SetCell(0, 0, CellData.Start(2));
            level.SetCell(1, 0, CellData.Raft());
            level.SetCell(2, 0, CellData.Stone(3));
            level.SetCell(3, 0, CellData.Raft());
            level.SetCell(4, 0, CellData.Goal(4));
            return level;
        }

        // --- Validation ---

        [Test]
        public void Validate_ValidLevel_ReturnsTrue()
        {
            LevelData level = MakeRaftLiftPuzzle();
            Assert.IsTrue(GridModel.Validate(level, out string error), error);
            Assert.IsNull(error);
        }

        [Test]
        public void Validate_MissingStartOrGoal_ReturnsFalse()
        {
            LevelData noStart = LevelData.CreateEmpty(3, 3);
            noStart.SetCell(2, 2, CellData.Goal());
            Assert.IsFalse(GridModel.Validate(noStart, out _));

            LevelData noGoal = LevelData.CreateEmpty(3, 3);
            noGoal.SetCell(0, 0, CellData.Start());
            Assert.IsFalse(GridModel.Validate(noGoal, out _));
        }

        [Test]
        public void Validate_DuplicateStart_ReturnsFalse()
        {
            LevelData level = LevelData.CreateEmpty(3, 1);
            level.SetCell(0, 0, CellData.Start());
            level.SetCell(1, 0, CellData.Start());
            level.SetCell(2, 0, CellData.Goal());
            Assert.IsFalse(GridModel.Validate(level, out _));
        }

        [Test]
        public void Validate_StoneHeightOutOfRange_ReturnsFalse()
        {
            LevelData level = MakeLineLevel(3);
            level.SetCell(1, 0, CellData.Stone(0));
            Assert.IsFalse(GridModel.Validate(level, out _));

            level.SetCell(1, 0, CellData.Stone(5));
            Assert.IsFalse(GridModel.Validate(level, out _));
        }

        [Test]
        public void Validate_FloodedStartAtStartWater_ReturnsFalse()
        {
            LevelData level = MakeLineLevel(3, startWater: 2);
            level.SetCell(0, 0, CellData.Start(2)); // h == w => flooded
            Assert.IsFalse(GridModel.Validate(level, out _));
        }

        [Test]
        public void Validate_InvalidWaterRange_ReturnsFalse()
        {
            LevelData level = MakeLineLevel(3);
            level.minWater = 3;
            level.maxWater = 1;
            Assert.IsFalse(GridModel.Validate(level, out _));
        }

        // --- Walkability & Height Rules ---

        [Test]
        public void Stone_WalkableOnlyWhenHeightGreaterThanWater()
        {
            LevelData level = MakeLineLevel(4, startWater: 0);
            level.SetCell(1, 0, CellData.Stone(2));
            level.SetCell(2, 0, CellData.Stone(4));
            var model = new GridModel(level);

            Assert.IsTrue(model.IsWalkableAtWater(new GridCoord(1, 0), 0));
            Assert.IsTrue(model.IsWalkableAtWater(new GridCoord(1, 0), 1));
            Assert.IsFalse(model.IsWalkableAtWater(new GridCoord(1, 0), 2));
            Assert.IsFalse(model.IsWalkableAtWater(new GridCoord(1, 0), 3));

            // h=4 never floods even at max water (3)
            Assert.IsTrue(model.IsWalkableAtWater(new GridCoord(2, 0), 3));
        }

        [Test]
        public void EmptyAndPillar_AreNeverWalkable()
        {
            LevelData level = MakeLineLevel(4);
            level.SetCell(1, 0, CellData.Empty());
            level.SetCell(2, 0, CellData.Pillar(2));
            var model = new GridModel(level);

            for (int w = GridConstants.MinWaterLevel; w <= GridConstants.MaxWaterLevel; w++)
            {
                Assert.IsFalse(model.IsWalkableAtWater(new GridCoord(1, 0), w));
                Assert.IsFalse(model.IsWalkableAtWater(new GridCoord(2, 0), w));
            }
        }

        [Test]
        public void Raft_AlwaysWalkable_AndFloatsAtWaterPlusOne()
        {
            LevelData level = MakeRaftLiftPuzzle();
            var model = new GridModel(level);

            for (int w = 0; w <= 3; w++)
            {
                Assert.IsTrue(model.IsWalkableAtWater(new GridCoord(1, 0), w));
                Assert.AreEqual(w + 1, model.GetTopHeightAt(new GridCoord(1, 0), w));
            }
        }

        [Test]
        public void Step_RejectsAnyHeightDifference()
        {
            LevelData level = MakeLineLevel(3);
            level.SetCell(0, 0, CellData.Start(4));
            level.SetCell(1, 0, CellData.Stone(3)); // diff = 1 -> blocked when MaxStepHeightDiff = 0!
            var model = new GridModel(level);

            MoveResult res = model.TryStep(Direction.East);
            Assert.IsFalse(res.Success);
            Assert.AreEqual(MoveFailureReason.HeightDiffTooLarge, res.FailureReason);
            Assert.AreEqual(new GridCoord(0, 0), model.PlayerPos);
        }

        [Test]
        public void ConfigurableGoalHeight_CanRequireDrainingWater()
        {
            // Goal at h=2: flooded at w=3, reachable once drained to w=1 (Raft top = 2 flush with Goal!).
            LevelData level = MakeLineLevel(3, startWater: 3);
            level.SetCell(0, 0, CellData.Start(4));
            level.SetCell(1, 0, CellData.Raft()); // top = 4 at w=3 (flush with Start), top = 2 at w=1 (flush with Goal)
            level.SetCell(2, 0, CellData.Goal(2));
            var model = new GridModel(level);

            Assert.IsFalse(model.IsWalkable(model.GoalPos));
            Assert.IsTrue(model.TryStep(Direction.East).Success); // Onto Raft at w=3 (flush with Start=4)
            Assert.IsFalse(model.TryStep(Direction.East).Success); // Goal flooded

            Assert.IsTrue(model.TrySetWaterLevel(1).Success); // Drain to w=1 -> Raft top=2, Goal top=2
            Assert.IsTrue(model.IsWalkable(model.GoalPos));
            MoveResult win = model.TryStep(Direction.East);
            Assert.IsTrue(win.Success);
            Assert.IsTrue(win.ReachedGoal);
            Assert.IsTrue(model.HasWon);
        }

        // --- Water Control Rules ---

        [Test]
        public void WaterChange_BlockedWhileWalking()
        {
            var model = new GridModel(MakeRaftLiftPuzzle());
            model.SetWalking(true);

            WaterChangeResult res = model.TrySetWaterLevel(2);
            Assert.IsFalse(res.Success);
            Assert.AreEqual(WaterChangeFailureReason.PlayerWalking, res.FailureReason);
            Assert.AreEqual(1, model.WaterLevel);
        }

        [Test]
        public void WaterChange_BlockedWhenItWouldFloodPlayerStone()
        {
            // Start is h=2 at w=1: rising to w=2 floods Start!
            var model = new GridModel(MakeRaftLiftPuzzle());

            WaterChangeResult fail = model.TrySetWaterLevel(2);
            Assert.IsFalse(fail.Success);
            Assert.AreEqual(WaterChangeFailureReason.WouldFloodPlayer, fail.FailureReason);
            Assert.AreEqual(1, model.WaterLevel);

            WaterChangeResult ok = model.TrySetWaterLevel(0);
            Assert.IsTrue(ok.Success);
            Assert.AreEqual(0, model.WaterLevel);
        }

        [Test]
        public void WaterChange_RespectsLockedWaterRange()
        {
            LevelData level = MakeRaftLiftPuzzle();
            level.minWater = 0;
            level.maxWater = 1;
            level.mechanics |= MechanicFlags.LockedWaterRange;
            var model = new GridModel(level);

            Assert.IsTrue(model.TryStep(Direction.East).Success); // Raft at w=1 (flush with Start=2)
            WaterChangeResult locked = model.TrySetWaterLevel(2);
            Assert.IsFalse(locked.Success);
            Assert.AreEqual(WaterChangeFailureReason.LockedByLevelRange, locked.FailureReason);
        }

        [Test]
        public void WaterChange_AllowedOnRaftEvenWhenPreviousStoneFloods()
        {
            var model = new GridModel(MakeRaftLiftPuzzle());

            Assert.IsTrue(model.TryStep(Direction.East).Success); // Onto Raft1 (top=2)
            Assert.IsTrue(model.TrySetWaterLevel(2).Success); // Raft1 floats to 3; Start(h=2) floods
            Assert.IsTrue(model.IsFlooded(model.StartPos));
            Assert.AreEqual(3, model.GetTopHeight(model.PlayerPos));

            // Stepping back onto flooded Start fails
            Assert.IsFalse(model.TryStep(Direction.West).Success);

            // Stepping forward to Stone(3), Raft2(3), lift to w=3 (top=4), then Goal(4) wins
            Assert.IsTrue(model.TryStep(Direction.East).Success); // Stone(3)
            Assert.IsTrue(model.TryStep(Direction.East).Success); // Raft2(top=3)
            Assert.IsTrue(model.TrySetWaterLevel(3).Success);     // Raft2 floats to 4
            MoveResult win = model.TryStep(Direction.East);       // Goal(4)
            Assert.IsTrue(win.Success);
            Assert.IsTrue(win.ReachedGoal);
            Assert.IsTrue(model.HasWon);
        }

        // --- BFS Pathfinding ---

        [Test]
        public void FindPath_ComputesShortestDetourAroundObstacle()
        {
            // 3x3 grid:
            // (0,2)=S(4) (1,2)=Pillar (2,2)=G(4)
            // (0,1)=S(4) (1,1)=Empty  (2,1)=S(4)
            // (0,0)=S(4) (1,0)=S(4)   (2,0)=S(4)
            // Shortest path: (0,2)->(0,1)->(0,0)->(1,0)->(2,0)->(2,1)->(2,2) => length 6
            LevelData level = LevelData.CreateEmpty(3, 3, "test_detour");
            for (int y = 0; y < 3; y++)
                for (int x = 0; x < 3; x++)
                    level.SetCell(x, y, CellData.Stone(4));

            level.SetCell(0, 2, CellData.Start(4));
            level.SetCell(1, 2, CellData.Pillar(4));
            level.SetCell(1, 1, CellData.Empty());
            level.SetCell(2, 2, CellData.Goal(4));

            var model = new GridModel(level);
            var path = new List<GridCoord>(16);

            bool found = model.FindPath(model.GoalPos, path);
            Assert.IsTrue(found);
            Assert.AreEqual(6, path.Count);
            Assert.AreEqual(new GridCoord(0, 1), path[0]);
            Assert.AreEqual(model.GoalPos, path[path.Count - 1]);
            Assert.IsFalse(path.Contains(model.StartPos));

            // Walk full path
            Assert.IsTrue(model.TryMoveTo(model.GoalPos, path));
            Assert.IsTrue(model.HasWon);
        }

        [Test]
        public void FindPath_ReturnsFalseWhenBlockedByFloodOrHeight()
        {
            var model = new GridModel(MakeRaftLiftPuzzle());
            var path = new List<GridCoord>(8);

            // At w=0, Raft top=1 cannot step onto Stone(3)
            Assert.IsFalse(model.FindPath(model.GoalPos, path));
            Assert.AreEqual(0, path.Count);
        }

        [Test]
        public void Reset_RestoresInitialStateAndCounters()
        {
            var model = new GridModel(MakeRaftLiftPuzzle());
            model.TryStep(Direction.East);
            model.TrySetWaterLevel(2);
            model.TryStep(Direction.East);
            model.TryStep(Direction.East);
            model.TrySetWaterLevel(3);
            model.TryStep(Direction.East);
            Assert.IsTrue(model.HasWon);
            Assert.AreEqual(6, model.TotalActionCount);

            model.Reset();
            Assert.IsFalse(model.HasWon);
            Assert.AreEqual(model.StartPos, model.PlayerPos);
            Assert.AreEqual(1, model.WaterLevel);
            Assert.AreEqual(0, model.MoveCount);
            Assert.AreEqual(0, model.WaterChangeCount);
        }

        // --- Snapshot & Serialization ---

        [Test]
        public void Snapshot_RoundTripsStateAndSupportsValueEquality()
        {
            var model = new GridModel(MakeRaftLiftPuzzle());
            GridState initial = model.GetSnapshot();

            model.TryStep(Direction.East);
            model.TrySetWaterLevel(2);
            GridState mid = model.GetSnapshot();
            Assert.AreNotEqual(initial, mid);
            Assert.AreNotEqual(initial.GetHashCode(), mid.GetHashCode());

            model.RestoreSnapshot(initial);
            Assert.AreEqual(initial, model.GetSnapshot());
            Assert.AreEqual(model.StartPos, model.PlayerPos);
            Assert.AreEqual(1, model.WaterLevel);
        }

        [Test]
        public void JsonRoundTrip_PreservesLevelDataExactly()
        {
            LevelData original = MakeRaftLiftPuzzle();
            original.parMoves = 4;
            original.displayName = "Raft Lift";
            string json = JsonUtility.ToJson(original);
            LevelData loaded = JsonUtility.FromJson<LevelData>(json);

            Assert.IsTrue(GridModel.Validate(loaded, out string error), error);
            Assert.AreEqual(original.levelId, loaded.levelId);
            Assert.AreEqual(original.width, loaded.width);
            Assert.AreEqual(original.height, loaded.height);
            Assert.AreEqual(original.parMoves, loaded.parMoves);
            Assert.AreEqual(original.cells.Length, loaded.cells.Length);
            Assert.AreEqual(CellType.Raft, loaded.GetCell(1, 0).type);
            Assert.AreEqual(3, loaded.GetCell(2, 0).height);
        }

        // --- Phase 7 Mechanic Hooks Verification ---

        [Test]
        public void InvertedRaft_RisesOppositeToWaterLevel()
        {
            LevelData level = MakeLineLevel(3);
            level.mechanics |= MechanicFlags.LinkedRaftPairs;
            level.SetCell(1, 0, CellData.Raft(isInverted: true));
            var model = new GridModel(level);

            Assert.AreEqual(4, model.GetTopHeightAt(new GridCoord(1, 0), 0));
            Assert.AreEqual(3, model.GetTopHeightAt(new GridCoord(1, 0), 1));
            Assert.AreEqual(2, model.GetTopHeightAt(new GridCoord(1, 0), 2));
            Assert.AreEqual(1, model.GetTopHeightAt(new GridCoord(1, 0), 3));
        }

        [Test]
        public void FragileTile_CollapsesAfterLeaving()
        {
            LevelData level = MakeLineLevel(3);
            level.mechanics |= MechanicFlags.FragileTiles;
            CellData fragile = CellData.Stone(4);
            fragile.isFragile = true;
            level.SetCell(1, 0, fragile);
            var model = new GridModel(level);

            Assert.IsTrue(model.TryStep(Direction.East).Success); // onto fragile
            Assert.IsTrue(model.IsWalkable(new GridCoord(1, 0)));
            Assert.IsTrue(model.TryStep(Direction.East).Success); // off fragile onto goal
            Assert.IsFalse(model.IsWalkable(new GridCoord(1, 0)));
        }

        [Test]
        public void SwitchAndGate_TogglesGateOpenMask()
        {
            LevelData level = MakeLineLevel(4);
            level.mechanics |= MechanicFlags.SwitchGates;
            CellData sw = CellData.Stone(4);
            sw.isSwitch = true;
            sw.groupId = 0;
            CellData gate = CellData.Stone(4);
            gate.isGate = true;
            gate.groupId = 0;
            gate.gateStartsOpen = false;
            level.SetCell(1, 0, sw);
            level.SetCell(2, 0, gate);
            var model = new GridModel(level);

            Assert.IsFalse(model.IsWalkable(new GridCoord(2, 0)));
            Assert.IsTrue(model.TryStep(Direction.East).Success); // step on switch
            Assert.IsTrue(model.IsWalkable(new GridCoord(2, 0)));
        }

        [Test]
        public void OneWayTile_BlocksWrongEntryAndReverseExit()
        {
            LevelData level = MakeLineLevel(3);
            level.mechanics |= MechanicFlags.OneWayTiles;
            CellData arrowEast = CellData.Stone(4);
            arrowEast.oneWayDir = Direction.East;
            level.SetCell(1, 0, arrowEast);
            var model = new GridModel(level);

            Assert.IsTrue(model.TryStep(Direction.East).Success); // enters moving East -> OK
            Assert.IsFalse(model.TryStep(Direction.West).Success); // cannot reverse back West
            Assert.IsTrue(model.TryStep(Direction.East).Success); // exits East to Goal -> OK
        }

        [Test]
        public void RotatingStair_RestrictsMovementToCurrentAxis()
        {
            LevelData level = MakeLineLevel(3);
            level.mechanics |= MechanicFlags.RotatingStairs;
            CellData stair = CellData.Stone(4);
            stair.isRotatingStair = true;
            stair.stairStartsEastWest = false; // starts N/S
            level.SetCell(1, 0, stair);
            var model = new GridModel(level);

            Assert.IsFalse(model.TryStep(Direction.East).Success); // blocked: stair faces N/S
            Assert.IsTrue(model.TryRotateStair(new GridCoord(1, 0))); // rotate to E/W
            Assert.IsTrue(model.TryStep(Direction.East).Success); // allowed now
            Assert.IsTrue(model.TryStep(Direction.East).Success);
        }

        [Test]
        public void MovingRailRaft_CarriesPlayerToNextStop()
        {
            LevelData level = MakeLineLevel(4, startWater: 3); // Flush Raft top = 4 matching Start(4) and Goal(4)
            level.mechanics |= MechanicFlags.MovingRaftRails;
            level.rails = new[]
            {
                new RailDef
                {
                    railId = 0,
                    stops = new[] { new GridCoord(1, 0), new GridCoord(2, 0) },
                    startStopIndex = 0
                }
            };
            var model = new GridModel(level);

            Assert.IsFalse(model.IsWalkable(new GridCoord(2, 0)));
            Assert.IsTrue(model.IsWalkable(new GridCoord(1, 0)));
            Assert.IsTrue(model.TryStep(Direction.East).Success); // onto rail raft at (1,0)
            Assert.IsTrue(model.TryAdvanceRail(0)); // moves raft & player to (2,0)
            Assert.AreEqual(new GridCoord(2, 0), model.PlayerPos);
            Assert.IsTrue(model.TryStep(Direction.East).Success); // onto Goal (3,0)
            Assert.IsTrue(model.HasWon);
        }

        [Test]
        public void TideSteps_AutoAdvancesWaterEveryNIntervals()
        {
            LevelData level = MakeLineLevel(5, startWater: 0);
            level.mechanics |= MechanicFlags.TideSteps;
            level.tideStepInterval = 2;
            level.tideStartsRising = true;
            level.SetCell(1, 0, CellData.Stone(4));
            level.SetCell(2, 0, CellData.Stone(4));
            level.SetCell(3, 0, CellData.Stone(4));
            var model = new GridModel(level);

            Assert.IsTrue(model.TryStep(Direction.East).Success);
            Assert.AreEqual(0, model.WaterLevel);
            Assert.IsTrue(model.TryStep(Direction.East).Success); // 2nd move triggers tide!
            Assert.AreEqual(1, model.WaterLevel);
        }
    }
}
