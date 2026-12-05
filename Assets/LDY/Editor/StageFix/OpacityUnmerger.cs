using System.Collections.Generic;
using System.Linq;
using LDY.StageFix;
using LDY.StageFix.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LDY.StageFixTools {
    // 1-5 Opacity Merge의 결과를 칸별 OpacityBlock 프리팹 인스턴스로 되돌린다.
    // 합친 오브젝트 = 이름이 OpacityBlock_merged_ 로 시작하거나 SlicedBlockArt가 붙은 OpacityBlock. 없으면 "할 일 없음".
    internal static class OpacityUnmerger {
        public const string PrefabPath = "Assets/Main/02.Prefabs/SkillBlock/OpacityBlock.prefab";
        private const string MergedPrefix = "OpacityBlock_merged_";

        public static List<string> RunScene(string scenePath, bool apply) {
            var lines = new List<string>();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null) {
                lines.Add("중단: " + PrefabPath + " 없음");
                return lines;
            }

            var scene = StageFixScenes.Open(scenePath, out var openedHere);
            var merged = new List<GameObject>();
            foreach (var block in StageFixScenes.Find<OpacityObj_HTY>(scene)) {
                var go = block.gameObject;
                if (PrefabUtility.IsOutermostPrefabInstanceRoot(go) &&
                    (go.name.StartsWith(MergedPrefix) || go.GetComponent<SlicedBlockArt>() != null))
                    merged.Add(go);
            }

            if (merged.Count == 0) {
                lines.Add("할 일 없음: 합친 투명화 블록이 없다 (" + scenePath + ")");
                StageFixScenes.CloseIfOpenedHere(scene, openedHere);
                return lines;
            }

            var restored = 0;
            foreach (var piece in merged) {
                var cells = CellsOf(piece, out var problem);
                lines.Add("- " + StageFixScenes.HierarchyPath(piece.transform) + " -> 칸 " + cells.Count + "개" + (problem != null ? " (" + problem + ")" : ""));
                if (!apply || cells.Count == 0)
                    continue;

                var parent = piece.transform.parent;
                var z = piece.transform.position.z;
                foreach (var center in cells) {
                    var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                    Undo.RegisterCreatedObjectUndo(instance, "Unmerge OpacityBlock");
                    if (parent != null)
                        instance.transform.SetParent(parent, true);
                    instance.name = prefab.name;
                    instance.transform.position = new Vector3(center.x, center.y, z);
                    restored++;
                }

                Undo.DestroyObjectImmediate(piece);
            }

            if (apply) {
                EditorSceneManager.MarkSceneDirty(scene);
                lines.Add("복원한 칸 " + restored + "개. 씬을 저장해야 반영된다(" + scenePath + ").");
            } else {
                StageFixScenes.CloseIfOpenedHere(scene, openedHere);
            }

            return lines;
        }

        // 합친 조각이 덮던 칸 중심들. 콜라이더 크기가 정수가 아니면 건너뛴다.
        private static List<Vector2> CellsOf(GameObject piece, out string problem) {
            problem = null;
            var result = new List<Vector2>();
            var box = piece.GetComponent<BoxCollider2D>();
            var scale = piece.transform.lossyScale;
            if (box == null) {
                problem = "BoxCollider2D 없음, 건너뜀";
                return result;
            }

            var w = box.size.x * Mathf.Abs(scale.x);
            var h = box.size.y * Mathf.Abs(scale.y);
            var cw = Mathf.RoundToInt(w);
            var ch = Mathf.RoundToInt(h);
            if (Mathf.Abs(w - cw) > 0.02f || Mathf.Abs(h - ch) > 0.02f || cw < 1 || ch < 1) {
                problem = "크기 " + w + "x" + h + " 가 칸 단위가 아니라 건너뜀";
                return result;
            }

            var origin = (Vector2)piece.transform.position + box.offset - new Vector2(cw, ch) * 0.5f;
            for (var x = 0; x < cw; x++)
                for (var y = 0; y < ch; y++)
                    result.Add(origin + new Vector2(x + 0.5f, y + 0.5f));
            return result;
        }

        // 다른 스테이지 보고용: 씬마다 이어진 칸 묶음(적용 안 함). 묶음은 런타임에 자동으로 한 덩어리로 동작한다.
        public static List<string> ReportOtherStages(string exceptPath) {
            var lines = new List<string>();
            var guid = StageFixScenes.GuidOf(PrefabPath);
            foreach (var path in StageFixScenes.ScenesContaining(guid)) {
                if (path == exceptPath)
                    continue;

                var scene = StageFixScenes.Open(path, out var openedHere);
                var blocks = StageFixScenes.Find<OpacityObj_HTY>(scene);
                var rects = blocks.Select(b => {
                    var c = b.GetComponent<Collider2D>();
                    var bounds = c != null ? c.bounds : new Bounds(b.transform.position, Vector3.one);
                    return new RectF(bounds.center.x, bounds.center.y, bounds.size.x, bounds.size.y);
                }).ToList();
                var ids = OpacityGrouping.Group(rects, 0.05f);
                var sizes = ids.GroupBy(i => i).Select(g => g.Count()).Where(n => n > 1).ToList();
                lines.Add("- " + path + ": 칸 " + blocks.Length + "개, 이어진 묶음 " + sizes.Count + "개" +
                          (sizes.Count == 0 ? "" : " (칸 수 " + string.Join(", ", sizes) + ")"));
                StageFixScenes.CloseIfOpenedHere(scene, openedHere);
            }

            return lines;
        }
    }
}
