using System.Collections.Generic;
using LDY.StageImport;
using LDY.StageImport.Core;
using UnityEngine;

namespace LDY.StageImportEditor {
    // darkMask·tabzone·custom 영역 묶음마다 오브젝트 하나, 덮는 사각형마다 BoxCollider2D 트리거 하나.
    // 영역 오브젝트 자체는 아무것과도 닿지 않게 둔다(표시용). custom 영역은 이름표(EditorOnly, Scene 뷰 전용)를 붙이고,
    // 규칙이 있는 이름(AreaFillRules: 신호가 가면 나타남 → SwitchToVisibleDoor, 버튼문 → StandardDoor, 올라가면 보이는 영역 → Blind 등)은
    // AreaFiller가 자식으로 채우고, 신호 묶음은 SignalGroupLinker가 가까운 스위치·버튼 door에 연결한다.
    internal sealed class AreaStep : ISceneStep {
        private const string RootName = AreaFiller.RootName;
        private const int IgnoreRaycastLayer = 2;

        public void Apply(SceneContext context) {
            if (context.Plan.Areas.Count == 0) return;
            var root = context.EnsureRoot(RootName);
            int dark = 0, tab = 0;
            var named = new SortedDictionary<string, int>();
            var filled = new SortedDictionary<string, int>();
            var fills = new List<AreaFillReport>();
            foreach (var area in context.Plan.Areas) {
                switch (area.Kind) {
                    case AreaKind.Dark:
                        Build(root, area, StageAreaKind.Dark, $"DarkArea_{dark++}", "");
                        break;
                    case AreaKind.Tab:
                        Build(root, area, StageAreaKind.Tab, $"TabArea_{tab++}", "");
                        break;
                    default:
                        var name = CustomBlockAssets.DisplayName(area.Key);
                        named.TryGetValue(name, out var index);
                        named[name] = index + 1;
                        var go = Build(root, area, StageAreaKind.Custom, $"{name}_Area_{index}", name);
                        foreach (var spot in LabelSpots.PerGroup(area.Cells))
                            BlockLabel.Attach(go.transform, name, new Vector3(spot.X, spot.Y, 0f));
                        var fill = AreaFiller.Apply(go, area.Cells, context.Job.Assignment.World);
                        if (fill.Kind == AreaFillKind.None) break;
                        context.Log.Info("영역 채움 " + fill.Describe(true));
                        if (fill.Error != null) context.Log.Warn($"영역 채움 {go.name}: {fill.Error}");
                        filled.TryGetValue(name, out var count);
                        filled[name] = count + 1;
                        fills.Add(fill);
                        break;
                }
            }

            // 신호 블록·버튼 문 묶음 → 가장 가까운 스위치·버튼 door(빈 것만). 스위치가 아직 없으면 "사용자 확인 필요"로 남는다.
            var link = SignalGroupLinker.Run(context.Scene, fills, true, context.Job.Assignment.StageId);
            foreach (var pair in link.PerGroup) context.Log.Info("신호 묶음 " + pair.Value);
            if (link.Error != null) context.Log.Warn(link.Error);

            if (dark > 0) context.Log.Warn($"어둠 영역 {dark}개: 인식하는 런타임 코드가 없어 표시용으로만 만들었다");
            if (tab > 0) context.Log.Warn($"탭 공간 {tab}개: 인식하는 런타임 코드가 없어 표시용으로만 만들었다");
            foreach (var pair in named) {
                if (filled.ContainsKey(pair.Key)) continue;
                context.Log.Warn($"custom 영역 '{pair.Key}' {pair.Value}개: 채울 규칙이 없어 이름표 붙은 트리거 사각형(표시용)으로 만들었다");
            }
        }

        private static GameObject Build(Transform root, AreaRegion area, StageAreaKind kind, string objectName,
            string label) {
            var go = new GameObject(objectName);
            go.transform.SetParent(root, false);
            go.layer = IgnoreRaycastLayer;
            go.AddComponent<StageArea>().Init(kind, area.Cells.Count, label);
            foreach (var rect in area.Rects) {
                var box = go.AddComponent<BoxCollider2D>();
                box.isTrigger = true;
                box.excludeLayers = ~0;
                box.offset = new Vector2(rect.CenterX, rect.CenterY);
                box.size = new Vector2(rect.Width, rect.Height);
            }

            return go;
        }
    }
}
