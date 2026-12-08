namespace LDY.PlayerMotion.Core {
    // normal은 상대 콜라이더 → 플레이어 방향 법선
    public static class ContactRules {
        public const float SideNormalYMin = 0.05f;

        public static bool IsGround(float normalY, float minGroundNormalY) => normalY >= minGroundNormalY;

        // 둥근 발바닥이 디딤면보다 높은 모서리를 밀면 법선이 위를 향해 몸이 들림
        // 그런 접촉으로 파고드는 수평 이동은 벽처럼 막음
        public static bool BlocksSide(float pointY, float supportY, float normalX, float normalY, float velocityX,
            float stepTolerance) =>
            pointY > supportY + stepTolerance && normalY > SideNormalYMin && normalX * velocityX < 0f;
    }
}
