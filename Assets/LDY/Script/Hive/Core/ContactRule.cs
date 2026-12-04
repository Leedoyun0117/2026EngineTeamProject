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
