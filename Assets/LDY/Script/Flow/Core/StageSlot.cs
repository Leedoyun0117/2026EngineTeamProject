namespace LDY.Flow.Core {
    public enum StageStatus {
        Open,
        Cleared,
        Locked,
        NotReady,
        Hidden
    }

    // 진행 순서대로 나열. number 0 = 튜토리얼. 숨긴 칸은 화면·해금 사슬 모두에서 제외
    public readonly struct StageSlot {
        public StageSlot(string id, int world, int number, bool isReady, bool isHidden = false) {
            Id = id;
            World = world;
            Number = number;
            IsReady = isReady;
            IsHidden = isHidden;
        }

        public string Id { get; }
        public int World { get; }
        public int Number { get; }
        public bool IsReady { get; }
        public bool IsHidden { get; }
    }
}
