namespace LDY.Script {
    // 루트를 Y 180으로 뒤집으면 자식 Z 회전·로컬 좌표가 월드에서 거울상이 됨. 그 보정 전담
    public static class GripFacing {
        public static bool IsRootMirrored(float rightAxisWorldX) {
            return rightAxisWorldX < 0f;
        }

        // 스프라이트 flipX와 루트 거울상은 서로 상쇄
        public static bool IsWorldFlipped(bool spriteFlipX, bool rootMirrored) {
            return spriteFlipX != rootMirrored;
        }

        // 거울상 부모 아래에선 부호 반전 필요
        public static float LocalAngle(float worldRadians, bool rootMirrored) {
            return rootMirrored ? -worldRadians : worldRadians;
        }
    }
}
