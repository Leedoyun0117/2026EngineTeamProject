using System;

namespace LDY.Rewind {
    // 되돌릴 수 있는 행동 종류(Scale~Discard)와, 되돌릴 수 없다고 표시만 하는 행동 종류(Cut~Drag).
    // 사용 안 함: 능력 되돌리기 기록(UndoLedger 등)은 기능에서 제외했고 테스트와 함께 남겨 둔다.
    public enum UndoKind {
        None = 0,
        Scale = 1,
        Opacity = 2,
        Stop = 3,
        Discard = 4,
        Cut = 10,
        Absorb = 11,
        Drag = 12
    }

    // 되돌리기 실행기가 돌려주는 결과. Overlap은 "지금은 안 되지만 기록은 남긴다", TargetGone·Stale은 기록을 버린다.
    public enum UndoOutcome {
        Done,
        TargetGone,
        Overlap,
        Stale
    }

    public enum UndoDenial {
        None,
        NothingToUndo,
        Irreversible,
        TargetGone,
        Overlap,
        Stale
    }

    public readonly struct UndoResult {
        private UndoResult(bool succeeded, UndoDenial denial) {
            Succeeded = succeeded;
            Denial = denial;
        }

        public bool Succeeded { get; }
        public UndoDenial Denial { get; }

        public static UndoResult Success => new UndoResult(true, UndoDenial.None);
        public static UndoResult Denied(UndoDenial denial) => new UndoResult(false, denial);
    }

    public static class UndoKinds {
        public static bool IsReversible(UndoKind kind) =>
            kind == UndoKind.Scale || kind == UndoKind.Opacity || kind == UndoKind.Stop || kind == UndoKind.Discard;

        public static bool IsMarker(UndoKind kind) =>
            kind == UndoKind.Cut || kind == UndoKind.Absorb || kind == UndoKind.Drag;
    }

    // 마지막 능력 사용 한 번. TargetId는 대상 식별(진단·테스트용), Value는 이전 값(알파·상태 번호), Revert는 실제 복원 동작.
    public sealed class UndoEntry {
        public UndoEntry(UndoKind kind, int targetId, float value, Func<UndoOutcome> revert) {
            Kind = kind;
            TargetId = targetId;
            Value = value;
            Revert = revert;
        }

        public UndoKind Kind { get; }
        public int TargetId { get; }
        public float Value { get; }
        public Func<UndoOutcome> Revert { get; }
    }

    // 한 단계짜리 되돌리기 기록. 엔진을 모른다.
    //  - Record: 다른 능력을 쓰면 이전 기록을 덮어쓴다.
    //  - MarkIrreversible: 컷·흡수·끌기처럼 되돌리지 않는 행동 뒤에는 Z를 거부한다(이전 기록도 버린다).
    //  - OnSkillChanged: 능력이 바뀌면(교체·버리기·흡수) 이전 기록을 버린다. 단, 버리기 기록은 버리기 자신이 낸 변경(능력 없음)을 견딘다.
    //  - Clear: 씬 전환·재시작.
    public sealed class UndoLedger {
        public UndoEntry Current { get; private set; }

        public bool HasEntry => Current != null;

        public void Record(UndoEntry entry) {
            Current = entry != null && UndoKinds.IsReversible(entry.Kind) && entry.Revert != null ? entry : null;
        }

        public void MarkIrreversible(UndoKind kind) {
            Current = UndoKinds.IsMarker(kind) ? new UndoEntry(kind, 0, 0f, null) : null;
        }

        public void OnSkillChanged(bool hasSkill) {
            var entry = Current;
            if (entry == null || UndoKinds.IsMarker(entry.Kind))
                return;

            if (entry.Kind == UndoKind.Discard && !hasSkill)
                return;

            Current = null;
        }

        public void Clear() => Current = null;

        public UndoResult TryUndo() {
            var entry = Current;
            if (entry == null)
                return UndoResult.Denied(UndoDenial.NothingToUndo);
            if (UndoKinds.IsMarker(entry.Kind))
                return UndoResult.Denied(UndoDenial.Irreversible);

            UndoOutcome outcome;
            try {
                outcome = entry.Revert();
            }
            catch (Exception) {
                // 대상이 도중에 사라지는 등 예상 밖 상황: 기록을 버리고 거부한다.
                if (Current == entry)
                    Current = null;
                return UndoResult.Denied(UndoDenial.TargetGone);
            }

            switch (outcome) {
                case UndoOutcome.Done:
                    if (Current == entry)
                        Current = null;
                    return UndoResult.Success;
                case UndoOutcome.Overlap:
                    return UndoResult.Denied(UndoDenial.Overlap);
                case UndoOutcome.TargetGone:
                    if (Current == entry)
                        Current = null;
                    return UndoResult.Denied(UndoDenial.TargetGone);
                default:
                    if (Current == entry)
                        Current = null;
                    return UndoResult.Denied(UndoDenial.Stale);
            }
        }
    }
}
