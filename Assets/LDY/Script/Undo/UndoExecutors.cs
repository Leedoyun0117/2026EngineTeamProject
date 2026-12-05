using System.Collections.Generic;
using HTY._01.Scripts.Skill;
using JJB.Script.Player;
using LDY.Hud.Adapters;
using LDY.Rewind;
using UnityEngine;

namespace LDY.Script {
    // 종류별 실제 복원. 팀원 코드의 공개 API만 쓰고(ChangeScale, UseSkill, ChangeSkillState 등),
    // 비공개 값은 읽기만 한다(Stop이 아직 걸려 있는지 확인용, 못 읽으면 거부).
    // 사용 안 함: 능력 되돌리기는 기능에서 제외했다(UndoService는 no-op). 코드는 남겨 둔다.
    internal static class UndoExecutors {
        // OpacityObj_HTY.Update가 쓰는 기준과 같아야 한다(알파 < 0.9면 콜라이더가 트리거).
        private const float SolidAlpha = 0.9f;

        private static readonly PrivateField<bool> StopFlag = PrivateField<bool>.Find(typeof(StopObjSkill_HTY), "_isStop");
        private static readonly PrivateField<GameObject> StopTarget = PrivateField<GameObject>.Find(typeof(StopObjSkill_HTY), "_stopObj");

        private static readonly List<Collider2D> Hits = new List<Collider2D>(16);

        public static UndoOutcome RevertScale(ReScaleObject_HTY target, ReScaleObject_HTY.ScaleState previous) {
            if (target == null)
                return UndoOutcome.TargetGone;

            var current = target.CurrentState;
            if (current == previous)
                return UndoOutcome.Stale;

            // ChangeScale은 Small → Normal → Large → Small 순환이라, 이전 상태까지 앞으로 돌린다. 겹치면 같은 순환으로 원래대로 돌린다.
            var steps = ((int)previous - (int)current + 3) % 3;
            Cycle(target, steps);
            Physics2D.SyncTransforms();
            if (OverlapsPlayer(target.gameObject)) {
                Cycle(target, 3 - steps);
                Physics2D.SyncTransforms();
                return UndoOutcome.Overlap;
            }

            return UndoOutcome.Done;
        }

        private static void Cycle(ReScaleObject_HTY target, int steps) {
            for (var i = 0; i < steps; i++)
                target.ChangeScale();
        }

        public static UndoOutcome RevertOpacity(SpriteRenderer target, float previousAlpha) {
            if (target == null)
                return UndoOutcome.TargetGone;

            // 다시 단단해지는 경우만 겹침을 본다(투명해지는 쪽은 통과가 되므로 끼일 일이 없다).
            var body = target.GetComponent<Collider2D>();
            if (body != null && target.GetComponent<OpacityObj_HTY>() != null && body.isTrigger && previousAlpha >= SolidAlpha
                && OverlapsPlayer(target.gameObject, true))
                return UndoOutcome.Overlap;

            var color = target.color;
            color.a = previousAlpha;
            target.color = color;
            return UndoOutcome.Done;
        }

        public static UndoOutcome RevertStop(GameObject target) {
            if (target == null)
                return UndoOutcome.TargetGone;

            var manager = SkillManager_HTY.Instance;
            var skill = manager != null ? manager.GetComponentInChildren<StopObjSkill_HTY>(true) : null;
            if (skill == null || StopFlag == null || StopTarget == null)
                return UndoOutcome.Stale;

            // 이미 풀렸거나(재입력·화면 이탈·교체) 다른 대상으로 옮겨졌으면 되돌릴 것이 없다.
            if (manager.CurrentSkill != skill._skillSO || !StopFlag.Read(skill) || StopTarget.Read(skill) != target)
                return UndoOutcome.Stale;

            // UseSkill은 "선택이 없을 때만" 현재 고정을 푼다. 다른 대상을 고르고 있었다면 선택만 비운다(외곽선도 원래대로).
            var selector = skill.GetComponentInParent<TargetSelector_HTY>();
            if (selector != null && selector._currentTarget != null) {
                if (selector._currentTarget.TryGetComponent(out SpriteRenderer sr) && selector._originMat != null
                    && !selector._currentTarget.TryGetComponent(out OpacityObj_HTY _))
                    sr.material = selector._originMat;
                selector.ExitTarget();
            }

            skill.UseSkill();
            return UndoOutcome.Done;
        }

        public static UndoOutcome RevertDiscard(SkillSo_HTY skill, GameObject dropped, bool hadGimmick) {
            var manager = SkillManager_HTY.Instance;
            if (dropped == null || manager == null)
                return UndoOutcome.TargetGone;

            // 버린 뒤에 다른 능력을 장착했다면 되돌리지 않는다.
            if (manager.CurrentSkill != null)
                return UndoOutcome.Stale;

            Object.Destroy(dropped);
            manager.ChangeSkillState(skill);

            var gimmick = FindGimmick();
            if (hadGimmick && gimmick != null)
                gimmick.TryAbsorb(skill);

            return UndoOutcome.Done;
        }

        public static JJBPlayerGimmick FindGimmick() {
            var manager = SkillManager_HTY.Instance;
            var gimmick = manager != null ? manager.GetComponentInParent<JJBPlayerGimmick>() : null;
            return gimmick != null ? gimmick : Object.FindFirstObjectByType<JJBPlayerGimmick>();
        }

        // 대상의 단단한 콜라이더가 플레이어와 겹치는가. includeTriggerSelf: 대상 자신이 지금 트리거여도 검사한다(곧 단단해질 예정).
        private static bool OverlapsPlayer(GameObject target, bool includeTriggerSelf = false) {
            var manager = SkillManager_HTY.Instance;
            if (manager == null)
                return false;

            var playerBody = manager.GetComponentInParent<Rigidbody2D>();
            var filter = new ContactFilter2D { useTriggers = false };
            foreach (var collider in target.GetComponents<Collider2D>()) {
                if (!collider.enabled || (collider.isTrigger && !includeTriggerSelf))
                    continue;

                Hits.Clear();
                collider.Overlap(filter, Hits);
                foreach (var hit in Hits)
                    if (IsPlayer(hit, manager.transform, playerBody))
                        return true;
            }

            return false;
        }

        private static bool IsPlayer(Collider2D hit, Transform playerRoot, Rigidbody2D playerBody) =>
            (playerBody != null && hit.attachedRigidbody == playerBody) || hit.transform.IsChildOf(playerRoot);
    }
}
