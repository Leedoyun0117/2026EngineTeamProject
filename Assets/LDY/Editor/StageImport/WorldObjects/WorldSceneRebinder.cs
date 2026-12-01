using System.Collections.Generic;
using System.IO;
using System.Linq;
using LDY.StageImport;
using LDY.StageImport.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LDY.StageImportEditor {
    // 열린 Imported 씬 하나에서 고른 종류만 월드 Variant로 바꾼다.
    //   (1) 팀원 원본 인스턴스 → 같은 인스턴스의 프리팹만 교체(위치·이름·링크 오버라이드 유지)
    //   (2) 분홍 임시 블록 "Temp_이름"(프리팹 아님) → 같은 칸에 Variant를 놓고 임시 블록·이름표를 지운다
    // 개수(InstanceRebindCheck)와 자리를 검증하고, 실패하면 error를 채운다(호출한 쪽이 저장하지 않음).
    internal static class WorldSceneRebinder {
        private const float Tolerance = 0.001f;

        public static List<string> Process(ImportedScene target, Scene scene, ICollection<WorldObjectKind> kinds, out int changed, out string error) {
            var lines = new List<string>();
            changed = 0;
            error = null;
            CellReady ready = WorldObjectAssets.Ready;

            var instanceGroups = ImportedScenes.InstanceRoots(scene).ToList()
                .Select(r => (r.go, cell: WorldObjectRules.RebindInstance(r.path, target.World, kinds, ready, CustomNameOf(r.go))))
                .Where(x => x.cell != null).GroupBy(x => x.cell, x => x.go).ToList();
            foreach (var group in instanceGroups) {
                lines.Add(ReplaceInstances(scene, group.Key, group.ToList(), ref changed, ref error));
                if (error != null) return lines;
            }

            var tempGroups = ImportedScenes.AllObjects(scene).ToList()
                .Where(go => !PrefabUtility.IsPartOfAnyPrefab(go))
                .Select(go => (go, cell: WorldObjectRules.RebindPlaceholder(go.name, target.World, kinds, ready)))
                .Where(x => x.cell != null).GroupBy(x => x.cell, x => x.go).ToList();
            foreach (var group in tempGroups) {
                lines.Add(ReplacePlaceholders(scene, group.Key, group.ToList(), ref changed, ref error));
                if (error != null) return lines;
            }

            int nested = ImportedScenes.NestedInstances(scene, p => WorldObjectRules.RebindInstance(p, target.World, kinds, ready) != null);
            if (nested > 0) lines.Add($"다른 프리팹 안에 든 원본 {nested}개는 건드리지 않음");
            return lines;
        }

        // ---------- (1) 원본 인스턴스 ----------

        private static string ReplaceInstances(Scene scene, WorldObjectCell cell, List<GameObject> originals, ref int changed, ref string error) {
            var variant = AssetDatabase.LoadAssetAtPath<GameObject>(cell.VariantPath);
            string head = $"{cell.Kind}: {Path.GetFileName(cell.BasePath)} {originals.Count}개 → {Path.GetFileName(cell.VariantPath)}";
            if (variant == null) { error = "Variant를 불러오지 못함: " + cell.VariantPath; return head + " ✗"; }

            int variantBefore = CountInstances(scene, cell.VariantPath);
            var snapshots = originals.Select(go => new TransformSnapshot(go, HasScaleOverride(go) ? go.transform.localScale : variant.transform.localScale)).ToList();
            var before = originals.Select(Footprint).ToList();
            var sizes = originals.Select(go => SizeOverrides.Capture(go, cell)).ToList();
            foreach (var go in originals)
                PrefabUtility.ReplacePrefabAssetOfPrefabInstance(go, variant, InteractionMode.AutomatedAction);
            var notes = originals.Select(go => SizeOverrides.Revert(go, cell)).Where(n => n != null).ToList();
            notes.AddRange(originals.Select((go, i) => SizeOverrides.Restore(go, sizes[i])).Where(n => n != null));
            notes.AddRange(originals.Select((go, i) => FootprintChange(go, before[i])).Where(n => n != null));
            notes.Add(SizeOverrides.ColorSummary(originals, cell));

            int originalAfter = CountInstances(scene, cell.BasePath);
            int variantAfter = CountInstances(scene, cell.VariantPath);
            var check = InstanceRebindCheck.Verify(variant != null, originals.Count, variantBefore, originalAfter, variantAfter);
            head += $" (교체 후 원본 {originalAfter}, Variant {variantAfter} / 기대 {variantBefore + originals.Count})";
            if (!check.Ok) { error = check.Error; return head + " ✗"; }
            foreach (var s in snapshots) {
                if (s.Same(out var why)) continue;
                error = "위치·회전·스케일·부모 유지 실패: " + why;
                return head + " ✗";
            }

            foreach (var go in originals) {
                if (SizeOverrides.ArtMatchesCollider(go, cell, out var why)) continue;
                error = "그림 범위와 콜라이더 불일치: " + why;
                return head + " ✗";
            }

            changed += originals.Count;
            return head + " ✓" + string.Concat(notes.Select(n => "\n        " + n));
        }

        // 그림 범위(월드 단위 크기·중심). 교체 전후를 비교해 크기가 바뀐 인스턴스를 알린다(실패는 아님).
        private static Bounds? Footprint(GameObject go) {
            var renderers = go.GetComponentsInChildren<Renderer>().Where(r => r.enabled && r.bounds.size != Vector3.zero).ToList();
            if (renderers.Count == 0) return null;
            var b = renderers[0].bounds;
            foreach (var r in renderers.Skip(1)) b.Encapsulate(r.bounds);
            return b;
        }

        private static string FootprintChange(GameObject go, Bounds? before) {
            var after = Footprint(go);
            if (before == null || after == null) return null;
            var a = before.Value;
            var b = after.Value;
            if ((a.size - b.size).sqrMagnitude < 1e-4f && (a.center - b.center).sqrMagnitude < 1e-4f) return null;
            bool aligned = OnGrid(b.min.x) && OnGrid(b.min.y) && OnGrid(b.max.x) && OnGrid(b.max.y);
            return $"⚠ {go.name} @({go.transform.position.x:0.##},{go.transform.position.y:0.##}): 그림 범위 {a.size.x:0.##}×{a.size.y:0.##} → {b.size.x:0.##}×{b.size.y:0.##}" +
                   $" (y {a.min.y:0.##}~{a.max.y:0.##} → {b.min.y:0.##}~{b.max.y:0.##}){(aligned ? "" : " 칸 경계에 안 맞음")}";
        }

        private static bool OnGrid(float v) => Mathf.Abs(v - Mathf.Round(v)) <= 0.01f;

        // 인스턴스가 들어 있는 custom 묶음 이름("Custom/문/문_group/StandardDoor" → "문"). 같은 바탕의 문·버튼 문을 가른다.
        private static string CustomNameOf(GameObject go) {
            var names = new List<string>();
            for (var t = go.transform.parent; t != null; t = t.parent) names.Add(t.name);
            return WorldObjectRules.CustomNameFromAncestors(names);
        }

        private static bool HasScaleOverride(GameObject go) {
            var source = PrefabUtility.GetCorrespondingObjectFromSource(go.transform);
            var mods = PrefabUtility.GetPropertyModifications(go);
            return mods != null && mods.Any(m => m.target == source && m.propertyPath.StartsWith("m_LocalScale"));
        }

        private static int CountInstances(Scene scene, string path) => ImportedScenes.InstanceRoots(scene).Count(r => r.path == path);

        // ---------- (2) 분홍 임시 블록 ----------

        private static string ReplacePlaceholders(Scene scene, WorldObjectCell cell, List<GameObject> temps, ref int changed, ref string error) {
            var variant = AssetDatabase.LoadAssetAtPath<GameObject>(cell.VariantPath);
            string tempName = temps[0].name;
            string head = $"{cell.Kind}: 분홍 '{tempName}' {temps.Count}개 → {Path.GetFileName(cell.VariantPath)}";
            if (variant == null) { error = "Variant를 불러오지 못함: " + cell.VariantPath; return head + " ✗"; }

            int variantBefore = CountInstances(scene, cell.VariantPath);
            var placed = new List<(GameObject go, Rect rect)>();
            var skipped = new List<string>();
            foreach (var temp in temps) {
                var rect = AreaOf(temp);
                if (!Mathf.Approximately(rect.width, 1f) || !Mathf.Approximately(rect.height, 1f)) {
                    skipped.Add($"({rect.center.x:0.#},{rect.center.y:0.#}) {rect.width:0.##}x{rect.height:0.##}");
                    continue;
                }

                var go = (GameObject)PrefabUtility.InstantiatePrefab(variant, scene);
                go.transform.SetParent(temp.transform.parent, true);
                go.transform.SetSiblingIndex(temp.transform.GetSiblingIndex());
                if (cell.Anchor == PlaceAnchor.Bottom) PrefabAligner.Bottom(go, rect.center.x, rect.yMin);
                else PrefabAligner.Center(go, rect.center);
                placed.Add((go, rect));
                Object.DestroyImmediate(temp);
            }

            int tempAfter = ImportedScenes.AllObjects(scene).Count(go => go.name == tempName && !PrefabUtility.IsPartOfAnyPrefab(go));
            int variantAfter = CountInstances(scene, cell.VariantPath);
            var check = InstanceRebindCheck.Verify(variant != null, placed.Count, variantBefore, tempAfter - skipped.Count, variantAfter);
            head += $" (교체 후 임시 {tempAfter}, Variant {variantAfter} / 기대 {variantBefore + placed.Count})" +
                    (skipped.Count > 0 ? $" | 한 칸이 아니라 건너뜀 {skipped.Count}개: {string.Join(", ", skipped)}" : "");
            if (!check.Ok) { error = check.Error; return head + " ✗"; }
            foreach (var (go, rect) in placed) {
                if (InCell(go, rect, cell.Anchor, out var why)) continue;
                error = "자리 검증 실패: " + why;
                return head + " ✗";
            }

            int labels = tempAfter == 0 ? RemoveLabels(scene, tempName.Substring(WorldObjectRules.PlaceholderPrefix.Length)) : 0;
            changed += placed.Count;
            return head + $" ✓ (이름표 {labels}개 지움)";
        }

        // PlaceholderBlock: 루트 = 영역 중심, 자식 Block의 스케일 = 영역 크기.
        private static Rect AreaOf(GameObject temp) {
            var body = temp.transform.Find("Block");
            var size = body != null ? (Vector2)body.lossyScale : Vector2.one;
            var c = (Vector2)temp.transform.position;
            return new Rect(c - size * 0.5f, size);
        }

        private static bool InCell(GameObject go, Rect rect, PlaceAnchor anchor, out string why) {
            why = null;
            var renderers = go.GetComponentsInChildren<Renderer>().Where(r => r.enabled && r.bounds.size != Vector3.zero).ToList();
            if (renderers.Count == 0) { why = go.name + ": 그림 범위 없음"; return false; }
            var b = renderers[0].bounds;
            foreach (var r in renderers.Skip(1)) b.Encapsulate(r.bounds);
            bool ok = anchor == PlaceAnchor.Bottom
                ? Mathf.Abs(b.center.x - rect.center.x) <= Tolerance && Mathf.Abs(b.min.y - rect.yMin) <= Tolerance
                : Mathf.Abs(b.center.x - rect.center.x) <= Tolerance && Mathf.Abs(b.center.y - rect.center.y) <= Tolerance;
            if (!ok) why = $"{go.name}: 그림 범위 중심 ({b.center.x:0.###},{b.center.y:0.###}) 아랫변 {b.min.y:0.###}, 칸 {rect}";
            return ok;
        }

        // 분홍 블록 묶음마다 붙은 이름표(EditorOnly, StageLabel). 그 이름의 임시 블록이 씬에 하나도 남지 않았을 때만 지운다.
        private static int RemoveLabels(Scene scene, string customName) {
            var labels = ImportedScenes.AllObjects(scene)
                .Where(go => !PrefabUtility.IsPartOfAnyPrefab(go) && go.TryGetComponent<StageLabel>(out var l) && l.Text == customName)
                .ToList();
            foreach (var go in labels) Object.DestroyImmediate(go);
            return labels.Count;
        }
    }
}
