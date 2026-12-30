using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using Tidewalk.Core;
using UnityEngine;

namespace Tidewalk.Tests.EditMode
{
    [TestFixture]
    public class LevelSolverTests
    {
        private const string ManifestPath = "Assets/_Project/Resources/Levels/campaign_manifest.json";
        private const string LevelsDir = "Assets/_Project/Resources/Levels";

        [Test]
        public void Solver_SolvesRaftLiftPuzzle_WithExactOptimalPar()
        {
            // Flush-only (MaxStepHeightDiff = 0):
            // Start(2) -> Raft1(2) -> Water(2) -> Stone(3) -> Raft2(3) -> Water(3) -> Goal(4) = 6 actions
            LevelData level = LevelData.CreateEmpty(5, 1, "raft_lift");
            level.startWater = 1;
            level.SetCell(0, 0, CellData.Start(2));
            level.SetCell(1, 0, CellData.Raft());
            level.SetCell(2, 0, CellData.Stone(3));
            level.SetCell(3, 0, CellData.Raft());
            level.SetCell(4, 0, CellData.Goal(4));

            SolveResult res = LevelSolver.Solve(level, checkWalkOnly: true);
            Assert.IsTrue(res.Solvable);
            Assert.AreEqual(6, res.MinActions);
            Assert.AreEqual(2, res.WaterChanges);
            Assert.IsFalse(res.WalkOnlySolvable);
        }

        [Test]
        public void Solver_DetectsUnsolvableLevel()
        {
            LevelData level = LevelData.CreateEmpty(3, 1, "unsolvable");
            level.SetCell(0, 0, CellData.Start(4));
            level.SetCell(1, 0, CellData.Empty());
            level.SetCell(2, 0, CellData.Goal(4));

            SolveResult res = LevelSolver.Solve(level);
            Assert.IsFalse(res.Solvable);
        }

        [Test]
        public void Solver_FlagsWalkOnlyLevel()
        {
            LevelData level = LevelData.CreateEmpty(3, 1, "walk_only");
            level.SetCell(0, 0, CellData.Start(4));
            level.SetCell(1, 0, CellData.Stone(4));
            level.SetCell(2, 0, CellData.Goal(4));

            SolveResult res = LevelSolver.Solve(level, checkWalkOnly: true);
            Assert.IsTrue(res.Solvable);
            Assert.IsTrue(res.WalkOnlySolvable);
            Assert.AreEqual(2, res.MinActions);
        }

        [Test]
        public void Solver_SolvesFromMidLevelState_ForHintSystem()
        {
            LevelData level = LevelData.CreateEmpty(4, 1, "hint_test");
            level.startWater = 1;
            level.SetCell(0, 0, CellData.Start(2));
            level.SetCell(1, 0, CellData.Raft());
            level.SetCell(2, 0, CellData.Stone(3));
            level.SetCell(3, 0, CellData.Goal(3));

            var model = new GridModel(level);
            Assert.IsTrue(model.TryStep(Direction.East).Success); // Now on Raft at w=1 (top=2)

            SolveResult hint = LevelSolver.SolveFromCurrentState(model);
            Assert.IsTrue(hint.Solvable);
            Assert.AreEqual(3, hint.MinActions); // Water(2) -> Stone(3) -> Goal(3)
            Assert.AreEqual(SolverActionType.SetWater, hint.Solution[0].Type);
            Assert.AreEqual(2, hint.Solution[0].TargetValue); // Must be exactly 2 (flush with Stone(3)!)
        }

        [Test]
        public void Solver_SolvesRotatingStairAndSwitchGate()
        {
            // Start(4) -> Stair(N/S) -> Switch(group 0) -> Gate(group 0, closed) -> Goal(4)
            LevelData level = LevelData.CreateEmpty(5, 1, "combo_mech");
            level.mechanics = MechanicFlags.RotatingStairs | MechanicFlags.SwitchGates;
            level.SetCell(0, 0, CellData.Start(4));
            CellData stair = CellData.Stone(4);
            stair.isRotatingStair = true;
            stair.stairStartsEastWest = false;
            level.SetCell(1, 0, stair);
            CellData sw = CellData.Stone(4);
            sw.isSwitch = true;
            sw.groupId = 0;
            level.SetCell(2, 0, sw);
            CellData gate = CellData.Stone(4);
            gate.isGate = true;
            gate.groupId = 0;
            gate.gateStartsOpen = false;
            level.SetCell(3, 0, gate);
            level.SetCell(4, 0, CellData.Goal(4));

            SolveResult res = LevelSolver.Solve(level);
            Assert.IsTrue(res.Solvable);
            Assert.AreEqual(1, res.StairRotations);
            Assert.AreEqual(1, res.SwitchesToggled);
            Assert.AreEqual(5, res.MinActions);
        }

