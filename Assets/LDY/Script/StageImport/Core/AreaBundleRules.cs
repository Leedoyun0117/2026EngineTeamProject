using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace LDY.StageImport.Core {
    public sealed class AreaBundleInput {
        public AreaBundleInput(string markerName, string areaName, AreaFillKind kind) {
            MarkerName = markerName;
            AreaName = areaName;
            Kind = kind;
        }

        public string MarkerName { get; }
        public string AreaName { get; }
        public AreaFillKind Kind { get; }
    }

    // 기본은 영역 오브젝트마다 SignalGroup_{영역 오브젝트 이름} 부모 하나
    // 예외(1-4): 같은 이름의 버튼문 영역이 여러 개 + 스위치·버튼이 하나뿐이면 SignalGroup_{스테이지}_ButtonDoors 하나로 묶음
    public static class AreaBundleRules {
        public const string ButtonDoorsSuffix = "_ButtonDoors";
        private static readonly Regex SceneStage = new Regex(@"^Stage(\d+-\d+)_", RegexOptions.Compiled);

        // "Stage1-4_1-4.unity" → "1-4".
        public static bool TryStageId(string sceneFileName, out string stageId) {
            var m = SceneStage.Match(sceneFileName ?? "");
            stageId = m.Success ? m.Groups[1].Value : null;
            return m.Success;
        }

        public static string SharedGroupName(string stageId) => AreaFillRules.GroupPrefix + stageId + ButtonDoorsSuffix;

        // 묶음에 안 쓰는 종류도 기본 이름으로 채움
        public static Dictionary<string, string> GroupNames(IReadOnlyList<AreaBundleInput> inputs, string stageId, int sourceCount) {
            var names = inputs.ToDictionary(i => i.MarkerName, i => AreaFillRules.GroupName(i.MarkerName));
            if (stageId == null || sourceCount != 1) return names;

            var sameName = inputs.Where(i => i.Kind == AreaFillKind.ButtonDoor)
                .GroupBy(i => CustomNames.Normalize(i.AreaName))
                .Where(g => g.Key.Length > 0 && g.Count() > 1);
            foreach (var group in sameName)
            foreach (var input in group)
                names[input.MarkerName] = SharedGroupName(stageId);
            return names;
        }

        public static bool IsShared(string groupName, string markerName) =>
            !string.Equals(groupName, AreaFillRules.GroupName(markerName), StringComparison.Ordinal);
    }
}
