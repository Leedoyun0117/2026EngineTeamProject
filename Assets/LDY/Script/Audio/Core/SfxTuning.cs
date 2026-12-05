namespace LDY.Audio.Core {
    // 뱅크 에셋을 다시 만들지 않아도 바로 먹는 키별 보정(순수). 거슬리는 소리만 여기서 줄인다.
    // 대포: 1-4에서 계속 울려 거슬린다. 화면 안에 대포가 있을 때만, 최소 0.5초 간격, 볼륨 40%.
    public static class SfxTuning {
        public const float CannonVolumeScale = 0.4f;
        public const float CannonMinInterval = 0.5f;
        public const float ScreenMargin = 0.05f;

        public static float VolumeScale(SfxKey key) => key == SfxKey.CannonFire ? CannonVolumeScale : 1f;

        // 뱅크의 minInterval과 비교해 더 큰 쪽을 쓴다.
        public static float MinInterval(SfxKey key, float bankInterval) =>
            key == SfxKey.CannonFire && bankInterval < CannonMinInterval ? CannonMinInterval : bankInterval;

        // 동시 수(maxVoices) 계산에 쓰는 한 번 재생의 길이. SFX2 버튼 클립은 2.84초인데 소리는 0.34초까지고 뒤는 무음이라,
        // 파일 길이로 세면 밟기·떼기 몇 번에 동시 수 3이 차서 다음 버튼 소리가 막힌다. 들리는 부분까지만 센다.
        public const float ButtonPressVoiceSeconds = 0.4f;

        public static float VoiceSeconds(SfxKey key, float clipLength) =>
            key == SfxKey.ButtonPress && clipLength > ButtonPressVoiceSeconds ? ButtonPressVoiceSeconds : clipLength;

        // 소리 내는 물체가 화면 안에 있을 때만 재생해야 하는 키인가.
        public static bool NeedsOnScreenSource(SfxKey key) => key == SfxKey.CannonFire;

        // 뷰포트 좌표(0~1)가 화면 안(여유 margin 포함)인가. z<=0이면 카메라 뒤.
        public static bool IsOnScreen(float viewX, float viewY, float viewZ, float margin) =>
            viewZ > 0f && viewX >= -margin && viewX <= 1f + margin && viewY >= -margin && viewY <= 1f + margin;
    }
}
