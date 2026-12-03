using UnityEngine;

namespace LDY.FloorDark {
    // 어둠 판이 쓰는 1x1 흰 스프라이트와 조명을 받지 않는 재질. 프리팹에 스프라이트 에셋을 따로 두지 않으려고 코드로 만든다.
    internal static class FloorDarkPlates {
        private const string UnlitShader = "Universal Render Pipeline/2D/Sprite-Unlit-Default";

        private static Sprite _white;
        private static Material _unlit;

        public static Sprite White {
            get {
                if (_white != null)
                    return _white;

                var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false) {
                    name = "FloorDarkPixel",
                    filterMode = FilterMode.Point,
                    hideFlags = HideFlags.HideAndDontSave
                };
                texture.SetPixel(0, 0, Color.white);
                texture.Apply(false, true);
                _white = Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
                _white.name = "FloorDarkPixel";
                _white.hideFlags = HideFlags.HideAndDontSave;
                return _white;
            }
        }

        // 지정한 재질이 있으면 그대로, 없으면 URP 2D 비조명 스프라이트 셰이더로 만든다(못 찾으면 null).
        public static Material Resolve(Material assigned) {
            if (assigned != null)
                return assigned;
            if (_unlit != null)
                return _unlit;

            var shader = Shader.Find(UnlitShader);
            if (shader == null)
                return null;

            _unlit = new Material(shader) { name = "FloorDarkUnlit", hideFlags = HideFlags.HideAndDontSave };
            return _unlit;
        }
    }
}
