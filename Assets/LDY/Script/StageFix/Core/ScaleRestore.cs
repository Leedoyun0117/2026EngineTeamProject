using System;
using System.Collections.Generic;

namespace LDY.StageFix.Core {
    // 확대·축소 해제 시 원래 크기 복귀 규칙
    public static class ScaleRestore {
        public const float DefaultDuration = 0.15f;

        // smoothstep
        public static float Ease(float t) {
            if (t <= 0f) return 0f;
            if (t >= 1f) return 1f;
            return t * t * (3f - 2f * t);
        }

        public static float Progress(float elapsed, float duration) => duration <= 0f ? 1f : Ease(elapsed / duration);

        public static float Lerp(float from, float to, float progress) => from + (to - from) * progress;

        // 커질 때만 끼일 수 있어서 겹침 확인
        public static bool NeedsOverlapCheck(float currentScale, float targetScale) => targetScale > currentScale + 0.0001f;
    }

    // isBlocked(dx, dy) = 그만큼 옮겼을 때 막히는지
    public static class PushOutSearch {
        private static readonly float[,] Directions = {
            { 0f, 1f }, { 1f, 0f }, { -1f, 0f }, { 0f, -1f },
            { 0.7071f, 0.7071f }, { -0.7071f, 0.7071f }, { 0.7071f, -0.7071f }, { -0.7071f, -0.7071f }
        };

        public static bool TryFind(float maxDistance, float step, Func<float, float, bool> isBlocked, out float dx, out float dy) {
            dx = 0f;
            dy = 0f;
            if (isBlocked == null)
                return true;
            if (!isBlocked(0f, 0f))
                return true;
            if (step <= 0f || maxDistance <= 0f)
                return false;

            for (var distance = step; distance <= maxDistance + 0.0001f; distance += step) {
                for (var i = 0; i < Directions.GetLength(0); i++) {
                    var x = Directions[i, 0] * distance;
                    var y = Directions[i, 1] * distance;
                    if (isBlocked(x, y))
                        continue;
                    dx = x;
                    dy = y;
                    return true;
                }
            }

            return false;
        }
    }

    // 해제 때 이 목록 전체 복구
    public sealed class ScaleChangeLedger<T> where T : class {
        private readonly List<T> _changed = new List<T>();

        public int Count => _changed.Count;

        public void Mark(T item) {
            if (item != null && !_changed.Contains(item))
                _changed.Add(item);
        }

        public void Clear(T item) => _changed.Remove(item);

        public List<T> Snapshot() => new List<T>(_changed);
    }
}
