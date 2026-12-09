using System.Collections.Generic;

namespace LDY.Pause.Core {
    public enum PauseWindow {
        Menu,
        Settings,
        KeyGuide
    }

    public enum PauseBack {
        None, // 닫혀 있어 할 일 없음
        Popped, // 한 단계 뒤로
        Closed // 메뉴까지 닫음
    }

    // 맨 아래는 항상 일시정지 메뉴. 정지(TimeFreeze)·입력 잠금은 IsOpen 동안만
    public sealed class PauseWindowStack {
        private readonly List<PauseWindow> _windows = new List<PauseWindow>();

        public bool IsOpen => _windows.Count > 0;
        public int Depth => _windows.Count;
        public PauseWindow Current => IsOpen ? _windows[_windows.Count - 1] : PauseWindow.Menu;

        // 닫혀 있을 때만 열기
        public bool Open() {
            if (IsOpen) return false;
            _windows.Add(PauseWindow.Menu);
            return true;
        }

        // 메뉴에서만 하위 창 진입, 같은 창 중복 쌓기 방지
        public bool Push(PauseWindow window) {
            if (!IsOpen || window == PauseWindow.Menu || _windows.Contains(window)) return false;
            _windows.Add(window);
            return true;
        }

        // ESC·"뒤로 가기": 하위 창이면 한 단계, 메뉴면 전부 닫기
        public PauseBack Back() {
            if (!IsOpen) return PauseBack.None;
            if (_windows.Count == 1) {
                _windows.Clear();
                return PauseBack.Closed;
            }

            _windows.RemoveAt(_windows.Count - 1);
            return PauseBack.Popped;
        }

        // 계속하기·다시 시작·스테이지 선택·씬 전환 공통. 어느 창에서든 스택을 비워 정지가 남지 않게
        public void CloseAll() => _windows.Clear();

        // 닫기는 전환 중에만 막고, 열기는 스테이지 안 + 전환 중 아닐 때만
        public static bool CanToggle(bool isOpen, bool inStage, bool loaderBusy) =>
            !loaderBusy && (isOpen || inStage);
    }
}
