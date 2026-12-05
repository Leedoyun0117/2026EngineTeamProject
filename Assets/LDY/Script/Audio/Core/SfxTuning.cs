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

        // 소리 내는 물체가 화면 안에 있을 때만 재생해야 하는 키인가.
        public static bool NeedsOnScreenSource(SfxKey key) => key == SfxKey.CannonFire;

        // 뷰포트 좌표(0~1)가 화면 안(여유 margin 포함)인가. z<=0이면 카메라 뒤.
        public static bool IsOnScreen(float viewX, float viewY, float viewZ, float margin) =>
            viewZ > 0f && viewX >= -margin && viewX <= 1f + margin && viewY >= -margin && viewY <= 1f + margin;
    }
}
