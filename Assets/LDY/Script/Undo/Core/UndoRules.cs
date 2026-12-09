namespace LDY.Rewind {
    // 미사용: UndoContext·UndoInputGate·UndoMessages는 능력 되돌리기용(위치 복귀는 RewindGate). UndoPressQueue만 사용
    // Z 허용 상황 판단 입력. 런타임이 채움
    public readonly struct UndoContext {
        public UndoContext(bool hasPlayer, bool abilitiesUsable, bool inStage, bool busy, bool menuOpen, bool dying, bool frozen) {
            HasPlayer = hasPlayer;
            AbilitiesUsable = abilitiesUsable;
            InStage = inStage;
            Busy = busy;
            MenuOpen = menuOpen;
            Dying = dying;
            Frozen = frozen;
        }

        public bool HasPlayer { get; }
        public bool AbilitiesUsable { get; } // 능력 허용 스위치 켜짐 + 입력 잠금 없음
        public bool InStage { get; }
        public bool Busy { get; } // 씬 전환·클리어 연출 중
        public bool MenuOpen { get; } // ESC 메뉴 또는 재시작 길게 누르기 중
        public bool Dying { get; }
        public bool Frozen { get; } // Alt 정지·히트스톱·timeScale 0
    }

    public static class UndoInputGate {
        public static bool Allows(UndoContext c) =>
            c.HasPlayer && c.AbilitiesUsable && c.InStage && !c.Busy && !c.MenuOpen && !c.Dying && !c.Frozen;
    }

    // Z와 능력 키가 같은 프레임에 겹치지 않게
    //  - 같은 프레임이면 Z 폐기(능력 우선, Z는 의도가 모호)
    //  - 그 외엔 Z를 한 프레임 미룸(능력 입력이 먼저 기록되게). 처리 프레임에 능력 키가 있으면 폐기
    public sealed class UndoPressQueue {
        private bool _pending;

        public bool Pending => _pending;

        public bool Step(bool zPressed, bool abilityKey) {
            var fire = false;
            if (_pending) {
                _pending = false;
                fire = !abilityKey;
            }

            if (zPressed && !abilityKey)
                _pending = true;

            return fire;
        }

        public void Reset() => _pending = false;
    }

    public static class UndoMessages {
        public static string For(UndoDenial denial) {
            switch (denial) {
                case UndoDenial.NothingToUndo: return "되돌릴 능력 사용이 없다";
                case UndoDenial.Irreversible: return "되돌릴 수 없는 행동이다";
                case UndoDenial.TargetGone: return "대상이 사라져 되돌릴 수 없다";
                case UndoDenial.Overlap: return "겹쳐서 되돌릴 수 없다";
                case UndoDenial.Stale: return "이미 상태가 바뀌어 되돌릴 수 없다";
                default: return string.Empty;
            }
        }
    }
}
