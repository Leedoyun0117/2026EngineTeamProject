using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace LDY.StageFixTools {
    // 1-5 전용: 그림이 비어 보이는 렌더러를 찾는다(스프라이트 null / Missing 참조 / 알파 0 / 꺼진 렌더러 / 타일맵의 빈 타일).
    // Dry Run은 목록만, Apply는 "프리팹 원본에는 값이 있는데 씬 오버라이드로 비워진 것"만 오버라이드를 되돌린다.
    // 코드가 일부러 비우는 것(VisibilityFxDriver의 빈 프레임, 투명화 블록의 사라짐, 하이라이트용 투명 부모)은 "의도"로 따로 적고 건드리지 않는다.
    internal static class BlankArtTool {
        private enum Kind { NullSprite, MissingSprite, ZeroAlpha, Disabled }

        public static List<string> Run(bool apply) {
            var lines = new List<string>();
            var scene = StageFixScenes.Open(StageFixScenes.Stage15, out var openedHere);
            var fixedCount = 0;
            var needArt = 0;
            var intended = 0;
            var total = 0;
            var changed = false;

            foreach (var sr in StageFixScenes.Find<SpriteRenderer>(scene)) {
                total++;
                var kinds = Classify(sr);
                if (kinds.Count == 0)
                    continue;

                var why = Intent(sr);
                var line = Describe(sr, kinds);
                if (why != null) {
                    intended++;
                    lines.Add("[의도] " + line + " <- " + why);
                    continue;
                }

                var source = PrefabUtility.GetCorrespondingObjectFromSource(sr);
                var sourceOk = source != null && source.sprite != null && source.color.a > 0.05f && source.enabled;
                if (sourceOk && PrefabUtility.IsPartOfPrefabInstance(sr)) {
                    lines.Add("[고침] " + line + " <- 프리팹 원본(" + AssetDatabase.GetAssetPath(source) + ")에는 " + source.sprite.name + " 있음, 씬 오버라이드 되돌림");
                    if (apply) {
                        RevertBroken(sr, kinds);
                        changed = true;
                        fixedCount++;
                    }
                } else {
                    needArt++;
                    lines.Add("[그림 필요] " + line + " <- 원본에도 그림이 없다(추정: " + Guess(sr) + ")");
                }
            }

            ReportTilemaps(scene, lines, ref needArt);

            lines.Insert(0, "렌더러 " + total + "개 검사: 고침 " + fixedCount + (apply ? "" : "(예정 " + CountFixable(lines) + ")")
                + ", 그림 필요 " + needArt + ", 의도 " + intended);
            if (apply && changed) {
                EditorSceneManager.MarkSceneDirty(scene);
                lines.Add("씬을 저장해야 반영된다(" + StageFixScenes.Stage15 + ").");
            }

            if (!apply)
                StageFixScenes.CloseIfOpenedHere(scene, openedHere);
            return lines;
        }

        private static int CountFixable(List<string> lines) {
            var n = 0;
            foreach (var l in lines)
                if (l.StartsWith("[고침]"))
                    n++;
            return n;
        }

        private static List<Kind> Classify(SpriteRenderer sr) {
            var kinds = new List<Kind>();
            var so = new SerializedObject(sr);
            var sprite = so.FindProperty("m_Sprite");
            if (sprite.objectReferenceValue == null)
                kinds.Add(sprite.objectReferenceInstanceIDValue != 0 ? Kind.MissingSprite : Kind.NullSprite);
            if (sr.color.a < 0.01f)
                kinds.Add(Kind.ZeroAlpha);
            if (!sr.enabled && sr.sprite != null)
                kinds.Add(Kind.Disabled);
            return kinds;
        }

        // 코드가 일부러 비우거나 숨기는 경우의 이유. 해당 없으면 null.
        private static string Intent(SpriteRenderer sr) {
            if (sr.GetComponent<OpacityObj_HTY>() != null)
                return "투명화 블록(OpacityObj_HTY)이 투명 상태를 그림 알파로 표현";
            if (sr.GetComponent("VisibilityFxDriver") != null)
                return "VisibilityFxDriver가 빈 프레임을 그림 없이 둠";
            if (sr.GetComponent("PressSpriteDriver") != null || sr.GetComponent("LeverSpriteDriver") != null || sr.GetComponent("PulseSpriteDriver") != null)
                return "ObjectAnim 드라이버가 재생 중 스프라이트를 갈아 끼움";
            if (sr.transform.childCount > 0 && sr.sprite == null)
                return "그림 없는 묶음 부모(자식 그림이 보임)";
            if (sr.GetComponent("HighlightMirror") != null)
                return "눈에 안 보이는 부모(HighlightMirror가 자식에 하이라이트)";
            if (!sr.gameObject.activeInHierarchy)
                return "비활성 오브젝트";
            return null;
        }

        private static string Describe(SpriteRenderer sr, List<Kind> kinds) {
            var comps = new StringBuilder();
            foreach (var c in sr.GetComponents<Component>())
                if (c != null && !(c is Transform) && !(c is SpriteRenderer))
                    comps.Append(c.GetType().Name).Append(' ');
            var prefab = PrefabUtility.GetCorrespondingObjectFromSource(sr.gameObject);
            var prefabPath = prefab != null ? AssetDatabase.GetAssetPath(prefab) : "씬 직접";
            return StageFixScenes.HierarchyPath(sr.transform) + " pos" + StageFixScenes.Pos(sr.transform.position)
                + " 상태=" + string.Join("/", kinds) + " 컴포넌트=[" + comps.ToString().Trim() + "] 출처=" + prefabPath;
        }

        private static string Guess(SpriteRenderer sr) {
            var n = sr.name.ToLowerInvariant();
            if (n.Contains("signal")) return "signal_block / signal_floor";
            if (n.Contains("box")) return "box_cd_case";
            if (n.Contains("lock")) return "자물쇠 스위치 그림(없음)";
            if (n.Contains("button")) return "button";
            if (n.Contains("ghost") || n.Contains("opacity")) return "ghost_block";
            return "이름·부모로 추정 불가: " + sr.name;
        }

        private static void RevertBroken(SpriteRenderer sr, List<Kind> kinds) {
            var so = new SerializedObject(sr);
            if (kinds.Contains(Kind.NullSprite) || kinds.Contains(Kind.MissingSprite))
                PrefabUtility.RevertPropertyOverride(so.FindProperty("m_Sprite"), InteractionMode.UserAction);
            if (kinds.Contains(Kind.ZeroAlpha))
                PrefabUtility.RevertPropertyOverride(so.FindProperty("m_Color"), InteractionMode.UserAction);
            if (kinds.Contains(Kind.Disabled))
                PrefabUtility.RevertPropertyOverride(so.FindProperty("m_Enabled"), InteractionMode.UserAction);
        }

        private static void ReportTilemaps(UnityEngine.SceneManagement.Scene scene, List<string> lines, ref int needArt) {
            foreach (var map in StageFixScenes.Find<Tilemap>(scene)) {
                var empty = 0;
                var sample = "";
                map.CompressBounds();
                foreach (var cell in map.cellBounds.allPositionsWithin) {
                    var tile = map.GetTile(cell);
                    if (tile == null)
                        continue;
                    if (map.GetSprite(cell) == null) {
                        empty++;
                        if (sample.Length < 80)
                            sample += "(" + cell.x + "," + cell.y + ") ";
                    }
                }

                var renderer = map.GetComponent<TilemapRenderer>();
                if (empty > 0 || (renderer != null && !renderer.enabled)) {
                    needArt += empty > 0 ? 1 : 0;
                    lines.Add("[타일맵] " + StageFixScenes.HierarchyPath(map.transform) + " 그림 없는 타일 " + empty + "칸 " + sample
                        + (renderer != null && !renderer.enabled ? " 렌더러 꺼짐" : ""));
                }
            }
        }
    }
}
