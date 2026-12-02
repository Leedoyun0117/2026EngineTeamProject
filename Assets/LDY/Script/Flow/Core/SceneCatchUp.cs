namespace LDY.Flow.Core {
    // 흐름 서비스가 첫 씬 로드 이벤트를 놓쳤을 때, 이미 열려 있는 씬을 한 번 뒤늦게 판정할지.
    // 선택 화면과 타이틀은 스테이지가 아니라서 세션을 열지 않는다.
    public static class SceneCatchUp {
        public static bool ShouldRun(bool handledByLoadEvent, bool sessionActive, bool loaderBusy,
            bool stageLoadPending, string scenePath, string selectPath, string titlePath) {
            if (handledByLoadEvent || sessionActive || loaderBusy || stageLoadPending) return false;
            return !SamePath(scenePath, selectPath) && !SamePath(scenePath, titlePath);
        }

        private static bool SamePath(string a, string b) =>
            !string.IsNullOrEmpty(a) && !string.IsNullOrEmpty(b) &&
            string.Equals(a, b, System.StringComparison.OrdinalIgnoreCase);
    }
}
