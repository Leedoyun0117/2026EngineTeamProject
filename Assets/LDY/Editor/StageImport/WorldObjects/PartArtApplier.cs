using System.Linq;
using System.Text;
using LDY.StageImport.Core;
using UnityEditor;
using UnityEngine;

namespace LDY.StageImportEditor {
    // 칸의 부품 하나(렌더러)에 그림을 입힌다: 스프라이트, 채우는 방식(PartFit), 콜라이더, 컴포넌트 값, 반복 Animator.
    internal static class PartArtApplier {
        public static bool Apply(GameObject root, WorldObjectCell cell, WorldPartSpec part, StringBuilder report) {
            var t = part.RendererPath.Length == 0 ? root.transform : root.transform.Find(part.RendererPath);
            if (t == null) { report.AppendLine($"  ✗ {part.Label}: 오브젝트를 찾지 못함"); return false; }
            var renderer = t.GetComponent<SpriteRenderer>();
            if (renderer == null) { report.AppendLine($"  ✗ {part.Label}: SpriteRenderer 없음"); return false; }
            var sprite = ArtFrames.Still(part, out var error);
            if (sprite == null) { report.AppendLine($"  ✗ {part.Label}: {error} ({part.ArtPath})"); return false; }

            float width = WorldWidth(renderer);
            renderer.sprite = sprite;
            switch (part.Fit) {
                case PartFit.OneCell:
                    if (t.TryGetComponent<BoxCollider2D>(out var cellBox)) {
                        cellBox.size = Vector2.one;
                        cellBox.offset = Vector2.zero;
                    }

                    break;
                case PartFit.ArtBounds:
                    t.localScale = Vector3.one;
                    renderer.drawMode = SpriteDrawMode.Simple;
                    FitCollider(t, sprite.bounds.size, sprite.bounds.center);
                    break;
                case PartFit.TileOriginalWidth:
                    t.localScale = Vector3.one;
                    var size = new Vector2(width / Mathf.Max(0.0001f, Mathf.Abs(t.lossyScale.x)), sprite.bounds.size.y);
                    renderer.drawMode = SpriteDrawMode.Tiled;
                    renderer.tileMode = SpriteTileMode.Continuous;
                    renderer.size = size;
                    var pivot = new Vector2(sprite.pivot.x / sprite.rect.width, sprite.pivot.y / sprite.rect.height);
                    FitCollider(t, size, new Vector2((0.5f - pivot.x) * size.x, (0.5f - pivot.y) * size.y));
                    break;
                case PartFit.TiledKeepSceneSize:
                    // 프리팹 기본은 그림 한 장 크기. 씬 크기는 임포터(StretchToRect)·Rebind(SizeOverrides.KeepWorldSize)가 정한다.
                    t.localScale = Vector3.one;
                    renderer.drawMode = SpriteDrawMode.Tiled;
                    renderer.tileMode = SpriteTileMode.Continuous;
                    renderer.size = sprite.bounds.size;
                    FitCollider(t, sprite.bounds.size, sprite.bounds.center);
                    if (sprite.border == Vector4.zero && !part.Border.IsZero)
                        report.AppendLine($"  ⚠ {part.Label}: 스프라이트 테두리가 0 (표 {part.Border}) → 그림 임포트 설정 확인");
                    break;
            }

            var tint = WorldObjectMap.Info(cell.Kind).Tint;
            if (tint.HasValue) {
                renderer.color = new Color(tint.Value.R, tint.Value.G, tint.Value.B, 1f);
                report.AppendLine($"  {part.Label}: 기본 색 {tint.Value.Hex} (툴 {WorldObjectMap.Info(cell.Kind).ToolColor}을 흰색 쪽으로 {WorldObjectMap.TintLighten:P0})");
            }

            if (!ApplyValues(t, part, report)) return false;
            if (part.LoopTag != null && !LoopAnimatorBuilder.Apply(t.gameObject, cell, part, report)) return false;
            report.AppendLine($"  {part.Label}: {sprite.name} (PPU {sprite.pixelsPerUnit}, {sprite.rect.width}x{sprite.rect.height}px, {part.Fit}) " +
                              $"그림 {Describe(renderer)} | 콜라이더 {DescribeCollider(t)}");
            return true;
        }

        // 지금 그려지는 가로 길이(월드 단위). Simple이면 스프라이트×스케일, Tiled/Sliced면 size×스케일. 다시 실행해도 같은 값.
        private static float WorldWidth(SpriteRenderer r) {
            float local = r.drawMode == SpriteDrawMode.Simple ? (r.sprite != null ? r.sprite.bounds.size.x : 1f) : r.size.x;
            return local * Mathf.Abs(r.transform.lossyScale.x);
        }

        private static void FitCollider(Transform t, Vector2 size, Vector2 center) {
            if (t.TryGetComponent<BoxCollider2D>(out var box)) {
                box.size = size;
                box.offset = center;
            }

            if (t.TryGetComponent<CapsuleCollider2D>(out var capsule)) {
                capsule.size = size;
                capsule.offset = center;
                capsule.direction = size.x > size.y ? CapsuleDirection2D.Horizontal : CapsuleDirection2D.Vertical;
            }
        }

        private static bool ApplyValues(Transform t, WorldPartSpec part, StringBuilder report) {
            foreach (var value in part.Values) {
                var component = t.GetComponents<MonoBehaviour>().FirstOrDefault(c => c != null && c.GetType().Name == value.TypeName);
                if (component == null) { report.AppendLine($"  ✗ {part.Label}: {value.TypeName} 컴포넌트 없음"); return false; }
                var so = new SerializedObject(component);
                var prop = so.FindProperty(value.Field);
                if (prop == null || prop.propertyType != SerializedPropertyType.Vector2) {
                    report.AppendLine($"  ✗ {part.Label}: {value.TypeName}.{value.Field} Vector2 필드 없음");
                    return false;
                }

                var before = prop.vector2Value;
                prop.vector2Value = new Vector2(value.X, value.Y);
                so.ApplyModifiedPropertiesWithoutUndo();
                report.AppendLine($"  {part.Label}: {value.TypeName}.{value.Field} {before} → ({value.X}, {value.Y}) (Variant 오버라이드)");
            }

            return true;
        }

        private static string Describe(SpriteRenderer r) =>
            r.drawMode == SpriteDrawMode.Simple ? $"Simple, 스케일 {r.transform.localScale.x:0.##}x{r.transform.localScale.y:0.##}" : $"{r.drawMode} {r.size.x:0.###}x{r.size.y:0.###}";

        private static string DescribeCollider(Transform t) {
            if (t.TryGetComponent<BoxCollider2D>(out var b)) return $"Box {b.size.x:0.###}x{b.size.y:0.###} @({b.offset.x:0.###},{b.offset.y:0.###}){(b.isTrigger ? " 트리거" : "")}";
            if (t.TryGetComponent<CapsuleCollider2D>(out var c)) return $"Capsule {c.size.x:0.###}x{c.size.y:0.###} @({c.offset.x:0.###},{c.offset.y:0.###}) {c.direction}";
            return "없음";
        }
    }
}
