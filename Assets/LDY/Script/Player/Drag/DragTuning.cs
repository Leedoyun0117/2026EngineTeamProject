namespace LDY.Script {
    // 드래그(DragSkill_HTY + HeldBoxDrive) 조정값.
    public static class DragTuning {
        public const float GrabGap = 0.04f;

        // 턱 넘는 짧은 뜸은 봐주기용 유예
        public const float AirGrace = 0.1f;

        // 턱 허용 높이 + 이 값보다 상자가 더 내려가면 떨어진 걸로 보고 놓음
        public const float FallMargin = 0.1f;

        // 벽에 막힌 상자 쪽으로 플레이어가 파고들기 방지 기준
        public const float HoldBack = 0.02f;

        // 간격이 이만큼 벌어지거나 좁혀지면 걸린 걸로 보고 놓음
        public const float SlipRelease = 0.25f;

        public const float MaxCorrectionSpeed = 4f;
    }
}
