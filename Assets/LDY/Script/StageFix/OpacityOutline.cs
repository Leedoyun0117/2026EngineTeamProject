using UnityEngine;

namespace LDY.StageFix {
    // 투명해진 블록의 위치를 알려 주는 점선 테두리. 바깥쪽 변(이웃 칸과 맞닿지 않은 변)에만 그린다.
    // 점선은 8x1 픽셀 무늬(4 켜고 4 끔)를 40PPU로 반복한다. 두께 2/40 유닛 ≈ 도트 2칸.
    public sealed class OpacityOutline : MonoBehaviour {
        private const float PixelsPerUnit = 40f;
        private const float Thickness = 2f / PixelsPerUnit;

        private static Sprite _dash;

        private SpriteRenderer[] _segments = new SpriteRenderer[0];

        public static OpacityOutline Create(Transform parent, Vector3 size, Material material, int sortingLayer, int sortingOrder,
            bool left, bool right, bool bottom, bool top) {
            var go = new GameObject("OpacityOutline");
            go.transform.SetParent(parent, false);
            var outline = go.AddComponent<OpacityOutline>();
            var half = new Vector2(size.x, size.y) * 0.5f;
            // 부모 스케일을 되돌려 월드 크기로 그린다.
            var scale = parent.lossyScale;
            go.transform.localScale = new Vector3(Safe(1f / scale.x), Safe(1f / scale.y), 1f);

            var list = new System.Collections.Generic.List<SpriteRenderer>();
            if (left) list.Add(Segment(go.transform, "L", new Vector2(-half.x + Thickness * 0.5f, 0f), size.y, true, material, sortingLayer, sortingOrder));
            if (right) list.Add(Segment(go.transform, "R", new Vector2(half.x - Thickness * 0.5f, 0f), size.y, true, material, sortingLayer, sortingOrder));
            if (bottom) list.Add(Segment(go.transform, "B", new Vector2(0f, -half.y + Thickness * 0.5f), size.x, false, material, sortingLayer, sortingOrder));
            if (top) list.Add(Segment(go.transform, "T", new Vector2(0f, half.y - Thickness * 0.5f), size.x, false, material, sortingLayer, sortingOrder));
            outline._segments = list.ToArray();
            outline.SetVisible(false, 0f, Color.white);
            return outline;
        }

        private static float Safe(float v) => float.IsInfinity(v) || float.IsNaN(v) ? 1f : v;

        private static SpriteRenderer Segment(Transform parent, string name, Vector2 center, float length, bool vertical,
            Material material, int sortingLayer, int sortingOrder) {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(center.x, center.y, 0f);
            go.transform.localRotation = vertical ? Quaternion.Euler(0f, 0f, 90f) : Quaternion.identity;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Dash();
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.tileMode = SpriteTileMode.Continuous;
            sr.size = new Vector2(length, Thickness);
            if (material != null)
                sr.sharedMaterial = material;
            sr.sortingLayerID = sortingLayer;
            sr.sortingOrder = sortingOrder;
            return sr;
        }

        private static Sprite Dash() {
            if (_dash != null)
                return _dash;

            var texture = new Texture2D(8, 1, TextureFormat.RGBA32, false) {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Repeat,
                hideFlags = HideFlags.HideAndDontSave
            };
            for (var x = 0; x < 8; x++)
                texture.SetPixel(x, 0, x < 4 ? Color.white : new Color(1f, 1f, 1f, 0f));
            texture.Apply(false, true);
            _dash = Sprite.Create(texture, new Rect(0f, 0f, 8f, 1f), new Vector2(0.5f, 0.5f), PixelsPerUnit, 0, SpriteMeshType.FullRect);
            _dash.hideFlags = HideFlags.HideAndDontSave;
            return _dash;
        }

        public void SetVisible(bool visible, float alpha, Color tint) {
            var color = tint;
            color.a = visible ? Mathf.Clamp01(alpha) : 0f;
            foreach (var segment in _segments)
                if (segment != null) {
                    segment.enabled = visible;
                    segment.color = color;
                }
        }
    }
}
