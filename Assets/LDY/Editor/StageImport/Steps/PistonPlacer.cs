using System.Collections.Generic;
using LDY.Piston;
using LDY.StageImport.Core;
using UnityEditor;
using UnityEngine;

namespace LDY.StageImportEditor {
    // 피스톤 프리팹(PistonRig)은 칸 덩어리 하나에 하나: 덩어리 크기가 머리, 기둥은 덩어리 위 ground 칸까지.
    internal static class PistonPlacer {
        public static bool Handles(GameObject prefab) => prefab != null && prefab.GetComponent<PistonRig>() != null;

        public static void Fit(SceneContext context, GameObject go, IReadOnlyList<GridPoint> cells) {
            var rig = go.GetComponent<PistonRig>();
            var solid = SolidCells(context.Plan);
            var layout = PistonClusterLayout.From(cells, (x, y) => solid.Contains(new GridPoint(x, y)), context.Plan.Height);

            go.transform.position = new Vector3(layout.AnchorX, layout.AnchorY, 0f);
            rig.Configure(new Vector2(layout.Head.Width, layout.Head.Height), layout.RodLength);
            foreach (var component in go.GetComponentsInChildren<Component>(true))
                PrefabUtility.RecordPrefabInstancePropertyModifications(component);

            if (!layout.IsRectangle)
                context.Log.Warn($"piston 덩어리 {layout.Head}가 사각형이 아니라 덮는 사각형 크기로 놓음");
        }

        private static HashSet<GridPoint> SolidCells(ImportPlan plan) {
            var set = new HashSet<GridPoint>();
            foreach (var tile in plan.Tiles)
                if (tile.Key == ToolKeys.Ground)
                    set.Add(tile.Cell);
            return set;
        }
    }
}
