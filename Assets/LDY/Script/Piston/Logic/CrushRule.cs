using System;

namespace LDY.Piston {
    public readonly struct Span {
        public Span(float minX, float maxX, float minY, float maxY) {
            MinX = minX;
            MaxX = maxX;
            MinY = minY;
            MaxY = maxY;
        }

        public float MinX { get; }
        public float MaxX { get; }
        public float MinY { get; }
        public float MaxY { get; }
        public float Height => MaxY - MinY;
    }

    public readonly struct CrushTolerance {
        public CrushTolerance(float minOverlap, float contact, float squeeze) {
            MinOverlap = minOverlap;
            Contact = contact;
            Squeeze = squeeze;
        }

        public float MinOverlap { get; }
        public float Contact { get; }
        public float Squeeze { get; }
    }

    // head.MinY는 이번 스텝에 머리가 내려갈 아랫변. supportTop은 플레이어 발밑 바닥·상자 윗면(없으면 공중).
    public static class CrushRule {
        public static bool IsCrushed(bool movingDown, Span head, Span player, float? supportTop, CrushTolerance tolerance) {
            if (!movingDown || !supportTop.HasValue) return false;

            var overlap = Math.Min(head.MaxX, player.MaxX) - Math.Max(head.MinX, player.MinX);
            if (overlap < tolerance.MinOverlap) return false;

            var under = player.MinY < head.MinY;
            var touching = player.MaxY >= head.MinY - tolerance.Contact;
            if (!under || !touching) return false;

            return head.MinY - supportTop.Value < player.Height - tolerance.Squeeze;
        }

        // 방향 포함. Up이면 head.MaxY가 찍는 면, 플레이어는 머리 위, support는 플레이어 머리 위 천장·상자의 아랫면.
        public static bool IsCrushed(bool movingToward, Span head, Span player, float? support, CrushTolerance tolerance,
            PistonDirection direction) {
            if (direction == PistonDirection.Down) return IsCrushed(movingToward, head, player, support, tolerance);
            float? onAxis = null;
            if (support.HasValue) onAxis = PistonAxis.ToAxis(support.Value, direction);
            return IsCrushed(movingToward, PistonAxis.ToAxis(head, direction), PistonAxis.ToAxis(player, direction), onAxis, tolerance);
        }
    }
}
