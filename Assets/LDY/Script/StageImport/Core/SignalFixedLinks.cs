using System;
using System.Collections.Generic;
using System.Linq;

namespace LDY.StageImport.Core {
    // 자동 판정(가장 가까운 것, 12칸 제한) 대신 스테이지별로 고정한 신호 연결. 위치는 칸 중심 월드 좌표
    // 묶음에 "앵커 칸"(그 칸을 덮는 블록)이 있으면 그 묶음을 정해 둔 스위치·버튼에 연결
    // 칸 종류·생성 방식과 무관해서 툴 데이터가 바뀌어도 결과 동일
    //
    // 1-5 (월드 좌표, 툴 칸 → 월드: x+0.5, 19-y+0.5)
    //   스위치(28.5,4.5)  → 드래그 UI 앞 세 칸  (0.5,11.5) (1.5,11.5) (1.5,10.5)
    //   버튼  (3.5,10.5)  → 자르기 UI 앞 세 칸  (17.5,11.5) (18.5,11.5) (17.5,10.5)
    public static class SignalFixedLinks {
        private sealed class Pin {
            public string Stage;
            public (float x, float y) Anchor; // 묶음에 있어야 하는 칸 중심
            public (float x, float y) Source; // 연결될 스위치·버튼 위치
        }

        private static readonly Pin[] Pins = {
            new Pin { Stage = "1-5", Anchor = (0.5f, 11.5f), Source = (28.5f, 4.5f) },
            new Pin { Stage = "1-5", Anchor = (17.5f, 11.5f), Source = (3.5f, 10.5f) }
        };

        // 앵커 칸을 덮는 rect가 있으면 고정 스위치·버튼 위치 반환
        public static bool TryPin(string stageId, IReadOnlyList<GridRect> rects, out (float x, float y) point) {
            point = default;
            if (stageId == null || rects == null) return false;
            foreach (var pin in Pins) {
                if (pin.Stage != stageId) continue;
                var cx = (int)Math.Floor(pin.Anchor.x);
                var cy = (int)Math.Floor(pin.Anchor.y);
                foreach (var r in rects) {
                    if (cx < r.X || cx >= r.X + r.Width || cy < r.Y || cy >= r.Y + r.Height) continue;
                    point = pin.Source;
                    return true;
                }
            }

            return false;
        }

        // 맨해튼 거리. 같으면 Id 작은 것
        public static SignalSource NearestTo((float x, float y) point, IReadOnlyList<SignalSource> sources) =>
            sources.OrderBy(s => Math.Abs(s.X - point.x) + Math.Abs(s.Y - point.y)).ThenBy(s => s.Id).FirstOrDefault();
    }
}
