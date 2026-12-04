namespace LDY.Spider {
    // 곰덫 몸 접촉으로 거미가 죽는지, 두 번 죽지 않는지를 정한다. 도망(Flee) 중인 거미는 이미 패배했으므로 죽이지 않는다.
    public sealed class SpiderVitality {
        public bool IsDead { get; private set; }

        public bool CanBeKilled(bool defeated) => !IsDead && !defeated;

        // 처음 성공할 때만 true. 이후 호출은 모두 false라 죽음 연출과 이벤트가 한 번만 나간다.
        public bool TryKill(bool defeated) {
            if (!CanBeKilled(defeated))
                return false;

            IsDead = true;
            return true;
        }
    }

    // 몸 위치 고정 여부에 따른 결정. 고정이면 몸은 배치 x에 머물고 피격 반동도 몸을 밀지 않는다.
    public static class PinRule {
        public static float BodyX(bool pinned, float anchorX, float trackedX) => pinned ? anchorX : trackedX;

        public static float Recoil(bool pinned, float recoil) => pinned ? 0f : recoil;

        public static bool MayReposition(bool pinned) => !pinned;
    }

    // 죽은 뒤 잠시 죽음 그림을 보여 준 다음 서서히 사라지는 알파.
    public static class DeathFade {
        public static float Alpha(float elapsed, float hold, float fade) {
            if (elapsed <= hold)
                return 1f;

            return fade <= 0f ? 0f : 1f - Easing.Clamp01((elapsed - hold) / fade);
        }

        public static bool IsDone(float elapsed, float hold, float fade) => elapsed >= hold + fade;
    }
}
