using System.Collections.Generic;
using LDY.Piston;
using LDY.StageImport.Core;
using UnityEditor;
using UnityEngine;

namespace LDY.StageImportEditor {
    // 피스톤 프리팹(PistonRig)은 칸 덩어리 하나에 하나: 덩어리 크기가 머리, 기둥은 덩어리 위 ground 칸까지.
    // 맵에 기둥 칸(custom "피스톤 기둥")이 머리 위에 있으면 그 열마다 기둥을 세우고, 없으면 가운데 하나.
    internal static class PistonPlacer {
        private const string RodName = "Rod";
        private const string MountName = "Mount";

        public static bool Handles(GameObject prefab) => prefab != null && prefab.GetComponent<PistonRig>() != null;

        public static void Fit(SceneContext context, GameObject go, IReadOnlyList<GridPoint> cells) {
            var rig = go.GetComponent<PistonRig>();
            var solid = SolidCells(context.Plan);
            var pillars = PillarCells(context.Plan);
            var layout = PistonClusterLayout.From(cells, (x, y) => solid.Contains(new GridPoint(x, y)), context.Plan.Height,
                (x, y) => pillars.Contains(new GridPoint(x, y)));

            go.transform.position = new Vector3(layout.AnchorX, layout.AnchorY, 0f);
            rig.Configure(new Vector2(layout.Head.Width, layout.Head.Height), layout.RodLength);
            foreach (var component in go.GetComponentsInChildren<Component>(true))
                PrefabUtility.RecordPrefabInstancePropertyModifications(component);
            PlaceRods(go, layout, context);

            if (!layout.IsRectangle)
                context.Log.Warn($"piston 덩어리 {layout.Head}가 사각형이 아니라 덮는 사각형 크기로 놓음");
        }

        // 첫 기둥은 프리팹의 Rod·Mount를 옮기고, 나머지는 복제한다(인스턴스에 더한 오브젝트, 원본 프리팹은 그대로).
        private static void PlaceRods(GameObject go, PistonLayout layout, SceneContext context) {
            var rod = go.transform.Find(RodName);
            var mount = go.transform.Find(MountName);
            if (rod == null) {
                context.Log.Warn($"piston '{go.name}'에 {RodName}이 없어 기둥 위치를 맞추지 않음");
                return;
            }

            for (var i = 0; i < layout.RodXs.Count; i++) {
                var offset = layout.RodXs[i] - layout.AnchorX;
                Place(i == 0 ? rod : Clone(rod, i), offset);
                if (mount != null) Place(i == 0 ? mount : Clone(mount, i), offset);
            }

            if (layout.RodXs.Count > 1) context.Log.Info($"piston {layout.Head}: 기둥 칸 {layout.RodXs.Count}열 → 기둥 {layout.RodXs.Count}개");
        }

        private static Transform Clone(Transform original, int index) {
            var copy = Object.Instantiate(original.gameObject, original.parent).transform;
            copy.name = $"{original.name} ({index})";
            return copy;
        }

        private static void Place(Transform t, float offsetX) {
            var p = t.localPosition;
            t.localPosition = new Vector3(offsetX, p.y, p.z);
            PrefabUtility.RecordPrefabInstancePropertyModifications(t);
        }

        private static HashSet<GridPoint> SolidCells(ImportPlan plan) {
            var set = new HashSet<GridPoint>();
            foreach (var tile in plan.Tiles)
                if (tile.Key == ToolKeys.Ground)
                    set.Add(tile.Cell);
            return set;
        }

        // 기둥 칸: custom 이름이 피스톤 기둥 항목(별칭 포함)인 칸.
        private static HashSet<GridPoint> PillarCells(ImportPlan plan) {
            var set = new HashSet<GridPoint>();
            foreach (var item in plan.Prefabs)
                if (IsPillar(item.Key))
                    set.UnionWith(CustomPlacer.Cells(item.Rect));
            foreach (var group in plan.Groups)
                if (IsPillar(group.Key))
                    set.UnionWith(group.Cells);
            return set;
        }

        private static bool IsPillar(string key) {
            if (!CustomKey.TryParse(key, out var name, out _)) return false;
            var normalized = CustomNames.Normalize(name);
            foreach (var pillar in CustomBlockSeed.PistonPillarNames)
                if (CustomNames.Normalize(pillar) == normalized)
                    return true;
            return false;
        }
    }
}
