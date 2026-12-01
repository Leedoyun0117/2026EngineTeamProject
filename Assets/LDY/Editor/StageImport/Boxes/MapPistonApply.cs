using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using LDY.Piston;
using LDY.StageImport.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace LDY.StageImportEditor {
    /// <summary>
    /// 맵 툴 최신 내보내기(_incoming/map/*.json)의 piston 칸만 지금 열린 Imported 씬에 반영한다. 씬을 다시 임포트하지 않으므로
    /// 팀원의 맵 수정·Rebind된 오브젝트·카메라·HUD는 그대로 둔다.
    /// 덩어리(상하좌우로 붙은 piston 칸) 하나 → Piston_LDY 하나. 머리·천장 고정점·기둥은 임포터와 같은 PistonClusterLayout.
    /// 천장은 씬의 Ground 타일맵(팀원 수정 반영), 기둥 칸은 JSON의 "피스톤 기둥"(별칭 포함) 칸.
    /// 덩어리 칸에 있는 BoxStage2_LDY 상자와 임시 오브젝트(Temp_*)만 지우고, 그 밖의 오브젝트는 지우지 않고 경고한다.
    /// 같은 자리·크기의 피스톤이 이미 있으면 건너뛴다. Apply는 Undo 한 번으로 되돌릴 수 있고 씬을 저장하지 않는다.
    /// stages1.json은 읽지도 바꾸지도 않는다.
    /// </summary>
    public static class MapPistonApply {
        private const string Root = "LDY/Objects/";
        private const string IncomingFolder = "_incoming/map";   // 프로젝트 폴더 기준(Assets 밖)
        private const string BoxPrefab = WorldObjectPaths.VariantFolder + "/BoxStage2_LDY.prefab";
        private const string PistonPrefab = CustomBlockSeed.PistonPrefab;
        private const string ObjectsRootName = "Imported Objects";
        private const string PistonContainerName = "piston";
        private const string GroundName = "Ground";
        private const string RodName = "Rod";
        private const string MountName = "Mount";
        private const float SameSpotTolerance = 0.05f;

        // 툴 custom 이름이 이것(정규화 후)이면 piston 칸. CustomBlockSeed의 piston 항목 이름과 별칭.
        private static readonly string[] PistonNames = { CustomBlockSeed.PistonName, "피스톤" };
        private static readonly Regex SceneNamePattern = new Regex(@"^Stage\d+-\d+_(.+?)(_v\d+)?$", RegexOptions.Compiled);

        [MenuItem(Root + "Apply Map Pistons To Scene (Dry Run)", priority = 87)]
        public static void DryRun() => Run(apply: false);

        [MenuItem(Root + "Apply Map Pistons To Scene (Apply)", priority = 88)]
        public static void Apply() => Run(apply: true);

        private sealed class Cluster {
            public List<GridPoint> Cells;
            public HashSet<GridPoint> CellSet;
            public PistonLayout Layout;
            public float JsonCeiling;
            public List<GameObject> ToDelete = new List<GameObject>();
            public List<string> DeleteLines = new List<string>();
            public List<string> Warnings = new List<string>();
            public GameObject Existing;
            public bool Blocked;   // 겹치는 다른 피스톤이 있어 놓지 않음
        }

        private static void Run(bool apply) {
            var log = new StringBuilder(apply ? "[MapPiston] Apply (씬 저장 안 함)\n" : "[MapPiston] Dry Run (아무것도 바꾸지 않음)\n");

            // ---- 씬 ----
            var scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || string.IsNullOrEmpty(scene.path) || !scene.path.StartsWith(ImportedScenes.Folder + "/")) {
                Fail(log, $"지금 열린 씬이 Imported 씬이 아니다: '{scene.path}'. {ImportedScenes.Folder}의 씬(예: Stage2-2_2-2)을 열고 실행할 것.");
                return;
            }

            var nameMatch = SceneNamePattern.Match(scene.name);
            if (!nameMatch.Success) {
                Fail(log, $"씬 이름 '{scene.name}'에서 맵 이름을 읽지 못함 (Stage{{월드}}-{{번호}}_{{맵이름}} 형식이어야 함).");
                return;
            }

            // ---- JSON ----
            var jsonPath = NewestIncomingJson(out var others);
            if (jsonPath == null) {
                Fail(log, $"{IncomingFolder}/ 에 JSON이 없다. 맵 툴 내보내기 파일을 넣고 다시 실행할 것.");
                return;
            }

            CursorStageFile file;
            try {
                file = CursorStageParser.Parse(File.ReadAllText(jsonPath));
            }
            catch (Exception e) {
                Fail(log, $"{jsonPath} 읽기 실패: {e.Message}");
                return;
            }

            var mapName = nameMatch.Groups[1].Value;
            var stage = file.Stages.FirstOrDefault(s => SceneNaming.Sanitize(s.Name) == mapName);
            log.AppendLine($"씬: {scene.path}");
            log.AppendLine($"JSON: {jsonPath}" + (others > 0 ? $" (폴더의 JSON {others + 1}개 중 가장 최근 것)" : ""));
            if (stage == null) {
                Fail(log, $"JSON에 맵 이름 '{mapName}'이 없다. 들어 있는 맵: {string.Join(", ", file.Stages.Select(s => $"{s.Name}({s.Id})"))}");
                return;
            }

            log.AppendLine($"맵: {stage.Name} (id {stage.Id}, {stage.Width}x{stage.Height})");

            // ---- 칸 분류 ----
            var keys = StageGrids.Keys(stage);
            bool IsPiston(int x, int y) => keys.Contains(x, y) && MatchesCustom(file, keys[x, y], PistonNames);
            bool IsPillar(int x, int y) => keys.Contains(x, y) && MatchesCustom(file, keys[x, y], CustomBlockSeed.PistonPillarNames);
            bool IsJsonGround(int x, int y) => keys.Contains(x, y) && keys[x, y] == ToolKeys.Ground;

            var regions = RegionFinder.Connected4(stage.Width, stage.Height, IsPiston);
            if (regions.Count == 0) {
                Fail(log, $"맵 {stage.Name}에 piston 칸이 없다 (custom 이름 {string.Join("/", PistonNames)}). 맵 툴에서 칠했는지 확인할 것.", warnOnly: true);
                return;
            }

            var ground = FindTilemap(scene, GroundName);
            if (ground == null) {
                Fail(log, $"씬에서 '{GroundName}' 타일맵을 찾지 못해 천장을 정할 수 없다.");
                return;
            }

            var tilemaps = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Tilemap>(true)).ToList();
            int mapHeight = Math.Max(stage.Height, ground.cellBounds.yMax);
            var instances = ImportedScenes.InstanceRoots(scene).ToList();
            var pistons = instances.Where(i => i.path == PistonPrefab).Select(i => i.go).ToList();
            var temps = ImportedScenes.AllObjects(scene)
                .Where(go => go.name.StartsWith(PlaceholderBlock.NamePrefix) && !PrefabUtility.IsPartOfPrefabInstance(go)).ToList();

            // ---- 덩어리별 계획 ----
            var clusters = new List<Cluster>();
            foreach (var cells in regions) {
                var c = new Cluster { Cells = cells, CellSet = new HashSet<GridPoint>(cells) };
                c.Layout = PistonClusterLayout.From(cells, (x, y) => ground.HasTile(new Vector3Int(x, y, 0)), mapHeight, IsPillar);
                c.JsonCeiling = PistonClusterLayout.From(cells, IsJsonGround, stage.Height, IsPillar).AnchorY;
                var head = c.Layout.Head;

                // 이미 놓인 피스톤
                foreach (var p in pistons) {
                    var pos = p.transform.position;
                    var rig = p.GetComponent<PistonRig>();
                    bool samePlace = Mathf.Abs(pos.x - c.Layout.AnchorX) < SameSpotTolerance && Mathf.Abs(pos.y - c.Layout.AnchorY) < SameSpotTolerance;
                    bool sameSize = rig != null && Vector2.Distance(rig.HeadSize, new Vector2(head.Width, head.Height)) < SameSpotTolerance;
                    if (samePlace && sameSize) { c.Existing = p; break; }
                    if (HeadOverlaps(p, rig, head)) {
                        c.Blocked = true;
                        c.Warnings.Add($"다른 크기·위치의 피스톤 '{p.name}' ({pos.x:0.##},{pos.y:0.##})가 이 범위와 겹친다 → 놓지 않음. 직접 확인할 것.");
                    }
                }

                // 범위 안 오브젝트
                foreach (var (go, path) in instances) {
                    if (path == PistonPrefab) continue;
                    var cell = CellOf(go);
                    if (!c.CellSet.Contains(cell)) continue;
                    if (path == BoxPrefab || path.StartsWith(StageImportPaths.TempPrefabs + "/")) {
                        c.ToDelete.Add(go);
                        c.DeleteLines.Add($"{Path.GetFileNameWithoutExtension(path)} '{go.name}' 칸 {cell} ← {Parent(go)}");
                    }
                    else c.Warnings.Add($"상자가 아닌 오브젝트 '{go.name}' ({Path.GetFileName(path)}) 칸 {cell} → 지우지 않음");
                }

                foreach (var go in temps) {
                    var cell = CellOf(go);
                    if (!c.CellSet.Contains(cell)) continue;
                    c.ToDelete.Add(go);
                    c.DeleteLines.Add($"임시 '{go.name}' 칸 {cell} ← {Parent(go)}");
                }

                // 범위 밖으로 이어진 상자(같은 덩어리였을 수 있음): 지우지 않고 알린다
                var outside = instances.Where(i => i.path == BoxPrefab && !c.CellSet.Contains(CellOf(i.go)) && TouchesCluster(CellOf(i.go), c.CellSet))
                    .Select(i => $"'{i.go.name}' {CellOf(i.go)}").ToList();
                if (outside.Count > 0) c.Warnings.Add($"범위 바로 옆 상자 {outside.Count}개는 지우지 않음: {string.Join(", ", outside)}");

                // 범위 안 타일
                foreach (var map in tilemaps) {
                    var hits = cells.Where(p => map.HasTile(new Vector3Int(p.X, p.Y, 0))).ToList();
                    if (hits.Count > 0) c.Warnings.Add($"타일맵 '{map.name}'에 타일 {hits.Count}칸 겹침 (지우지 않음): {string.Join(" ", hits.Take(10))}{(hits.Count > 10 ? " …" : "")}");
                }

                if (Mathf.Abs(c.JsonCeiling - c.Layout.AnchorY) > 0.01f)
                    c.Warnings.Add($"천장이 JSON({c.JsonCeiling:0.##})과 씬 Ground 타일맵({c.Layout.AnchorY:0.##})에서 다르다 → 씬 기준으로 놓음");
                if (!c.Layout.IsRectangle)
                    c.Warnings.Add($"직사각형이 아님: 빈 칸 {head.Width * head.Height - cells.Count}개, 덮는 사각형 {head.Width}×{head.Height}로 놓음");
                if (Mathf.RoundToInt(c.Layout.AnchorY) >= mapHeight)
                    c.Warnings.Add($"머리 위 Ground 타일이 없다 → 맵 꼭대기(y {mapHeight})까지 기둥");
                clusters.Add(c);
            }

            // ---- 보고 ----
            log.AppendLine($"piston 덩어리 {clusters.Count}개, 씬의 기존 Piston_LDY {pistons.Count}개\n");
            for (var i = 0; i < clusters.Count; i++) {
                var c = clusters[i];
                var h = c.Layout.Head;
                int toolTop = stage.Height - 1 - (h.Y + h.Height - 1), toolBottom = stage.Height - 1 - h.Y;
                log.AppendLine($"#{i + 1} 칸 x {h.X}~{h.X + h.Width - 1}, y {h.Y}~{h.Y + h.Height - 1} (툴 열 {h.X}~{h.X + h.Width - 1}, 행 {toolTop}~{toolBottom}) → {h.Width}×{h.Height}, piston 칸 {c.Cells.Count}개");
                log.AppendLine($"   피스톤: 루트(천장 고정점) ({c.Layout.AnchorX:0.##}, {c.Layout.AnchorY:0.##}), 머리 {h.Width}×{h.Height}, 기둥 길이 {c.Layout.RodLength:0.##}");
                log.AppendLine($"   기둥 x: {string.Join(", ", c.Layout.RodXs.Select(x => x.ToString("0.##")))} ({(c.Layout.RodXs.Count > 1 || HasPillarAbove(c, IsPillar, ground, mapHeight) ? "기둥 칸 열마다" : "기둥 칸 없음 → 가운데 하나")})");
                if (c.Existing != null) log.AppendLine($"   ✓ 이미 있음: '{c.Existing.name}' → 건너뜀");
                else if (c.Blocked) log.AppendLine("   ✗ 겹치는 피스톤이 있어 건너뜀");
                else {
                    log.AppendLine($"   지울 것 {c.ToDelete.Count}개" + (c.ToDelete.Count == 0 ? " (범위에 상자 없음 → 피스톤만 놓음)" : ":"));
                    foreach (var line in c.DeleteLines) log.AppendLine("     - " + line);
                }

                foreach (var w in c.Warnings) log.AppendLine("   ⚠ " + w);
            }

            var work = clusters.Where(c => c.Existing == null && !c.Blocked).ToList();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PistonPrefab);
            if (prefab == null || prefab.GetComponent<PistonRig>() == null) {
                Fail(log, $"\n중단: {PistonPrefab} 가 없다(또는 PistonRig 없음). 먼저 LDY/Objects/Create Piston Prefabs 를 실행할 것.");
                return;
            }

            if (work.Count == 0) {
                log.AppendLine("\n놓을 피스톤 없음 (모두 이미 있거나 건너뜀).");
                Debug.Log(log.ToString());
                return;
            }

            int deleteCount = work.Sum(c => c.ToDelete.Count);
            if (!apply) {
                log.AppendLine($"\n요약: 피스톤 {work.Count}개 놓기, 오브젝트 {deleteCount}개 지우기. 문제 없으면 (Apply) 실행 → 확인 후 직접 Ctrl+S.");
                if (clusters.Any(c => c.Warnings.Count > 0)) Debug.LogWarning(log.ToString()); else Debug.Log(log.ToString());
                return;
            }

            if (!EditorUtility.DisplayDialog("맵 piston 칸 → 씬",
                    $"{scene.name}: Piston_LDY {work.Count}개를 놓고 상자·임시 오브젝트 {deleteCount}개를 지웁니다.\n" +
                    "Ctrl+Z 한 번으로 되돌릴 수 있고, 씬은 저장하지 않습니다.", "적용", "취소")) return;

            // ---- Apply ----
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Apply Map Pistons To Scene");

            var container = PistonContainer(scene);
            var placed = new List<GameObject>();
            foreach (var c in work) {
                var h = c.Layout.Head;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                if (container != null) go.transform.SetParent(container, true);
                go.name = $"Piston_LDY ({h.Width}x{h.Height} @ {h.X},{h.Y})";
                go.transform.position = new Vector3(c.Layout.AnchorX, c.Layout.AnchorY, 0f);
                go.GetComponent<PistonRig>().Configure(new Vector2(h.Width, h.Height), c.Layout.RodLength);
                PlaceRods(go, c.Layout);
                foreach (var component in go.GetComponentsInChildren<Component>(true))
                    PrefabUtility.RecordPrefabInstancePropertyModifications(component);
                Undo.RegisterCreatedObjectUndo(go, "Create Piston");
                placed.Add(go);

                foreach (var d in c.ToDelete.Where(d => d != null)) Undo.DestroyObjectImmediate(d);
            }

            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(scene);
            Selection.objects = placed.Cast<UnityEngine.Object>().ToArray();

            log.AppendLine($"\n결과: 피스톤 {placed.Count}개 놓음, 오브젝트 {deleteCount}개 지움. 씬은 저장하지 않았다(확인 후 Ctrl+S, 되돌리려면 Ctrl+Z).");
            Debug.Log(log.ToString());
        }

        // ---------------- 도우미 ----------------

        private static void Fail(StringBuilder log, string message, bool warnOnly = false) {
            log.AppendLine(message);
            if (warnOnly) Debug.LogWarning(log.ToString()); else Debug.LogError(log.ToString());
        }

        private static string NewestIncomingJson(out int others) {
            others = 0;
            var folder = Path.Combine(Path.GetDirectoryName(Application.dataPath) ?? "", IncomingFolder);
            if (!Directory.Exists(folder)) return null;
            var files = new DirectoryInfo(folder).GetFiles("*.json").OrderByDescending(f => f.LastWriteTimeUtc).ToList();
            if (files.Count == 0) return null;
            others = files.Count - 1;
            return IncomingFolder + "/" + files[0].Name;
        }

        private static bool MatchesCustom(CursorStageFile file, string key, IEnumerable<string> names) {
            if (string.IsNullOrEmpty(key)) return false;
            string name = key;
            if (key.StartsWith(ToolKeys.CustomPrefix)) {
                var custom = file.FindCustom(key);
                if (custom == null) return false;
                name = custom.Name;
            }

            var normalized = CustomNames.Normalize(name);
            return names.Any(n => CustomNames.Normalize(n) == normalized);
        }

        private static GridPoint CellOf(GameObject go) {
            var p = go.transform.position;
            return new GridPoint(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y));
        }

        private static bool TouchesCluster(GridPoint p, HashSet<GridPoint> cells) =>
            cells.Contains(new GridPoint(p.X + 1, p.Y)) || cells.Contains(new GridPoint(p.X - 1, p.Y)) ||
            cells.Contains(new GridPoint(p.X, p.Y + 1)) || cells.Contains(new GridPoint(p.X, p.Y - 1));

        // 피스톤 머리는 루트(천장 고정점) 아래 RodLength만큼, 가로 가운데 = 루트 x.
        private static bool HeadOverlaps(GameObject piston, PistonRig rig, GridRect head) {
            if (rig == null) return false;
            var pos = piston.transform.position;
            var size = rig.HeadSize;
            float top = pos.y - rig.RodLength, bottom = top - size.y;
            float left = pos.x - size.x * 0.5f, right = pos.x + size.x * 0.5f;
            return left < head.X + head.Width - 0.01f && right > head.X + 0.01f &&
                   bottom < head.Y + head.Height - 0.01f && top > head.Y + 0.01f;
        }

        private static bool HasPillarAbove(Cluster c, Func<int, int, bool> isPillar, Tilemap ground, int mapHeight) {
            var h = c.Layout.Head;
            for (var x = h.X; x < h.X + h.Width; x++)
            for (var y = h.Y + h.Height; y < mapHeight && !ground.HasTile(new Vector3Int(x, y, 0)); y++)
                if (isPillar(x, y)) return true;
            return false;
        }

        private static string Parent(GameObject go) => go.transform.parent != null ? go.transform.parent.name : "(씬 루트)";

        // "Imported Objects/piston" (없으면 만든다). "Imported Objects"가 없으면 씬 루트.
        private static Transform PistonContainer(Scene scene) {
            Transform objects = null;
            foreach (var root in scene.GetRootGameObjects()) {
                objects = root.name == ObjectsRootName ? root.transform : root.transform.Find(ObjectsRootName);
                if (objects != null) break;
            }

            if (objects == null) return null;
            var child = objects.Find(PistonContainerName);
            if (child != null) return child;
            var go = new GameObject(PistonContainerName);
            go.transform.SetParent(objects, false);
            Undo.RegisterCreatedObjectUndo(go, "Create Piston Container");
            return go.transform;
        }

        // PistonPlacer와 같게: 첫 기둥은 프리팹의 Rod·Mount를 옮기고, 나머지는 복제.
        private static void PlaceRods(GameObject go, PistonLayout layout) {
            var rod = go.transform.Find(RodName);
            var mount = go.transform.Find(MountName);
            if (rod == null) return;
            for (var i = 0; i < layout.RodXs.Count; i++) {
                var offset = layout.RodXs[i] - layout.AnchorX;
                MoveX(i == 0 ? rod : Clone(rod, i), offset);
                if (mount != null) MoveX(i == 0 ? mount : Clone(mount, i), offset);
            }
        }

        private static Transform Clone(Transform original, int index) {
            var copy = UnityEngine.Object.Instantiate(original.gameObject, original.parent).transform;
            copy.name = $"{original.name} ({index})";
            return copy;
        }

        private static void MoveX(Transform t, float x) {
            var p = t.localPosition;
            t.localPosition = new Vector3(x, p.y, p.z);
        }

        private static Tilemap FindTilemap(Scene scene, string name) {
            foreach (var root in scene.GetRootGameObjects())
            foreach (var map in root.GetComponentsInChildren<Tilemap>(true))
                if (map.gameObject.name == name)
                    return map;
            return null;
        }
    }
}
