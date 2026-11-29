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

    // 카탈로그 항목 하나를 실제 씬·루트에 맞춰 Ready 또는 숨김으로 정한다. 있는 것만 Ready.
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

        // Imported 씬 이름은 Stage{id}_{맵 이름}.unity. 정확히 하나일 때만 연결한다.
        public static StageLink ForImported(string id, IEnumerable<string> scenePaths) {
            var prefix = ImportedPrefix + id + "_";
            var matches = (scenePaths ?? Enumerable.Empty<string>())
                .Where(p => Path.GetFileName(p ?? "").StartsWith(prefix, StringComparison.Ordinal) &&
                            p.EndsWith(".unity", StringComparison.Ordinal))
                .Distinct().ToList();
            if (matches.Count == 0) return StageLink.Hidden($"{prefix}*.unity 없음");
            if (matches.Count > 1) return StageLink.Hidden("후보 여럿: " + string.Join(", ", matches));
            return new StageLink(true, matches[0], "", "씬 있음");
        }
    }
}
