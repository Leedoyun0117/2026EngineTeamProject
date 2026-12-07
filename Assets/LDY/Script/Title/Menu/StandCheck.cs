using UnityEngine;

namespace LDY.Script {
    // 타이틀 아이콘(MenuIcon)용
    public static class StandCheck {
        public static bool IsStandingOn(Collider2D body, Collider2D platform) {
            if (platform == null || !platform.IsTouching(body))
                return false;

            return body.bounds.min.y >= platform.bounds.max.y - TitleTuning.StandTolerance;
        }
    }
}
