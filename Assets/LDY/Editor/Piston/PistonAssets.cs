using System.IO;
using System.Linq;
using System.Text;
using LDY.Piston;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace LDY.PistonEditor {
    // 설정·그림 에셋을 만들거나 읽는다. 그림은 원본을 윗변 가운데 피벗(PPU = 칸당 픽셀, Full Rect, 원본 border 그대로)으로 복사해 Tiled로 쓴다.
    internal static class PistonAssets {
        public static PistonSettings EnsureSettings(StringBuilder report) {
            var settings = AssetDatabase.LoadAssetAtPath<PistonSettings>(PistonPaths.Settings);
            if (settings != null) return settings;
            EnsureFolder(PistonPaths.DataFolder);
            settings = ScriptableObject.CreateInstance<PistonSettings>();
            AssetDatabase.CreateAsset(settings, PistonPaths.Settings);
            report.AppendLine("설정 만듦: " + PistonPaths.Settings);
            return settings;
        }

        public static PistonArt EnsureArt(StringBuilder report) {
            EnsureFolder(PistonPaths.DataFolder);
            var art = AssetDatabase.LoadAssetAtPath<PistonArt>(PistonPaths.Art);
            if (art == null) {
                art = ScriptableObject.CreateInstance<PistonArt>();
                AssetDatabase.CreateAsset(art, PistonPaths.Art);
                report.AppendLine("그림 모음 만듦: " + PistonPaths.Art);
            }

            report.AppendLine("\n[그림]");
            art.headSource = Pick(art.headSource, PistonPaths.HeadArt, report);
            art.rodSource = Pick(art.rodSource, PistonPaths.RodArt, report);
            art.mountSource = Pick(art.mountSource, PistonPaths.MountArt, report);

            if (art.headSource != null && EnsureBorder(art.headSource, art.headBorder, report))
                art.headSource = Reload(art.headSource);

            art.headBaked = Bake(art.headSource, PistonPaths.HeadBaked, art.pixelsPerCell, report);
            art.rodBaked = Bake(art.rodSource, PistonPaths.RodBaked, art.pixelsPerCell, report);
            art.mountBaked = Bake(art.mountSource, PistonPaths.MountBaked, art.pixelsPerCell, report);
            if (art.headBaked != null && art.headBaked.border != art.headBorder)
                report.AppendLine($"⚠ 머리 사본 border {art.headBaked.border} ≠ 지정값 {art.headBorder} → 원본 스프라이트 border 확인");

            EditorUtility.SetDirty(art);
            AssetDatabase.SaveAssets();
            return art;
        }

        public static void EnsureFolder(string folder) {
            if (AssetDatabase.IsValidFolder(folder)) return;
            var parent = Path.GetDirectoryName(folder)?.Replace('\\', '/');
            if (!string.IsNullOrEmpty(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }

        // 비어 있거나 예전 임시 그림(타일셋)이면 새 아트로 바꾼다. 사람이 다른 그림을 지정했으면 그대로 둔다.
        private static Sprite Pick(Sprite current, string artPath, StringBuilder report) {
            if (current != null && AssetDatabase.GetAssetPath(current) != PistonPaths.LegacyTileset) return current;
            var sprite = LoadSprite(artPath);
            if (sprite == null) report.AppendLine("⚠ 그림을 찾지 못함: " + artPath);
            else report.AppendLine($"원본 그림 {(current == null ? "지정" : "교체")}: {artPath}");
            return sprite;
        }

        private static Sprite LoadSprite(string path) {
            var sprites = AssetDatabase.LoadAllAssetRepresentationsAtPath(path).OfType<Sprite>().ToList();
            var name = Path.GetFileNameWithoutExtension(path);
            return sprites.FirstOrDefault(s => s.name == name) ?? sprites.FirstOrDefault();
        }

        private static Sprite Reload(Sprite sprite) {
            var path = AssetDatabase.GetAssetPath(sprite);
            return AssetDatabase.LoadAllAssetRepresentationsAtPath(path).OfType<Sprite>().FirstOrDefault(s => s.name == sprite.name) ?? sprite;
        }

        // 원본 스프라이트의 Sprite Border를 Sprite Editor 데이터로 넣는다(Aseprite 임포터는 다시 임포트해도 border를 유지한다).
        private static bool EnsureBorder(Sprite sprite, Vector4 border, StringBuilder report) {
            var path = AssetDatabase.GetAssetPath(sprite);
            var importer = AssetImporter.GetAtPath(path);
            var factories = new SpriteDataProviderFactories();
            factories.Init();
            var provider = factories.GetSpriteEditorDataProviderFromObject(importer);
            if (provider == null) {
                report.AppendLine($"⚠ {path}: Sprite Editor 데이터를 열 수 없어 border를 넣지 못함");
                return false;
            }

            provider.InitSpriteEditorDataProvider();
            var rects = provider.GetSpriteRects();
            var target = rects.FirstOrDefault(r => r.name == sprite.name) ?? (rects.Length == 1 ? rects[0] : null);
            if (target == null) {
                report.AppendLine($"⚠ {path}: 스프라이트 '{sprite.name}'의 rect를 찾지 못함");
                return false;
            }

            if (target.border == border) {
                report.AppendLine($"{path}: Sprite Border 이미 {Format(border)}");
                return false;
            }

            target.border = border;
            provider.SetSpriteRects(rects);
            provider.Apply();
            importer.SaveAndReimport();
            report.AppendLine($"{path}: Sprite Border {Format(border)} 넣음");
            return true;
        }

        // 같은 경로에 덮어써 GUID를 유지한다(프리팹 참조가 끊기지 않게). border는 원본 값을 그대로 옮긴다.
        private static Sprite Bake(Sprite source, string path, float pixelsPerCell, StringBuilder report) {
            if (source == null) return null;
            var rect = source.rect;
            var baked = Sprite.Create(source.texture, rect, new Vector2(0.5f, 1f), pixelsPerCell, 0,
                SpriteMeshType.FullRect, source.border);
            baked.name = Path.GetFileNameWithoutExtension(path);

            var existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            var result = baked;
            if (existing == null) {
                AssetDatabase.CreateAsset(baked, path);
            } else {
                EditorUtility.CopySerialized(baked, existing);
                Object.DestroyImmediate(baked);
                EditorUtility.SetDirty(existing);
                result = existing;
            }

            report.AppendLine($"사본 {(existing == null ? "만듦" : "갱신")}: {path} ← {source.name} " +
                              $"({rect.width}x{rect.height}px, PPU {pixelsPerCell} → {result.bounds.size.x:0.###}x{result.bounds.size.y:0.###}유닛, " +
                              $"border 원본 {Format(source.border)} → 사본 {Format(result.border)})");
            return result;
        }

        private static string Format(Vector4 b) => $"L{b.x:0}/B{b.y:0}/R{b.z:0}/T{b.w:0}";
    }
}
