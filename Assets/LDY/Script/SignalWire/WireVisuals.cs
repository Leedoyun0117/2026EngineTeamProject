using LDY.Flow;
using UnityEngine;

namespace LDY.SignalWire {
    // FlowSettings에서 읽은 색·정렬 설정. 설정이 없으면 코드 기본값.
    internal readonly struct WireVisuals {
        public readonly Color[] Lits;
        public readonly Color[] Terrain;
        public readonly Color Cable;
        public readonly Color Outline;
        public readonly Color LedOff;
        public readonly Color LedOn;
        public readonly int SortingOffset;

        private WireVisuals(Color[] lits, Color[] terrain, Color cable, Color outline, Color ledOff, Color ledOn, int sortingOffset) {
            Lits = lits;
            Terrain = terrain;
            Cable = cable;
            Outline = outline;
            LedOff = ledOff;
            LedOn = ledOn;
            SortingOffset = sortingOffset;
        }

        public static WireVisuals Create(FlowSettings s) {
            var sets = s != null && s.wireColors != null && s.wireColors.Length > 0 ? s.wireColors : WireColorSet.Defaults();
            var lits = new Color[sets.Length];
            for (var i = 0; i < lits.Length; i++) lits[i] = sets[i].lit;
            var terrain = s != null && s.wireTerrainColors != null && s.wireTerrainColors.Length > 0
                ? s.wireTerrainColors
                : new[] { new Color(0.36f, 0.38f, 0.52f), new Color(0.45f, 0.38f, 0.28f), new Color(0.34f, 0.30f, 0.40f) };
            return new WireVisuals(lits, terrain,
                s != null ? s.wireCableColor : new Color(0.62f, 0.64f, 0.70f),
                s != null ? s.wireOutlineColor : new Color(0.04f, 0.05f, 0.10f, 0.95f),
                s != null ? s.wireLedOffColor : new Color(0.08f, 0.10f, 0.28f),
                s != null ? s.wireLedOnColor : new Color(0.30f, 1.00f, 0.45f),
                s != null ? s.wireSortingOffset : 1);
        }

        public Color LitFor(int index) => Lits[((index % Lits.Length) + Lits.Length) % Lits.Length];

        // 월드 번호(1부터)의 지형 색. 범위를 벗어나면 가장 가까운 것.
        public Color TerrainOf(int world) => Terrain[Mathf.Clamp(world - 1, 0, Terrain.Length - 1)];

        // 새긴 홈 색(지형보다 어둡게)과 아래·오른쪽 밝은 테두리 색.
        public static Color Groove(Color terrain) => new Color(terrain.r * 0.55f, terrain.g * 0.55f, terrain.b * 0.55f, 1f);
        public static Color Edge(Color terrain) => new Color(Mathf.Min(1f, terrain.r * 1.3f), Mathf.Min(1f, terrain.g * 1.3f), Mathf.Min(1f, terrain.b * 1.3f), 1f);
        public static Color Brighter(Color c, float t) => Color.Lerp(c, Color.white, t);
    }
}
