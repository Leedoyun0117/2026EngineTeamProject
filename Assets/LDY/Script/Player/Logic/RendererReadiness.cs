namespace LDY.Script {
    public enum RendererReadiness {
        Ready,
        MissingAnimSet,
        Broken
    }

    public static class RendererReadinessRules {
        // 세트만 없으면 애니 없이 기본 스프라이트 유지. 소스·렌더 대상 없으면 동작 불가
        public static RendererReadiness Evaluate(bool hasSource, bool hasTarget, bool hasAnimSet) {
            if (!hasSource || !hasTarget)
                return RendererReadiness.Broken;

            return hasAnimSet ? RendererReadiness.Ready : RendererReadiness.MissingAnimSet;
        }
    }
}
