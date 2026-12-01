using System.Collections.Generic;
using System.Linq;
using System.Text;
using LDY.StageImport.Core;
using UnityEditor;
using UnityEditor.U2D.Aseprite;
using UnityEngine;

namespace LDY.StageImportEditor {
    internal sealed class ArtImportPlan {
        public List<string> ToFix { get; } = new List<string>();
        public HashSet<string> Blocked { get; } = new HashSet<string>();
        public Dictionary<string, ArtPivot> Pivot { get; } = new Dictionary<string, ArtPivot>();
        public Dictionary<string, ArtBorder> Border { get; } = new Dictionary<string, ArtBorder>();
    }

    // 표의 그림을 칸 크기(PPU 40)·표의 피벗(캔버스 기준)으로 맞춘다. LDY 그림만, 그 그림을 스케일로 보정해 쓰는 다른 프리팹이 없을 때만.
    internal static class WorldArtImport {
        public const float CellPpu = 40f;

        public static ArtImportPlan Plan(IEnumerable<WorldObjectCell> cells, StringBuilder report) {
            var plan = new ArtImportPlan();
            var list = cells.ToList();
            var variants = new HashSet<string>(WorldObjectMap.All.Select(c => c.VariantPath));
            report.AppendLine("\n[그림 PPU·피벗]");
            foreach (var group in list.SelectMany(c => c.Parts).Where(p => WorldObjectAssets.ArtExists(p.ArtPath)).GroupBy(p => p.ArtPath)) {
                var art = group.Key;
                var pivots = group.Select(p => p.Pivot).Distinct().ToList();
                if (pivots.Count > 1) {
                    report.AppendLine($"  ✗ {art}: 표에서 피벗이 둘 이상({string.Join(", ", pivots)}) → 바꾸지 않음");
                    plan.Blocked.Add(art);
                    continue;
                }

                var borders = group.Select(p => p.Border).Distinct().ToList();
                if (borders.Count > 1) {
                    report.AppendLine($"  ✗ {art}: 표에서 테두리가 둘 이상({string.Join(", ", borders)}) → 바꾸지 않음");
                    plan.Blocked.Add(art);
                    continue;
                }

                plan.Pivot[art] = pivots[0];
                plan.Border[art] = borders[0];
                var importer = AssetImporter.GetAtPath(art);
                float ppu = Ppu(importer);
                bool ppuOk = Mathf.Approximately(ppu, CellPpu), pivotOk = PivotMatches(importer, pivots[0]);
                bool borderOk = borders[0].IsZero || ArtBorders.Matches(importer, borders[0]);
                var users = PrefabUsers(art).Where(u => !variants.Contains(u.path)).ToList();
                string userText = users.Count == 0 ? "다른 프리팹 없음" : string.Join(", ", users.Select(u => $"{u.path}(스케일 {u.scale:0.##})"));
                string now = $"PPU {ppu}, 피벗 {PivotText(importer)}" + (borders[0].IsZero ? "" : $", 테두리 {ArtBorders.Describe(importer)}");
                if (ppuOk && pivotOk && borderOk) { report.AppendLine($"  {art}: {now} → 그대로 | 사용 프리팹: {userText}"); continue; }
                if (!art.StartsWith("Assets/LDY/")) {
                    report.AppendLine($"  ✗ {art}: {now}, LDY 소유 아님 → 바꾸지 않음 (소유자 요청 필요)");
                    plan.Blocked.Add(art);
                    continue;
                }

                var compensated = users.Where(u => !Mathf.Approximately(u.scale, 1f)).ToList();
                if (!ppuOk && compensated.Count > 0) {
                    report.AppendLine($"  ✗ {art}: {now}, 스케일로 보정 중인 프리팹이 있어 바꾸지 않음: " +
                                      string.Join(", ", compensated.Select(u => $"{u.path}(스케일 {u.scale:0.##})")));
                    plan.Blocked.Add(art);
                    continue;
                }

                report.AppendLine($"  {art}: {now} → PPU {CellPpu}, 피벗 {pivots[0]}" + (borders[0].IsZero ? "" : $", 테두리 {borders[0]}·Full Rect") + $" 예정 | 사용 프리팹: {userText}" +
                                  (!pivotOk && users.Count > 0 ? " ⚠ 피벗이 바뀌어 위 프리팹의 그림 위치가 달라짐" : ""));
                plan.ToFix.Add(art);
            }

            return plan;
        }

        public static void Apply(ArtImportPlan plan, StringBuilder report) {
            foreach (var art in plan.ToFix) {
                var importer = AssetImporter.GetAtPath(art);
                var pivot = plan.Pivot[art];
                switch (importer) {
                    case AsepriteImporter aseprite:
                        aseprite.spritePixelsPerUnit = CellPpu;
                        aseprite.filterMode = FilterMode.Point;
                        aseprite.mipmapEnabled = false;
                        aseprite.pivotSpace = PivotSpaces.Canvas;
                        aseprite.pivotAlignment = Alignment(pivot);
                        var platform = aseprite.GetImporterPlatformSettings(EditorUserBuildSettings.activeBuildTarget);
                        platform.overridden = true;
                        platform.textureCompression = TextureImporterCompression.Uncompressed;
                        aseprite.SetImporterPlatformSettings(platform);
                        break;
                    case TextureImporter texture:
                        var settings = new TextureImporterSettings();
                        texture.ReadTextureSettings(settings);
                        settings.spritePixelsPerUnit = CellPpu;
                        settings.spriteAlignment = (int)Alignment(pivot);
                        texture.SetTextureSettings(settings);
                        texture.filterMode = FilterMode.Point;
                        texture.mipmapEnabled = false;
                        texture.textureCompression = TextureImporterCompression.Uncompressed;
                        break;
                    default:
                        report.AppendLine($"  ✗ {art}: 그림 임포터가 아님 → 바꾸지 않음");
                        continue;
                }

                importer.SaveAndReimport();
                var after = AssetImporter.GetAtPath(art);
                if (!plan.Border[art].IsZero) ArtBorders.Apply(art, plan.Border[art], report);
                report.AppendLine($"  {art}: 바꿈 → PPU {Ppu(after)}, 피벗 {PivotText(after)}" + (plan.Border[art].IsZero ? "" : $", 테두리 {ArtBorders.Describe(AssetImporter.GetAtPath(art))}"));
            }
        }

        private static SpriteAlignment Alignment(ArtPivot pivot) => pivot == ArtPivot.Bottom ? SpriteAlignment.BottomCenter : SpriteAlignment.Center;

        private static float Ppu(AssetImporter importer) {
            switch (importer) {
                case AsepriteImporter a: return a.spritePixelsPerUnit;
                case TextureImporter t: return t.spritePixelsPerUnit;
                default: return -1f;
            }
        }

        private static bool PivotMatches(AssetImporter importer, ArtPivot pivot) {
            switch (importer) {
                case AsepriteImporter a: return a.pivotSpace == PivotSpaces.Canvas && a.pivotAlignment == Alignment(pivot);
                case TextureImporter t:
                    var s = new TextureImporterSettings();
                    t.ReadTextureSettings(s);
                    return s.spriteAlignment == (int)Alignment(pivot);
                default: return false;
            }
        }

        private static string PivotText(AssetImporter importer) {
            switch (importer) {
                case AsepriteImporter a: return $"{a.pivotSpace}/{a.pivotAlignment}";
                case TextureImporter t:
                    var s = new TextureImporterSettings();
                    t.ReadTextureSettings(s);
                    return ((SpriteAlignment)s.spriteAlignment).ToString();
                default: return "?";
            }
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
    }
}
