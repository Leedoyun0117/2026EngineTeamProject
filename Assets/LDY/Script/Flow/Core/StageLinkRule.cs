using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace LDY.Flow.Core {
    public readonly struct StageLink {
        public StageLink(bool ready, string scenePath, string subRootName, string reason) {
            Ready = ready;
            ScenePath = scenePath ?? "";
            SubRootName = subRootName ?? "";
            Reason = reason;
        }

        public bool Ready { get; }
        public string ScenePath { get; }
        public string SubRootName { get; }
        public string Reason { get; }

        public static StageLink Hidden(string reason) => new StageLink(false, "", "", reason);
    }

    // 카탈로그 항목을 실제 씬·루트와 대조해 Ready/숨김 결정. 존재하는 것만 Ready
    public static class StageLinkRule {
        public const string ImportedPrefix = "Stage";

        public static string SubRootName(int world, int number) =>
            number == StageNaming.TutorialNumber ? $"Stage{world}-Tutorial" : $"Stage{world}-{number}";

        public static StageLink ForSubRoot(string scenePath, bool sceneExists, string subRootName,
            ICollection<string> rootNamesInScene) {
            if (!sceneExists) return StageLink.Hidden("씬 없음 " + scenePath);
            if (rootNamesInScene == null || !rootNamesInScene.Contains(subRootName))
                return StageLink.Hidden($"루트 {subRootName} 없음");
            return new StageLink(true, scenePath, subRootName, "루트 있음");
        }

        // 개편으로 씬 파일명과 id가 어긋난 칸. 씬 파일 이름은 안 바꾸니 id → 파일명을 직접 매핑
        // 새 1-5 = 새 JSON(stages_1204)에서 임포트한 Stage1-5_1-5, 새 3-5 = 기존 3-6 씬
        // 새 2-5 = Stage2-5_2-5: 팀원 커밋 a4dc883("2-6 to 2-5", 12/5)이 기존 2-6 내용을 이 파일로 옮기고 Stage2-6_2-6.unity 삭제
        // 고아(연결 안 함): 기존 1-5(Stage1-5.unity), 옛 3-5(Stage3-5_3-5.unity)
        private static readonly Dictionary<string, string> SceneFileOverrides = new Dictionary<string, string> {
            ["1-5"] = "Stage1-5_1-5.unity",
            ["2-5"] = "Stage2-5_2-5.unity",
            ["3-5"] = "Stage3-6_3-6.unity"
        };

        public static bool TryGetOverride(string id, out string fileName) =>
            SceneFileOverrides.TryGetValue(id ?? "", out fileName);

        // 고정 목록 파일이면 해당 칸 id. 파일명만으로 id를 추정하면 틀리는 도구들이 월드 판정할 때 사용
        // 예: Stage1-5_1-5.unity -> "1-5"
        public static bool TryPinnedId(string fileName, out string id) {
            id = null;
            var name = fileName ?? "";
            foreach (var pair in SceneFileOverrides) {
                if (pair.Value != name) continue;
                id = pair.Key;
                return true;
            }

            return false;
        }

        // 이름은 기본형(Stage{id}.unity, Stage{id}_*.unity)인데 그 칸엔 다른 파일이 연결된 고아 씬
        // 예: Stage1-5.unity(기존 1-5), Stage3-5_3-5.unity(옛 3-5). 2-5는 고정 파일이 Stage2-5_2-5라 고아 없음. 도구에서 제외 필터용
        public static bool IsOrphan(string fileName) {
            var name = fileName ?? "";
            if (TryPinnedId(name, out _)) return false;
            foreach (var id in SceneFileOverrides.Keys)
                if (name == ImportedPrefix + id + ".unity" ||
                    name.StartsWith(ImportedPrefix + id + "_", StringComparison.Ordinal))
                    return true;
            return false;
        }

        // "1-5" -> 1. 파싱 실패 시 false
        public static bool TryWorldOfId(string id, out int world) {
            world = 0;
            var text = id ?? "";
            var dash = text.IndexOf('-');
            return dash > 0 && int.TryParse(text.Substring(0, dash), out world);
        }

        // Stage{id}_{맵 이름}.unity 또는 Stage{id}.unity. 정확히 하나일 때만 연결
        // SceneFileOverrides에 있는 id는 그 파일만 봄
        public static StageLink ForImported(string id, IEnumerable<string> scenePaths) {
            var paths = (scenePaths ?? Enumerable.Empty<string>()).Where(p => !string.IsNullOrEmpty(p)).ToList();
            if (TryGetOverride(id, out var pinned)) {
                var pinnedMatches = paths.Where(p => Path.GetFileName(p) == pinned).Distinct().ToList();
                return pinnedMatches.Count == 1
                    ? new StageLink(true, pinnedMatches[0], "", "지정 씬 있음")
                    : StageLink.Hidden($"지정 씬 {pinned} 없음");
            }

            var prefix = ImportedPrefix + id + "_";
            var exact = ImportedPrefix + id + ".unity";
            var matches = paths
                .Where(p => (Path.GetFileName(p).StartsWith(prefix, StringComparison.Ordinal) ||
                             Path.GetFileName(p) == exact) &&
                            p.EndsWith(".unity", StringComparison.Ordinal))
                .Distinct().ToList();
            if (matches.Count == 0) return StageLink.Hidden($"{prefix}*.unity 없음");
            if (matches.Count > 1) return StageLink.Hidden("후보 여럿: " + string.Join(", ", matches));
            return new StageLink(true, matches[0], "", "씬 있음");
        }
    }
}
