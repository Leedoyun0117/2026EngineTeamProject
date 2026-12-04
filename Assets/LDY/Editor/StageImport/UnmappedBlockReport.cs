using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using LDY.StageImport.Core;
using UnityEditor;
using UnityEngine;

namespace LDY.StageImportEditor {
    // 읽기 전용. 툴 export의 custom 이름을 CustomBlockMap과 맞춰 보고, 비었거나 기본 스프라이트인 것의 후보를 적는다.
    internal static class UnmappedBlockReport {
        private const string Folder = "_incoming/reports";
        private const string File_ = "unmapped_blocks.md";

        // 이름에 이 낱말이 든 custom 이름 -> 프리팹 이름에서 찾을 낱말
        private static readonly Dictionary<string, string[]> Hints = new Dictionary<string, string[]> {
            { "좌우적", new[] { "enemy" } },
            { "공격하는무언가", new[] { "enemy", "attack", "bullet" } },
            { "어두울때만보이는블록", new[] { "dark", "hidden", "ghost" } },
            { "올라가면보이는영역", new[] { "visible", "blind" } },
            { "신호가가면나타남", new[] { "visible", "signal" } },
            { "상자로만누를수있는버튼", new[] { "buttonbox", "button" } },
            { "버튼문테스트열림", new[] { "door" } },
            { "벽", new[] { "wall" } },
            { "r", new[] { "lrdoor" } },
            { "l", new[] { "lrdoor" } }
        };

        // jsonPath가 null이면 StageImportSettings의 경로(없으면 후보 중 있는 것)를 읽는다.
        public static void Run(string jsonPathOverride = null) {
            var jsonPath = jsonPathOverride ?? StageImportPaths.ConfiguredJson();
            var map = AssetDatabase.LoadAssetAtPath<CustomBlockMap>(StageImportPaths.CustomMap);
            var sb = new StringBuilder("## Unmapped Blocks\n\n");
            sb.AppendLine($"- CustomBlockMap: `{StageImportPaths.CustomMap}` ({(map != null ? "있음" : "없음")})");
            sb.AppendLine($"- stages json: `{jsonPath ?? "없음"}`\n");
            if (map == null || jsonPath == null) {
                Output(sb);
                return;
            }

            var file = CursorStageParser.Parse(System.IO.File.ReadAllText(jsonPath));
            var prefabs = AllPrefabs();
            sb.AppendLine("| id | 이름 | col | 항목 | 매핑 프리팹 | 상태 | 기본 스프라이트 | 후보(소유) | 쓰인 맵(칸) |");
            sb.AppendLine("|---|---|---|---|---|---|---|---|---|");
            foreach (var custom in file.Customs) {
                var entry = FindEntry(map, custom.Name, out var viaAlias);
                sb.AppendLine(Row(custom, entry, viaAlias, prefabs) + " " + Usage(file, custom.Id) + " |");
            }

            AppendTempAbsorb(sb);
            Output(sb);
        }

        private static string Row(CustomBlock custom, CustomBlockMap.Entry entry, bool viaAlias, List<string> prefabs) {
            if (entry == null)
                return $"| {custom.Id} | {custom.Name} | {custom.Col} | (항목 없음) | | 분홍 임시 블록 | | {Candidates(custom.Name, prefabs)} |";

            var path = entry.prefab != null ? AssetDatabase.GetAssetPath(entry.prefab) : "";
            var status = entry.tile != CustomTileReplace.None ? "타일 대체"
                : entry.prefab != null ? "프리팹"
                : entry.decoration != null ? "장식 그림"
                : entry.binding == CustomBinding.Area ? "영역 표시"
                : entry.skipIfEmpty ? "건너뜀" : "비어 있음(분홍 임시 블록)";
            var alias = viaAlias ? " (별칭)" : "";
            var empty = entry.prefab == null && entry.decoration == null && entry.tile == CustomTileReplace.None;
            return $"| {custom.Id} | {custom.Name} | {custom.Col} | {entry.name}{alias} | {path} | {status} | {DefaultSprite(entry.prefab)} | " +
                   $"{(empty ? Candidates(custom.Name, prefabs) : "")} |";
        }

