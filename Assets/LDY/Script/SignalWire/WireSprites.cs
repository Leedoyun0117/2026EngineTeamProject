using UnityEngine;

namespace LDY.SignalWire {
    // 1픽셀 흰 사각형 하나(크기·색은 SpriteRenderer로). 소유자가 Dispose로 해제
    internal sealed class WireSprites {
        private Texture2D _pixelTexture;

        public Sprite Pixel { get; private set; }

        public WireSprites(int pixelsPerUnit) {
            _pixelTexture = new Texture2D(1, 1, TextureFormat.RGBA32, false) {
                filterMode = FilterMode.Point,
                name = "SignalWirePixel",
                hideFlags = HideFlags.HideAndDontSave
            };
            _pixelTexture.SetPixel(0, 0, Color.white);
            _pixelTexture.Apply(false, false);
            Pixel = Sprite.Create(_pixelTexture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), pixelsPerUnit, 0, SpriteMeshType.FullRect);
        }

        public void Dispose() {
            if (Pixel != null) Object.Destroy(Pixel);
            if (_pixelTexture != null) Object.Destroy(_pixelTexture);
            Pixel = null;
            _pixelTexture = null;
        }
    }
}
