namespace LDY.Audio.Core {
    // 키별 재생 구간(시작 위치·최대 길이·끝 페이드)의 순수 계산. 시간은 모두 초.
    // startOffset 0, maxDuration 0이면 "구간 없음" → 기존처럼 클립 전체를 PlayOneShot으로 재생한다.
    public static class SfxTrim {
        // 끝까지 이 정도는 남겨 둔다(시작 위치가 클립 끝을 넘지 않게).
        public const float EndGuard = 0.01f;

        public static bool IsTrimmed(float startOffset, float maxDuration) => startOffset > 0f || maxDuration > 0f;

        public static float ClampOffset(float startOffset, float clipLength) {
            if (startOffset <= 0f)
                return 0f;

            var limit = clipLength - EndGuard;
            if (limit <= 0f)
                return 0f;
            return startOffset < limit ? startOffset : limit;
        }

        // 한 번 재생이 실제로 들리는 길이(동시 수 계산용). maxDuration이 있으면 maxDuration + 페이드, 없으면 시작 위치부터 끝까지.
        public static float VoiceSeconds(float clipLength, float startOffset, float maxDuration, float fadeOut) {
            var remaining = clipLength - ClampOffset(startOffset, clipLength);
            if (remaining < 0f)
                remaining = 0f;
            if (maxDuration <= 0f)
                return remaining;

            var limited = maxDuration + (fadeOut > 0f ? fadeOut : 0f);
            return limited < remaining ? limited : remaining;
        }

        // 재생 시작 뒤 elapsed초일 때의 볼륨 배율(0~1). maxDuration까지 1, 그 뒤 fadeOut 동안 1→0. done이면 정지할 때.
        public static float Gain(float elapsed, float maxDuration, float fadeOut, out bool done) {
            done = false;
            if (maxDuration <= 0f || elapsed < maxDuration)
                return 1f;

            if (fadeOut <= 0f) {
                done = true;
                return 0f;
            }

            var t = (elapsed - maxDuration) / fadeOut;
            if (t >= 1f) {
                done = true;
                return 0f;
            }

            return 1f - t;
        }
    }
}
