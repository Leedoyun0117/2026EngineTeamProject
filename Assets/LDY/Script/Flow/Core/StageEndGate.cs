namespace LDY.Flow.Core {
    public enum StageEnd {
        None,
        Cleared,
        Restart
    }

    // 한 시도는 클리어·재시작 중 먼저 온 하나로만 종료. 새 씬 열리면 Reset
    public sealed class StageEndGate {
        public StageEnd Claimed { get; private set; }

        public bool TryClaim(StageEnd end) {
            if (end == StageEnd.None || Claimed != StageEnd.None)
                return false;

            Claimed = end;
            return true;
        }

        public void Reset() => Claimed = StageEnd.None;
    }

    // 죽는 중인 플레이어는 골에 닿아도 클리어 아님
    public static class GoalContact {
        public static bool Accepts(bool alreadyReached, bool isPrimaryPlayer, bool playerDying) =>
            !alreadyReached && isPrimaryPlayer && !playerDying;
    }
}
