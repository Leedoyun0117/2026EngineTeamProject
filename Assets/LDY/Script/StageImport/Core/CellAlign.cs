namespace LDY.StageImport.Core {
    // 임포터(PrefabAligner.Center)·Snap 메뉴 공용. 칸 (n,m) 중심 = (n+0.5, m+0.5)
    public static class CellAlign {
        public const float Tolerance = 0.001f;

        // boundsOffset = 그림 범위 중심 - transform 위치(피벗이 만드는 차이)
        public static float PivotFor(float cellCenter, float boundsOffset) => cellCenter - boundsOffset;

        public static float CellCenterOf(float v) => (float)System.Math.Floor(v) + 0.5f;

        public static bool IsCentered(float v) => System.Math.Abs(v - CellCenterOf(v)) <= Tolerance;
    }

    public enum SnapKind { AlreadyCentered, Move, Unexpected }

    public readonly struct SnapPlan {
        public SnapPlan(SnapKind kind, float targetX, float targetY, float dx, float dy) {
            Kind = kind;
            TargetX = targetX;
            TargetY = targetY;
            Dx = dx;
            Dy = dy;
        }

        public SnapKind Kind { get; }
        public float TargetX { get; }
        public float TargetY { get; }
        public float Dx { get; }
        public float Dy { get; }
    }

    // 예전 Main/BoxStage2 그림(PPU 100, 35×40px, 피벗 Bottom)은 그림 중심이 transform보다 (+0.005, +0.2) 위라
    // 임포터가 transform을 (n+0.495, m+0.3)에 놓았음. 지금 그림은 피벗 Center라 transform이 칸 중심이어야 함
    // 예상 이동량(+0.005, +0.2)과 다르면 안 옮기고 Unexpected로 보고
    public static class World2BoxSnap {
        public const int World = 2;
        public const float ExpectedDx = 0.005f;
        public const float ExpectedDy = 0.2f;

        public static SnapPlan Plan(float x, float y) {
            float tx = CellAlign.CellCenterOf(x), ty = CellAlign.CellCenterOf(y);
            float dx = tx - x, dy = ty - y;
            if (CellAlign.IsCentered(x) && CellAlign.IsCentered(y)) return new SnapPlan(SnapKind.AlreadyCentered, tx, ty, dx, dy);
            bool expected = System.Math.Abs(dx - ExpectedDx) <= CellAlign.Tolerance && System.Math.Abs(dy - ExpectedDy) <= CellAlign.Tolerance;
            return new SnapPlan(expected ? SnapKind.Move : SnapKind.Unexpected, tx, ty, dx, dy);
        }
    }
}
