using HTY._01.Scripts.Skill;
using LDY.Rewind;
using UnityEngine;

namespace LDY.Script {
    // 미사용: Z는 이제 "이전 안전 위치 복귀"만(UndoRunner). 능력 되돌리기는 기능에서 제외
    // 팀원 코드가 이미 이 메서드를 호출할 수 있어서 시그니처는 유지하고 내부는 no-op(삭제 금지)
    // 기록 로직(UndoLedger, UndoExecutors)은 테스트와 함께 보존
    public static class UndoService {
        internal static readonly UndoLedger Ledger = new UndoLedger(); // 미사용

        public static void RecordScale(ReScaleObject_HTY target, ReScaleObject_HTY.ScaleState previous) { }

        public static void RecordOpacity(SpriteRenderer target, float previousAlpha) { }

        public static void RecordStop(GameObject target) { }

        public static void RecordDiscard(SkillSo_HTY skill, GameObject dropped) { }

        public static void RecordCut() { }

        public static void RecordAbsorb() { }

        public static void RecordDrag() { }
    }
}
