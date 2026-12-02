using UnityEngine;

namespace LDY.Hud {
    // 칸 단위로 찍는 작은 텍스처 하나와 그 스프라이트. 칸 하나가 월드에서 정확히 1/ppu라 선형 보간·곡선 없이 픽셀 격자에 놓인다.
    internal sealed class PixelRingPainter {
        private static readonly Color32 On = new Color32(255, 255, 255, 255);
        private static readonly Color32 Off = new Color32(255, 255, 255, 0);

        private Texture2D _texture;
        private Color32[] _pixels;
        private Sprite _sprite;
        private int _width;
        private int _height;
        private float _ppu;

        public Sprite Sprite => _sprite;
        public int Width => _width;
        public int Height => _height;

        // 크기나 ppu가 달라지면 새로 만들고 true. 새로 만든 텍스처는 전부 투명.
        public bool Ensure(int width, int height, float ppu) {
            if (_texture != null && _width == width && _height == height && Mathf.Approximately(_ppu, ppu))
                return false;

            Dispose();
            _width = width;
            _height = height;
            _ppu = ppu;
            _pixels = new Color32[width * height];
            ClearAll();
            _texture = new Texture2D(width, height, TextureFormat.RGBA32, false) {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave
            };
            _sprite = Sprite.Create(_texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), ppu, 0u,
                SpriteMeshType.FullRect);
            _sprite.hideFlags = HideFlags.DontSave;
            Apply();
            return true;
        }

        public void ClearAll() {
            if (_pixels == null)
                return;

            for (var i = 0; i < _pixels.Length; i++)
                _pixels[i] = Off;
        }

        public void Set(int x, int y, bool on) {
            if (x < 0 || y < 0 || x >= _width || y >= _height)
                return;

            _pixels[y * _width + x] = on ? On : Off;
        }

        public void Apply() {
            if (_texture == null)
                return;

            _texture.SetPixels32(_pixels);
            _texture.Apply(false);
        }

        public void Dispose() {
            if (_sprite != null)
                Object.Destroy(_sprite);
            if (_texture != null)
                Object.Destroy(_texture);
            _sprite = null;
            _texture = null;
            _pixels = null;
            _width = 0;
            _height = 0;
        }
    }
}
