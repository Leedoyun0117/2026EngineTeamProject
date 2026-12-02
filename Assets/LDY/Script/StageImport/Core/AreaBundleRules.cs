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

    // 영역 오브젝트마다 SignalGroup_{영역 오브젝트 이름} 부모 하나가 기본이다.
    // 예외: 영역 이름이 같은 버튼문 영역이 한 씬에 여러 개이고 스위치·버튼이 하나뿐이면, 그 영역들의 문을 부모 하나(SignalGroup_{스테이지}_ButtonDoors)로 묶는다(1-4).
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

        // 영역 오브젝트 이름 → 묶음 부모 이름. 묶음에 쓰지 않는 종류도 기본 이름으로 채운다.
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
