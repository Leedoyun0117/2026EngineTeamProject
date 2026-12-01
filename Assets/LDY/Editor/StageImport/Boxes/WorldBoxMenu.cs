using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using LDY.FlowEditor;
using LDY.Piston;
using LDY.StageImport.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LDY.StageImportEditor {
    /// <summary>
    /// 상자 전용 메뉴. Variant 만들기·씬 교체는 월드 오브젝트 표(WorldObjectMap의 Box 칸)로 처리하고,
    /// 여기는 상자만의 일(대응표 box 항목 올리기, 월드2 상자 칸 중심 맞춤)만 한다. 수동 실행 전용.
    /// </summary>
    public static class WorldBoxMenu {
        private const string Root = "LDY/Objects/";
        private static readonly WorldObjectKind[] BoxOnly = { WorldObjectKind.Box };

        // ================= 1. Variant 만들기 / 2. Imported 씬의 상자 교체 (월드 오브젝트 표의 Box 칸) =================

        [MenuItem(Root + "Create World Box Variants", priority = 60)]
        public static void CreateVariants() => WorldObjectRunner.Create(BoxOnly);

        [MenuItem(Root + "Rebind Boxes In Imported Scenes (Dry Run)", priority = 61)]
        public static void RebindDryRun() => WorldObjectRunner.Rebind(BoxOnly, apply: false);

        [MenuItem(Root + "Rebind Boxes In Imported Scenes (Apply)", priority = 62)]
        public static void RebindApply() => WorldObjectRunner.Rebind(BoxOnly, apply: true);

        // ================= 1-b. 대응표(StageTileMap_World{n})의 box 항목을 Variant로 =================
        // 앞으로 임포트할 때 원본 대신 Variant가 놓이도록. 기본값(원본 상자)인 항목만 바꾸고 직접 지정한 값은 둔다.

        [MenuItem(Root + "Upgrade Box In World Maps (Dry Run)", priority = 65)]
        public static void UpgradeMapsDryRun() => UpgradeMaps(apply: false);

        [MenuItem(Root + "Upgrade Box In World Maps (Apply)", priority = 66)]
        public static void UpgradeMapsApply() => UpgradeMaps(apply: true);

        private static void UpgradeMaps(bool apply) {
            var worlds = WorldBoxMap.All.Select(s => s.World).OrderBy(w => w).ToList();
            if (apply && !EditorUtility.DisplayDialog("대응표 box 항목",
                    "다음 대응표의 box 항목이 원본 상자(기본값)이면 월드별 Variant로 바꾸고 저장합니다:\n\n" +
                    string.Join("\n", worlds.Select(StageImportPaths.WorldMap)), "적용", "취소")) return;

            var log = new FlowLog(apply ? "[WorldBox] Upgrade Box In World Maps (Apply)" : "[WorldBox] Upgrade Box In World Maps (Dry Run, 저장 안 함)");
            int total = worlds.Sum(w => WorldMapStore.UpgradeBoxOnly(w, apply, log));
            log.Info(apply ? $"결과: {total}개 바꿈" : $"결과: {total}개 바뀔 예정");
            log.Print();
        }

        // ================= 3. 월드2 상자를 칸 중심으로 =================
        // 대상: LDY Imported 월드2 씬의 BoxStage2_LDY 인스턴스만. 예상 이동량(World2BoxSnap)과 다른 것은 옮기지 않고 목록으로 남긴다.

        [MenuItem(Root + "Snap World2 Boxes To Cell Center (Dry Run)", priority = 70)]
        public static void SnapDryRun() => Snap(apply: false);

        [MenuItem(Root + "Snap World2 Boxes To Cell Center (Apply)", priority = 71)]
        public static void SnapApply() => Snap(apply: true);

        private static void Snap(bool apply) {
            var targets = ImportedScenes.Find().Where(t => t.World == World2BoxSnap.World).ToList();
            var spec = WorldBoxMap.SpecFor(World2BoxSnap.World, out _);
            if (targets.Count == 0) { Debug.Log("[WorldBox] 월드2 Imported 씬 없음"); return; }
            if (AssetDatabase.LoadAssetAtPath<GameObject>(spec.VariantPath) == null) { Debug.LogError("[WorldBox] Variant 없음: " + spec.VariantPath); return; }
            if (apply && !EditorUtility.DisplayDialog("월드2 상자 칸 중심 맞춤",
                    $"다음 씬의 {Path.GetFileName(spec.VariantPath)} 인스턴스를 (+{World2BoxSnap.ExpectedDx}, +{World2BoxSnap.ExpectedDy}) 옮겨 칸 중심에 맞추고, " +
                    "검증을 통과한 씬만 저장합니다. 다른 오브젝트는 건드리지 않습니다.\n\n" + string.Join("\n", targets.Select(t => t.ScenePath)), "적용", "취소")) return;

            var report = new StringBuilder(apply ? "[WorldBox] Snap World2 Boxes (Apply)\n" : "[WorldBox] Snap World2 Boxes (Dry Run, 저장 안 함)\n");
            report.AppendLine($"예상 이동량 dx +{World2BoxSnap.ExpectedDx}, dy +{World2BoxSnap.ExpectedDy} (허용 오차 {CellAlign.Tolerance})");
            var failures = new List<string>();
            int total = 0, moved = 0, unexpected = 0;
            bool ran = ImportedScenes.ForEach(targets, (t, scene) => {
                string line = SnapScene(scene, t.ScenePath, spec.VariantPath, apply, report, ref total, ref moved, ref unexpected, out string error);
                report.AppendLine("  " + t.FileName + ": " + line);
                if (error == null) return;
                failures.Add(t.ScenePath + " — " + error);
                Debug.LogError($"[WorldBox] {t.ScenePath}: {error} → 저장 안 함");
            });
            if (!ran) return;

            report.AppendLine($"\n합계: 인스턴스 {total}개, {(apply ? "옮김" : "옮길 것")} {moved}개, 예상 밖(안 옮김) {unexpected}개");
            if (failures.Count == 0) report.AppendLine(apply ? "결과: 성공 (모든 씬 검증 통과)" : "결과: 저장 안 함");
            else {
                report.AppendLine($"결과: 실패 {failures.Count}/{targets.Count}씬 (실패 씬은 저장 안 함)");
                foreach (var f in failures) report.AppendLine("  ✗ " + f);
            }

            if (failures.Count == 0 && unexpected == 0) Debug.Log(report.ToString()); else Debug.LogWarning(report.ToString());
        }

        private static string SnapScene(Scene scene, string scenePath, string variantPath, bool apply, StringBuilder report,
                                        ref int total, ref int moved, ref int unexpected, out string error) {
            error = null;
            // 씬을 열 때마다 다시 불러온다(열기 전 캐시는 언로드로 파괴될 수 있음).
            var variant = AssetDatabase.LoadAssetAtPath<GameObject>(variantPath);
            if (variant == null) { error = "Variant를 불러오지 못함: " + variantPath; return "실패 (Variant 로드 실패)"; }

            var boxes = ImportedScenes.InstanceRoots(scene).Where(r => r.path == variantPath).Select(r => r.go).ToList();
            var plans = boxes.Select(go => (go, before: go.transform.position, plan: World2BoxSnap.Plan(go.transform.position.x, go.transform.position.y))).ToList();
            int toMove = plans.Count(p => p.plan.Kind == SnapKind.Move);
            int already = plans.Count(p => p.plan.Kind == SnapKind.AlreadyCentered);
            var odd = plans.Where(p => p.plan.Kind == SnapKind.Unexpected).ToList();
            total += boxes.Count;
            unexpected += odd.Count;
            foreach (var p in odd)
                report.AppendLine($"    ⚠ 예상 밖 (안 옮김) {Path.GetFileName(scenePath)} '{p.go.name}' ({p.before.x:0.###},{p.before.y:0.###}) → 칸 중심까지 dx {p.plan.Dx:0.###}, dy {p.plan.Dy:0.###}");
            var moves = plans.Where(p => p.plan.Kind == SnapKind.Move).Select(p => p.plan).ToList();
            string range = moves.Count == 0 ? "" :
                $", 이동량 dx {moves.Min(m => m.Dx):0.####}~{moves.Max(m => m.Dx):0.####}, dy {moves.Min(m => m.Dy):0.####}~{moves.Max(m => m.Dy):0.####}";
            string counts = $"{Path.GetFileName(variantPath)} {boxes.Count}개 (옮길 것 {toMove}, 이미 중심 {already}, 예상 밖 {odd.Count}{range})";
            if (!apply) { moved += toMove; return counts; }
            if (toMove == 0) return counts + " → 변경 없음 (저장 안 함)";

            foreach (var p in plans.Where(p => p.plan.Kind == SnapKind.Move))
                p.go.transform.position = new Vector3(p.plan.TargetX, p.plan.TargetY, p.before.z);

            // 검증: 개수 그대로, 옮긴 것과 이미 중심이던 것은 소수부 0.5/0.5, 예상 밖은 제자리.
            int after = ImportedScenes.InstanceRoots(scene).Count(r => r.path == variantPath);
            if (after != boxes.Count) { error = $"인스턴스 수 바뀜: 기대 {boxes.Count}, 실제 {after}"; return counts + " ✗ 검증 실패"; }
            foreach (var p in plans) {
                if (p.go == null) { error = "인스턴스가 사라짐(참조 끊김)"; return counts + " ✗ 검증 실패"; }
                var pos = p.go.transform.position;
                bool ok = p.plan.Kind == SnapKind.Unexpected
                    ? pos == p.before
                    : CellAlign.IsCentered(pos.x) && CellAlign.IsCentered(pos.y) && Mathf.Approximately(pos.z, p.before.z);
                if (ok) continue;
                error = $"위치 검증 실패 '{p.go.name}': ({pos.x:0.####},{pos.y:0.####},{pos.z:0.####})";
                return counts + " ✗ 검증 실패";
            }

            if (!ImportedScenes.Save(scene)) { error = "SaveScene 실패"; return counts + " ✗ 저장 실패"; }
            moved += toMove;
            return counts + " ✓ 저장";
        }
    }

    /// <summary>
    /// 씬에서 선택한 BoxStage2_LDY 상자들 → Piston_LDY 하나. 원본 맵에 piston 기호가 칠해지기 전까지 쓰는 임시 변환.
    /// 상자 칸 = floor(위치). 머리·고정점·기둥 길이는 임포터와 같은 PistonClusterLayout(천장·바닥 = 씬 Ground 타일맵).
    /// 방향은 New Piston Direction 선택(기본 Auto)을 따르고 Dry Run에 판단 근거를 보인다.
    /// Apply는 Undo 한 번으로 되돌릴 수 있고 씬을 저장하지 않는다. 원본 맵 JSON은 건드리지 않는다.
    /// </summary>
    public static class BoxClusterToPiston {
        private const string Root = "LDY/Objects/";
        private const string BoxPrefab = WorldObjectPaths.VariantFolder + "/BoxStage2_LDY.prefab";
        private const string PistonPrefab = WorldObjectPaths.VariantFolder + "/Piston_LDY.prefab";   // PistonPaths.Prefab 와 같아야 한다
        private const string GroundName = "Ground";
        private const string RodName = "Rod";
        private const string MountName = "Mount";

        [MenuItem(Root + "Convert Box Cluster To Piston (Dry Run)", priority = 85)]
        public static void DryRun() => Run(apply: false);

        [MenuItem(Root + "Convert Box Cluster To Piston (Apply)", priority = 86)]
        public static void Apply() => Run(apply: true);

        private static void Run(bool apply) {
            var log = new StringBuilder(apply ? "[BoxToPiston] Apply (씬 저장 안 함)\n" : "[BoxToPiston] Dry Run (아무것도 바꾸지 않음)\n");

            // ---- 선택 → 상자 인스턴스 ----
            var boxes = new List<GameObject>();
            int ignored = 0;
            foreach (var picked in Selection.gameObjects) {
                var root = PrefabUtility.GetOutermostPrefabInstanceRoot(picked);
                if (root != null && root.scene.IsValid() && PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(root) == BoxPrefab) {
                    if (!boxes.Contains(root)) boxes.Add(root);
                }
                else ignored++;
            }

            log.AppendLine($"선택 {Selection.gameObjects.Length}개 → 상자(BoxStage2_LDY) {boxes.Count}개" + (ignored > 0 ? $", 상자 아님 {ignored}개 무시" : ""));
            if (boxes.Count == 0) {
                log.AppendLine("중단: 선택에 BoxStage2_LDY 상자가 없다. 하이어라키나 씬 뷰에서 덩어리의 상자들을 선택할 것.");
                Debug.LogWarning(log.ToString());
                return;
            }

            var scene = boxes[0].scene;
            if (boxes.Any(b => b.scene != scene)) {
                log.AppendLine("중단: 선택한 상자가 여러 씬에 걸쳐 있다.");
                Debug.LogError(log.ToString());
                return;
            }

            // ---- 칸 ----
            var cells = new List<GridPoint>();
            var seen = new HashSet<GridPoint>();
            int duplicates = 0;
            foreach (var b in boxes) {
                var p = b.transform.position;
                var cell = new GridPoint(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y));
                if (seen.Add(cell)) cells.Add(cell);
                else duplicates++;
            }

            // ---- 천장(씬 Ground 타일맵) ----
            var ground = FindGround(scene);
            if (ground == null) {
                log.AppendLine($"중단: 씬 '{scene.name}'에서 '{GroundName}' 타일맵을 찾지 못해 천장 고정점을 정할 수 없다.");
                Debug.LogError(log.ToString());
                return;
            }

            int minY = cells.Min(c => c.Y), maxY = cells.Max(c => c.Y);
            int mapHeight = Math.Max(ground.cellBounds.yMax, maxY + 1);
            bool IsSolid(int x, int y) => ground.HasTile(new Vector3Int(x, y, 0));
            var direction = PistonDirectionMode.Decide(PistonClusterLayout.Guess(cells, IsSolid, mapHeight, null), out var directionLine);
            bool fromFloor = direction == PistonDirection.Up;
            var layout = PistonClusterLayout.From(cells, IsSolid, mapHeight, null, fromFloor);
            var head = layout.Head;
            int missing = head.Width * head.Height - cells.Count;
            int stroke = MapPistonApply.StrokeCells(layout, fromFloor, IsSolid, mapHeight);

            log.AppendLine($"씬: {scene.path}");
            log.AppendLine($"덩어리: 칸 x {head.X}~{head.X + head.Width - 1}, y {minY}~{maxY} → {head.Width}×{head.Height} (상자 칸 {cells.Count}개)");
            if (duplicates > 0) log.AppendLine($"  ⚠ 같은 칸에 겹친 상자 {duplicates}개 (같이 지운다)");
            if (!layout.IsRectangle) log.AppendLine($"  ⚠ 직사각형이 아니다: 빈 칸 {missing}개. 덮는 사각형 {head.Width}×{head.Height} 크기로 놓는다.");
            log.AppendLine($"방향: {directionLine}");
            log.AppendLine($"피스톤: 머리 {head.Width}×{head.Height}, 루트({(fromFloor ? "바닥" : "천장")} 고정점) ({layout.AnchorX:0.##}, {layout.AnchorY:0.##}), 찍는 거리 {stroke}칸");
            log.AppendLine($"기둥: 길이 {layout.RodLength:0.##}, x {string.Join(", ", layout.RodXs.Select(x => x.ToString("0.##")))} (기둥 칸 정보가 없으니 가운데 하나)");
            if (!fromFloor && Mathf.RoundToInt(layout.AnchorY) >= mapHeight) log.AppendLine($"  ⚠ 머리 위 Ground 타일이 없다 → 맵 꼭대기(y {mapHeight})까지 기둥");
            if (layout.RodLength <= 0f) log.AppendLine($"  ⚠ 기둥 길이 0: 머리가 {(fromFloor ? "바닥" : "천장")}에 맞닿음");
            if (stroke == 0) log.AppendLine($"  ⚠ 움직일 거리 0칸: 머리 {(fromFloor ? "위" : "아래")}가 바로 Ground라 피스톤이 움직이지 않는다");

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PistonPrefab);
            var parent = boxes[0].transform.parent;
            log.AppendLine($"부모: {(parent != null ? parent.name : "(씬 루트)")}, 지울 상자: {boxes.Count}개");
            if (prefab == null || prefab.GetComponent<PistonRig>() == null) {
                log.AppendLine($"중단: {PistonPrefab} 가 없다(또는 PistonRig 없음). 먼저 LDY/Objects/Create Piston Prefabs 를 실행할 것.");
                Debug.LogError(log.ToString());
                return;
            }

            if (!apply) {
                log.AppendLine("\n문제 없으면 같은 선택 상태에서 (Apply) 실행. Apply 후 확인하고 직접 씬 저장(Ctrl+S).");
                Debug.Log(log.ToString());
                return;
            }

            if (!EditorUtility.DisplayDialog("상자 덩어리 → 피스톤",
                    $"{scene.name}: 상자 {boxes.Count}개를 지우고 Piston_LDY {head.Width}×{head.Height} 하나를 놓습니다.\n" +
                    "Ctrl+Z 로 되돌릴 수 있고, 씬은 저장하지 않습니다.", "적용", "취소")) return;

            // ---- Apply ----
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Convert Box Cluster To Piston");

            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            if (parent != null) go.transform.SetParent(parent, true);
            go.name = $"Piston_LDY {direction} ({head.Width}x{head.Height} @ {head.X},{head.Y})";
            go.transform.position = new Vector3(layout.AnchorX, layout.AnchorY, 0f);
            go.GetComponent<PistonRig>().Configure(new Vector2(head.Width, head.Height), layout.RodLength, direction);
            PlaceRod(go, layout);
            foreach (var component in go.GetComponentsInChildren<Component>(true))
                PrefabUtility.RecordPrefabInstancePropertyModifications(component);
            Undo.RegisterCreatedObjectUndo(go, "Create Piston");

            foreach (var b in boxes) Undo.DestroyObjectImmediate(b);
            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(scene);
            Selection.activeGameObject = go;

            log.AppendLine($"\n결과: '{go.name}' 놓음, 상자 {boxes.Count}개 지움. 씬은 저장하지 않았다(확인 후 Ctrl+S, 되돌리려면 Ctrl+Z).");
            Debug.Log(log.ToString());
        }

        // 임포터(PistonPlacer)와 같게: 첫 기둥 x = RodXs[0] - AnchorX. 기둥 칸이 없으니 하나뿐이다.
        private static void PlaceRod(GameObject go, PistonLayout layout) {
            float offset = layout.RodXs[0] - layout.AnchorX;
            foreach (var name in new[] { RodName, MountName }) {
                var t = go.transform.Find(name);
                if (t == null) continue;
                var p = t.localPosition;
                t.localPosition = new Vector3(offset, p.y, p.z);
            }
        }

        private static UnityEngine.Tilemaps.Tilemap FindGround(Scene scene) {
            foreach (var root in scene.GetRootGameObjects())
            foreach (var map in root.GetComponentsInChildren<UnityEngine.Tilemaps.Tilemap>(true))
                if (map.gameObject.name == GroundName)
                    return map;
            return null;
        }
    }
}
