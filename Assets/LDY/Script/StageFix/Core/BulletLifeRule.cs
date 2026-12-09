namespace LDY.StageFix.Core {
    public static class BulletLifeRule {
        public const float DefaultMaxAge = 20f;

        // 플레이어(Bullet이 사망 처리)·다른 포탄 제외
        public static bool DestroysOnHit(bool otherIsTrigger, bool otherIsPlayer, bool otherIsBullet) =>
            !otherIsTrigger && !otherIsPlayer && !otherIsBullet;

        // 화면에 한 번이라도 들어왔다 나갔거나, 수명 초과
        // 대포가 화면 위라 처음엔 화면 밖 생성 → '한 번도 안 봤음'으로는 안 지움
        public static bool ShouldDespawn(bool everVisible, bool visibleNow, float age, float maxAge) =>
            (everVisible && !visibleNow) || (maxAge > 0f && age >= maxAge);
    }
}
