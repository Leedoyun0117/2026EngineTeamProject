namespace LDY.Hive.Core {
    // 플레이어 코드는 안 보고 Physics2D 발밑 검사 결과만으로 판정
    public static class GroundedJudge {
        // hitGround: 발밑 레이가 Ground에 닿음, gap: 발 바닥 y - 닿은 점 y(파고들면 음수), maxGap: 허용 거리
        public static bool IsGrounded(bool hitGround, float gap, float maxGap) {
            return hitGround && gap <= maxGap;
        }
    }

    // 매달린 벌집은 플레이어가 바닥에 서 있을 때만 죽임
    // 로프 매달림·공중(발밑 Ground가 멂)은 안전
    public static class ContactKillRule {
        public static bool ShouldKill(bool hiveLethal, bool playerGrounded) => hiveLethal && playerGrounded;
    }
}

namespace LDY.Hive.Core {
    // 벌집 콜라이더 하단이 곰덫 트리거 상단까지 내려왔을 때만 파괴. 곰덫 위 공간에 겹친 것만으론 안 부서짐
    public static class TrapContactRule {
        public static bool BottomReachesTop(float hiveBottomY, float trapTopY, float tolerance) {
            return hiveBottomY <= trapTopY + tolerance;
        }

        // 벌집 하단을 곰덫 윗면에 맞추는 상승량(파고들었으면 위로, 이미 위면 0)
        public static float LiftToTop(float hiveBottomY, float trapTopY) {
            return System.Math.Max(0f, trapTopY - hiveBottomY);
        }
    }

    // 벌집 하단에서 아래로 쏜 캐스트가 "이번 틱 이동량 + 여유" 안에서 Ground를 찾았을 때만 착지
    public static class GroundCastRule {
        public static float CastDistance(float verticalSpeed, float deltaTime, float margin) {
            return System.Math.Abs(verticalSpeed) * deltaTime + margin;
        }

        // gap = 벌집 하단 y - 바닥 y. 음수(파고듦)도 착지
        public static bool Lands(bool hitGround, float gap, float castDistance) {
            return hitGround && gap <= castDistance;
        }

        // 양수면 아래로
        public static float DropToGround(float hiveBottomY, float groundY) => hiveBottomY - groundY;
    }

    // break 애니 끝 + linger초 후 제거. 마지막 프레임이 공중에 남지 않게
    public static class BreakCleanup {
        public static float AnimationSeconds(int frames, float fps) => fps <= 0f ? 0f : frames / fps;

        public static bool IsDone(float elapsed, int frames, float fps, float lingerSeconds) {
            return elapsed >= AnimationSeconds(frames, fps) + lingerSeconds;
        }
    }
}
