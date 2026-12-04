namespace LDY.SignalWire.Core {
    // 색(0..1). UnityEngine의 색 타입과 겹치지 않게 따로 둔다.
    public readonly struct WireTint {
        public readonly float R, G, B, A;

        public WireTint(float r, float g, float b, float a) {
            R = r;
            G = g;
            B = b;
            A = a;
        }
    }

    // 흐린 색과 켜짐 색 한 쌍.
    public readonly struct WireColorPair {
        public readonly WireTint Dim;
        public readonly WireTint Lit;
        public readonly WireTint Pulse;

        public WireColorPair(WireTint dim, WireTint lit, WireTint pulse) {
            Dim = dim;
            Lit = lit;
            Pulse = pulse;
        }
    }

    // 스테이지 안에서 연결마다 돌려 쓰는 팔레트(4쌍).
    public static class WirePalette {
        public static readonly WireColorPair[] Pairs = {
            new WireColorPair(new WireTint(0.65f, 0.88f, 1.00f, 0.85f), new WireTint(0.35f, 0.85f, 1.00f, 1f), new WireTint(0.85f, 0.97f, 1.00f, 1f)),
            new WireColorPair(new WireTint(1.00f, 0.65f, 0.30f, 0.85f), new WireTint(1.00f, 0.80f, 0.25f, 1f), new WireTint(1.00f, 0.96f, 0.80f, 1f)),
            new WireColorPair(new WireTint(0.55f, 0.95f, 0.60f, 0.85f), new WireTint(0.45f, 1.00f, 0.55f, 1f), new WireTint(0.88f, 1.00f, 0.90f, 1f)),
            new WireColorPair(new WireTint(1.00f, 0.60f, 0.85f, 0.85f), new WireTint(1.00f, 0.50f, 0.85f, 1f), new WireTint(1.00f, 0.90f, 0.97f, 1f)),
        };

        public static WireColorPair Pick(int index) {
            var n = Pairs.Length;
            return Pairs[((index % n) + n) % n];
        }
    }
}
