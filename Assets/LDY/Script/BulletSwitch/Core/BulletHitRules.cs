using System.Collections.Generic;

namespace LDY.Cannonball.Core {
    // 포탄 스위치 작동 대상 판정(엔진 의존 없음)
    // HES Bullet 컴포넌트(타입 이름 문자열로만 앎) 또는 "Bullet" 태그. 플레이어는 무조건 제외
    public static class BulletHitRules {
        public const string PlayerTag = "Player";
        public const string BulletTag = "Bullet";
        public const string BulletTypeName = "HES.Script.Object.Bullet";

        // 부딪힌 물체(+부모)의 컴포넌트 전체 타입 이름
        public static bool IsBullet(string tag, IEnumerable<string> componentTypeNames) {
            if (tag == PlayerTag) return false;
            if (tag == BulletTag) return true;
            if (componentTypeNames == null) return false;
            foreach (var name in componentTypeNames)
                if (name == BulletTypeName)
                    return true;
            return false;
        }
    }
}
