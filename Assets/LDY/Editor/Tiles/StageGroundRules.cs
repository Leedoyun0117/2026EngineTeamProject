using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace LDY.TilesEditor {
    /// <summary>월드 하나의 지형 룰타일 + 타일셋 그림 위치. 1·2·3스테이지가 같은 규칙으로 쓴다.</summary>
    public readonly struct GroundSpec {
        public GroundSpec(int world, string groundPath, string sheetPath) {
            World = world;
            GroundPath = groundPath;
            SheetPath = sheetPath;
        }

        public int World { get; }
        public string GroundPath { get; }
        public string SheetPath { get; }
        public string TileName => "Stage" + World + "_Ground";
        public string SpritePrefix => "tileset_stage" + World + "_";
        public string SpriteName(int index) => SpritePrefix + index;
    }

    /// <summary>
    /// 지형 룰타일 공통 로직: 이웃 조건 검증, 스프라이트 재지정, 사용처 조사, 백업.
    /// 규칙 i → {prefix}i, 기본 스프라이트 → {prefix}5. 이웃 조건/순서/output/transform은 건드리지 않는다.
    /// </summary>
    public static class StageGroundRules {
        public const string OwnerLdy = "LDY";
        public const string BackupDir = "_incoming/tiles/backup";
        public const int RuleCount = 16;
        public const int InnerIndex = 5;

        public static GroundSpec Spec(int world) => new GroundSpec(world,
            $"Assets/LDY/Tiles/Stage{world}/Stage{world}_Ground.asset",
            $"Assets/LDY/Sprites/tileset_stage{world}.aseprite");

        public static string ProjectRoot => Path.GetFullPath(Path.Combine(Application.dataPath, ".."));

        // ---- 검증 ----

        /// <summary>룰타일 에셋(spec.GroundPath)을 읽어 이웃 조건과 시트 스프라이트를 검증한다.</summary>
        public static bool Analyze(GroundSpec spec, StringBuilder report, out SerializedObject so, out Sprite[] sprites, out Object tile) {
            so = null; sprites = null;
            tile = AssetDatabase.LoadMainAssetAtPath(spec.GroundPath);
            if (tile == null) { report.AppendLine("에셋 없음: " + spec.GroundPath); return false; }
            so = new SerializedObject(tile);
            bool ok = LoadSheetSprites(spec, report, out sprites);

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
            report.AppendLine($"  기본 | {(def != null ? def.name : "None")} → {spec.SpriteName(InnerIndex)}");
            if (!ok) report.AppendLine("※ 이웃 조건 불일치 또는 스프라이트 누락이 있습니다.");
            return ok;
        }

        /// <summary>시트에서 {prefix}0~15 스프라이트를 읽는다. 없는 칸은 null + 보고.</summary>
        public static bool LoadSheetSprites(GroundSpec spec, StringBuilder report, out Sprite[] sprites) {
            var all = AssetDatabase.LoadAllAssetRepresentationsAtPath(spec.SheetPath).OfType<Sprite>()
                .GroupBy(s => s.name).ToDictionary(g => g.Key, g => g.First(), System.StringComparer.Ordinal);
            sprites = new Sprite[RuleCount];
            bool ok = true;
            for (int i = 0; i < RuleCount; i++) {
                if (!all.TryGetValue(spec.SpriteName(i), out sprites[i])) { report.AppendLine("스프라이트 없음: " + spec.SpriteName(i)); ok = false; }
            }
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

        // ---- 적용 ----

        /// <summary>규칙 0~15 스프라이트와 기본 스프라이트를 시트 스프라이트로 바꾸고 저장한다.</summary>
        public static void Reassign(SerializedObject so, Sprite[] sprites, Object tile) {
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
        }

        // ---- 사용처 / 소유자 ----

        public static List<string> FindUsers(GroundSpec spec, string filter) {
            string guid = AssetDatabase.AssetPathToGUID(spec.GroundPath);
            var list = new List<string>();
            if (string.IsNullOrEmpty(guid)) return list;
            string root = ProjectRoot;
            foreach (string g in AssetDatabase.FindAssets(filter, new[] { "Assets" })) {
                string p = AssetDatabase.GUIDToAssetPath(g);
                try { if (File.ReadAllText(Path.Combine(root, p)).Contains(guid)) list.Add(p); } catch (IOException) { }
            }
            list.Sort(System.StringComparer.Ordinal);
            return list;
        }

        public static string Owner(string assetPath) {
            var parts = assetPath.Split('/');
            return parts.Length > 2 ? parts[1] : "?";
        }
        public static bool IsLdy(string assetPath) => Owner(assetPath) == OwnerLdy;

        public static string BackupAsset(GroundSpec spec) {
            string dir = Path.Combine(ProjectRoot, BackupDir);
            Directory.CreateDirectory(dir);
            string name = spec.TileName;
            string dst = Path.Combine(dir, name + ".asset");
            for (int n = 2; File.Exists(dst); n++) dst = Path.Combine(dir, name + "_" + n + ".asset");
            File.Copy(Path.Combine(ProjectRoot, spec.GroundPath), dst);
            return dst;
        }
    }
}
