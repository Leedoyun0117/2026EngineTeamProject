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

        // ---- 상자 그림 (월드2 document_box, 월드3 trash_box) ----
        // 경로는 LDY.StageImport.Core의 WorldBoxMap.DocumentArt / TrashArt와 같아야 한다(이 어셈블리는 그쪽을 참조하지 않음).
        private const string TrashIncoming = "Assets/LDY/Sprites/trash_box.aseprite";
        internal static readonly string[] BoxArts = {
            "Assets/LDY/Sprites/stage2_explorer_objects/stage2_explorer_objects/document_box.aseprite",
            "Assets/LDY/Sprites/stage3_recycle_objects (1)/stage3_recycle_objects/trash_box.aseprite",
        };

        // 40×40 상자 그림: (처음이면 trash_box를 월드3 폴더로 옮기고) PPU 40, Point, Mip OFF, 압축 없음, 피벗 Center(캔버스 기준).
        [MenuItem(Root + "Apply Box Art Import Settings", priority = 2)]
        private static void ApplyBoxArt() {
            bool move = AssetImporter.GetAtPath(TrashIncoming) != null;
            if (!EditorUtility.DisplayDialog("Box Art Import Settings",
                    (move ? $"{TrashIncoming}\n→ {BoxArts[1]} 로 옮긴 뒤 (GUID 유지)\n\n" : "") +
                    $"다음 그림을 PPU {TargetPpu}, Point, Mip OFF, 압축 없음, 피벗 Center로 바꿉니다:\n\n" + string.Join("\n", BoxArts), "적용", "취소"))
                return;

            var sb = new StringBuilder("[BoxArt] Apply Box Art Import Settings\n");
            bool ok = MoveIncomingTrash(sb);
            foreach (var path in BoxArts) {
                if (!(AssetImporter.GetAtPath(path) is AsepriteImporter)) { sb.AppendLine($"  ✗ {path}: Aseprite 그림 없음 → 건너뜀"); ok = false; continue; }
                Reimport(path, SpriteAlignment.Center);
                var a = (AsepriteImporter)AssetImporter.GetAtPath(path);
                var platform = a.GetImporterPlatformSettings(EditorUserBuildSettings.activeBuildTarget);
                sb.AppendLine($"  {path} (GUID {AssetDatabase.AssetPathToGUID(path)})");
                sb.AppendLine($"    PPU {a.spritePixelsPerUnit}, 필터 {a.filterMode}, 밉맵 {a.mipmapEnabled}, 압축 {platform.textureCompression}({platform.name}), 피벗 {a.pivotSpace}/{a.pivotAlignment}");
                foreach (var s in AssetDatabase.LoadAllAssetRepresentationsAtPath(path).OfType<Sprite>())
                    sb.AppendLine($"    스프라이트 {s.name}: {s.rect.width}x{s.rect.height}px → {s.bounds.size.x:0.###}x{s.bounds.size.y:0.###}유닛, 중심 {s.bounds.center.x:0.###},{s.bounds.center.y:0.###}");
            }

            sb.AppendLine(ok ? "결과: 성공 → 다음은 LDY/Objects/Create World Box Variants" : "결과: 일부 실패 (✗ 참고)");
            if (ok) Debug.Log(sb.ToString()); else Debug.LogError(sb.ToString());
        }

        private static bool MoveIncomingTrash(StringBuilder sb) {
            if (AssetImporter.GetAtPath(TrashIncoming) == null) {
                sb.AppendLine($"  trash_box 이동: {TrashIncoming} 없음 → 이미 옮겼거나 없음");
                return true;
            }

            if (AssetImporter.GetAtPath(BoxArts[1]) != null) {
                sb.AppendLine($"  ✗ trash_box 이동: 두 곳에 다 있음 → 옮기지 않음 ({TrashIncoming}, {BoxArts[1]})");
                return false;
            }

            string guid = AssetDatabase.AssetPathToGUID(TrashIncoming);
            string error = AssetDatabase.MoveAsset(TrashIncoming, BoxArts[1]);
            if (!string.IsNullOrEmpty(error)) { sb.AppendLine("  ✗ trash_box 이동 실패: " + error); return false; }
            string after = AssetDatabase.AssetPathToGUID(BoxArts[1]);
            sb.AppendLine($"  trash_box 이동: {TrashIncoming} → {BoxArts[1]} (GUID {guid} → {after}{(guid == after ? ", 유지" : ", ✗ 바뀜")})");
            return guid == after;
        }

        internal static void Reimport(string path) => Reimport(path, null);

        // pivot을 주면 Aseprite 그림의 기본 피벗을 캔버스 기준 그 정렬로 바꾼다(텍스처는 무시).
        internal static void Reimport(string path, SpriteAlignment? pivot) {
            var importer = AssetImporter.GetAtPath(path);
            switch (importer) {
                case AsepriteImporter aseprite:
                    aseprite.spritePixelsPerUnit = TargetPpu;
                    aseprite.filterMode = FilterMode.Point;
                    aseprite.mipmapEnabled = false;
                    if (pivot.HasValue) {
                        aseprite.pivotSpace = PivotSpaces.Canvas;
                        aseprite.pivotAlignment = pivot.Value;
                    }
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
