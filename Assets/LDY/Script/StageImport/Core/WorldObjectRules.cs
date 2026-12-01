using System;
using System.Collections.Generic;

namespace LDY.StageImport.Core {
    // 칸이 "연결됨"인지: 그림이 모두 있고 Variant 에셋이 있다. 에셋 확인은 호출한 쪽(에디터)이 함수로 넘긴다.
    public delegate bool CellReady(WorldObjectCell cell);

    // 표를 읽어 무엇을 놓을지·무엇을 바꿀지 정하는 순수 규칙. 에셋을 읽지 않는다.
    public static class WorldObjectRules {
        public const string PlaceholderPrefix = "Temp_";

        // 임포터가 custom 칸에 놓을 프리팹 경로.
        // 대응표 프리팹이 어떤 칸의 바탕이면 그 칸, 대응표가 비어 있으면(분홍) custom 이름으로 칸을 찾는다. 직접 지정한 다른 프리팹은 그대로.
        // 칸이 없거나 빈칸(그림·Variant 없음)이면 원래 경로(없으면 null = 분홍)를 돌려준다.
        public static string PrefabFor(string entryName, string mappedPrefab, int world, CellReady ready, out WorldObjectCell cell) {
            cell = FindCell(entryName, mappedPrefab, world);
            return cell != null && ready(cell) ? cell.VariantPath : mappedPrefab;
        }

        public static WorldObjectCell FindCell(string entryName, string mappedPrefab, int world) {
            if (!string.IsNullOrEmpty(mappedPrefab))
                return WorldObjectMap.TryByBase(mappedPrefab, world, entryName, out var byBase) ? byBase : null;
            if (!WorldObjectMap.TryKindByCustomName(entryName, out var kind)) return null;
            return WorldObjectMap.TryGet(kind, world, out var byName) ? byName : null;
        }

        // Rebind: 씬에 놓인 프리팹 인스턴스(원본 경로)를 바꿀 칸. 고른 종류가 아니거나 빈칸이면 null(원본 유지).
        // customName: 인스턴스가 들어 있는 custom 묶음 이름(같은 바탕을 쓰는 문·버튼 문을 가른다).
        public static WorldObjectCell RebindInstance(string sourcePath, int world, ICollection<WorldObjectKind> kinds, CellReady ready,
            string customName = null) {
            if (!WorldObjectMap.TryByBase(sourcePath, world, customName, out var cell)) return null;
            return Pick(cell, kinds, ready);
        }

        // 씬 계층의 조상 이름들(가까운 것부터)에서 표에 있는 custom 이름을 찾는다. 임포터는 "Custom/{이름}/{이름}_group/인스턴스"로 놓는다.
        public static string CustomNameFromAncestors(IEnumerable<string> ancestorNames) {
            const string groupSuffix = "_group";
            foreach (var raw in ancestorNames) {
                if (string.IsNullOrEmpty(raw)) continue;
                var name = raw.EndsWith(groupSuffix, StringComparison.Ordinal) ? raw.Substring(0, raw.Length - groupSuffix.Length) : raw;
                if (WorldObjectMap.TryKindByCustomName(name, out _)) return name;
            }

            return null;
        }

        // Rebind: 분홍 임시 블록 루트("Temp_이름")를 바꿀 칸.
        public static WorldObjectCell RebindPlaceholder(string objectName, int world, ICollection<WorldObjectKind> kinds, CellReady ready) {
            if (string.IsNullOrEmpty(objectName) || !objectName.StartsWith(PlaceholderPrefix, StringComparison.Ordinal)) return null;
            var name = objectName.Substring(PlaceholderPrefix.Length);
            if (!WorldObjectMap.TryKindByCustomName(name, out var kind) || !WorldObjectMap.TryGet(kind, world, out var cell)) return null;
            return Pick(cell, kinds, ready);
        }

        public static string PlaceholderName(string customName) => PlaceholderPrefix + customName;

        private static WorldObjectCell Pick(WorldObjectCell cell, ICollection<WorldObjectKind> kinds, CellReady ready) =>
            kinds != null && kinds.Contains(cell.Kind) && ready(cell) ? cell : null;
    }
}
