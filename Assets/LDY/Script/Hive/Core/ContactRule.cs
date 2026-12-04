namespace LDY.Hive.Core {
    // 플레이어가 "바닥에 서 있는가"를 발밑 검사 결과로 판정한다. 플레이어 코드는 보지 않고 Physics2D 결과만 받는다.
    public static class GroundedJudge {
        // hitGround: 발밑으로 쏜 선이 Ground에 닿았는가, gap: 발 바닥 y - 닿은 점 y(발이 땅에 파고들면 음수), maxGap: 허용 거리(설정값)
        public static bool IsGrounded(bool hitGround, float gap, float maxGap) {
            return hitGround && gap <= maxGap;
        }
    }

    // 매달린 벌집의 접촉 사망 규칙: 벌집이 매달려 있고 플레이어가 바닥에 서 있을 때만 죽인다.
    // 로프에 매달려 있거나 공중에 있으면(발밑에 Ground가 멀면) 죽지 않는다.
    public static class ContactKillRule {
        public static bool ShouldKill(bool hiveLethal, bool playerGrounded) => hiveLethal && playerGrounded;
    }
}

namespace LDY.Hive.Core {
    // 곰덫이 벌집을 부수는 조건: 벌집 콜라이더의 아래 끝이 곰덫 트리거의 위 끝까지 내려왔을 때만. 곰덫 위쪽 공간에 겹친 것만으로는 부서지지 않는다.
    public static class TrapContactRule {
        public static bool BottomReachesTop(float hiveBottomY, float trapTopY, float tolerance) {
            return hiveBottomY <= trapTopY + tolerance;
        }

        // 부서지는 자리: 벌집 아래 끝이 곰덫 윗면에 오도록 올려야 하는 양(곰덫 속으로 파고들었으면 위로, 이미 위면 0).
        public static float LiftToTop(float hiveBottomY, float trapTopY) {
            return System.Math.Max(0f, trapTopY - hiveBottomY);
        }
    }

    // 바닥 착지 조건: 벌집 콜라이더 아래 끝에서 아래로 쏜 캐스트가 "이번 틱 이동량 + 여유" 안에서 Ground를 찾았을 때만.
    public static class GroundCastRule {
        public static float CastDistance(float verticalSpeed, float deltaTime, float margin) {
            return System.Math.Abs(verticalSpeed) * deltaTime + margin;
        }

        // gap = 벌집 아래 끝 y - 바닥 y(캐스트가 닿은 점). 음수(파고듦)도 착지다.
        public static bool Lands(bool hitGround, float gap, float castDistance) {
            return hitGround && gap <= castDistance;
        }

        // 바닥에 닿게 내리려면 아래로 옮겨야 하는 양(양수면 아래로).
        public static float DropToGround(float hiveBottomY, float groundY) => hiveBottomY - groundY;
    }

    // 부서진 뒤 정리: break 애니메이션이 끝나고 linger초가 지나면 사라진다. 마지막 프레임이 공중에 남지 않게 한다.
    public static class BreakCleanup {
        public static float AnimationSeconds(int frames, float fps) => fps <= 0f ? 0f : frames / fps;

        public static bool IsDone(float elapsed, int frames, float fps, float lingerSeconds) {
            return elapsed >= AnimationSeconds(frames, fps) + lingerSeconds;
        }
    }
}
