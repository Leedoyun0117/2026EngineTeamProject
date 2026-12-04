namespace LDY.StageImport.Core {
    // custom 대응표(이름 기준, 모든 스테이지 공통)와 따로, 특정 스테이지의 특정 custom 이름만 다른 오브젝트로 바꾸는 표.
    // 같은 이름을 쓰는 다른 맵(예: 스위치를 HES Switch로 쓰는 맵)은 그대로 둔다.
    public static class StageObjectOverrides {
        // 수평으로 고정된 동안만 켜지는 1-5 스위치(LDY HorizontalLockSwitch).
        public const string LockSwitchKey = "lock_switch";

        // 월드 1 상자로만 눌리는 1-5 버튼(LDY BoxOnlyButton).
        public const string BoxButtonKey = "box_button";

        // custom 이름의 정규화된 이름(CustomNames.Normalize).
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
