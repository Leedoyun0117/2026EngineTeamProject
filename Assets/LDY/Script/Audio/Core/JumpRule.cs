namespace LDY.Audio.Core {
    // 직전 프레임 접지 → 지금 공중 + 상승 속도 충분하면 이륙으로 판정
    // 발판에서 걸어 떨어질 땐(상승 속도 없음) 무음
    public static class JumpRule {
        public const float DefaultMinUpVelocity = 1.5f;

        public static bool IsTakeoff(bool wasGrounded, bool grounded, float velocityY, float minUpVelocity) =>
            wasGrounded && !grounded && velocityY > minUpVelocity;
    }
}
