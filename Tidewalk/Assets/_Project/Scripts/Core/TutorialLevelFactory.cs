using System;

namespace Tidewalk.Core
{
    /// <summary>
    /// Hand-authored definitions for the first 10 tutorial levels of World 1 (Still Pool).
    /// Authored for strictly flush walking (MaxStepHeightDiff = 0): every elevation change uses a Raft.
    /// Teaches: walk, BFS pathfind detour, raft lift, sinking stone, breather, flood warning,
    /// draining water, two-step climb, point of no return, and combined capstone.
    /// </summary>
    public static class TutorialLevelFactory
    {
        public const int TutorialCount = 10;

        public static LevelData[] CreateAllTutorials()
        {
            var tutorials = new LevelData[TutorialCount]
            {
                CreateTutorial01_Walk(),
                CreateTutorial02_Pathfind(),
                CreateTutorial03_RaftLift(),
                CreateTutorial04_SinkingStone(),
                CreateTutorial05_Breather(),
                CreateTutorial06_FloodWarning(),
                CreateTutorial07_Drain(),
                CreateTutorial08_TwoStepClimb(),
                CreateTutorial09_PointOfNoReturn(),
                CreateTutorial10_TempleThreshold()
            };

            for (int i = 0; i < tutorials.Length; i++)
            {
                SolveResult solve = LevelSolver.Solve(tutorials[i], maxStates: 20000, checkWalkOnly: true);
                if (!solve.Solvable)
                    throw new InvalidOperationException($"Handcrafted tutorial {tutorials[i].levelId} is NOT solvable!");
                tutorials[i].parMoves = solve.MinActions;
            }

            return tutorials;
        }

        private static LevelData BaseTutorial(int index, string name, int w, int h, int startWater, string hintKey)
        {
            var level = LevelData.CreateEmpty(w, h, $"w01_l{index:D2}");
            level.worldIndex = 0;
            level.levelInWorld = index - 1;
            level.displayName = name;
            level.minWater = 0;
            level.maxWater = 3;
            level.startWater = startWater;
            level.isTutorial = true;
            level.tutorialHintKey = hintKey;
            level.mechanics = MechanicFlags.None;
            return level;
        }

        // 1. Teach walking: straight flat causeway (all h=4).
        private static LevelData CreateTutorial01_Walk()
        {
            var l = BaseTutorial(1, "First Step", 4, 3, 0, "tutorial_walk");
            l.SetCell(0, 1, CellData.Start(4));
            l.SetCell(1, 1, CellData.Stone(4));
            l.SetCell(2, 1, CellData.Stone(4));
            l.SetCell(3, 1, CellData.Goal(4));
            l.SetCell(1, 2, CellData.Pillar(3));
            l.SetCell(2, 0, CellData.Pillar(2));
            return l;
        }

        // 2. Teach tap pathfinding: flat detour around water pool and pillar.
        private static LevelData CreateTutorial02_Pathfind()
        {
            var l = BaseTutorial(2, "Around the Pool", 4, 3, 0, "tutorial_pathfind");
            l.SetCell(0, 2, CellData.Start(4));
            l.SetCell(1, 2, CellData.Pillar(4));
            l.SetCell(3, 2, CellData.Goal(4));
            l.SetCell(0, 1, CellData.Stone(4));
            l.SetCell(3, 1, CellData.Stone(4));
            l.SetCell(0, 0, CellData.Stone(4));
            l.SetCell(1, 0, CellData.Stone(4));
            l.SetCell(2, 0, CellData.Stone(4));
            l.SetCell(3, 0, CellData.Stone(4));
            return l;
        }

        // 3. Teach raft lift (flush transitions only): Start(2) -> Raft -> Stone(3) -> Raft -> Goal(4).
        private static LevelData CreateTutorial03_RaftLift()
        {
            var l = BaseTutorial(3, "Rise With the Raft", 5, 3, 1, "tutorial_raft_lift");
            l.SetCell(0, 1, CellData.Start(2));
            l.SetCell(1, 1, CellData.Raft());
            l.SetCell(2, 1, CellData.Stone(3));
            l.SetCell(3, 1, CellData.Raft());
            l.SetCell(4, 1, CellData.Goal(4));
            l.SetCell(0, 0, CellData.Pillar(2));
            l.SetCell(4, 2, CellData.Pillar(4));
            return l;
        }

        // 4. Teach sinking stone: lower terrace sinks beneath water as you lift via rafts to Goal(4).
        private static LevelData CreateTutorial04_SinkingStone()
        {
            var l = BaseTutorial(4, "Sinking Stones", 4, 3, 1, "tutorial_sinking_stone");
            l.SetCell(0, 2, CellData.Start(2));
            l.SetCell(1, 2, CellData.Stone(2));
            l.SetCell(3, 2, CellData.Goal(4));
            l.SetCell(0, 1, CellData.Stone(2));
            l.SetCell(1, 1, CellData.Raft());
            l.SetCell(2, 1, CellData.Stone(3));
            l.SetCell(3, 1, CellData.Raft());
            l.SetCell(0, 0, CellData.Pillar(2));
            l.SetCell(2, 0, CellData.Stone(1));
            l.SetCell(3, 0, CellData.Pillar(4));
            return l;
        }

