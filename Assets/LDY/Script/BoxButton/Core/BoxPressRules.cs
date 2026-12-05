namespace LDY.BoxButton.Core {
    // 상자 전용 버튼이 "누른 것"으로 치는 대상의 판정(순수 규칙).
    // 상자 = 상자 컴포넌트(PushableBlock 등)를 가진 물체. 플레이어와 플레이어 복제체(같은 프리팹이라 플레이어 컴포넌트·태그가 같다)는 상자가 아니다.
    public static class BoxPressRules {
        public const string PlayerTag = "Player";

        // hasBoxComponent: 부딪힌 물체(또는 부모)에 상자 컴포넌트가 있는가. hasPlayerComponent: 플레이어 이동 컴포넌트가 있는가(본체·복제체 공통).
        // 플레이어·복제체가 올라온 것(상자가 아닌 사람)인가. 이 경우 버튼은 눌리지 않고 거절 반응만 한다.
        public static bool IsRejected(bool hasBoxComponent, bool hasPlayerComponent, string tag) =>
            !IsPresser(hasBoxComponent, hasPlayerComponent, tag) && (hasPlayerComponent || tag == PlayerTag);

        public static bool IsPresser(bool hasBoxComponent, bool hasPlayerComponent, string tag) {
            if (!hasBoxComponent) return false;
            if (hasPlayerComponent) return false;
            return tag != PlayerTag;
        }
    }
}
