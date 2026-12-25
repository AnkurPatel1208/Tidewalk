namespace Tidewalk.Core
{
    public enum WaterChangeFailureReason
    {
        None = 0,
        NoChange = 1,
        PlayerWalking = 2,
        OutOfRange = 3,
        LockedByLevelRange = 4,
        WouldFloodPlayer = 5,
        LevelWon = 6
    }

    public readonly struct WaterChangeResult
    {
        public readonly bool Success;
        public readonly int PreviousWater;
        public readonly int NewWater;
        public readonly WaterChangeFailureReason FailureReason;

        public WaterChangeResult(
            bool success,
            int previousWater,
            int newWater,
            WaterChangeFailureReason failureReason)
        {
            Success = success;
            PreviousWater = previousWater;
            NewWater = newWater;
            FailureReason = failureReason;
        }

        public static WaterChangeResult Ok(int previousWater, int newWater)
            => new WaterChangeResult(true, previousWater, newWater, WaterChangeFailureReason.None);

        public static WaterChangeResult Fail(int currentWater, WaterChangeFailureReason reason)
            => new WaterChangeResult(false, currentWater, currentWater, reason);
    }

    public enum MoveFailureReason
    {
        None = 0,
        OutOfBounds = 1,
        NotAdjacent = 2,
        NotWalkable = 3,
        HeightDiffTooLarge = 4,
        BlockedByOneWay = 5,
        BlockedByGate = 6,
        BlockedByFragile = 7,
        BlockedByStairAxis = 8,
        NoPath = 9,
        SameCell = 10,
        LevelWon = 11
    }

    public readonly struct MoveResult
    {
        public readonly bool Success;
        public readonly GridCoord From;
        public readonly GridCoord To;
        public readonly MoveFailureReason FailureReason;
        public readonly bool ReachedGoal;

        public MoveResult(
            bool success,
            GridCoord from,
            GridCoord to,
            MoveFailureReason failureReason,
            bool reachedGoal = false)
        {
            Success = success;
            From = from;
            To = to;
            FailureReason = failureReason;
            ReachedGoal = reachedGoal;
        }

        public static MoveResult Ok(GridCoord from, GridCoord to, bool reachedGoal)
            => new MoveResult(true, from, to, MoveFailureReason.None, reachedGoal);

        public static MoveResult Fail(GridCoord from, GridCoord to, MoveFailureReason reason)
            => new MoveResult(false, from, to, reason, false);
    }
}
