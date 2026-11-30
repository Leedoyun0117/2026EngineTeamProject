using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using LDY.FlowEditor;
using LDY.StageImport.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LDY.StageImportEditor {
    /// <summary>
    /// 월드별 상자 Variant(WorldBoxMap) 만들기 + Imported 씬에 놓인 원본 상자를 Variant로 교체. 수동 실행 전용.
    /// 원본(Main/Box, Main/BoxStage2)은 읽기만 한다. 변경은 Assets/LDY 아래 Variant·LDY 그림·LDY Imported 씬에만.
    /// </summary>
    public static class WorldBoxMenu {
        private const string Root = "LDY/Objects/";
        private const float CellPpu = 40f;
        private const string PpuPath = "m_TextureImporterSettings.m_SpritePixelsToUnits";
        private const string ImportedFolder = "Assets/LDY/Scenes/Imported";
        private static readonly Regex SceneName = new Regex(@"^Stage(\d+)-\d+_", RegexOptions.Compiled);

        // ================= 1. Variant 만들기 =================

        [MenuItem(Root + "Create World Box Variants", priority = 60)]
        public static void CreateVariants() {
            var report = new StringBuilder("[WorldBox] Create World Box Variants\n");
            var specs = WorldBoxMap.All.OrderBy(s => s.World).ToList();

            // (1) 그림 PPU 확인. LDY 소유이고 스케일 보정 중인 프리팹이 없을 때만 40으로 바꾼다.
            var ppuPlan = PlanPpu(specs, report, out var blockedArt);
            if (ppuPlan.Count > 0 && !EditorUtility.DisplayDialog("상자 그림 PPU",
                    "다음 그림을 PPU 40으로 바꿉니다:\n\n" + string.Join("\n", ppuPlan) +
                    "\n\n같은 그림을 쓰는 팀원 프리팹은 그림 크기가 달라집니다(보고에 목록).", "적용", "취소")) return;
            foreach (var art in ppuPlan) SetPpu(art, report);

            // (2) Variant 만들기 (이미 있으면 스프라이트·콜라이더 갱신, GUID 유지)
            bool ok = true;
            foreach (var spec in specs) {
                report.AppendLine($"\n== 월드 {spec.World}: {spec.VariantPath}");
                if (blockedArt.Contains(spec.ArtPath)) {
                    report.AppendLine("중단: 그림 PPU가 40이 아니어서 크기를 맞출 수 없음 (위 PPU 보고 참고)");
                    ok = false;
                    continue;
                }

                ok &= CreateOne(spec, report);
            }

            AssetDatabase.SaveAssets();
            report.AppendLine(ok ? "\n결과: 성공" : "\n결과: 일부 실패 (위 '중단:' 참고)");
            if (ok) Debug.Log(report.ToString()); else Debug.LogError(report.ToString());
        }

        private static List<string> PlanPpu(List<WorldBoxSpec> specs, StringBuilder report, out HashSet<string> blocked) {
            var plan = new List<string>();
            blocked = new HashSet<string>();
            var variantPaths = new HashSet<string>(specs.Select(s => s.VariantPath));
            report.AppendLine("\n[그림 PPU]");
            foreach (var art in specs.Select(s => s.ArtPath).Distinct()) {
                var importer = AssetImporter.GetAtPath(art);
                if (importer == null) { report.AppendLine($"  {art}: 그림 없음"); blocked.Add(art); continue; }
                float ppu = ReadPpu(importer);
                var users = PrefabUsers(art).Where(u => !variantPaths.Contains(u.path)).ToList();
                string userText = users.Count == 0 ? "다른 프리팹 없음" : string.Join(", ", users.Select(u => $"{u.path}(스케일 {u.scale:0.##})"));
                if (Mathf.Approximately(ppu, CellPpu)) { report.AppendLine($"  {art}: PPU {ppu} → 그대로 | 사용 프리팹: {userText}"); continue; }
                if (!art.StartsWith("Assets/LDY/")) {
                    report.AppendLine($"  {art}: PPU {ppu}, LDY 소유 아님 → 바꾸지 않음 (소유자 요청 필요)");
                    blocked.Add(art);
                    continue;
                }

                var compensated = users.Where(u => !Mathf.Approximately(u.scale, 1f)).ToList();
                if (compensated.Count > 0) {
                    report.AppendLine($"  {art}: PPU {ppu}, 스케일로 보정 중인 프리팹이 있어 바꾸지 않음: " +
                                      string.Join(", ", compensated.Select(u => $"{u.path}(스케일 {u.scale:0.##})")));
                    blocked.Add(art);
                    continue;
                }

                report.AppendLine($"  {art}: PPU {ppu} → {CellPpu} 예정 | 사용 프리팹: {userText}");
                plan.Add(art);
            }

            return plan;
        }

        private static float ReadPpu(AssetImporter importer) {
            if (importer is TextureImporter texture) return texture.spritePixelsPerUnit;
            var prop = new SerializedObject(importer).FindProperty(PpuPath);
            return prop != null ? prop.floatValue : -1f;
        }

        private static void SetPpu(string art, StringBuilder report) {
            var importer = AssetImporter.GetAtPath(art);
            if (importer is TextureImporter texture) {
                texture.spritePixelsPerUnit = CellPpu;
            } else {
                var so = new SerializedObject(importer);
                var prop = so.FindProperty(PpuPath);
                if (prop == null) { report.AppendLine($"  {art}: PPU 속성을 찾지 못함 → 바꾸지 않음"); return; }
                prop.floatValue = CellPpu;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            importer.SaveAndReimport();
            report.AppendLine($"  {art}: PPU {CellPpu}로 바꿈 (지금 값 {ReadPpu(AssetImporter.GetAtPath(art))})");
        }

        // 이 그림의 스프라이트를 쓰는 프리팹과, 그 렌더러의 스케일(lossyScale, 축 중 1에서 가장 먼 값).
        private static List<(string path, float scale)> PrefabUsers(string art) {
            var list = new List<(string, float)>();
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" })) {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (!AssetDatabase.GetDependencies(path, false).Contains(art)) continue;
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null) continue;
                foreach (var r in prefab.GetComponentsInChildren<SpriteRenderer>(true)) {
                    if (r.sprite == null || AssetDatabase.GetAssetPath(r.sprite) != art) continue;
                    var s = r.transform.lossyScale;
                    float worst = Mathf.Abs(Mathf.Abs(s.x) - 1f) > Mathf.Abs(Mathf.Abs(s.y) - 1f) ? Mathf.Abs(s.x) : Mathf.Abs(s.y);
                    list.Add((path, worst));
                }
            }

            return list;
        }

        // 없으면 원본의 Variant로 만들고, 있으면 그 에셋을 열어 스프라이트·콜라이더만 갱신한다(같은 경로에 저장 → GUID 유지).
        private static bool CreateOne(WorldBoxSpec spec, StringBuilder report) {
            if (!spec.VariantPath.StartsWith("Assets/LDY/")) { report.AppendLine("중단: LDY 밖의 경로는 쓰지 않음"); return false; }
            var basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(spec.BasePath);
            if (basePrefab == null) { report.AppendLine("중단: 원본 프리팹 없음: " + spec.BasePath); return false; }
            var sprites = AssetDatabase.LoadAllAssetRepresentationsAtPath(spec.ArtPath).OfType<Sprite>().ToList();
            var sprite = sprites.FirstOrDefault(s => s.name == spec.SpriteName) ?? (sprites.Count == 1 ? sprites[0] : null);
            if (sprite == null) { report.AppendLine($"중단: 스프라이트 '{spec.SpriteName}'를 찾지 못함: {spec.ArtPath} ({sprites.Count}개)"); return false; }

            bool existed = AssetDatabase.LoadAssetAtPath<GameObject>(spec.VariantPath) != null;
            string guidBefore = existed ? AssetDatabase.AssetPathToGUID(spec.VariantPath) : null;
            if (existed) {
                if (!IsVariantOf(spec)) { report.AppendLine("중단: 기존 에셋이 원본의 Variant가 아님 → 건드리지 않음"); return false; }
                var root = PrefabUtility.LoadPrefabContents(spec.VariantPath);
                try {
                    if (!ApplyArt(root, sprite, spec, report)) return false;
                    PrefabUtility.SaveAsPrefabAsset(root, spec.VariantPath, out bool saved);
                    if (!saved) { report.AppendLine("중단: 저장 실패"); return false; }
                } finally {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            } else {
                if (!EnsureFolder(WorldBoxMap.VariantFolder)) { report.AppendLine("중단: 폴더를 만들지 못함: " + WorldBoxMap.VariantFolder); return false; }
                // 열려 있는 씬을 더럽히지 않도록 프리뷰 씬에서 만든다.
                var preview = EditorSceneManager.NewPreviewScene();
                try {
                    var instance = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab, preview);
                    if (!ApplyArt(instance, sprite, spec, report)) return false;
                    PrefabUtility.SaveAsPrefabAsset(instance, spec.VariantPath, out bool saved);
                    if (!saved) { report.AppendLine("중단: 저장 실패"); return false; }
                } finally {
                    EditorSceneManager.ClosePreviewScene(preview);
                }
            }

            if (!IsVariantOf(spec)) { report.AppendLine("중단: 저장한 에셋이 원본의 Variant가 아님 → 확인 필요"); return false; }
            string guidAfter = AssetDatabase.AssetPathToGUID(spec.VariantPath);
            if (existed && guidAfter != guidBefore) { report.AppendLine($"중단: GUID가 바뀜 {guidBefore} → {guidAfter}"); return false; }

            var variant = AssetDatabase.LoadAssetAtPath<GameObject>(spec.VariantPath);
            var r = variant.GetComponent<SpriteRenderer>();
            var c = variant.GetComponent<BoxCollider2D>();
            var bounds = sprite.bounds;
            var pivot = new Vector2(sprite.pivot.x / sprite.rect.width, sprite.pivot.y / sprite.rect.height);
            report.AppendLine((existed ? "갱신" : "생성") + $": Variant of {spec.BasePath} (GUID {guidAfter})");
            report.AppendLine($"  스프라이트 {(r != null && r.sprite == sprite ? sprite.name : "✗ 적용 안 됨")} (PPU {sprite.pixelsPerUnit}, {sprite.rect.width}x{sprite.rect.height}px → " +
                              $"{bounds.size.x:0.###}x{bounds.size.y:0.###}유닛, 중심 {bounds.center.x:0.###},{bounds.center.y:0.###}, 피벗 {pivot.x:0.###},{pivot.y:0.###})");
            if (bounds.center.sqrMagnitude > 0.0001f)
                report.AppendLine("  ⚠ 그림 중심이 원점에서 벗어남 → 'Apply Box Art Import Settings'로 피벗 Center가 적용됐는지 확인");
            report.AppendLine(c != null ? $"  콜라이더 size {c.size.x:0.###}x{c.size.y:0.###}, offset {c.offset.x:0.###},{c.offset.y:0.###}" : "  콜라이더 없음 (원본에 BoxCollider2D 없음)");
            return true;
        }

        // 루트 SpriteRenderer에 월드 그림, BoxCollider2D는 그림 여백과 상관없이 한 칸(1×1, 중심 원점).
        private static bool ApplyArt(GameObject root, Sprite sprite, WorldBoxSpec spec, StringBuilder report) {
            var renderer = root.GetComponent<SpriteRenderer>();
            if (renderer == null) { report.AppendLine("중단: 루트에 SpriteRenderer 없음"); return false; }
            renderer.sprite = sprite;
            var collider = root.GetComponent<BoxCollider2D>();
            if (collider != null) {
                collider.size = new Vector2(spec.ColliderSize, spec.ColliderSize);
                collider.offset = Vector2.zero;
            }

            return true;
        }

        private static bool IsVariantOf(WorldBoxSpec spec) {
            var variant = AssetDatabase.LoadAssetAtPath<GameObject>(spec.VariantPath);
            if (variant == null || PrefabUtility.GetPrefabAssetType(variant) != PrefabAssetType.Variant) return false;
            var source = PrefabUtility.GetCorrespondingObjectFromSource(variant);
            return source != null && AssetDatabase.GetAssetPath(source) == spec.BasePath;
        }

        private static bool EnsureFolder(string folder) {
            if (AssetDatabase.IsValidFolder(folder)) return true;
            var parent = Path.GetDirectoryName(folder)?.Replace('\\', '/');
            if (string.IsNullOrEmpty(parent) || !EnsureFolder(parent)) return false;
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
            return AssetDatabase.IsValidFolder(folder);
        }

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

        // ================= 2. Imported 씬의 상자 교체 =================

        private readonly struct Target {
            public Target(string scenePath, int world) { ScenePath = scenePath; World = world; }
            public string ScenePath { get; }
            public int World { get; }
        }

        private readonly struct Snapshot {
            public Snapshot(GameObject go) {
                Go = go;
                Parent = go.transform.parent;
                Sibling = go.transform.GetSiblingIndex();
                Position = go.transform.localPosition;
                Rotation = go.transform.localRotation;
                Scale = go.transform.localScale;
            }

            public GameObject Go { get; }
            public Transform Parent { get; }
            public int Sibling { get; }
            public Vector3 Position { get; }
            public Quaternion Rotation { get; }
            public Vector3 Scale { get; }

            public bool Same(out string why) {
                why = null;
                if (Go == null) { why = "인스턴스가 다른 객체로 바뀜(참조 끊김 가능)"; return false; }
                var t = Go.transform;
                if (t.parent != Parent || t.GetSiblingIndex() != Sibling) why = "부모/순서 바뀜";
                else if (t.localPosition != Position) why = $"위치 바뀜 {Position} → {t.localPosition}";
                else if (t.localRotation != Rotation) why = "회전 바뀜";
                else if (t.localScale != Scale) why = $"스케일 바뀜 {Scale} → {t.localScale}";
                if (why != null) why = Go.name + ": " + why;
                return why == null;
            }
        }

        [MenuItem(Root + "Rebind Boxes In Imported Scenes (Dry Run)", priority = 61)]
        public static void RebindDryRun() => Rebind(apply: false);

        [MenuItem(Root + "Rebind Boxes In Imported Scenes (Apply)", priority = 62)]
        public static void RebindApply() => Rebind(apply: true);

        private static void Rebind(bool apply) {
            var targets = FindTargets();
            if (targets.Count == 0) { Debug.Log("[WorldBox] 대상 씬 없음"); return; }
            foreach (var w in targets.Select(t => t.World).Distinct()) {
                var path = WorldBoxMap.PathFor(w, out _);
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) {
                    Debug.LogError($"[WorldBox] 월드 {w} 상자 Variant 없음: {path} → 'Create World Box Variants' 먼저 실행");
                    return;
                }
            }

            if (apply && !EditorUtility.DisplayDialog("상자 Variant 교체",
                    "LDY Imported 씬의 원본 상자 인스턴스를 월드별 Variant로 바꾸고, 검증을 통과한 씬만 저장합니다:\n\n" +
                    string.Join("\n", targets.Select(t => t.ScenePath)), "적용", "취소")) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var report = new StringBuilder(apply ? "[WorldBox] Rebind Boxes (Apply)\n" : "[WorldBox] Rebind Boxes (Dry Run, 메모리에서 교체·검증만, 저장 안 함)\n");
            var failures = new List<string>();
            var setup = EditorSceneManager.GetSceneManagerSetup();
            try {
                foreach (var t in targets) {
                    string line = ProcessScene(t, apply, out string error);
                    report.AppendLine("  " + Path.GetFileName(t.ScenePath) + ": " + line);
                    if (error == null) continue;
                    failures.Add(t.ScenePath + " — " + error);
                    Debug.LogError($"[WorldBox] {t.ScenePath}: {error} → 저장 안 함");
                }
            } finally {
                // 저장 안 한 메모리 변경(Dry Run, 검증 실패)을 버리고 원래 씬 구성으로 되돌린다.
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                if (setup.Length > 0) EditorSceneManager.RestoreSceneManagerSetup(setup);
            }

            report.AppendLine();
            if (failures.Count == 0) report.AppendLine(apply ? "결과: 성공 (모든 씬 검증 통과)" : "결과: 모든 씬 검증 통과 (저장 안 함)");
            else {
                report.AppendLine($"결과: 실패 {failures.Count}/{targets.Count}씬 (실패 씬은 저장 안 함)");
                foreach (var f in failures) report.AppendLine("  ✗ " + f);
            }

            AppendTeamScenes(report);
            if (failures.Count == 0) Debug.Log(report.ToString()); else Debug.LogError(report.ToString());
        }

        private static string ProcessScene(Target t, bool apply, out string error) {
            error = null;
            var scene = EditorSceneManager.OpenScene(t.ScenePath, OpenSceneMode.Single);

            // OpenScene 직후 다시 불러온다 (씬 열기 전 캐시는 언로드로 파괴될 수 있음).
            var spec = WorldBoxMap.SpecFor(t.World, out bool fellBack);
            var variant = AssetDatabase.LoadAssetAtPath<GameObject>(spec.VariantPath);
            string warn = fellBack ? $" ⚠ 월드 {t.World} 매핑 없음 → {Path.GetFileName(spec.VariantPath)}로 대체" : "";
            if (variant == null) { error = "Variant를 불러오지 못함: " + spec.VariantPath; return "실패 (Variant 로드 실패)" + warn; }

            var roots = InstanceRoots(scene).ToList();
            var originals = roots.Where(r => r.path == spec.BasePath).Select(r => r.go).ToList();
            var otherOriginals = roots.Count(r => r.path != spec.BasePath && WorldBoxMap.IsOriginal(r.path));
            int nested = NestedOriginals(scene);
            int originalBefore = originals.Count;
            int variantBefore = roots.Count(r => r.path == spec.VariantPath);
            string extra = (otherOriginals > 0 ? $" | 다른 원본 상자 {otherOriginals}개는 바탕이 달라 건너뜀" : "") +
                           (nested > 0 ? $" | 다른 프리팹 안에 든 원본 상자 {nested}개는 건드리지 않음" : "") + warn;
            if (originalBefore == 0) return $"{Path.GetFileName(spec.BasePath)} 0개 → 변경 없음 (저장 안 함){extra}";

            var snapshots = originals.Select(go => new Snapshot(go)).ToList();
            foreach (var go in originals)
                PrefabUtility.ReplacePrefabAssetOfPrefabInstance(go, variant, InteractionMode.AutomatedAction);

            bool variantAlive = variant != null;
            var after = InstanceRoots(scene).ToList();
            int originalAfter = after.Count(r => r.path == spec.BasePath);
            int variantAfter = after.Count(r => r.path == spec.VariantPath);
            var check = InstanceRebindCheck.Verify(variantAlive, originalBefore, variantBefore, originalAfter, variantAfter);
            string counts = $"{Path.GetFileName(spec.BasePath)} {originalBefore}개 → {Path.GetFileName(spec.VariantPath)} " +
                            $"(교체 후 원본 {originalAfter}개, Variant {variantAfter}개 / 기대 {variantBefore + originalBefore}개)";
            if (!check.Ok) { error = check.Error; return counts + " ✗ 검증 실패" + extra; }

            foreach (var s in snapshots) {
                if (s.Same(out string why)) continue;
                error = "위치·회전·스케일·부모 유지 실패: " + why;
                return counts + " ✗ 검증 실패" + extra;
            }

            if (!apply) return counts + " ✓ 검증 통과 (시뮬레이션)" + extra;
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) { error = "SaveScene 실패"; return counts + " ✗ 저장 실패" + extra; }
            return counts + " ✓ 저장" + extra;
        }

        // ================= 3. 월드2 상자를 칸 중심으로 =================
        // 대상: LDY Imported 월드2 씬의 BoxStage2_LDY 인스턴스만. 예상 이동량(World2BoxSnap)과 다른 것은 옮기지 않고 목록으로 남긴다.

        [MenuItem(Root + "Snap World2 Boxes To Cell Center (Dry Run)", priority = 70)]
        public static void SnapDryRun() => Snap(apply: false);

        [MenuItem(Root + "Snap World2 Boxes To Cell Center (Apply)", priority = 71)]
        public static void SnapApply() => Snap(apply: true);

        private static void Snap(bool apply) {
            var targets = FindTargets().Where(t => t.World == World2BoxSnap.World).ToList();
            var spec = WorldBoxMap.SpecFor(World2BoxSnap.World, out _);
            if (targets.Count == 0) { Debug.Log("[WorldBox] 월드2 Imported 씬 없음"); return; }
            if (AssetDatabase.LoadAssetAtPath<GameObject>(spec.VariantPath) == null) { Debug.LogError("[WorldBox] Variant 없음: " + spec.VariantPath); return; }
            if (apply && !EditorUtility.DisplayDialog("월드2 상자 칸 중심 맞춤",
                    $"다음 씬의 {Path.GetFileName(spec.VariantPath)} 인스턴스를 (+{World2BoxSnap.ExpectedDx}, +{World2BoxSnap.ExpectedDy}) 옮겨 칸 중심에 맞추고, " +
                    "검증을 통과한 씬만 저장합니다. 다른 오브젝트는 건드리지 않습니다.\n\n" + string.Join("\n", targets.Select(t => t.ScenePath)), "적용", "취소")) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var report = new StringBuilder(apply ? "[WorldBox] Snap World2 Boxes (Apply)\n" : "[WorldBox] Snap World2 Boxes (Dry Run, 저장 안 함)\n");
            report.AppendLine($"예상 이동량 dx +{World2BoxSnap.ExpectedDx}, dy +{World2BoxSnap.ExpectedDy} (허용 오차 {CellAlign.Tolerance})");
            var failures = new List<string>();
            int total = 0, moved = 0, unexpected = 0;
            var setup = EditorSceneManager.GetSceneManagerSetup();
            try {
                foreach (var t in targets) {
                    string line = SnapScene(t.ScenePath, spec.VariantPath, apply, report, ref total, ref moved, ref unexpected, out string error);
                    report.AppendLine("  " + Path.GetFileName(t.ScenePath) + ": " + line);
                    if (error == null) continue;
                    failures.Add(t.ScenePath + " — " + error);
                    Debug.LogError($"[WorldBox] {t.ScenePath}: {error} → 저장 안 함");
                }
            } finally {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                if (setup.Length > 0) EditorSceneManager.RestoreSceneManagerSetup(setup);
            }

            report.AppendLine($"\n합계: 인스턴스 {total}개, {(apply ? "옮김" : "옮길 것")} {moved}개, 예상 밖(안 옮김) {unexpected}개");
            if (failures.Count == 0) report.AppendLine(apply ? "결과: 성공 (모든 씬 검증 통과)" : "결과: 저장 안 함");
            else {
                report.AppendLine($"결과: 실패 {failures.Count}/{targets.Count}씬 (실패 씬은 저장 안 함)");
                foreach (var f in failures) report.AppendLine("  ✗ " + f);
            }

            if (failures.Count == 0 && unexpected == 0) Debug.Log(report.ToString()); else Debug.LogWarning(report.ToString());
        }

        private static string SnapScene(string scenePath, string variantPath, bool apply, StringBuilder report,
                                        ref int total, ref int moved, ref int unexpected, out string error) {
            error = null;
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            // 씬을 열 때마다 다시 불러온다(열기 전 캐시는 언로드로 파괴될 수 있음).
            var variant = AssetDatabase.LoadAssetAtPath<GameObject>(variantPath);
            if (variant == null) { error = "Variant를 불러오지 못함: " + variantPath; return "실패 (Variant 로드 실패)"; }

            var boxes = InstanceRoots(scene).Where(r => r.path == variantPath).Select(r => r.go).ToList();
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
            int after = InstanceRoots(scene).Count(r => r.path == variantPath);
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

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) { error = "SaveScene 실패"; return counts + " ✗ 저장 실패"; }
            moved += toMove;
            return counts + " ✓ 저장";
        }

        private static IEnumerable<(GameObject go, string path)> InstanceRoots(Scene scene) {
            foreach (var root in scene.GetRootGameObjects())
            foreach (var tr in root.GetComponentsInChildren<Transform>(true)) {
                var go = tr.gameObject;
                if (!PrefabUtility.IsOutermostPrefabInstanceRoot(go)) continue;
                yield return (go, PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(go));
            }
        }

        private static int NestedOriginals(Scene scene) {
            int n = 0;
            foreach (var root in scene.GetRootGameObjects())
            foreach (var tr in root.GetComponentsInChildren<Transform>(true)) {
                var go = tr.gameObject;
                if (!PrefabUtility.IsAnyPrefabInstanceRoot(go) || PrefabUtility.IsOutermostPrefabInstanceRoot(go)) continue;
                if (WorldBoxMap.IsOriginal(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(go))) n++;
            }

            return n;
        }

        private static List<Target> FindTargets() {
            var list = new List<Target>();
            foreach (var g in AssetDatabase.FindAssets("t:Scene", new[] { ImportedFolder })) {
                var path = AssetDatabase.GUIDToAssetPath(g);
                var m = SceneName.Match(Path.GetFileName(path));
                if (!m.Success || !path.StartsWith("Assets/LDY/")) continue;
                list.Add(new Target(path, int.Parse(m.Groups[1].Value)));
            }

            return list.OrderBy(t => t.ScenePath, System.StringComparer.Ordinal).ToList();
        }

        // 팀원 씬은 고치지 않고, 원본 상자를 쓰는 곳만 알린다.
        private static void AppendTeamScenes(StringBuilder report) {
            var guids = WorldBoxMap.OriginalPrefabs.Select(p => (p, AssetDatabase.AssetPathToGUID(p))).ToList();
            report.AppendLine("\n[팀원 씬 — 원본 상자 사용 중, 이번엔 수정 안 함]");
            var root = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            foreach (var g in AssetDatabase.FindAssets("t:Scene", new[] { "Assets" })) {
                var path = AssetDatabase.GUIDToAssetPath(g);
                if (path.StartsWith("Assets/LDY/")) continue;
                string text;
                try { text = File.ReadAllText(Path.Combine(root, path)); } catch (IOException) { continue; }
                var used = guids.Where(x => !string.IsNullOrEmpty(x.Item2) && text.Contains(x.Item2)).Select(x => Path.GetFileName(x.p)).ToList();
                if (used.Count > 0) report.AppendLine($"  {path}: {string.Join(", ", used)}");
            }
        }
    }
}
