using HTY._01.Scripts.Skill;
using JJB.Script.Player;
using LDY.Undo.Core;
using UnityEngine;

namespace LDY.Script {
    // 팀원이 능력 코드에서 부르는 "되돌리기 기록" 창구. 능력을 쓰기 "직전"의 값을 넘기면 된다.
    // Assembly-CSharp 안에 있어서 팀원 코드는 using LDY.Script; 만 있으면 부를 수 있다(별도 asmdef 참조 불필요).
    // 기록이 없거나 호출이 늦게 들어와도 예외 없이, Z는 "되돌릴 수 없음"으로만 거부한다.
    public static class UndoService {
        internal static readonly UndoLedger Ledger = new UndoLedger();

        // ReScaleObjSkill_HTY.UseSkill: reScale.ChangeScale() 호출 "직전"에. previous는 그때의 reScale.CurrentState.
        public static void RecordScale(ReScaleObject_HTY target, ReScaleObject_HTY.ScaleState previous) {
            if (target == null)
                return;

            Ledger.Record(new UndoEntry(UndoKind.Scale, System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(target), (float)previous,
                () => UndoExecutors.RevertScale(target, previous)));
        }

        // OpacitySkill_HTY.UseSkill: 색을 바꾸기 "직전"에. previousAlpha는 그때의 spriteRenderer.color.a.
        public static void RecordOpacity(SpriteRenderer target, float previousAlpha) {
            if (target == null)
                return;

            Ledger.Record(new UndoEntry(UndoKind.Opacity, System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(target), previousAlpha,
                () => UndoExecutors.RevertOpacity(target, previousAlpha)));
        }

        // StopObjSkill_HTY.StopObject: 대상을 고정한 "뒤"(_stopObj = target 이후)에. 되돌리면 "같은 대상에 C 재입력"과 같은 해제가 일어난다.
        public static void RecordStop(GameObject target) {
            if (target == null)
                return;

            Ledger.Record(new UndoEntry(UndoKind.Stop, System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(target), 0f,
                () => UndoExecutors.RevertStop(target)));
        }

        // SkillManager_HTY.SkillDrop: Instantiate 직후, _currentSkill = null 이전에. dropped는 Instantiate가 돌려준 인스턴스.
        // (이 시점에는 JJBPlayerGimmick.HasGimmick이 아직 유지돼 있어서, 되돌릴 때 기믹 상태도 같이 복원할 수 있다.)
        public static void RecordDiscard(SkillSo_HTY skill, GameObject dropped) {
            if (skill == null || dropped == null)
                return;

            var gimmick = UndoExecutors.FindGimmick();
            var hadGimmick = gimmick != null && gimmick.HasGimmick;
            Ledger.Record(new UndoEntry(UndoKind.Discard, System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(dropped), 0f,
                () => UndoExecutors.RevertDiscard(skill, dropped, hadGimmick)));
        }

        // 되돌릴 수 없는 행동(선택). 부르면 그 뒤 Z는 "되돌릴 수 없음"으로 거부된다. 안 불러도 능력 교체·씬 전환 때는 기록이 자동으로 버려진다.
        public static void RecordCut() => Ledger.MarkIrreversible(UndoKind.Cut);

        public static void RecordAbsorb() => Ledger.MarkIrreversible(UndoKind.Absorb);

        public static void RecordDrag() => Ledger.MarkIrreversible(UndoKind.Drag);
    }
}
