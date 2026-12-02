using System.Collections.Generic;
using UnityEngine;

namespace LDY.PlayerMotion {
    public interface IMotionReadout {
        Vector2 Velocity { get; }
        bool IsGrounded { get; }
        bool IsControlled { get; }
        bool IsJumpRising { get; }
        Rigidbody2D Body { get; }
        PlayerMoveSettings Settings { get; }
    }

    // 플레이어 그림(몸체 밑의 SpriteRenderer). 몸 위치는 그대로 두고 그림만 픽셀 격자에 맞출 수 있다.
    public interface IPlayerVisual {
        Transform Visual { get; }
        bool PixelSnap { get; set; }
        // 이번 프레임에 실제로 그려질 월드 위치(스냅 켜짐이면 스냅된 값)
        Vector3 DrawnPosition { get; }
    }

    public static class PlayerVisuals {
        private static readonly List<IPlayerVisual> Items = new List<IPlayerVisual>();

        public static void Add(IPlayerVisual visual) {
            if (!Items.Contains(visual))
                Items.Add(visual);
        }

        public static void Remove(IPlayerVisual visual) => Items.Remove(visual);

        public static IPlayerVisual For(Rigidbody2D body) {
            if (body == null)
                return null;
            foreach (var item in Items)
                if (item.Visual != null && item.Visual.IsChildOf(body.transform))
                    return item;
            return null;
        }

        // 1/ppu 격자로 반올림(카메라 스냅과 같은 반올림).
        public static Vector3 Snap(Vector3 position, float pixelsPerUnit) {
            if (pixelsPerUnit <= 0f)
                return position;
            return new Vector3(Mathf.Round(position.x * pixelsPerUnit) / pixelsPerUnit,
                Mathf.Round(position.y * pixelsPerUnit) / pixelsPerUnit, position.z);
        }
    }

    public static class MotionReadouts {
        private static readonly List<IMotionReadout> Items = new List<IMotionReadout>();

        public static void Add(IMotionReadout readout) {
            if (!Items.Contains(readout))
                Items.Add(readout);
        }

        public static void Remove(IMotionReadout readout) => Items.Remove(readout);

        public static IMotionReadout Current {
            get {
                foreach (var item in Items)
                    if (item.IsControlled)
                        return item;
                return Items.Count > 0 ? Items[0] : null;
            }
        }
    }
}
