using UnityEngine;

namespace LDY.Script {
    // 보조 화면은 한 번에 하나. 닫는 프레임엔 메뉴 입력을 막아 닫기·실행 겹침 방지
    public class SubScreenController : MonoBehaviour, IMenuBlocker {
        [SerializeField] private SubScreenPanel[] panels;

        private IButtonInput _cancel;
        private int _closedFrame = -1;
        private ISubScreen _current;

        public bool Blocking => _current != null || _closedFrame == Time.frameCount;

        public void Initialize(IButtonInput cancel) {
            _cancel = cancel;
            foreach (var panel in panels)
                panel.gameObject.SetActive(false);
        }

        public void Tick() {
            if (_current == null || !_cancel.Pressed)
                return;

            if (_current is ISubScreenCancelHandler handler && handler.HandleCancel())
                return;

            CloseCurrent();
        }

        public bool Open(ISubScreen screen) {
            if (_current != null)
                return false;

            // 못 여는 화면이면 _current를 안 잡음 → 빈 창이 열린 채 ESC로만 닫히는 상태 방지
            if (screen is SubScreenPanel panel && !panel.CanOpen)
                return false;

            _current = screen;
            screen.Open();
            return true;
        }

        public void CloseCurrent() {
            if (_current == null)
                return;

            var closing = _current;
            _current = null;
            _closedFrame = Time.frameCount;
            closing.Close();
        }
    }
}