namespace LDY.StageFix.Core {
    // 포탄이 사라지는 규칙(순수).
    public static class BulletLifeRule {
        public const float DefaultMaxAge = 20f;

        // 고체(트리거가 아닌) 콜라이더에 닿으면 사라진다. 플레이어(Bullet이 사망 처리)·다른 포탄은 제외.
        public static bool DestroysOnHit(bool otherIsTrigger, bool otherIsPlayer, bool otherIsBullet) =>
            !otherIsTrigger && !otherIsPlayer && !otherIsBullet;

        // 한 번이라도 화면 안에 들어왔다가 밖으로 나갔거나, 너무 오래 살았다.
        // (대포가 화면 위에 있어서 처음엔 화면 밖에서 태어나므로 '한 번도 안 봤다'는 이유로는 지우지 않는다.)
        public static bool ShouldDespawn(bool everVisible, bool visibleNow, float age, float maxAge) =>
            (everVisible && !visibleNow) || (maxAge > 0f && age >= maxAge);
    }
}
