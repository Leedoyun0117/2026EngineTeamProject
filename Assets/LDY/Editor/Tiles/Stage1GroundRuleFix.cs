using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace LDY.TilesEditor {
    /// <summary>
    /// Stage1_Ground 룰타일: 규칙 i 스프라이트 = tileset_stage1_i, 기본 스프라이트 = tileset_stage1_5 로 재지정.
    /// 스프라이트 참조만 바꾸며 이웃 조건/순서/output/transform은 건드리지 않는다. 모든 메뉴는 수동 실행 전용.
    /// 되돌리기: _incoming/tiles/backup/Stage1_Ground.asset 을 원래 경로로 복사.
    /// </summary>
    public static class Stage1GroundRuleFix {
        const string GroundPath = "Assets/LDY/Tiles/Stage1/Stage1_Ground.asset";
        const string SheetPath = "Assets/LDY/Sprites/tileset_stage1.aseprite";
        const string BackupDir = "_incoming/tiles/backup";
        const string OwnerLdy = "LDY";
        const int RuleCount = 16;
        const int InnerIndex = 5;

        [MenuItem("LDY/Tiles/Fix Stage1 Ground (Dry Run)")]
        public static void DryRun() {
            var report = new StringBuilder("[Stage1GroundFix] Dry Run\n");
            bool ok = Analyze(report, out _, out _, out _);
            report.AppendLine(ok ? "→ Apply 가능" : "→ Apply 불가 (위 문제 해결 필요)");

            var scenes = FindUsers("t:Scene");
            report.AppendLine("\n[Stage1_Ground를 쓰는 씬]");
            report.AppendLine("  LDY 소유:");
            foreach (var s in scenes.Where(IsLdy)) report.AppendLine("    " + s);
            report.AppendLine("  그 외(소유자에게 요청 필요):");
            foreach (var s in scenes.Where(p => !IsLdy(p))) report.AppendLine("    [" + Owner(s) + "] " + s);

            var prefabs = FindUsers("t:Prefab");
            report.AppendLine("\n[참고: Stage1_Ground를 쓰는 프리팹 (이번 메뉴는 수정하지 않음)]");
            foreach (var p in prefabs) report.AppendLine("    [" + Owner(p) + "] " + p);
            Debug.Log(report.ToString());
        }

        [MenuItem("LDY/Tiles/Fix Stage1 Ground (Apply)")]
        public static void Apply() {
            var report = new StringBuilder("[Stage1GroundFix] Apply\n");
            if (!Analyze(report, out var so, out var sprites, out var tile)) {
                Debug.LogError(report + "→ 검증 실패: 적용하지 않음.");
                return;
            }
            if (!EditorUtility.DisplayDialog("Stage1_Ground 스프라이트 재지정",
                    "규칙 0~15의 스프라이트를 tileset_stage1_0~15로, 기본 스프라이트를 tileset_stage1_5로 바꿉니다.\n" +
                    "실행 전 " + BackupDir + "/Stage1_Ground.asset 에 백업합니다.", "적용", "취소")) return;

            string backup = BackupAsset();
            var rules = so.FindProperty("m_TilingRules");
            for (int i = 0; i < RuleCount; i++) {
                var arr = rules.GetArrayElementAtIndex(i).FindPropertyRelative("m_Sprites");
                arr.arraySize = 1;
                arr.GetArrayElementAtIndex(0).objectReferenceValue = sprites[i];
            }
            so.FindProperty("m_DefaultSprite").objectReferenceValue = sprites[InnerIndex];
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(tile);
            AssetDatabase.SaveAssets();
            Debug.Log("[Stage1GroundFix] 적용 완료. 백업: " + backup);
        }

        [MenuItem("LDY/Tiles/Refresh Stage1 Tilemaps (LDY Scenes)")]
        public static void RefreshScenes() {
            var all = FindUsers("t:Scene");
            var mine = all.Where(IsLdy).ToList();
            var others = all.Where(p => !IsLdy(p)).ToList();
            if (mine.Count == 0) { Debug.Log("[Stage1GroundFix] 대상 LDY 씬 없음."); return; }

            if (!EditorUtility.DisplayDialog("Stage1 Tilemap 새로고침",
                    "다음 LDY 씬을 열어 RefreshAllTiles 후 변경된 경우만 저장합니다:\n\n" + string.Join("\n", mine), "진행", "취소")) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var setup = EditorSceneManager.GetSceneManagerSetup();
            var ground = AssetDatabase.LoadAssetAtPath<TileBase>(GroundPath);
            var report = new StringBuilder("[Stage1GroundFix] Refresh 결과\n");
            try {
                foreach (string path in mine) {
                    var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                    int changedCells = 0, maps = 0;
                    foreach (var tm in Object.FindObjectsByType<Tilemap>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
                        if (tm.gameObject.scene != scene || !tm.ContainsTile(ground)) continue;
                        maps++;
                        var before = new Dictionary<Vector3Int, Sprite>();
                        foreach (var c in tm.cellBounds.allPositionsWithin) if (tm.HasTile(c)) before[c] = tm.GetSprite(c);
                        tm.RefreshAllTiles();
                        foreach (var kv in before) if (tm.GetSprite(kv.Key) != kv.Value) changedCells++;
                    }
                    if (changedCells > 0) {
                        EditorSceneManager.MarkSceneDirty(scene);
                        EditorSceneManager.SaveScene(scene);
                    }
                    report.AppendLine($"  {path}: Tilemap {maps}개, 바뀐 셀 {changedCells}" + (changedCells > 0 ? " → 저장" : " → 저장 안 함"));
                }
            } finally {
                if (setup.Length > 0) EditorSceneManager.RestoreSceneManagerSetup(setup);
            }
            report.AppendLine("\n[건너뜀 — 소유자에게 요청 필요]");
            foreach (var p in others) report.AppendLine("  [" + Owner(p) + "] " + p);
            Debug.Log(report.ToString());
        }

        // ---- 검증/조사 ----

        static bool Analyze(StringBuilder report, out SerializedObject so, out Sprite[] sprites, out Object tile) {
            so = null; sprites = null;
            tile = AssetDatabase.LoadMainAssetAtPath(GroundPath);
            if (tile == null) { report.AppendLine("에셋 없음: " + GroundPath); return false; }
            so = new SerializedObject(tile);
            bool ok = true;

            var all = AssetDatabase.LoadAllAssetRepresentationsAtPath(SheetPath).OfType<Sprite>().ToDictionary(s => s.name, s => s, System.StringComparer.Ordinal);
            sprites = new Sprite[RuleCount];
            for (int i = 0; i < RuleCount; i++) {
                if (!all.TryGetValue("tileset_stage1_" + i, out sprites[i])) { report.AppendLine("스프라이트 없음: tileset_stage1_" + i); ok = false; }
            }

            var rules = so.FindProperty("m_TilingRules");
            if (rules == null || rules.arraySize != RuleCount) {
                report.AppendLine("규칙 수가 " + RuleCount + "이 아님: " + (rules == null ? "null" : rules.arraySize.ToString()));
                return false;
            }

            report.AppendLine("규칙 | 이웃 조건 | 현재 스프라이트 → 바꿀 스프라이트");
            for (int i = 0; i < RuleCount; i++) {
                var r = rules.GetArrayElementAtIndex(i);
                string cond = CheckNeighbors(r, i, out bool match);
                if (!match) ok = false;
                var cur = r.FindPropertyRelative("m_Sprites");
                string curName = cur.arraySize > 0 && cur.GetArrayElementAtIndex(0).objectReferenceValue != null ? cur.GetArrayElementAtIndex(0).objectReferenceValue.name : "None";
                string target = sprites[i] != null ? sprites[i].name : "(없음)";
                report.AppendLine($"  {i,2} | {cond} {(match ? "OK" : "불일치!")} | {curName} → {target}" + (curName == target ? " (변경 없음)" : ""));
            }
            var def = so.FindProperty("m_DefaultSprite").objectReferenceValue;
            report.AppendLine($"  기본 | {(def != null ? def.name : "None")} → tileset_stage1_{InnerIndex}");
            if (!ok) report.AppendLine("※ 이웃 조건 불일치 또는 스프라이트 누락이 있습니다.");
            return ok;
        }

        // 기대: 규칙 i → g=i/4 (위/아래), k=i%4 (왼/오). 위O: g∈{1,2}, 아래O: g∈{0,1}, 왼O: k∈{1,2}, 오O: k∈{0,1}
        static string CheckNeighbors(SerializedProperty rule, int i, out bool match) {
            int g = i / 4, k = i % 4;
            var expect = new Dictionary<Vector2Int, int> {
                { new Vector2Int(0, 1), (g == 1 || g == 2) ? 1 : 2 },
                { new Vector2Int(0, -1), (g == 0 || g == 1) ? 1 : 2 },
                { new Vector2Int(-1, 0), (k == 1 || k == 2) ? 1 : 2 },
                { new Vector2Int(1, 0), (k == 0 || k == 1) ? 1 : 2 },
            };
            var vals = rule.FindPropertyRelative("m_Neighbors");
            var pos = rule.FindPropertyRelative("m_NeighborPositions");
            var actual = new Dictionary<Vector2Int, int>();
            for (int n = 0; pos != null && n < pos.arraySize; n++) {
                var v = pos.GetArrayElementAtIndex(n).vector3IntValue;
                actual[new Vector2Int(v.x, v.y)] = (vals != null && n < vals.arraySize) ? vals.GetArrayElementAtIndex(n).intValue : 0;
            }
            match = true;
            foreach (var e in expect) if (!actual.TryGetValue(e.Key, out int a) || a != e.Value) match = false;
            foreach (var a in actual) if (!expect.ContainsKey(a.Key) && a.Value != 0) match = false;

            string Ch(int x, int y) => actual.TryGetValue(new Vector2Int(x, y), out int v) ? (v == 1 ? "O" : v == 2 ? "X" : "?") : "?";
            return "?" + Ch(0, 1) + "?/" + Ch(-1, 0) + "*" + Ch(1, 0) + "/?" + Ch(0, -1) + "?";
        }

        static List<string> FindUsers(string filter) {
            string guid = AssetDatabase.AssetPathToGUID(GroundPath);
            string root = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            var list = new List<string>();
            foreach (string g in AssetDatabase.FindAssets(filter, new[] { "Assets" })) {
                string p = AssetDatabase.GUIDToAssetPath(g);
                try { if (File.ReadAllText(Path.Combine(root, p)).Contains(guid)) list.Add(p); } catch (IOException) { }
            }
            list.Sort(System.StringComparer.Ordinal);
            return list;
        }

        static string Owner(string assetPath) {
            var parts = assetPath.Split('/');
            return parts.Length > 2 ? parts[1] : "?";
        }
        static bool IsLdy(string assetPath) => Owner(assetPath) == OwnerLdy;

        static string BackupAsset() {
            string root = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string dir = Path.Combine(root, BackupDir);
            Directory.CreateDirectory(dir);
            string dst = Path.Combine(dir, "Stage1_Ground.asset");
            for (int n = 2; File.Exists(dst); n++) dst = Path.Combine(dir, "Stage1_Ground_" + n + ".asset");
            File.Copy(Path.Combine(root, GroundPath), dst);
            return dst;
        }
    }
}
