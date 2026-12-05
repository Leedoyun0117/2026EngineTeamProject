using System;
using System.Collections.Generic;

namespace LDY.StageFix.Core {
    public enum OpacityPhase {
        Solid,
        FadingOut,
        Ghost,
        FadingIn
    }

    public enum ToggleResult {
        Hiding,
        Showing,
        Rejected
    }

    // 투명화 블록 하나의 상태 전이(순수). 블록마다 하나씩 가지므로 전역 플래그가 없다.
    // Solid → (쓰면) FadingOut 0.3초 → Ghost(완전 투명, 통과) → (쓰면) FadingIn 0.3초 → Solid.
    // 다시 나타날 때 겹치는 것이 있으면(appearBlocked) 나타나지 않고 Rejected.
    public sealed class OpacityBlockState {
        public const float DefaultFade = 0.3f;

        private readonly float _fade;
        private OpacityPhase _phase;
        private float _alpha;

        public OpacityBlockState(float fadeSeconds = DefaultFade, bool startGhost = false) {
            _fade = Math.Max(0.0001f, fadeSeconds);
            _phase = startGhost ? OpacityPhase.Ghost : OpacityPhase.Solid;
            _alpha = startGhost ? 0f : 1f;
        }

        public OpacityPhase Phase => _phase;
        public float Alpha => _alpha;

        // 막는 상태인가: 단단할 때와 나타나는 중. 사라지는 중과 투명할 때는 통과한다.
        public bool BlocksMovement => _phase == OpacityPhase.Solid || _phase == OpacityPhase.FadingIn;

        // 투명(사라지는 중 포함) 쪽인가: 위치 표시 점선을 보여 줄 때.
        public bool ShowsOutline => _phase == OpacityPhase.Ghost || _phase == OpacityPhase.FadingOut;

        public ToggleResult Toggle(bool appearBlocked) {
            if (_phase == OpacityPhase.Solid || _phase == OpacityPhase.FadingIn) {
                _phase = OpacityPhase.FadingOut;
                return ToggleResult.Hiding;
            }

            if (appearBlocked)
                return ToggleResult.Rejected;

            _phase = OpacityPhase.FadingIn;
            return ToggleResult.Showing;
        }

        // 시간을 흘린다. 단계가 바뀌면 true.
        public bool Tick(float dt) {
            if (_phase == OpacityPhase.FadingOut) {
                _alpha -= dt / _fade;
                if (_alpha > 0f)
                    return false;
                _alpha = 0f;
                _phase = OpacityPhase.Ghost;
                return true;
            }

            if (_phase == OpacityPhase.FadingIn) {
                _alpha += dt / _fade;
                if (_alpha < 1f)
                    return false;
                _alpha = 1f;
                _phase = OpacityPhase.Solid;
                return true;
            }

            return false;
        }

        public void SetSolid() {
            _phase = OpacityPhase.Solid;
            _alpha = 1f;
        }

        public void SetGhost() {
            _phase = OpacityPhase.Ghost;
            _alpha = 0f;
        }
    }

    public readonly struct RectF {
        public RectF(float centerX, float centerY, float width, float height) {
            CenterX = centerX;
            CenterY = centerY;
            Width = width;
            Height = height;
        }

        public float CenterX { get; }
        public float CenterY { get; }
        public float Width { get; }
        public float Height { get; }
        public float MinX => CenterX - Width * 0.5f;
        public float MaxX => CenterX + Width * 0.5f;
        public float MinY => CenterY - Height * 0.5f;
        public float MaxY => CenterY + Height * 0.5f;
    }

    public static class OpacityOverlap {
        public const float RestShrink = 0.03f;

        // 두 상자가 shrink만큼 안쪽으로 겹치는가. 닿기만 한 것(위에 서 있기)은 겹침이 아니다.
        public static bool Intersects(RectF a, RectF b, float shrink) =>
            a.MinX + shrink < b.MaxX && a.MaxX - shrink > b.MinX &&
            a.MinY + shrink < b.MaxY && a.MaxY - shrink > b.MinY;

        public static bool AnyOverlap(IReadOnlyList<RectF> blocks, IReadOnlyList<RectF> others, float shrink) {
            for (var i = 0; i < blocks.Count; i++)
                for (var j = 0; j < others.Count; j++)
                    if (Intersects(blocks[i], others[j], shrink))
                        return true;
            return false;
        }
    }

    // 조준 대상 목록을 묶음 단위로 줄인다. 각 묶음에서 대표 하나만 남긴다(미리 고른 대상 preferred가 묶음에 있으면 그것).
    // groupKeys[i] < 0 이면 묶음이 없는 대상이라 그대로 둔다. 거리순으로 정렬된 목록을 받아 순서를 지킨다.
    public static class GroupDedupe {
        public static List<int> Pick(IReadOnlyList<int> groupKeys, int preferred) {
            var kept = new List<int>();
            var chosen = new Dictionary<int, int>();
            for (var i = 0; i < groupKeys.Count; i++) {
                var key = groupKeys[i];
                if (key < 0) {
                    kept.Add(i);
                    continue;
                }

                if (!chosen.ContainsKey(key)) {
                    chosen[key] = i;
                    kept.Add(i);
                } else if (i == preferred) {
                    kept[kept.IndexOf(chosen[key])] = i;
                    chosen[key] = i;
                }
            }

            return kept;
        }
    }

    // 맞닿은(변을 공유하는) 투명화 블록 칸을 하나의 묶음으로 본다. 대각선은 잇지 않는다.
    public static class OpacityGrouping {
        public static int[] Group(IReadOnlyList<RectF> rects, float eps) {
            var parent = new int[rects.Count];
            for (var i = 0; i < parent.Length; i++)
                parent[i] = i;

            int Find(int x) {
                while (parent[x] != x) {
                    parent[x] = parent[parent[x]];
                    x = parent[x];
                }

                return x;
            }

            for (var i = 0; i < rects.Count; i++)
                for (var j = i + 1; j < rects.Count; j++)
                    if (Touches(rects[i], rects[j], eps))
                        parent[Find(i)] = Find(j);

            var ids = new int[rects.Count];
            var map = new Dictionary<int, int>();
            for (var i = 0; i < rects.Count; i++) {
                var root = Find(i);
                if (!map.TryGetValue(root, out var id)) {
                    id = map.Count;
                    map[root] = id;
                }

                ids[i] = id;
            }

            return ids;
        }

        public static bool Touches(RectF a, RectF b, float eps) {
            var overlapX = Math.Min(a.MaxX, b.MaxX) - Math.Max(a.MinX, b.MinX);
            var overlapY = Math.Min(a.MaxY, b.MaxY) - Math.Max(a.MinY, b.MinY);
            var sideBySide = Math.Abs(overlapX) <= eps && overlapY > eps || Math.Abs(overlapY) <= eps && overlapX > eps;
            var inside = overlapX > eps && overlapY > eps;
            return sideBySide || inside;
        }
    }
}
