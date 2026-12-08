namespace LDY.BoxButton.Core {
    // 상자 전용 버튼의 눌림 대상 판정
    // 상자 = PushableBlock 등 상자 컴포넌트 보유. 복제체는 같은 프리팹이라 플레이어 컴포넌트·태그가 같아서 플레이어로 취급
    public static class BoxPressRules {
        public const string PlayerTag = "Player";

        // hasBoxComponent: 물체(또는 부모)에 상자 컴포넌트 있음 / hasPlayerComponent: 플레이어 이동 컴포넌트 있음(본체·복제체 공통)
        // true면 눌림 없이 거절 반응만
        public static bool IsRejected(bool hasBoxComponent, bool hasPlayerComponent, string tag) =>
            !IsPresser(hasBoxComponent, hasPlayerComponent, tag) && (hasPlayerComponent || tag == PlayerTag);

        public static bool IsPresser(bool hasBoxComponent, bool hasPlayerComponent, string tag) {
            if (!hasBoxComponent) return false;
            if (hasPlayerComponent) return false;
            return tag != PlayerTag;
        }
    }
}
