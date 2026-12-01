using System.Linq;
using System.Text;
using LDY.StageImport.Core;
using UnityEditor;
using UnityEditor.U2D.Aseprite;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace LDY.StageImportEditor {
    // Aseprite 그림의 9-슬라이스 테두리와 Full Rect 메시(Tiled에 필요). Sprite Editor와 같은 ISpriteEditorDataProvider로 넣는다.
    // 임포터는 sprite ID가 같으면 다시 임포트해도 테두리를 유지한다(그림 내용만 바뀌는 덮어쓰기는 그대로 남음).
    internal static class ArtBorders {
        // SpriteRect.border = (왼, 아래, 오른, 위)
        private static Vector4 ToVector(ArtBorder b) => new Vector4(b.Left, b.Bottom, b.Right, b.Top);

        public static bool Matches(AssetImporter importer, ArtBorder border) {
            if (!(importer is AsepriteImporter aseprite) || aseprite.spriteMeshType != SpriteMeshType.FullRect) return false;
            var rects = Rects(importer);
            return rects != null && rects.Length > 0 && rects.All(r => r.border == ToVector(border));
        }

        public static string Describe(AssetImporter importer) {
            if (!(importer is AsepriteImporter aseprite)) return "Aseprite 아님";
            var rects = Rects(importer);
            var b = rects != null && rects.Length > 0 ? rects[0].border : Vector4.zero;
            return $"L{b.x} R{b.z} T{b.w} B{b.y}, 메시 {aseprite.spriteMeshType}";
        }

        public static void Apply(string art, ArtBorder border, StringBuilder report) {
            if (!(AssetImporter.GetAtPath(art) is AsepriteImporter aseprite)) {
                report.AppendLine($"  ✗ {art}: Aseprite 그림이 아니라 테두리를 넣지 못함");
                return;
            }

            if (aseprite.spriteMeshType != SpriteMeshType.FullRect) {
                aseprite.spriteMeshType = SpriteMeshType.FullRect;
                aseprite.SaveAndReimport();
            }

            var provider = (ISpriteEditorDataProvider)AssetImporter.GetAtPath(art);
            provider.InitSpriteEditorDataProvider();
            var rects = provider.GetSpriteRects();
            foreach (var r in rects) r.border = ToVector(border);
            provider.SetSpriteRects(rects);
            provider.Apply();
            ((AssetImporter)provider).SaveAndReimport();

            var sprites = AssetDatabase.LoadAllAssetRepresentationsAtPath(art).OfType<Sprite>().ToList();
            bool ok = sprites.Count > 0 && sprites.All(s => s.border == ToVector(border));
            report.AppendLine(ok
                ? $"  {art}: 테두리 {border}, Full Rect 적용 (스프라이트 {sprites.Count}개 확인)"
                : $"  ✗ {art}: 테두리 적용 확인 실패 ({string.Join(", ", sprites.Select(s => $"{s.name} {s.border}"))}) → Sprite Editor에서 직접 확인");
        }

        private static SpriteRect[] Rects(AssetImporter importer) {
            if (!(importer is ISpriteEditorDataProvider provider)) return null;
            provider.InitSpriteEditorDataProvider();
            return provider.GetSpriteRects();
        }
    }
}
