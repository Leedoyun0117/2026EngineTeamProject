using System;

namespace LDY.Hud.Core {
    public readonly struct CueLook {
        public static readonly CueLook Hidden = default;

        public CueLook(bool visible, bool dimmed, bool thick, bool showKey) {
            Visible = visible;
            Dimmed = dimmed;
            Thick = thick;
            ShowKey = showKey;
        }

        public bool Visible { get; }
        public bool Dimmed { get; }
        public bool Thick { get; }
        public bool ShowKey { get; }
    }

    // 든 능력으로 쓸 수 있는 대상(CanIf가 맞는 것)만 표시. 사거리 밖은 흐리게, 지금 고른 대상은 굵게 + 사용 키.
    public static class AbilityCueRules {
        public static CueLook Resolve(AbilityId objectAbility, AbilitySlotState held, bool inRange, bool selected) {
            if (objectAbility == AbilityId.None || !held.IsMapped || held.Id != objectAbility)
                return CueLook.Hidden;

            return new CueLook(true, !inRange, selected, selected);
        }

        public static bool HasTargets(AbilitySlotState held) {
            if (!held.IsMapped)
                return false;

            foreach (var id in CanIfMap.Entries.Values)
                if (id == held.Id)
                    return true;
            return false;
        }
    }

    // 이 콜라이더(의 GameObject)가 든 능력의 대상인가. 태영 스킬과 같은 기준:
    // 드래그는 DragSkill_HTY처럼 DragObj가 붙은 것(CanIf는 보지 않음), 나머지는 TargetSelector_HTY처럼 Object_HTY._myCan이 맞는 것.
    public static class CueTargetRule {
        public static bool Matches(AbilityId held, bool hasDragObj, AbilityId objectCanIf) {
            if (held == AbilityId.Drag)
                return hasDragObj;
            return held != AbilityId.None && objectCanIf == held;
        }
    }

    // 깜빡임(밝기만)과 말풍선 흔들림(정수 픽셀). time은 초, period는 한 주기 초.
    public static class CuePulse {
        public static float Brightness(float time, float period, float min) {
            if (period <= 0f)
                return 1f;

            var wave = 0.5 + 0.5 * Math.Cos(2.0 * Math.PI * time / period);
            return (float)(min + (1.0 - min) * wave);
        }

        // 지금 R로 선택된 대상은 깜빡이지 않고 항상 최대 밝기.
        public static float For(bool selected, float pulse) => selected ? 1f : pulse;

        public static int Bob(float time, float period, int amplitude) {
            if (period <= 0f || amplitude <= 0)
                return 0;

            var wave = 0.5 - 0.5 * Math.Cos(2.0 * Math.PI * time / period);
            return (int)Math.Round(wave * amplitude, MidpointRounding.AwayFromZero);
        }
    }

    // 캔버스 배율이 정수가 아니어도 이 요소만 정수 배율로 보이게 하는 localScale.
    public static class IntegerScale {
        public static float LocalScale(float canvasScale) {
            if (canvasScale <= 0f)
                return 1f;

            var whole = Math.Max(1f, (float)Math.Floor(canvasScale + 0.0001f));
            return whole / canvasScale;
        }
    }
}
