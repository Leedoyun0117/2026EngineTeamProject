namespace LDY.Script {
    // 시작 화면·Alt 공용 상수
    public static class TitleTuning {
        // 포커스 복귀 직후 프레임 시간 튐 방지용 상한(초)
        public const float MaxDeltaTime = 0.05f;

        // 발판 윗면에 "서 있다"고 보는 허용 오차
        public const float StandTolerance = 0.1f;

        // 정지한 것으로 보는 세로 속도
        public const float RestSpeed = 0.1f;

        // 겹침 없이 시작하려고 살짝 띄움(이후 중력이 내려앉힘)
        public const float StandGap = 0.02f;

        // 0 나눗셈 방지용 하한
        public const float MinScale = 0.0001f;
    }
}