        // 이 custom id가 쓰인 맵 이름과 칸 수("1-5 ×4, 2-3 ×42").
        private static string Usage(CursorStageFile file, string customId) {
            var parts = new List<string>();
            foreach (var stage in file.Stages) {
                var count = stage.Cells.Count(c => c == customId);
                if (count > 0) parts.Add($"{stage.Name} ×{count}");
            }

            return string.Join(", ", parts);
        }

        private static CustomBlockMap.Entry FindEntry(CustomBlockMap map, string name, out bool viaAlias) {
            viaAlias = false;
            var key = CustomNames.Normalize(name);
            foreach (var entry in map.Entries)
                if (CustomNames.Normalize(entry.name) == key)
                    return entry;

            foreach (var entry in map.Entries) {
                if (entry.aliases != null && entry.aliases.Any(a => CustomNames.Normalize(a) == key)) {
                    viaAlias = true;
                    return entry;
                }
            }

            return null;
        }

        // 프리팹 안 SpriteRenderer 중 프로젝트 밖(패키지·내장) 스프라이트나 빈 스프라이트를 쓰는 것.
        private static string DefaultSprite(GameObject prefab) {
            if (prefab == null)
                return "";

            var names = new List<string>();
            foreach (var renderer in prefab.GetComponentsInChildren<SpriteRenderer>(true)) {
                var path = renderer.sprite != null ? AssetDatabase.GetAssetPath(renderer.sprite) : null;
                if (renderer.sprite == null)
                    names.Add(renderer.name + ":빈 스프라이트");
                else if (string.IsNullOrEmpty(path) || !path.StartsWith("Assets/"))
                    names.Add($"{renderer.name}:{renderer.sprite.name}(기본)");
            }

            return string.Join(", ", names);
        }

        private static string Candidates(string customName, List<string> prefabs) {
            var key = CustomNames.Normalize(customName);
            var tokens = Hints.Where(h => key.Contains(h.Key)).SelectMany(h => h.Value).Distinct().ToList();
            if (tokens.Count == 0)
                return "";

            var found = prefabs.Where(p => tokens.Any(t => Path.GetFileNameWithoutExtension(p).ToLowerInvariant().Contains(t)))
                .Select(p => $"{p} ({Owner(p)})").Take(6);
            return string.Join("<br>", found);
        }

        private static void AppendTempAbsorb(StringBuilder sb) {
            sb.AppendLine("\n### Temp_abs_* (흡수 픽업 임시 프리팹)\n");
            if (!AssetDatabase.IsValidFolder(StageImportPaths.TempPrefabs)) {
                sb.AppendLine("- 폴더 없음");
                return;
            }

            foreach (var file in Directory.GetFiles(StageImportPaths.TempPrefabs, "Temp_abs_*.prefab")) {
                var ability = Path.GetFileNameWithoutExtension(file).Substring("Temp_abs_".Length);
                var real = AssetDatabase.FindAssets("ui_" + ability + " t:Prefab")
                    .Select(AssetDatabase.GUIDToAssetPath)
                    .Where(p => Path.GetFileNameWithoutExtension(p).ToLowerInvariant() == "ui_" + ability)
                    .Select(p => $"{p} ({Owner(p)})");
                sb.AppendLine($"- {Path.GetFileName(file)} → 실제 흡수 프리팹 후보: {string.Join(", ", real.DefaultIfEmpty("없음"))}");
            }
        }

        private static List<string> AllPrefabs() =>
            AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" }).Select(AssetDatabase.GUIDToAssetPath).ToList();

        private static string Owner(string path) {
            var parts = path.Split('/');
            return parts.Length > 1 ? parts[1] : "?";
        }

        private static void Output(StringBuilder sb) {
            Directory.CreateDirectory(Folder);
            System.IO.File.WriteAllText(Path.Combine(Folder, File_), sb.ToString());
            Debug.Log(sb + $"\n({Folder}/{File_} 저장)");
        }
    }
}
