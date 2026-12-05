#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine;
using UnityEngine.InputSystem;

namespace LDY.Script {
    // 에디터·개발 빌드 전용. 화면 글자는 기본 꺼짐, F2로 켜고 끈다.
    public class TitleClickProbe : MonoBehaviour {
        [SerializeField] private AltModeController alt;

        private MenuIcon[] _icons;
        private string _lastExecuted = "-";
        private bool _visible;

        private void Update() {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.f2Key.wasPressedThisFrame)
                _visible = !_visible;
        }

        private void Start() {
            _icons = FindObjectsByType<MenuIcon>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var icon in _icons)
                icon.Executed += HandleExecuted;
        }

        private void OnDestroy() {
            if (_icons == null)
                return;

            foreach (var icon in _icons)
                if (icon != null)
                    icon.Executed -= HandleExecuted;
        }

        private void OnGUI() {
            if (!_visible || alt == null)
                return;

            GUI.Label(new Rect(10, 10, 520, 80),
                "A/D 이동, Space 점프, E 실행, Alt 홀드+클릭 실행, ESC 닫기\n" +
                $"phase: {alt.Phase}  timeScale: {Time.timeScale}\n" +
                $"cursor: {alt.CursorWorldPosition}\n" +
                $"마지막 실행: {_lastExecuted}");
        }

        private void HandleExecuted(MenuIcon icon) {
            _lastExecuted = $"{icon.name} (phase {alt.Phase}, timeScale {Time.timeScale})";
            Debug.Log($"[TitleProbe] 실행: {_lastExecuted}");
        }
    }
}
#endif