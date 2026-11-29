namespace LDY.StageImport.Core {
    public readonly struct GroundSwapResult {
        public GroundSwapResult(bool ok, string error) { Ok = ok; Error = error; }
        public bool Ok { get; }
        public string Error { get; }
    }

    // 지형 룰타일 교체(from → to) 전후 칸 수 검증. 씬/에셋과 무관한 순수 함수.
    // 통과 조건: to를 불러왔고, 교체 후 from 칸 0, to 칸 = 교체 전 to 칸 + 교체 전 from 칸.
    public static class GroundSwapCheck {
        public static GroundSwapResult Verify(bool toLoaded, int fromBefore, int toBefore, int fromAfter, int toAfter) {
            if (!toLoaded) return new GroundSwapResult(false, "대상 룰타일(to)을 불러오지 못함 (null/파괴됨)");
            int expected = toBefore + fromBefore;
            if (fromAfter != 0)
                return new GroundSwapResult(false, $"교체 후 from 칸이 남음: 기대 0, 실제 {fromAfter}");
            if (toAfter != expected)
                return new GroundSwapResult(false, $"교체 후 to 칸 수 불일치: 기대 {expected} (기존 {toBefore} + 교체 {fromBefore}), 실제 {toAfter}");
            return new GroundSwapResult(true, null);
        }
    }
}
