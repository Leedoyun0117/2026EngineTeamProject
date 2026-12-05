using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using LDY.ObjectAnim;
using UnityEditor;
using UnityEngine;

namespace LDY.ObjectAnimEditor {
    // 메뉴 LDY/Objects/Relink Button Anim (Dry Run) / (Apply)
    // ObjectAnimLibrary의 버튼 그림(눌림 규칙이 쓰는 그림) 프레임 참조가 비었거나(None) 끊겼을 때(Missing),
    // 같은 .aseprite의 Frame_N 스프라이트로 다시 잇는다. 그림 파일과 .meta는 건드리지 않으므로 guid는 바뀌지 않는다.
    // 라이브러리 에셋(LDY 소유)만 고친다. 팀원 프리팹·씬의 렌더러 스프라이트는 보고만 한다.
    public static class ButtonAnimRelink {
        private const string Tag = "[ButtonAnimRelink]";
        private static readonly Regex FrameName = new Regex(@"^Frame_(\d+)$");

        [MenuItem("LDY/Objects/Relink Button Anim (Dry Run)", priority = 60)]
        private static void DryRun() => Run(false);

        [MenuItem("LDY/Objects/Relink Button Anim (Apply)", priority = 61)]
        private static void Apply() => Run(true);

        private static void Run(bool apply) {
            var library = AssetDatabase.LoadAssetAtPath<ObjectClipLibrary>(ObjectAnimLibraryBuilder.AssetPath);
            if (library == null) {
                Debug.LogError($"{Tag} {ObjectAnimLibraryBuilder.AssetPath} 없음 → LDY/ObjectAnim/Build Library 먼저 실행");
                return;
            }

            var buttonArts = ObjectAnimRules.All.Where(r => r.IsPress).Select(r => r.ArtId).Distinct().ToList();
            var so = new SerializedObject(library);
            var arts = so.FindProperty("arts");
            var log = new StringBuilder($"{Tag} {(apply ? "Apply" : "Dry Run")} — 버튼 그림 {buttonArts.Count}개\n");
            var fixes = 0;
            var problems = 0;

            foreach (var artId in buttonArts) {
                var index = FindArt(arts, artId);
                if (index < 0) {
                    problems++;
                    log.AppendLine($"  ✗ {artId}: 라이브러리에 그림 항목 없음 → LDY/ObjectAnim/Build Library 실행 필요(이 메뉴로는 못 고침)");
                    continue;
                }

                if (!ObjectAnimArt.TryFind(artId, out var art)) {
                    problems++;
                    log.AppendLine($"  ✗ {artId}: ObjectAnimArt 표에 없음");
                    continue;
                }

                var expected = LoadFrames(art);
                var frames = arts.GetArrayElementAtIndex(index).FindPropertyRelative("frames");
                if (frames.arraySize != art.FrameCount) {
                    problems++;
                    log.AppendLine($"  ✗ {artId}: 프레임 칸 {frames.arraySize}개 ≠ 그림 {art.FrameCount}개 → Build Library 실행 필요");
                    continue;
                }

                var artFixes = 0;
                for (var i = 0; i < frames.arraySize; i++) {
                    var slot = frames.GetArrayElementAtIndex(i);
                    var current = slot.objectReferenceValue as Sprite;
                    var missing = current == null && slot.objectReferenceInstanceIDValue != 0;
                    expected.TryGetValue(i, out var want);

                    if (art.IsBlank(i)) {
                        if (current != null) log.AppendLine($"  ! {artId} Frame_{i}: 빈 프레임인데 참조가 있음(그대로 둠)");
                        continue;
                    }

                    if (want == null) {
                        problems++;
                        log.AppendLine($"  ✗ {artId} Frame_{i}: {art.Path}에 Frame_{i} 스프라이트가 없음(그림 파일/임포트 확인)");
                        continue;
                    }

                    if (current == want) continue;

                    artFixes++;
                    var was = missing ? "Missing" : current == null ? "None" : $"다른 스프라이트 '{AssetDatabase.GetAssetPath(current)}:{current.name}'";
                    log.AppendLine($"  → {artId} Frame_{i}: {was} → {want.name}");
                    if (apply) slot.objectReferenceValue = want;
                }

                if (artFixes == 0) log.AppendLine($"  ✓ {artId}: 프레임 {frames.arraySize}개 모두 연결됨");
                fixes += artFixes;
            }

            if (apply && fixes > 0) {
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(library);
                AssetDatabase.SaveAssets();
            }

            log.AppendLine(fixes == 0
                ? "  ⇒ 다시 이을 참조 없음"
                : apply ? $"  ⇒ {fixes}개 다시 이음(라이브러리 에셋만 저장, guid 변화 없음)" : $"  ⇒ {fixes}개 다시 이을 예정 → (Apply) 실행");
            ReportSceneRenderers(log);

            if (problems > 0) Debug.LogWarning(log.ToString());
            else Debug.Log(log.ToString());
        }

        private static int FindArt(SerializedProperty arts, string artId) {
            for (var i = 0; i < arts.arraySize; i++)
                if (arts.GetArrayElementAtIndex(i).FindPropertyRelative("artId").stringValue == artId)
                    return i;
            return -1;
        }

        private static Dictionary<int, Sprite> LoadFrames(ObjectAnimArt art) {
            var result = new Dictionary<int, Sprite>();
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(art.Path)) {
                if (!(asset is Sprite sprite)) continue;
                var match = FrameName.Match(sprite.name);
                if (match.Success) result[int.Parse(match.Groups[1].Value)] = sprite;
            }

            return result;
        }

        // 열린 씬의 버튼 렌더러 스프라이트가 비었는지(보고만. 팀원 프리팹·씬은 고치지 않는다).
        private static void ReportSceneRenderers(StringBuilder log) {
            var pressTypes = new HashSet<string>(ObjectAnimRules.All.Where(r => r.IsPress).Select(r => r.ComponentType));
            var lines = new List<string>();
            foreach (var b in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
                if (b == null) continue;
                var type = b.GetType();
                if (!pressTypes.Contains(type.FullName) && !pressTypes.Contains(type.Name)) continue;
                if (!b.TryGetComponent<SpriteRenderer>(out var sr)) lines.Add($"    {b.name} ({type.Name}): SpriteRenderer 없음");
                else if (sr.sprite == null) lines.Add($"    {b.name} ({type.Name}): 렌더러 스프라이트 None/Missing → 프리팹/씬 쪽 끊김(직접 수정 필요, 이 메뉴는 안 고침)");
            }

            log.AppendLine(lines.Count == 0 ? "  열린 씬 버튼 렌더러: 이상 없음" : "  열린 씬 버튼 렌더러 문제:\n" + string.Join("\n", lines));
        }
    }
}
