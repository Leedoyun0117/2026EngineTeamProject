namespace LDY.Audio.Core {
    // 뱅크 재빌드 없이 바로 먹히는 키별 보정. 거슬리는 소리만 여기서 줄임
    // 대포: 1-4에서 계속 울려서 거슬림 → 화면 안에 있을 때만, 최소 0.5초 간격, 볼륨 40%
    public static class SfxTuning {
        public const float CannonVolumeScale = 0.4f;
        public const float CannonMinInterval = 0.5f;
        public const float ScreenMargin = 0.05f;

        public static float VolumeScale(SfxKey key) => key == SfxKey.CannonFire ? CannonVolumeScale : 1f;

        // 뱅크 minInterval과 비교해 큰 쪽 사용
        public static float MinInterval(SfxKey key, float bankInterval) =>
            key == SfxKey.CannonFire && bankInterval < CannonMinInterval ? CannonMinInterval : bankInterval;

        // SFX2 버튼 클립은 2.84초인데 실제 소리는 0.34초까지고 나머지는 무음이라,
        // 파일 길이로 세면 몇 번 밟기만 해도 동시 수 3이 차서 다음 버튼 소리가 막힘 → 들리는 구간만 카운트
        public const float ButtonPressVoiceSeconds = 0.4f;

        public static float VoiceSeconds(SfxKey key, float clipLength) =>
            key == SfxKey.ButtonPress && clipLength > ButtonPressVoiceSeconds ? ButtonPressVoiceSeconds : clipLength;

        // 소리 나는 물체가 화면 안일 때만 재생하는 키
        public static bool NeedsOnScreenSource(SfxKey key) => key == SfxKey.CannonFire;

        // 뷰포트 좌표(0~1) 화면 안 판정(margin 포함). z<=0이면 카메라 뒤
        public static bool IsOnScreen(float viewX, float viewY, float viewZ, float margin) =>
            viewZ > 0f && viewX >= -margin && viewX <= 1f + margin && viewY >= -margin && viewY <= 1f + margin;
    }
}
