using LDY.PlayerMerge;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace LDY.Script {
    // player_anim_cursor.aseprite를 같은 경로에 덮어써서 스프라이트 ID가 바뀐 뒤 참조를 다시 잇는다.
    // Dry Run: 아무것도 쓰지 않고 태그, 임포트 설정, 세트 참조, 프리팹 기본 스프라이트 상태를 보고한다.
    // Apply: 1. Match Import Settings → 2. Build Anim Set → 3. Assign To Players → 프리팹 기본 스프라이트를 Frame_0으로.
    // .meta 삭제나 Clean Reimport는 하지 않는다.
    internal static class CursorRelinkMenu {
        private const string Root = "LDY/Cursor Character/Relink After Overwrite/";
        private const string BaseFrame = "Frame_0";

        private static readonly string[] Prefabs = { PlayerPrefabPaths.Final, CursorPlayerAssigner.TitlePrefabPath };

        // 덮어쓰기 전(커밋 ca54541) 파일의 태그 범위. 지금 파일과 대조하는 기준이다.
        private static readonly (string Name, int From, int To)[] PreviousTags = {
            ("idle", 0, 3), ("walk", 4, 9), ("run", 10, 15), ("sit_down", 16, 18), ("sit_loop", 19, 19),
            ("stand_up", 20, 22), ("jump", 23, 24), ("fall", 25, 26), ("grab", 27, 27), ("rope_hang", 28, 29),
            ("rope_climb", 30, 33), ("rope_climb_down", 34, 37), ("push", 38, 41), ("land", 42, 43),
            ("trapped", 44, 48), ("death", 49, 51), ("pull", 52, 55)
        };

        [MenuItem(Root + "Dry Run (read-only)")]
        private static void DryRun() {
            var report = new List<string>();
            var ok = Inspect(report);
            Log("Dry Run", ok, report);
        }

        [MenuItem(Root + "Apply")]
        private static void Apply() {
            if (!EditorUtility.DisplayDialog("Cursor Relink",
                    "임포트 설정 맞추기 → PlayerAnimSet_Cursor 다시 굽기 → 플레이어 프리팹 연결 → 기본 스프라이트 Frame_0 연결을 실행합니다.\n"
                    + $"쓰는 파일: player_anim_cursor.aseprite.meta(설정 6가지), {PlayerAnimSetBuilder.CursorSetPath}, "
                    + string.Join(", ", Prefabs), "실행", "취소"))
                return;

            var report = new List<string>();
            var ok = Step("1. Match Import Settings", () => CursorImportMatcher.MatchByName(report), report)
                     && Step("2. Build Anim Set", PlayerAnimSetBuilder.BuildCursor, report)
                     && Step("3. Assign To Players", () => CursorPlayerAssigner.Run(report), report)
                     && Step($"기본 스프라이트 {BaseFrame} 연결", () => RelinkBaseSprite(report), report);
            AssetDatabase.SaveAssets();

            report.Add("--- 적용 후 상태 ---");
            ok = Inspect(report) && ok;
            Log("Apply", ok, report);
        }

        private static bool Inspect(List<string> report) {
            if (!CursorAssetLocator.TryFind(CursorAssetLocator.CursorFile, out var path, report))
                return false;

            var ok = CheckTags(path, report, out var frameCount);
            ok &= CheckImport(path, frameCount, report);
            ok &= CheckSet(path, report);
            foreach (var prefab in Prefabs)
                ok &= CheckPrefab(prefab, path, report);
            return ok;
        }

        private static bool CheckTags(string path, List<string> report, out int frameCount) {
            frameCount = 0;
            if (!AsepriteTagParser.TryParse(File.ReadAllBytes(path), out var info, out var error)) {
                report.Add($"[태그] {path} 를 읽지 못함: {error}");
                return false;
            }

            frameCount = info.FrameCount;
            report.Add($"[태그] 파일 프레임 {info.FrameCount}개, 태그 {info.Tags.Count}개");
            var ok = true;
            foreach (var spec in CursorTagSpecs.All) {
                var found = info.Tags.Where(t => t.Name == spec.Name).ToList();
                var previous = PreviousTags.Where(p => p.Name == spec.Name).ToList();
                var before = previous.Count == 1 ? $"{previous[0].From}-{previous[0].To}" : "없음";

                var label = CursorTagSpecs.Label(spec.Id);
                if (found.Count == 0) {
                    report.Add($"  {(spec.Optional ? "참고" : "누락")} {label}: 파일에 없음 (이전 {before})");
                    ok &= spec.Optional;
                    continue;
                }

                if (found.Count > 1) {
                    report.Add($"  중복 {label}: {found.Count}개");
                    ok = false;
                    continue;
                }

                var tag = found[0];
                var now = $"{tag.From}-{tag.To}";
                var inRange = tag.From >= 0 && tag.To >= tag.From && tag.To < info.FrameCount;
                ok &= inRange;
                var state = !inRange ? "범위 오류" : now == before ? "같음" : "변경";
                report.Add($"  {state} {label}: {now} (이전 {before})");
            }

            foreach (var tag in info.Tags.Where(t => CursorTagSpecs.All.All(s => s.Name != t.Name)))
                report.Add(CursorTagSpecs.IsIgnored(tag.Name)
                    ? $"  참고 {tag.Name} 태그: {tag.From}-{tag.To} 사용 안 함 (Push 클립은 pull 태그 사용)"
                    : $"  참고 표에 없는 태그 {tag.Name}: {tag.From}-{tag.To} (빌드에서 무시)");

            return ok;
        }

        private static bool CheckImport(string path, int frameCount, List<string> report) {
            var sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToArray();
            var names = new HashSet<string>(sprites.Select(s => s.name));
            var missing = Enumerable.Range(0, frameCount).Where(i => !names.Contains($"Frame_{i}")).ToList();
            var ok = sprites.Length == frameCount && missing.Count == 0;
            report.Add($"[임포트] 스프라이트 {sprites.Length}개 (파일 프레임 {frameCount})"
                       + (missing.Count > 0 ? $", 없는 번호: {string.Join(",", missing.Take(10))}" : ""));

            var sample = sprites.FirstOrDefault(s => s.name == BaseFrame);
            if (sample == null)
                return false;

            var ppuOk = Mathf.Approximately(sample.pixelsPerUnit, PlayerArt.PixelsPerUnit);
            var filterOk = sample.texture.filterMode == FilterMode.Point;
            var format = sample.texture.format;
            var formatOk = format == TextureFormat.RGBA32 || format == TextureFormat.ARGB32 || format == TextureFormat.RGB24;
            report.Add($"  PPU {sample.pixelsPerUnit} (기대 {PlayerArt.PixelsPerUnit}){Mark(ppuOk)}, "
                       + $"필터 {sample.texture.filterMode}{Mark(filterOk)}, 포맷 {format}{Mark(formatOk)}"
                       + (ppuOk && filterOk && formatOk ? "" : " → Apply의 1단계가 맞춤"));
            return ok && ppuOk && filterOk && formatOk;
        }

        private static bool CheckSet(string path, List<string> report) {
            var set = AssetDatabase.LoadAssetAtPath<PlayerAnimSet>(PlayerAnimSetBuilder.CursorSetPath);
            if (set == null) {
                report.Add($"[세트] {PlayerAnimSetBuilder.CursorSetPath} 없음");
                return false;
            }

            var current = new HashSet<Sprite>(AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>());
            var ok = true;
            var lines = new List<string>();
            foreach (var entry in set.Clips) {
                var frames = entry.clip?.frames ?? new Sprite[0];
                var broken = frames.Count(f => f == null);
                var foreign = frames.Count(f => f != null && !current.Contains(f));
                var range = frames.Length > 0 && broken == 0
                    ? $"{frames.First().name}~{frames.Last().name}"
                    : "-";
                var bad = broken + foreign > 0;
                ok &= !bad;
                lines.Add($"  {(bad ? "깨짐" : "정상")} {CursorTagSpecs.Label(entry.id)}: 프레임 {frames.Length}, "
                          + $"끊긴 참조 {broken}, 다른 파일 {foreign}, {range}");
            }

            var alt = set.AltSprite;
            var altBroken = alt == null;
            ok &= !altBroken;
            report.Add($"[세트] {PlayerAnimSetBuilder.CursorSetPath}: 클립 {set.Clips.Length}개, "
                       + $"AltSprite {(altBroken ? "끊김/없음" : alt.name)}");
            report.AddRange(lines);
            return ok;
        }

        private static bool CheckPrefab(string prefabPath, string asepritePath, List<string> report) {
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (root == null) {
                report.Add($"[프리팹] {prefabPath} 없음");
                return false;
            }

            var ok = true;
            var renderers = root.GetComponentsInChildren<PlayerRenderer>(true);
            if (renderers.Length == 0)
                report.Add($"[프리팹] {prefabPath}: PlayerRenderer 없음");

            foreach (var renderer in renderers) {
                var target = TargetOf(renderer);
                if (target == null) {
                    report.Add($"[프리팹] {prefabPath} {renderer.name}: SpriteRenderer 없음");
                    ok = false;
                    continue;
                }

                var property = new SerializedObject(target).FindProperty("m_Sprite");
                var sprite = property.objectReferenceValue as Sprite;
                string state;
                if (sprite != null)
                    state = AssetDatabase.GetAssetPath(sprite) == asepritePath ? sprite.name : $"{sprite.name} (다른 파일)";
                else
                    state = property.objectReferenceInstanceIDValue != 0 ? "Missing(끊긴 참조)" : "None";

                var good = sprite != null && sprite.name == BaseFrame && AssetDatabase.GetAssetPath(sprite) == asepritePath;
                ok &= good;
                var animSet = new SerializedObject(renderer).FindProperty("animSet").objectReferenceValue;
                report.Add($"[프리팹] {prefabPath} {target.name}: 기본 스프라이트 {state}{Mark(good)}, "
                           + $"animSet {(animSet != null ? animSet.name : "없음")}");
            }

            return ok;
        }

        // CursorPlayerAssigner가 idle 첫 프레임을 넣지만, idle 범위와 상관없이 Frame_0으로 맞춘다.
        private static bool RelinkBaseSprite(List<string> report) {
            if (!CursorAssetLocator.TryFind(CursorAssetLocator.CursorFile, out var path, report))
                return false;

            var frame = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault(s => s.name == BaseFrame);
            if (frame == null) {
                report.Add($"중단: {path} 에 {BaseFrame} 가 없음");
                return false;
            }

            foreach (var prefabPath in Prefabs) {
                var root = PrefabUtility.LoadPrefabContents(prefabPath);
                try {
                    var changed = false;
                    foreach (var renderer in root.GetComponentsInChildren<PlayerRenderer>(true)) {
                        var target = TargetOf(renderer);
                        if (target == null || target.sprite == frame)
                            continue;

                        target.sprite = frame;
                        changed = true;
                    }

                    if (changed)
                        PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                    report.Add($"{prefabPath}: {(changed ? $"기본 스프라이트를 {BaseFrame}으로 연결" : $"이미 {BaseFrame}")}");
                }
                finally {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }

            return true;
        }

        private static SpriteRenderer TargetOf(PlayerRenderer renderer) {
            var target = new SerializedObject(renderer).FindProperty("target").objectReferenceValue as SpriteRenderer;
            return target != null ? target : renderer.GetComponentInChildren<SpriteRenderer>(true);
        }

        private static string Mark(bool ok) => ok ? "" : " ✗";

        private static bool Step(string label, System.Func<bool> action, List<string> report) {
            var ok = action();
            report.Add($"{label}: {(ok ? "완료" : "실패")}");
            return ok;
        }

        private static void Log(string label, bool ok, List<string> report) {
            var message = $"[CursorRelink {label}] {(ok ? "이상 없음" : "문제 있음")}\n- {string.Join("\n- ", report)}";
            if (ok)
                Debug.Log(message);
            else
                Debug.LogError(message);
        }
    }
}
