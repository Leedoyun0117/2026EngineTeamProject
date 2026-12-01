using System.Collections.Generic;
using System.Linq;
using LDY.StageImport.Core;
using UnityEditor;
using UnityEngine;

namespace LDY.StageImportEditor {
    // 교체한 인스턴스의 씬 오버라이드 정리. 임포터가 원본 그림을 늘리려고 씬에 남긴 크기 값(Tiled size, 콜라이더 size·offset)은
    // Variant가 그림 크기를 정하는 부품(ArtBounds·TileOriginalWidth)에서는 틀린 값이라 되돌린다. 색(m_Color) 등 다른 오버라이드는 둔다.
    internal static class SizeOverrides {
        private static readonly string[] RendererProps = { "m_DrawMode", "m_Size", "m_SpriteTilingProperty" };
        private static readonly string[] ColliderProps = { "m_Size", "m_Offset" };

        public static string Revert(GameObject instance, WorldObjectCell cell) {
            var reverted = new List<string>();
            foreach (var part in cell.Parts.Where(p => p.Fit == PartFit.ArtBounds || p.Fit == PartFit.TileOriginalWidth)) {
                var t = part.RendererPath.Length == 0 ? instance.transform : instance.transform.Find(part.RendererPath);
                if (t == null) continue;
                if (t.TryGetComponent<SpriteRenderer>(out var r)) reverted.AddRange(RevertProps(r, RendererProps).Select(p => $"{part.Label} SpriteRenderer.{p}"));
                foreach (var c in t.GetComponents<Collider2D>())
                    if (c is BoxCollider2D || c is CapsuleCollider2D)
                        reverted.AddRange(RevertProps(c, ColliderProps).Select(p => $"{part.Label} {c.GetType().Name}.{p}"));
            }

            return reverted.Count == 0 ? null : $"{instance.name}: 씬 크기 오버라이드 되돌림 ({string.Join(", ", reverted)})";
        }

        // ---------- TiledKeepSceneSize(문): 씬 크기 유지 ----------
        // 원본은 스케일 (1, 3.03)에 Tiled size·콜라이더 size를 씬에 덮어써 둔 상태. Variant는 스케일 1이라 그대로 두면 3.03배 작아진다.
        // 교체 전 월드 크기를 재 두었다가, 교체 뒤 새 스케일 기준으로 같은 월드 크기가 되도록 다시 넣는다(되돌리지 않음).
        public sealed class WorldSize {
            public string Path;
            public Vector2 Renderer;
            public Vector2? ColliderSize;
            public Vector2 ColliderOffset;
        }

        public static List<WorldSize> Capture(GameObject instance, WorldObjectCell cell) {
            var list = new List<WorldSize>();
            foreach (var part in KeepParts(cell)) {
                var t = Find(instance, part);
                if (t == null || !t.TryGetComponent<SpriteRenderer>(out var r)) continue;
                var scale = Abs(t.lossyScale);
                var local = r.drawMode == SpriteDrawMode.Simple ? (r.sprite != null ? (Vector2)r.sprite.bounds.size : Vector2.one) : r.size;
                var size = new WorldSize { Path = part.RendererPath, Renderer = Vector2.Scale(local, scale) };
                if (t.TryGetComponent<BoxCollider2D>(out var box)) {
                    size.ColliderSize = Vector2.Scale(box.size, scale);
                    size.ColliderOffset = Vector2.Scale(box.offset, scale);
                }

                list.Add(size);
            }

            return list;
        }

        public static string Restore(GameObject instance, List<WorldSize> sizes) {
            var lines = new List<string>();
            foreach (var s in sizes) {
                var t = s.Path.Length == 0 ? instance.transform : instance.transform.Find(s.Path);
                if (t == null || !t.TryGetComponent<SpriteRenderer>(out var r)) continue;
                var scale = Abs(t.lossyScale);
                r.drawMode = SpriteDrawMode.Tiled;
                r.tileMode = SpriteTileMode.Continuous;
                r.size = Div(s.Renderer, scale);
                PrefabUtility.RecordPrefabInstancePropertyModifications(r);
                if (s.ColliderSize.HasValue && t.TryGetComponent<BoxCollider2D>(out var box)) {
                    box.size = Div(s.ColliderSize.Value, scale);
                    box.offset = Div(s.ColliderOffset, scale);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(box);
                }

                lines.Add($"{s.Renderer.x:0.##}×{s.Renderer.y:0.##}");
            }

            return lines.Count == 0 ? null : $"{instance.name} @({instance.transform.position.x:0.##},{instance.transform.position.y:0.##}): 씬 크기 유지 {string.Join(", ", lines)}칸 (스케일 1 기준 Tiled size로 환산)";
        }

