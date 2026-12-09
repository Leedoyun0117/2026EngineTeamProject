namespace LDY.Spider {
    // 곰덫 몸 접촉 사망 판정 + 중복 사망 방지. 도망(Flee) 중이면 이미 패배라 안 죽임
    public sealed class SpiderVitality {
        public bool IsDead { get; private set; }

        public bool CanBeKilled(bool defeated) => !IsDead && !defeated;

        // 첫 성공만 true → 죽음 연출·이벤트 1회 보장
        public bool TryKill(bool defeated) {
            if (!CanBeKilled(defeated))
                return false;

            IsDead = true;
            return true;
        }
    }

    // 고정이면 몸은 배치 x 유지, 피격 반동도 몸을 안 밂
    public static class PinRule {
        public static float BodyX(bool pinned, float anchorX, float trackedX) => pinned ? anchorX : trackedX;

        public static float Recoil(bool pinned, float recoil) => pinned ? 0f : recoil;

        public static bool MayReposition(bool pinned) => !pinned;
    }

    // 잠시 죽음 그림 보여 준 뒤 서서히 사라지는 알파
    public static class DeathFade {
        public static float Alpha(float elapsed, float hold, float fade) {
            if (elapsed <= hold)
                return 1f;

            return fade <= 0f ? 0f : 1f - Easing.Clamp01((elapsed - hold) / fade);
        }

        public static bool IsDone(float elapsed, float hold, float fade) => elapsed >= hold + fade;
    }
}
