using HTY._01.Scripts.Skill;
using LDY.Rewind;
using UnityEngine;

namespace LDY.Script {
    // 사용 안 함: Z는 이제 "이전 안전한 위치로 복귀"만 한다(UndoRunner). 능력 되돌리기는 기능에서 제외했다.
    // 팀원 코드가 이미 이 메서드들을 부르고 있을 수 있어 시그니처는 그대로 두고 내부는 아무 일도 하지 않는다(no-op).
    // 되돌리기 기록 로직(UndoLedger, UndoExecutors)은 지우지 않고 테스트와 함께 남겨 두었다.
    public static class UndoService {
        internal static readonly UndoLedger Ledger = new UndoLedger(); // 사용 안 함

        public static void RecordScale(ReScaleObject_HTY target, ReScaleObject_HTY.ScaleState previous) { }

        public static void RecordOpacity(SpriteRenderer target, float previousAlpha) { }

        public static void RecordStop(GameObject target) { }

        public static void RecordDiscard(SkillSo_HTY skill, GameObject dropped) { }

        public static void RecordCut() { }

        public static void RecordAbsorb() { }

        public static void RecordDrag() { }
    }
}