        // 그림 범위 = 콜라이더 범위인지(월드 단위, 회전 없음 가정). 문 Dry Run 검증.
        public static bool ArtMatchesCollider(GameObject instance, WorldObjectCell cell, out string why) {
            why = null;
            foreach (var part in KeepParts(cell)) {
                var t = Find(instance, part);
                if (t == null || !t.TryGetComponent<SpriteRenderer>(out var r) || !t.TryGetComponent<BoxCollider2D>(out var box)) continue;
                var scale = Abs(t.lossyScale);
                var art = r.bounds;
                var center = (Vector2)t.TransformPoint(box.offset);
                var size = Vector2.Scale(box.size, scale);
                if (Near(art.center, center) && Near(art.size, size)) continue;
                why = $"{instance.name} @({instance.transform.position.x:0.##},{instance.transform.position.y:0.##}): 그림 {art.size.x:0.###}×{art.size.y:0.###} 중심 ({art.center.x:0.###},{art.center.y:0.###}) " +
                      $"≠ 콜라이더 {size.x:0.###}×{size.y:0.###} 중심 ({center.x:0.###},{center.y:0.###})";
                return false;
            }

            return true;
        }

        private static IEnumerable<WorldPartSpec> KeepParts(WorldObjectCell cell) => cell.Parts.Where(p => p.Fit == PartFit.TiledKeepSceneSize);
        private static Transform Find(GameObject go, WorldPartSpec part) => part.RendererPath.Length == 0 ? go.transform : go.transform.Find(part.RendererPath);
        private static Vector2 Abs(Vector3 v) => new Vector2(Mathf.Abs(v.x), Mathf.Abs(v.y));
        private static Vector2 Div(Vector2 a, Vector2 b) => new Vector2(a.x / Mathf.Max(b.x, 1e-4f), a.y / Mathf.Max(b.y, 1e-4f));
        private static bool Near(Vector2 a, Vector2 b) => (a - b).sqrMagnitude <= 1e-4f;

        // 부품 렌더러에 색 오버라이드가 있으면 그대로 유지(같은 인스턴스라 교체 뒤에도 남는다), 없으면 Variant 색(흰색).
        public static string ColorSummary(IEnumerable<GameObject> instances, WorldObjectCell cell) {
            var kept = new List<string>();
            var white = new List<string>();
            foreach (var go in instances) {
                var t = cell.Parts.Count > 0 && cell.Parts[0].RendererPath.Length > 0 ? go.transform.Find(cell.Parts[0].RendererPath) : go.transform;
                if (t == null || !t.TryGetComponent<SpriteRenderer>(out var r)) continue;
                var at = $"({go.transform.position.x:0.##},{go.transform.position.y:0.##})";
                if (HasOverride(r, "m_Color")) kept.Add($"{at} {ColorUtility.ToHtmlStringRGBA(r.color)}");
                else white.Add(at);
            }

            var tint = WorldObjectMap.Info(cell.Kind).Tint;
            var variantColor = tint.HasValue ? $"종류 기본 색 {tint.Value.Hex}" : "흰색";
            return $"색: 인스턴스 색 유지 {kept.Count}개{(kept.Count > 0 ? " " + string.Join(", ", kept) : "")}, " +
                   $"색 오버라이드 없음 → {variantColor} {white.Count}개{(white.Count > 0 ? " " + string.Join(", ", white) : "")}";
        }

        private static IEnumerable<string> RevertProps(Component component, IEnumerable<string> roots) {
            foreach (var root in roots) {
                // 되돌릴 때마다 새로 읽는다(앞의 되돌림으로 직렬화 상태가 바뀜).
                var prop = new SerializedObject(component).FindProperty(root);
                if (prop == null || !prop.prefabOverride) continue;
                PrefabUtility.RevertPropertyOverride(prop, InteractionMode.AutomatedAction);
                yield return root;
            }
        }

        private static bool HasOverride(Component component, string path) {
            var prop = new SerializedObject(component).FindProperty(path);
            return prop != null && prop.prefabOverride;
        }
    }
}
