namespace LDY.Death {
    public enum DeathPhase {
        Alive,
        Dying,
        RestartRequested
    }

    // 사망 시작·재시작 요청 둘 다 1회만
    public sealed class DeathGate {
        public DeathPhase Phase { get; private set; } = DeathPhase.Alive;
        public bool IsDying => Phase != DeathPhase.Alive;

        public bool TryBegin() {
            if (Phase != DeathPhase.Alive)
                return false;

            Phase = DeathPhase.Dying;
            return true;
        }

        public bool TryRequestRestart() {
            if (Phase != DeathPhase.Dying)
                return false;

            Phase = DeathPhase.RestartRequested;
            return true;
        }
    }
}
