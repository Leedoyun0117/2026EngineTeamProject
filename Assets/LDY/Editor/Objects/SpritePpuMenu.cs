using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.U2D.Aseprite;
using UnityEngine;

namespace LDY.ObjectsEditor {
    internal static class SpritePpuMenu {
        private const string Root = "LDY/Objects/";
        private const string ReportFolder = "_incoming/reports";
        private const float TargetPpu = SpriteUsageScanner.CellPixels;

        [MenuItem(Root + "Fix Sprite PPU (Dry Run)", priority = 0)]
        private static void DryRun() => Report(SpriteUsageScanner.Scan(), "ppu_dry_run.md", "Fix Sprite PPU (Dry Run)", false);

        [MenuItem(Root + "Fix Sprite PPU (Apply)", priority = 1)]
        private static void Apply() {
            var rows = SpriteUsageScanner.Scan();
            var targets = Eligible(rows);
            if (targets.Count == 0) {
                Report(rows, "ppu_apply.md", "Fix Sprite PPU (Apply) - 바꿀 것 없음", false);
                return;
            }

            if (!EditorUtility.DisplayDialog("Fix Sprite PPU", $"LDY 텍스처 {targets.Count}개를 PPU {TargetPpu}, Point, Mip OFF, 압축 없음으로 바꿉니다.", "적용", "취소"))
                return;

            AssetDatabase.StartAssetEditing();
            try {
                foreach (var path in targets)
                    Reimport(path);
            }
            finally {
                AssetDatabase.StopAssetEditing();
            }

            AssetDatabase.Refresh();
            Report(SpriteUsageScanner.Scan(), "ppu_apply.md", "Fix Sprite PPU (Apply) 결과: 적용 " + targets.Count, true);
        }

        // LDY 소유 텍스처 중, 쓰는 곳이 전부 (PPU 40 또는 단순 그리기·스케일 1)인 것만.
        private static List<string> Eligible(List<SpriteUsage> rows) =>
            rows.Where(r => r.TexturePath != null && ObjectOwner.IsLdy(r.TexturePath))
                .GroupBy(r => r.TexturePath)
                .Where(g => g.Any(u => u.Class == UsageClass.Fixable) && g.All(u => u.Class == UsageClass.Fixable || u.Class == UsageClass.Ok))
                .Select(g => g.Key)
                .ToList();

        internal static void Reimport(string path) {
            var importer = AssetImporter.GetAtPath(path);
            switch (importer) {
                case AsepriteImporter aseprite:
                    aseprite.spritePixelsPerUnit = TargetPpu;
                    aseprite.filterMode = FilterMode.Point;
                    aseprite.mipmapEnabled = false;
                    var platform = aseprite.GetImporterPlatformSettings(EditorUserBuildSettings.activeBuildTarget);
                    platform.overridden = true;
                    platform.textureCompression = TextureImporterCompression.Uncompressed;
                    aseprite.SetImporterPlatformSettings(platform);
                    break;
                case TextureImporter texture:
                    texture.spritePixelsPerUnit = TargetPpu;
                    texture.filterMode = FilterMode.Point;
                    texture.mipmapEnabled = false;
                    texture.textureCompression = TextureImporterCompression.Uncompressed;
                    break;
                default:
                    return;
            }

            importer.SaveAndReimport();
        }

        private static void Report(List<SpriteUsage> rows, string file, string title, bool applied) {
            var eligible = new HashSet<string>(Eligible(rows));
            var sb = new StringBuilder($"## {title}\n\n");
            sb.AppendLine("| 분류 | 씬 | 프리팹(소유) | 렌더러 | 텍스처(소유) | PPU | 스케일 | 칸 크기(현재) | 칸 크기(PPU40) | 적용 대상 |");
            sb.AppendLine("|---|---|---|---|---|---|---|---|---|---|");
            foreach (var r in rows.OrderBy(r => r.Class == UsageClass.Ok).ThenBy(r => r.PrefabPath)) {
                var target = r.TexturePath != null && eligible.Contains(r.TexturePath);
                sb.AppendLine($"| {r.Class} | {r.Scenes} | {r.PrefabPath} ({r.PrefabOwner}) | {r.Renderer} | " +
                              $"{r.TexturePath} ({r.TextureOwner}) | {r.Ppu} | {r.Scale.x:0.##}x{r.Scale.y:0.##} | " +
                              $"{r.Cells.x:0.##}x{r.Cells.y:0.##} | {r.CellsAt40.x:0.##}x{r.CellsAt40.y:0.##} | {(target ? "예" : "")} |");
            }

            sb.AppendLine("\n팀원 소유 텍스처 중 PPU≠40(목록만):");
            foreach (var path in rows.Where(r => r.Class != UsageClass.Ok && r.TexturePath != null && !ObjectOwner.IsLdy(r.TexturePath))
                         .Select(r => r.TexturePath).Distinct())
                sb.AppendLine("- " + path);

            Directory.CreateDirectory(ReportFolder);
            File.WriteAllText(Path.Combine(ReportFolder, file), sb.ToString());
            EditorGUIUtility.systemCopyBuffer = sb.ToString();
            Debug.Log(sb + $"\n(_incoming/reports/{file} 저장{(applied ? "" : "")})");
        }
    }
}
