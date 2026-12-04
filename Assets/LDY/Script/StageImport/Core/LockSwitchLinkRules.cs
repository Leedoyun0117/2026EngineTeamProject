using System;
using System.Collections.Generic;
using System.Linq;

namespace LDY.StageImport.Core {
    public readonly struct PlatformSpot {
        public PlatformSpot(int id, float x, float y) {
            Id = id;
            X = x;
            Y = y;
        }

        public int Id { get; }
        public float X { get; }
        public float Y { get; }
    }

    // 수평 고정 스위치가 읽을 회전 발판을 고르는 규칙. 스테이지별 고정이 있으면 그 위치에 가장 가까운 발판, 없으면 스위치에서 가장 가까운 발판.
    public static class LockSwitchLinkRules {
        // 고정이 없을 때 이보다 먼 발판은 고르지 않는다(칸).
        public const float MaxDistance = 30f;

        // 1-5: 3칸 회전 발판(칸 23~25, 높이 2)의 가운데.
        private static readonly Dictionary<string, (float x, float y)> PlatformPicks = new Dictionary<string, (float, float)> {
            ["1-5"] = (24.5f, 2.5f)
        };

        public static bool HasPick(string stageId) => stageId != null && PlatformPicks.ContainsKey(stageId);

        // 고른 발판의 Id, 없으면 -1. reason에 까닭.
        public static int Choose(string stageId, float switchX, float switchY, IReadOnlyList<PlatformSpot> platforms, out string reason) {
            reason = null;
            if (platforms == null || platforms.Count == 0) {
                reason = "씬에 회전 발판(RotateBlock)이 없음";
                return -1;
            }

            if (stageId != null && PlatformPicks.TryGetValue(stageId, out var pick)) {
                reason = "고정 연결";
                return platforms.OrderBy(p => Math.Abs(p.X - pick.x) + Math.Abs(p.Y - pick.y)).ThenBy(p => p.Id).First().Id;
            }

            var nearest = platforms.OrderBy(p => Dist(p, switchX, switchY)).ThenBy(p => p.Id).First();
            if (Dist(nearest, switchX, switchY) > MaxDistance) {
                reason = $"가장 가까운 발판도 {MaxDistance:0}칸보다 멂";
                return -1;
            }

            reason = "가장 가까운 발판";
            return nearest.Id;
        }

        private static float Dist(PlatformSpot p, float x, float y) {
            var dx = p.X - x;
            var dy = p.Y - y;
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }
    }
}
