namespace LDY.Audio.Core {
    // 점프 소리 판정(순수). 직전 프레임 접지 → 지금 공중이고 위로 충분히 빠르면 이륙(점프)으로 본다.
    // 발판에서 걸어 떨어질 때(위 속도 없음)는 울리지 않는다.
    public static class JumpRule {
        public const float DefaultMinUpVelocity = 1.5f;

        public static bool IsTakeoff(bool wasGrounded, bool grounded, float velocityY, float minUpVelocity) =>
            wasGrounded && !grounded && velocityY > minUpVelocity;
    }
}
