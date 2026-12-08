using LDY.StageImport.Core;
using UnityEngine;

namespace LDY.StageImportEditor {
    // 프리팹마다 피벗이 제각각이라 렌더러 범위 기준으로 정렬. 범위 없으면 피벗 그대로
    internal static class PrefabAligner {
        // 계산은 CellAlign.PivotFor, 테스트는 WorldBoxMapTests
        public static void Center(GameObject go, Vector3 center) {
            go.transform.position = center;
            if (!TryBounds(go, out var bounds)) return;
            var offset = bounds.center - center; // transform이 center일 때 그림 중심과의 차이
            go.transform.position = new Vector3(CellAlign.PivotFor(center.x, offset.x), CellAlign.PivotFor(center.y, offset.y),
                CellAlign.PivotFor(center.z, offset.z));
        }

        public static void Bottom(GameObject go, float centerX, float bottomY) {
            go.transform.position = new Vector3(centerX, bottomY, 0f);
            if (!TryBounds(go, out var bounds)) return;
            go.transform.position += new Vector3(centerX - bounds.center.x, bottomY - bounds.min.y, 0f);
        }

        private static bool TryBounds(GameObject go, out Bounds bounds) {
            bounds = default;
            var found = false;
            foreach (var renderer in go.GetComponentsInChildren<Renderer>()) {
                if (!renderer.enabled || renderer.bounds.size == Vector3.zero) continue;
                if (!found) bounds = renderer.bounds;
                else bounds.Encapsulate(renderer.bounds);
                found = true;
            }

            return found;
        }
    }
}
