using UnityEngine.InputSystem;

namespace LDY.KeyGuide {
    // 한 프레임의 키 입력. Keyboard.current를 직접 읽어 timeScale과 상관없이 동작한다(일시정지 메뉴와 같은 방식).
    public readonly struct KeyGuideInput {
        public readonly bool Previous;
        public readonly bool Next;
        public readonly bool Confirm;
        public readonly bool Cancel;

        private KeyGuideInput(bool previous, bool next, bool confirm, bool cancel) {
            Previous = previous;
            Next = next;
            Confirm = confirm;
            Cancel = cancel;
        }

        public static KeyGuideInput Read() {
            var keyboard = Keyboard.current;
            if (keyboard == null) return default;
            return new KeyGuideInput(
                keyboard.leftArrowKey.wasPressedThisFrame,
                keyboard.rightArrowKey.wasPressedThisFrame,
                keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame ||
                keyboard.spaceKey.wasPressedThisFrame,
                keyboard.escapeKey.wasPressedThisFrame);
        }
    }
}
