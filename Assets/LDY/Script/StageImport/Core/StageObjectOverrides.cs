namespace LDY.StageImport.Core {
    // custom 대응표(이름 기준, 전 스테이지 공통)와 별개로 특정 스테이지의 특정 이름만 다른 오브젝트로 교체
    // 같은 이름을 쓰는 다른 맵(예: 스위치를 HES Switch로 쓰는 맵)은 그대로
    public static class StageObjectOverrides {
        // 1-5 수평 고정 중에만 켜지는 스위치(LDY HorizontalLockSwitch)
        public const string LockSwitchKey = "lock_switch";

        // 1-5 월드 1 상자로만 눌리는 버튼(LDY BoxOnlyButton)
        public const string BoxButtonKey = "box_button";

        // CustomNames.Normalize 결과
        private const string SwitchName = "스위치";
        private const string ButtonName = "버튼";

        public static bool TryGet(string stageId, string customName, out string key) {
            key = null;
            if (stageId != "1-5") return false;
            var name = CustomNames.Normalize(customName);
            if (name == CustomNames.Normalize(SwitchName)) key = LockSwitchKey;
            else if (name == CustomNames.Normalize(ButtonName)) key = BoxButtonKey;
            return key != null;
        }
    }
}