        // 5. Relaxing breather level (5th slot): single gentle lift onto Goal(3).
        private static LevelData CreateTutorial05_Breather()
        {
            var l = BaseTutorial(5, "Quiet Crossing", 4, 3, 1, "tutorial_breather");
            l.SetCell(0, 1, CellData.Start(2));
            l.SetCell(1, 1, CellData.Raft());
            l.SetCell(2, 1, CellData.Raft());
            l.SetCell(3, 1, CellData.Goal(3));
            l.SetCell(0, 2, CellData.Pillar(3));
            l.SetCell(3, 0, CellData.Pillar(4));
            return l;
        }

        // 6. Teach flood warning: Start(2) at w=1 cannot raise water until stepping onto flush Raft.
        private static LevelData CreateTutorial06_FloodWarning()
        {
            var l = BaseTutorial(6, "Hold Your Ground", 4, 3, 1, "tutorial_flood_warning");
            l.SetCell(0, 1, CellData.Start(2));
            l.SetCell(1, 1, CellData.Raft());
            l.SetCell(2, 1, CellData.Stone(4));
            l.SetCell(3, 1, CellData.Goal(4));
            l.SetCell(1, 0, CellData.Stone(1)); // Already flooded visual cue
            l.SetCell(2, 2, CellData.Stone(1)); // Already flooded visual cue
            l.SetCell(3, 0, CellData.Pillar(4));
            return l;
        }

        // 7. Teach draining water via two flush rafts down to Goal(1).
        private static LevelData CreateTutorial07_Drain()
        {
            var l = BaseTutorial(7, "Lower the Tide", 5, 3, 3, "tutorial_drain");
            l.SetCell(0, 1, CellData.Start(4));
            l.SetCell(1, 1, CellData.Raft());
            l.SetCell(2, 1, CellData.Stone(2));
            l.SetCell(3, 1, CellData.Raft());
            l.SetCell(4, 1, CellData.Goal(1));
            l.SetCell(0, 2, CellData.Pillar(4));
            l.SetCell(4, 0, CellData.Pillar(3));
            return l;
        }

        // 8. Two-step climb: drain to uncover middle stone, then rise again to high Goal.
        private static LevelData CreateTutorial08_TwoStepClimb()
        {
            var l = BaseTutorial(8, "Two-Step Climb", 5, 3, 3, "tutorial_multi_step");
            l.SetCell(0, 1, CellData.Start(4));
            l.SetCell(1, 1, CellData.Raft());
            l.SetCell(2, 1, CellData.Stone(2));
            l.SetCell(3, 1, CellData.Raft());
            l.SetCell(4, 1, CellData.Goal(4));
            l.SetCell(2, 2, CellData.Pillar(3));
            l.SetCell(2, 0, CellData.Pillar(2));
            return l;
        }

        // 9. Point of no return: rising water sinks each stone behind you.
        private static LevelData CreateTutorial09_PointOfNoReturn()
        {
            var l = BaseTutorial(9, "Point of No Return", 5, 4, 0, "tutorial_no_return");
            l.SetCell(0, 2, CellData.Start(1));
            l.SetCell(1, 2, CellData.Raft());
            l.SetCell(2, 2, CellData.Stone(2));
            l.SetCell(3, 2, CellData.Raft());
            l.SetCell(4, 2, CellData.Goal(4));
            l.SetCell(2, 1, CellData.Stone(1));
            l.SetCell(2, 3, CellData.Pillar(3));
            l.SetCell(0, 0, CellData.Pillar(2));
            l.SetCell(4, 0, CellData.Pillar(4));
            return l;
        }

        // 10. Mini-capstone combining flat terrace, turn, drain, reveal, and three flush raft lifts.
        private static LevelData CreateTutorial10_TempleThreshold()
        {
            var l = BaseTutorial(10, "Temple Threshold", 5, 4, 2, "tutorial_capstone");
            l.SetCell(0, 3, CellData.Start(3));
            l.SetCell(1, 3, CellData.Stone(3));
            l.SetCell(1, 2, CellData.Raft());
            l.SetCell(2, 2, CellData.Stone(2));
            l.SetCell(2, 1, CellData.Raft());
            l.SetCell(3, 1, CellData.Stone(1));
            l.SetCell(3, 0, CellData.Raft());
            l.SetCell(4, 0, CellData.Goal(4));
            l.SetCell(0, 1, CellData.Pillar(3));
            l.SetCell(4, 2, CellData.Pillar(4));
            l.SetCell(4, 3, CellData.Pillar(2));
            return l;
        }
    }
}