        [Test]
        public void Solver_SolvesMovingRailRaft()
        {
            LevelData level = LevelData.CreateEmpty(4, 1, "rail_solve");
            level.startWater = 3; // Flush Raft top = 4 matching Start(4) and Goal(4)
            level.mechanics = MechanicFlags.MovingRaftRails;
            level.SetCell(0, 0, CellData.Start(4));
            level.SetCell(3, 0, CellData.Goal(4));
            level.rails = new[]
            {
                new RailDef
                {
                    railId = 0,
                    stops = new[] { new GridCoord(1, 0), new GridCoord(2, 0) },
                    startStopIndex = 0
                }
            };

            SolveResult res = LevelSolver.Solve(level);
            Assert.IsTrue(res.Solvable);
            Assert.AreEqual(1, res.RailAdvances);
            Assert.AreEqual(3, res.MinActions);
        }

        [Test]
        public void Tutorials_AllTenAreValidAndSolvable()
        {
            LevelData[] tutorials = TutorialLevelFactory.CreateAllTutorials();
            Assert.AreEqual(10, tutorials.Length);

            for (int i = 0; i < tutorials.Length; i++)
            {
                Assert.IsTrue(GridModel.Validate(tutorials[i], out string err), $"{tutorials[i].levelId}: {err}");
                SolveResult res = LevelSolver.Solve(tutorials[i], maxStates: 30000, checkWalkOnly: true);
                Assert.IsTrue(res.Solvable, $"Tutorial {tutorials[i].levelId} must be solvable.");
                Assert.AreEqual(res.MinActions, tutorials[i].parMoves);

                // Tutorials 3..10 must require water manipulation!
                if (i >= 2)
                {
                    Assert.IsFalse(res.WalkOnlySolvable, $"Tutorial {tutorials[i].levelId} should require changing water.");
                    Assert.GreaterOrEqual(res.WaterChanges, 1);
                }
            }
        }

        [Test]
        public void ExportedCampaign_All200LevelsValidUniqueAndSolvable()
        {
            Assert.IsTrue(File.Exists(ManifestPath), $"Missing {ManifestPath}. Run Tidewalk -> Generate 200 Levels & Report.");
            CampaignManifest manifest = JsonUtility.FromJson<CampaignManifest>(File.ReadAllText(ManifestPath));

            Assert.AreEqual(10, manifest.worlds.Length);
            Assert.AreEqual(200, manifest.totalLevels);

            var ids = new HashSet<string>();
            int verified = 0;

            foreach (WorldManifestEntry world in manifest.worlds)
            {
                Assert.AreEqual(20, world.levelIds.Length, $"World {world.worldId} should have 20 levels.");
                for (int i = 0; i < world.levelIds.Length; i++)
                {
                    string id = world.levelIds[i];
                    Assert.IsTrue(ids.Add(id), $"Duplicate levelId: {id}");

                    string filePath = $"{LevelsDir}/{id}.json";
                    Assert.IsTrue(File.Exists(filePath), $"Missing level JSON: {filePath}");

                    LevelData level = JsonUtility.FromJson<LevelData>(File.ReadAllText(filePath));
                    Assert.IsTrue(GridModel.Validate(level, out string err), $"{id} invalid: {err}");

                    SolveResult solve = LevelSolver.Solve(level, maxStates: 50000, checkWalkOnly: true);
                    Assert.IsTrue(solve.Solvable, $"{id} is NOT solvable!");
                    Assert.AreEqual(solve.MinActions, level.parMoves, $"{id} parMoves mismatch.");
                    Assert.GreaterOrEqual(level.parMoves, 3, $"{id} is trivially short.");
                    bool isTut = level.isTutorial;
                    Assert.IsTrue(
                        IsometricVisibility.CheckLevel(level, solve, out string visErr, rejectDenseBricks: !isTut, checkAllStonesAtRest: !isTut),
                        $"{id} failed isometric visibility check: {visErr}");
                    verified++;
                }
            }

            Assert.AreEqual(200, verified);
        }
    }
}
