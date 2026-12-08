namespace LDY.StageImport.Core {
    // 씬 인스턴스 교체(원본 → Variant, 분홍 임시 블록 → Variant) 전후 개수 검증. 순수 함수
    // 통과: Variant 로드됨 + 교체 후 원본 0개 + Variant = 교체 전 Variant + 교체 전 원본
    public static class InstanceRebindCheck {
        public static GroundSwapResult Verify(bool variantLoaded, int originalBefore, int variantBefore, int originalAfter, int variantAfter) {
            if (!variantLoaded) return new GroundSwapResult(false, "Variant 프리팹을 불러오지 못함 (null/파괴됨)");
            int expected = variantBefore + originalBefore;
            if (originalAfter != 0)
                return new GroundSwapResult(false, $"교체 후 원본 인스턴스가 남음: 기대 0, 실제 {originalAfter}");
            if (variantAfter != expected)
                return new GroundSwapResult(false, $"교체 후 Variant 인스턴스 수 불일치: 기대 {expected} (기존 {variantBefore} + 교체 {originalBefore}), 실제 {variantAfter}");
            return new GroundSwapResult(true, null);
        }
    }
}
