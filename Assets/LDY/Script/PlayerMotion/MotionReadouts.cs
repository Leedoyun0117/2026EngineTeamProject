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
