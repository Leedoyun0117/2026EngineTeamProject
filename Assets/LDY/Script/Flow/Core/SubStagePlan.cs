using System;
using System.Collections.Generic;
using System.Linq;

namespace LDY.Flow.Core {
    // 한 씬에 스테이지 루트가 여럿일 때 켜고 끌 대상. 카탈로그 등록 루트만 끔
    public readonly struct SubStagePlan {
        private SubStagePlan(string activate, IReadOnlyList<string> deactivate) {
            Activate = activate;
            Deactivate = deactivate;
        }

        public static readonly SubStagePlan WholeScene = new SubStagePlan(null, Array.Empty<string>());

        public bool UsesSubRoot => Activate != null;
        public string Activate { get; }
        public IReadOnlyList<string> Deactivate { get; }

        public static SubStagePlan For(string subRootName, IEnumerable<string> siblingNames,
            IEnumerable<string> knownRootNames) {
            if (string.IsNullOrEmpty(subRootName)) return WholeScene;
            var known = new HashSet<string>(knownRootNames.Where(n => !string.IsNullOrEmpty(n)));
            var off = siblingNames.Where(n => n != subRootName && known.Contains(n)).Distinct().ToList();
            return new SubStagePlan(subRootName, off);
        }

        // 선택 화면 없이 바로 실행 시: 켜 둔 루트 중 카탈로그 순 첫 번째. 없으면 null
        public static string PickActive(IEnumerable<string> knownRootNamesInOrder, ICollection<string> activeNames) =>
            knownRootNamesInOrder.FirstOrDefault(activeNames.Contains);
    }
}
