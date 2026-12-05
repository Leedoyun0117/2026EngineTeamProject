using System.Collections.Generic;

namespace LDY.Cannonball.Core {
    // 포탄 스위치를 작동시키는 것이 무엇인지 정하는 규칙(엔진 없음).
    // 포탄은 HES Bullet 컴포넌트(타입 이름 문자열로만 안다) 또는 "Bullet" 태그로 알아본다. 플레이어는 어떤 경우에도 아니다.
    public static class BulletHitRules {
        public const string PlayerTag = "Player";
        public const string BulletTag = "Bullet";
        public const string BulletTypeName = "HES.Script.Object.Bullet";

        // componentTypeNames: 부딪힌 물체(와 부모)에 붙은 컴포넌트의 전체 타입 이름.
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
