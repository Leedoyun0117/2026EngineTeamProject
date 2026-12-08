using System.Text;
using LDY.Flow;
using UnityEngine;

namespace LDY.StageImportEditor {
    // 즉사 트리거 자식("Hazard"). 분홍 블록 col=hazard와 같은 StageDeathZone 사용, 범위 = 루트 그림 범위
    // 이미 있으면 크기만 재조정
    internal static class HazardChild {
        private const string Name = "Hazard";

        public static bool Ensure(GameObject root, StringBuilder report) {
            var renderer = root.GetComponent<SpriteRenderer>();
            if (renderer == null || renderer.sprite == null) { report.AppendLine("  ✗ Hazard: 루트 그림이 없어 범위를 정할 수 없음"); return false; }

            var t = root.transform.Find(Name);
            if (t == null) {
                t = new GameObject(Name).transform;
                t.SetParent(root.transform, false);
            }

            t.localPosition = Vector3.zero;
            t.localRotation = Quaternion.identity;
            t.localScale = Vector3.one;
            if (!t.TryGetComponent<BoxCollider2D>(out var box)) box = t.gameObject.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = renderer.sprite.bounds.size;
            box.offset = renderer.sprite.bounds.center;
            if (!t.TryGetComponent<StageDeathZone>(out _)) t.gameObject.AddComponent<StageDeathZone>();
            report.AppendLine($"  Hazard: StageDeathZone 트리거 {box.size.x:0.###}x{box.size.y:0.###} @({box.offset.x:0.###},{box.offset.y:0.###})");
            return true;
        }
    }
}
