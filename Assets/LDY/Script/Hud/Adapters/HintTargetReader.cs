using JJB.Script.Player;
using JJB.Script.Player.Interface;
using LDY.Hud.Core;
using UnityEngine;

namespace LDY.Hud.Adapters {
    internal readonly struct HintTargetInfo {
        public HintTargetInfo(Transform target, AbilityId ability, bool absorbable) {
            Target = target;
            Ability = ability;
            Absorbable = absorbable;
        }

        public Transform Target { get; }
        public AbilityId Ability { get; }
        public bool Absorbable { get; }
        public bool HasHint => Ability != AbilityId.None || Absorbable;
    }

    // 팀원 컴포넌트를 읽기만 한다. 능력 대상은 태영 Object_HTY._myCan(공개 필드, TargetSelector_HTY와 같은 기준),
    // 흡수 대상은 지빈 IAbsorbable(흡수 판정과 같은 기준)이다. 플레이어 본체·복제체는 제외한다.
    internal static class HintTargetReader {
        public static bool TryRead(Component hit, out HintTargetInfo info) {
            info = default;
            if (hit == null || hit.GetComponentInParent<JJBPlayer>() != null)
                return false;

            var ability = AbilityId.None;
            var target = hit.transform;
            var objectHty = hit.GetComponentInParent<Object_HTY>();
            if (objectHty != null) {
                ability = CanIfMap.Resolve(objectHty._myCan.ToString());
                target = objectHty.transform;
            }

            var absorbable = hit.GetComponentInParent<IAbsorbable>();
            var absorbTarget = absorbable as Component;
            if (absorbTarget != null && objectHty == null)
                target = absorbTarget.transform;

            info = new HintTargetInfo(target, ability, absorbTarget != null);
            return info.HasHint;
        }

        public static bool TryRead(Transform target, out HintTargetInfo info) {
            info = default;
            return target != null && TryRead((Component)target, out info);
        }
    }
}
