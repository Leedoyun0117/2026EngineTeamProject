namespace LDY.SignalWire.Core {
    // FlowSettings 값을 안전 범위로 보정해서 사용
    public readonly struct WireStyle {
        public readonly int PixelsPerUnit;
        public readonly int ThicknessPx;
        public readonly float TravelSeconds;
        public readonly float MergeGap;
        public readonly float DepthCells;
        public readonly WireRouteCosts Costs;

        public WireStyle(int pixelsPerUnit, int thicknessPx, float travelSeconds, float mergeGap, float depthCells, WireRouteCosts costs) {
            PixelsPerUnit = pixelsPerUnit < 1 ? PixelGrid.DefaultPixelsPerUnit : pixelsPerUnit;
            ThicknessPx = thicknessPx < 2 ? 2 : thicknessPx - (thicknessPx % 2); // 가운데 선 + 밝은 테두리 한 줄을 위해 짝수 두께
            TravelSeconds = travelSeconds < 0f ? 0f : travelSeconds;
            MergeGap = mergeGap < 0f ? 0f : mergeGap;
            DepthCells = depthCells;
            Costs = costs;
        }

        public WireLattice Lattice => new WireLattice(PixelsPerUnit, DepthCells);

        public static WireStyle Default => new WireStyle(PixelGrid.DefaultPixelsPerUnit, 2, 0.4f, 1.5f, 0.45f, WireRouteCosts.Default);
    }
}
