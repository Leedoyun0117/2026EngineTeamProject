namespace LDY.Piston {
    // Down: 천장에 매달려 아래로 찍는다. Up: 바닥에 붙어 위로 찍는다.
    public enum PistonDirection {
        Down,
        Up
    }

    // 방향은 회전이 아니라 축으로 처리한다. 진행축 u = Down이면 y, Up이면 -y.
    // u 공간에서는 Up도 '위에서 아래로 찍는' Down 계산과 똑같다: 고정변(base)이 u 위쪽, 찍는 면(face)이 u 아래쪽.
    //   Down: 고정변 = 머리 윗변, 찍는 면 = 아랫변, 멈추는 면 = 바닥·상자의 윗면
    //   Up  : 고정변 = 머리 아랫변, 찍는 면 = 윗변, 멈추는 면 = 천장·상자의 아랫면
    public static class PistonAxis {
        // 찍는 쪽의 y 부호. Down -1, Up +1.
        public static float Sign(PistonDirection direction) => direction == PistonDirection.Up ? 1f : -1f;

        public static float ToAxis(float y, PistonDirection direction) => direction == PistonDirection.Up ? -y : y;

        public static float FromAxis(float u, PistonDirection direction) => ToAxis(u, direction);

        public static Span ToAxis(Span span, PistonDirection direction) =>
            direction == PistonDirection.Up ? new Span(span.MinX, span.MaxX, -span.MaxY, -span.MinY) : span;
    }
}
