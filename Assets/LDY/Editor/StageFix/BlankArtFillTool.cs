using System.Collections.Generic;
using System.Linq;
using LDY.ObjectAnim;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LDY.StageFixTools {
    // 1-5 전용: 하얗게(유니티 기본 스프라이트) 또는 비어 보이는 렌더러를 찾아 만들어 둔 aseprite 그림을 씬 인스턴스에만 넣는다.
    // 기존 "1-5 Blank Art"는 스프라이트가 null/Missing/알파 0/꺼짐인 것만 봐서, 2D 패키지 기본 Square(흰 네모)가 들어 있는 HES Switch를 못 잡았다.
    // 프리팹 원본·.meta는 건드리지 않는다(씬 오버라이드만). Dry Run은 후보와 PPU·크기·피벗을 보여 주고,
    // Apply는 Matches에서 Confirmed=true인 항목만, Stage1-5_1-5가 열려 있을 때만 적용하고 dirty 표시만 한다(저장은 사용자).
    internal static class BlankArtFillTool {
        private const float ExpectedPpu = 40f;
        private const float MinShift = 0.01f;   // 이보다 작은 위치 차이는 보정하지 않는다
        private const float AtTolerance = 0.05f; // 매칭표 위치 확인 허용 오차
        private const string W1Root = "Assets/LDY/Sprites/stage1_music_objects/";
        private const string W2 = "Assets/LDY/Sprites/stage2_explorer_objects/stage2_explorer_objects/";

        private sealed class Candidate {
            public readonly string ArtPath;
            public readonly string Frame;
            public readonly string Note;

            public Candidate(string artPath, string frame, string note) {
                ArtPath = artPath;
                Frame = frame;
                Note = note;
            }
        }

        private sealed class Match {
            public readonly string ComponentType; // 이 컴포넌트가 붙은 렌더러에 적용(풀 네임)
            public readonly bool Confirmed;        // true인 항목만 Apply가 적용한다
            public readonly int Chosen;            // Confirmed일 때 쓸 후보 번호
            public readonly Vector2 At;            // 확정 대상의 월드 위치(다른 위치의 같은 컴포넌트는 적용 안 함)
            public readonly Candidate[] Candidates;

            public Match(string componentType, bool confirmed, int chosen, Vector2 at, params Candidate[] candidates) {
                ComponentType = componentType;
                Confirmed = confirmed;
                Chosen = chosen;
                At = at;
                Candidates = candidates;
            }
        }

        // 매칭표. 기획 확인 전에는 Confirmed=false로 두어 Apply가 건드리지 않는다.
        // HES Switch(1-5 (28.5, 4.5)): 기획 확정(12-06) → 후보 1 월드2 레버.
        private static readonly Match[] Matches = {
            new Match("HES.Script.Object.Switch", true, 1, new Vector2(28.5f, 4.5f),
                new Candidate(W1Root + "lockswitch_w1.aseprite", "Frame_0",
                    "1-5용으로 12-05에 추가된 월드1 스위치 그림. 다만 LockSwitch(꺼짐/점등/눌림 3상태)용이라 HES Switch에선 애니가 연결 안 되고 첫 프레임만 보임"),
                new Candidate(W2 + "lever.aseprite", "Frame_0",
                    "월드2 레버. HES Switch와 off/on 규칙(LeverW2)이 맞아 켜고 끌 때 그림이 자동으로 바뀜. 다만 월드2 그림"))
        };

        public static List<string> Run(bool apply) {
            var lines = new List<string>();
            var scene = StageFixScenes.Open(StageFixScenes.Stage15, out var openedHere);
            if (apply && openedHere) {
                StageFixScenes.CloseIfOpenedHere(scene, true);
                lines.Add("중단: " + StageFixScenes.Stage15 + " 를 먼저 열어 두고 Apply 하세요(열린 씬에만 적용).");
                return lines;
            }

            var found = 0;
            var applied = 0;
            foreach (var sr in StageFixScenes.Find<SpriteRenderer>(scene)) {
                if (!IsBlank(sr, out var why))
                    continue;

                found++;
                lines.Add("[대상] " + StageFixScenes.HierarchyPath(sr.transform) + " pos" + StageFixScenes.Pos(sr.transform.position)
                    + " 상태=" + why + " 크기(월드)=" + Size(sr.bounds.size) + " 컴포넌트=[" + Components(sr) + "] 출처=" + Source(sr));
                var match = FindMatch(sr);
                if (match == null) {
                    lines.Add("  매칭 없음: 건드리지 않음");
                    continue;
                }

                for (var i = 0; i < match.Candidates.Length; i++)
                    lines.Add("  후보 " + i + ": " + Describe(match.Candidates[i], sr) + " — " + match.Candidates[i].Note);

                if (!match.Confirmed) {
                    lines.Add("  매칭 미확정: 적용 안 함(기획 확인 뒤 BlankArtFillTool.Matches에서 Confirmed/Chosen 지정)");
                    continue;
                }

                if (Vector2.Distance(sr.transform.position, match.At) > AtTolerance) {
                    lines.Add("  확정 위치 " + Vec(match.At) + "와 달라 적용 안 함");
                    continue;
                }

                var sprite = Load(match.Candidates[match.Chosen]);
                if (sprite == null) {
                    lines.Add("  중단: 후보 " + match.Chosen + " 스프라이트를 못 읽음");
                    continue;
                }

                var shift = Correction(sr, sprite);
                lines.Add("  " + (apply ? "적용" : "적용 예정") + ": 후보 " + match.Chosen + " (" + sprite.name + ")");
                lines.Add("  위치 보정: " + (shift.sqrMagnitude < MinShift * MinShift
                    ? "불필요(아래 끝·가운데가 지금과 같음, 차이 " + Vec(shift) + ")"
                    : "인스턴스 위치 " + Vec(shift) + " 이동(아래 끝·가운데 맞춤, 오브젝트 전체·콜라이더도 같이 움직임)")
                    + " / 스케일: 그대로(픽셀 그림 비율 유지, 보이는 크기 " + Size(Scaled(sprite, sr)) + " vs 지금 " + Size(sr.bounds.size) + ")");
                lines.AddRange(ToggleCheck(sr, sprite));
                if (apply) {
                    Undo.RecordObject(sr, "1-5 Fill Blank Art");
                    sr.sprite = sprite;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(sr);
                    if (shift.sqrMagnitude >= MinShift * MinShift) {
                        Undo.RecordObject(sr.transform, "1-5 Fill Blank Art");
                        sr.transform.position += shift;
                        PrefabUtility.RecordPrefabInstancePropertyModifications(sr.transform);
                    }

                    applied++;
                }
            }

            lines.Insert(0, "흰/빈 렌더러 " + found + "개, " + (apply ? "적용 " + applied + "개" : "Dry Run(바꾼 것 없음)"));
            if (apply && applied > 0) {
                EditorSceneManager.MarkSceneDirty(scene);
                lines.Add("씬을 저장해야 반영된다(" + StageFixScenes.Stage15 + ").");
            }

            if (!apply)
                StageFixScenes.CloseIfOpenedHere(scene, openedHere);
            return lines;
        }

        // 흰 네모: 2D 패키지 기본 도형(Square 등)이나 내장 스프라이트. 빈 것: 보이는 오브젝트인데 스프라이트가 null(묶음 부모·코드가 비우는 것은 뺀다).
        private static bool IsBlank(SpriteRenderer sr, out string why) {
            why = null;
            if (!sr.gameObject.activeInHierarchy || (sr.hideFlags & HideFlags.DontSave) != 0)
                return false;

            if (sr.sprite == null) {
                if (sr.transform.childCount > 0 || sr.GetComponent<OpacityObj_HTY>() != null || sr.GetComponent("VisibilityFxDriver") != null)
                    return false;
                why = "스프라이트 없음";
                return true;
            }

            var path = AssetDatabase.GetAssetPath(sr.sprite);
            if (path.StartsWith("Packages/com.unity.2d.sprite") || path.StartsWith("Resources/unity_builtin_extra") || path.StartsWith("Library/")) {
                why = "기본 흰 스프라이트(" + sr.sprite.name + ", " + path + ")";
                return true;
            }

            return false;
        }

        private static Match FindMatch(SpriteRenderer sr) {
            foreach (var match in Matches)
                foreach (var c in sr.GetComponents<Component>())
                    if (c != null && c.GetType().FullName == match.ComponentType)
                        return match;
            return null;
        }

        private static Sprite Load(Candidate candidate) =>
            AssetDatabase.LoadAllAssetsAtPath(candidate.ArtPath).OfType<Sprite>().FirstOrDefault(s => s.name == candidate.Frame);

        // PPU·픽셀 크기·피벗·월드 크기와, 지금 렌더러 경계 대비 아래쪽이 얼마나 어긋나는지.
        private static string Describe(Candidate candidate, SpriteRenderer sr) {
            var sprite = Load(candidate);
            if (sprite == null)
                return candidate.ArtPath + " / " + candidate.Frame + " (못 읽음)";

            var ppu = sprite.pixelsPerUnit;
            var pivot = new Vector2(sprite.pivot.x / sprite.rect.width, sprite.pivot.y / sprite.rect.height);
            var scale = sr.transform.lossyScale;
            var world = new Vector3(sprite.bounds.size.x * Mathf.Abs(scale.x), sprite.bounds.size.y * Mathf.Abs(scale.y), 0f);
            var bottomNow = sr.bounds.min.y;
            var bottomNew = sr.transform.position.y + sprite.bounds.min.y * Mathf.Abs(scale.y);
            return candidate.ArtPath + " / " + candidate.Frame + ": " + sprite.rect.width + "x" + sprite.rect.height + "px, PPU " + ppu
                + (Mathf.Abs(ppu - ExpectedPpu) > 0.001f ? "(기준 40 아님!)" : "(OK)") + ", 피벗 (" + pivot.x.ToString("0.##") + ", " + pivot.y.ToString("0.##") + ")"
                + ", 월드 크기 " + Size(world) + ", 아래 끝 " + bottomNow.ToString("0.###") + "→" + bottomNew.ToString("0.###")
                + (Mathf.Abs(bottomNew - bottomNow) > 0.05f ? " (피벗 차이로 위치 어긋남: 위치 보정 필요)" : "");
        }

        // 새 그림의 아래 끝·가로 가운데를 지금 렌더러 경계에 맞추는 월드 이동량(회전 없는 인스턴스 기준).
        private static Vector3 Correction(SpriteRenderer sr, Sprite sprite) {
            var scale = sr.transform.lossyScale;
            var local = sprite.bounds;
            var newCenterX = sr.transform.position.x + local.center.x * scale.x;
            var newBottom = sr.transform.position.y + local.min.y * Mathf.Abs(scale.y);
            var now = sr.bounds;
            return new Vector3(now.center.x - newCenterX, now.min.y - newBottom, 0f);
        }

        private static Vector3 Scaled(Sprite sprite, SpriteRenderer sr) {
            var scale = sr.transform.lossyScale;
            return new Vector3(sprite.bounds.size.x * Mathf.Abs(scale.x), sprite.bounds.size.y * Mathf.Abs(scale.y), 0f);
        }

        // 켜고 끌 때 ObjectAnim Toggle 규칙이 이 인스턴스에 붙을지(ObjectAnimInstaller와 같은 순서로 확인).
        private static IEnumerable<string> ToggleCheck(SpriteRenderer sr, Sprite sprite) {
            var library = Resources.Load<ObjectClipLibrary>(ObjectClipLibrary.ResourcePath);
            if (library == null) {
                yield return "  토글 연결: X (Resources/" + ObjectClipLibrary.ResourcePath + " 라이브러리 없음)";
                yield break;
            }

            var component = sr.GetComponents<Component>().FirstOrDefault(c => c != null && c.GetType().FullName == ObjectAnimRules.SwitchType);
            if (component == null) {
                yield return "  토글 연결: X (같은 오브젝트에 " + ObjectAnimRules.SwitchType + " 없음)";
                yield break;
            }

            if (!library.TryFind(sprite, out var art)) {
                yield return "  토글 연결: X (" + sprite.name + "이 라이브러리에 없음: LDY ObjectAnim 라이브러리 다시 굽기 필요)";
                yield break;
            }

            if (!ObjectAnimRules.TryMatch(ObjectAnimRules.SwitchType, art.artId, out var rule) || !rule.IsToggle) {
                yield return "  토글 연결: X (" + art.artId + "에 맞는 Toggle 규칙 없음)";
                yield break;
            }

            var off = library.TryGetClip(art, rule.ToggleClip(false), out _);
            var on = library.TryGetClip(art, rule.ToggleClip(true), out _);
            var field = FindBool(component.GetType(), "_isActive");
            yield return "  토글 연결: " + (off && on && field ? "O" : "X") + " (그림 " + art.artId + ", 규칙 " + rule.Id
                + ", off 클립 " + (off ? "있음" : "없음") + ", on 클립 " + (on ? "있음" : "없음")
                + ", " + component.GetType().Name + "._isActive " + (field ? "있음 → LeverSpriteDriver가 Play 때 자동 부착" : "없음(트리거 미러링으로 대체)") + ")";
        }

        private static bool FindBool(System.Type type, string name) {
            for (var t = type; t != null; t = t.BaseType) {
                var f = t.GetField(name, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
                if (f != null && f.FieldType == typeof(bool))
                    return true;
            }

            return false;
        }

        private static string Vec(Vector3 v) => "(" + v.x.ToString("0.###") + ", " + v.y.ToString("0.###") + ")";

        private static string Size(Vector3 s) => s.x.ToString("0.###") + "x" + s.y.ToString("0.###");

        private static string Components(SpriteRenderer sr) =>
            string.Join(" ", sr.GetComponents<Component>().Where(c => c != null && !(c is Transform) && !(c is SpriteRenderer)).Select(c => c.GetType().Name));

        private static string Source(SpriteRenderer sr) {
            var prefab = PrefabUtility.GetCorrespondingObjectFromSource(sr.gameObject);
            return prefab != null ? AssetDatabase.GetAssetPath(prefab) : "씬 직접";
        }
    }
}
