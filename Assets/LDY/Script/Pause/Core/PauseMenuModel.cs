using System;

namespace LDY.Pause.Core {
    public enum PauseItem {
        Resume,
        Settings,
        KeyGuide,
        Restart,
        StageSelect
    }

    // 항목을 실행한 결과로 바깥(창 스택, 씬 흐름)이 해야 할 일.
    public enum PauseAction {
        None,
        Resume,
        OpenSettings,
        OpenKeyGuide,
        Restart,
        StageSelect
    }

    // 일시정지 메뉴 한 화면의 선택 항목. 열림/닫힘은 PauseWindowStack이 맡는다. 엔진을 모른다.
    public sealed class PauseMenuModel {
        private readonly WrapCursor _cursor = new WrapCursor(Enum.GetValues(typeof(PauseItem)).Length);

        public PauseItem Selected => (PauseItem)_cursor.Index;

        // 메뉴를 새로 열 때 맨 위(계속하기)로 되돌린다.
        public void Reset() => _cursor.Set(0);

        public void Move(int direction) => _cursor.Move(direction);

        public void Select(PauseItem item) => _cursor.Set((int)item);

        public PauseAction Activate() => ActionOf(Selected);

        public static PauseAction ActionOf(PauseItem item) {
            switch (item) {
                case PauseItem.Resume: return PauseAction.Resume;
                case PauseItem.Settings: return PauseAction.OpenSettings;
                case PauseItem.KeyGuide: return PauseAction.OpenKeyGuide;
                case PauseItem.Restart: return PauseAction.Restart;
                case PauseItem.StageSelect: return PauseAction.StageSelect;
                default: return PauseAction.None;
            }
        }
    }

    // 640x360 기준 화면을 정수 배율로만 늘린다.
    public static class PauseScale {
        public const float BaseWidth = 640f;
        public const float BaseHeight = 360f;

        public static int Factor(int screenWidth, int screenHeight) {
            var fit = Math.Min(screenWidth / BaseWidth, screenHeight / BaseHeight);
            return Math.Max(1, (int)Math.Floor(fit));
        }
    }
}
