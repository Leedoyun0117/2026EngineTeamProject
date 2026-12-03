using LDY.Flow;
using LDY.Pause.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace LDY.Script {
    public enum QuickRestartSound {
        Start,
        Cancel,
        Fire
    }

    // 스테이지 안에서 Backspace를 길게 누르면 현재 스테이지를 다시 시작한다(SceneFlow.RequestRestart 그대로).
    // 스테이지 세션이 있고, 로더가 바쁘지 않고, 일시정지 메뉴가 닫혀 있을 때만 읽는다. 런타임에 한 번 만들어 씬을 넘어 남는다.
    public sealed class QuickRestart : MonoBehaviour {
        private const float BarWidth = 48f;
        private const float BarHeight = 4f;
        private const float BarMargin = 4f;

        private readonly HoldTracker _hold = new HoldTracker(0.3f);
        private Canvas _canvas;
        private CanvasScaler _scaler;
        private RectTransform _fill;
        private bool _announced;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create() {
            if (FindFirstObjectByType<QuickRestart>() != null) return;
            var go = new GameObject("[LDY QuickRestart]");
            DontDestroyOnLoad(go);
            go.AddComponent<QuickRestart>();
        }

        private void Update() {
            var flow = SceneFlow.Instance;
            var keyboard = Keyboard.current;
            if (flow == null || keyboard == null) {
                _hold.Reset();
                Show(false);
                return;
            }

            _hold.Seconds = flow.QuickRestartHoldSeconds;
            var menu = PauseMenu.Instance;
            var allowed = flow.InStage && !flow.IsBusy && (menu == null || !menu.IsOpen);
            var fired = _hold.Tick(keyboard.backspaceKey.isPressed, allowed, Time.unscaledDeltaTime);

            if (fired) {
                PlaySound(QuickRestartSound.Fire);
                _announced = false;
                Show(false);
                flow.RequestRestart();
                return;
            }

            var holding = _hold.Holding;
            if (holding && !_announced) PlaySound(QuickRestartSound.Start);
            if (!holding && _announced) PlaySound(QuickRestartSound.Cancel);
            _announced = holding;
            Show(holding);
            if (holding) SetProgress(_hold.Progress);
        }

        private void Show(bool visible) {
            if (_canvas == null) {
                if (!visible) return;
                Build();
            }

            if (_canvas.gameObject.activeSelf != visible) _canvas.gameObject.SetActive(visible);
        }

        private void SetProgress(float progress) {
            _scaler.scaleFactor = PauseScale.Factor(Screen.width, Screen.height);
            _fill.anchorMax = new Vector2(Mathf.Clamp01(progress), 1f);
        }

        // 왼쪽 아래 구석. 오른쪽 위는 일시정지 버튼, 위쪽 가운데는 토스트와 배너가 쓴다.
        private void Build() {
            _canvas = UiFactory.CreateCanvas("QuickRestartCanvas", 120, transform);
            _scaler = _canvas.GetComponent<CanvasScaler>();
            _scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            _scaler.scaleFactor = 1f;
            _canvas.GetComponent<GraphicRaycaster>().enabled = false;

            var back = NewImage("Back", _canvas.transform, new Color(0f, 0f, 0f, 0.6f));
            back.anchorMin = back.anchorMax = back.pivot = Vector2.zero;
            back.anchoredPosition = new Vector2(BarMargin, BarMargin);
            back.sizeDelta = new Vector2(BarWidth, BarHeight);

            _fill = NewImage("Fill", back, Color.white);
            _fill.anchorMin = Vector2.zero;
            _fill.anchorMax = new Vector2(0f, 1f);
            _fill.offsetMin = _fill.offsetMax = Vector2.zero;
            _canvas.gameObject.SetActive(false);
        }

        private static RectTransform NewImage(string name, Transform parent, Color color) {
            var rect = UiFactory.Rect(name, parent);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return rect;
        }

        // 효과음 훅. 사운드 시트가 생기면 여기서 재생한다.
        private static void PlaySound(QuickRestartSound sound) { }
    }
}
