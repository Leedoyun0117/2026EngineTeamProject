namespace LDY.Flow.Core {
    public enum StageEnd {
        None,
        Cleared,
        Restart
    }

    // 한 번의 스테이지 시도는 클리어와 재시작 중 먼저 온 하나로만 끝난다. 새 씬이 열리면 Reset.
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

    // 골 접촉을 클리어로 받을지. 죽는 중인 플레이어는 골에 닿아도 클리어가 아니다.
    public static class GoalContact {
        public static bool Accepts(bool alreadyReached, bool isPrimaryPlayer, bool playerDying) =>
            !alreadyReached && isPrimaryPlayer && !playerDying;
    }
}
