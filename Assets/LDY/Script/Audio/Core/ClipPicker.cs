namespace LDY.Audio.Core {
    // 클립이 둘 이상이면 직전 클립은 피함
    public static class ClipPicker {
        // roll은 [0,1) 난수, last는 직전 인덱스(없으면 -1). count 0이면 -1
        public static int Pick(int count, int last, float roll) {
            if (count <= 0)
                return -1;
            if (count == 1)
                return 0;

            var candidates = last >= 0 && last < count ? count - 1 : count;
            var index = (int)(Clamp01(roll) * candidates);
            if (index >= candidates)
                index = candidates - 1;
            if (last >= 0 && last < count && index >= last)
                index++;
            return index;
        }

        private static float Clamp01(float value) => value < 0f ? 0f : value > 0.999999f ? 0.999999f : value;
    }
}
