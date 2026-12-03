using System.Collections.Generic;

namespace LDY.Pause.Core {
    public enum PauseWindow {
        Menu,
        Settings,
        KeyGuide
    }

    public enum PauseBack {
        None, // 닫혀 있어서 할 일 없음
        Popped, // 한 단계 뒤로
        Closed // 메뉴까지 닫음
    }

    // 열린 창의 순서. 맨 아래는 항상 일시정지 메뉴. 정지(TimeFreeze)와 입력 잠금은 IsOpen이 켜져 있는 동안만 건다.
    public sealed class PauseWindowStack {
        private readonly List<PauseWindow> _windows = new List<PauseWindow>();

        public bool IsOpen => _windows.Count > 0;
        public int Depth => _windows.Count;
        public PauseWindow Current => IsOpen ? _windows[_windows.Count - 1] : PauseWindow.Menu;

        // 닫혀 있을 때만 메뉴를 연다. 바뀌었으면 true
        public bool Open() {
            if (IsOpen) return false;
            _windows.Add(PauseWindow.Menu);
            return true;
        }

        // 메뉴에서만 하위 창으로 들어간다. 이미 열린 창을 또 쌓지 않는다.
        public bool Push(PauseWindow window) {
            if (!IsOpen || window == PauseWindow.Menu || _windows.Contains(window)) return false;
            _windows.Add(window);
            return true;
        }

        // ESC와 "뒤로 가기": 하위 창이면 한 단계, 메뉴면 전부 닫는다.
        public PauseBack Back() {
            if (!IsOpen) return PauseBack.None;
            if (_windows.Count == 1) {
                _windows.Clear();
                return PauseBack.Closed;
            }

            _windows.RemoveAt(_windows.Count - 1);
            return PauseBack.Popped;
        }

        // 계속하기, 다시 시작, 스테이지 선택, 씬 전환. 어느 창에서든 스택이 비어 정지가 남지 않는다.
        public void CloseAll() => _windows.Clear();

        // ESC/버튼으로 열고 닫을 수 있는 때: 닫을 때는 전환 중에만 막고, 열 때는 스테이지 안이고 전환 중이 아닐 때만.
        public static bool CanToggle(bool isOpen, bool inStage, bool loaderBusy) =>
            !loaderBusy && (isOpen || inStage);
    }
}
