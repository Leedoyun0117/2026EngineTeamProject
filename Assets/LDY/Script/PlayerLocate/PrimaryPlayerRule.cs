using System;
using System.Collections.Generic;

namespace LDY.PlayerLocate {
    // 판별에 필요한 값만 담아 Unity 없이 테스트용
    public readonly struct PlayerCandidate {
        public PlayerCandidate(string name, bool hasActiveInput) {
            Name = name;
            HasActiveInput = hasActiveInput;
        }

        public string Name { get; }

        // isActiveAndEnabled 기준
        public bool HasActiveInput { get; }
    }

    public enum PrimaryReason {
        None,
        ActiveInput,
        Name,
        Fallback
    }

    public readonly struct PrimaryPick {
        public static readonly PrimaryPick None = new PrimaryPick(-1, PrimaryReason.None);

        public PrimaryPick(int index, PrimaryReason reason) {
            Index = index;
            Reason = reason;
        }

        public int Index { get; }
        public PrimaryReason Reason { get; }
        public bool Found => Index >= 0;

        // 규칙으로 못 가려서 첫 후보 선택(호출 쪽에서 경고)
        public bool IsAmbiguous => Reason == PrimaryReason.Fallback;
    }

    // "Player" 태그가 여럿일 때(복사 플레이어 등) 본체 선택 규칙
    // 1) 활성 PlayerInput → 2) 이름에 Copy/Clone 없음 순으로 좁힘
    // 그래도 여럿이면 첫 번째(Fallback)
    public static class PrimaryPlayerRule {
        private static readonly string[] CopyMarkers = { "Copy", "Clone" };

        public static PrimaryPick Pick(IReadOnlyList<PlayerCandidate> candidates) {
            if (candidates == null || candidates.Count == 0) return PrimaryPick.None;

            var pool = new List<int>(candidates.Count);
            for (var i = 0; i < candidates.Count; i++) pool.Add(i);

            var byInput = pool.FindAll(i => candidates[i].HasActiveInput);
            if (byInput.Count == 1) return new PrimaryPick(byInput[0], PrimaryReason.ActiveInput);
            if (byInput.Count > 1) pool = byInput;

            var byName = pool.FindAll(i => !LooksLikeCopy(candidates[i].Name));
            if (byName.Count == 1) return new PrimaryPick(byName[0], PrimaryReason.Name);
            if (byName.Count > 1) pool = byName;

            return new PrimaryPick(pool[0], PrimaryReason.Fallback);
        }

        // 골처럼 본체만 반응해야 하는 곳용. 후보가 없으면 못 가리니 통과
        public static bool IsPrimary(IReadOnlyList<PlayerCandidate> candidates, int index) {
            if (candidates == null || candidates.Count == 0) return true;
            return index >= 0 && Pick(candidates).Index == index;
        }

        public static bool LooksLikeCopy(string name) {
            if (string.IsNullOrEmpty(name)) return false;
            foreach (var marker in CopyMarkers)
                if (name.IndexOf(marker, StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            return false;
        }
    }
}
