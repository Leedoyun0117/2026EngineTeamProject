using LDY.SignalWire.Core;
using System.Collections.Generic;
using UnityEngine;

namespace LDY.SignalWire {
    // 대상 오브젝트(묶음이면 자식 전부)의 월드 경계 상자. 꺼져 있는 오브젝트도 스프라이트 크기로 직접 계산한다.
    internal static class WireBoxBuilder {
        public static bool TryBuild(GameObject root, ICollection<GameObject> exclude, out WireBox box) {
            box = default;
            if (root == null) return false;
            var any = false;
            foreach (var sr in root.GetComponentsInChildren<SpriteRenderer>(true)) {
                if (sr == null || sr.sprite == null) continue;
                if (exclude != null && exclude.Contains(sr.gameObject)) continue;
                var b = SpriteBox(sr);
                box = any ? box.Union(b) : b;
                any = true;
            }

            if (any) return true;
            var p = root.transform.position;
            box = WireBox.AroundPoint(p.x, p.y, 0.5f);
            return true;
        }

        private static WireBox SpriteBox(SpriteRenderer sr) {
            var t = sr.transform;
            var scale = t.lossyScale;
            Vector2 localCenter;
            Vector2 localSize;
            if (sr.drawMode != SpriteDrawMode.Simple) {
                localCenter = Vector2.zero;
                localSize = sr.size;
            }
            else {
                localCenter = sr.sprite.bounds.center;
                localSize = sr.sprite.bounds.size;
            }

            var center = t.TransformPoint(localCenter);
            var w = Mathf.Abs(localSize.x * scale.x);
            var h = Mathf.Abs(localSize.y * scale.y);
            var z = Mathf.Abs(Mathf.DeltaAngle(t.eulerAngles.z, 0f));
            if (Mathf.Abs(z - 90f) < 1f) {
                var swap = w;
                w = h;
                h = swap;
            }

            return new WireBox(center.x - w * 0.5f, center.y - h * 0.5f, center.x + w * 0.5f, center.y + h * 0.5f);
        }
    }
}
