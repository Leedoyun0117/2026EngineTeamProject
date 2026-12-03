using System.Collections.Generic;
using LDY.Flow.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace LDY.Flow {
    // 창에 그릴 한 월드의 노드 지도
    public sealed class ClearNodeView {
        public string Title;
        public string Caption;
        public string TimeText;
        public List<string> Labels = new List<string>();
        public List<bool> Cleared = new List<bool>();
        public int FromIndex;
        public int ToIndex;
    }

    // 스테이지를 깬 뒤 다음 스테이지로 넘어가는 짧은 "노드 이동" 창(Win95). 위에서 아래로 내려오는 움직임은 UiSlideIn이 맡는다.
    // 방금 깬 노드가 켜져 있고, 다음 노드까지 칸 단위로 점이 이동해 도착하면 다음 노드가 켜진다.
    // 시간은 unscaled라 timeScale이 0이어도 흐르고, 모든 좌표는 정수 캔버스 픽셀이다. Enter/Space로 건너뛴다.
    public sealed class ClearNodeWindow : MonoBehaviour {
        private const float Width = 300f;
        private const float Height = 112f;
        private const float NodeSize = 20f;
        private const float NodePitch = 40f;
        private const float CellSize = 3f;
        private const float CellStep = 4f;
        private const int LinkCells = 5;
        private const float NodesTop = 36f;
        private const float MaxStep = 0.05f;

        private readonly List<Image> _nodeLit = new List<Image>();
        private readonly List<Image> _cells = new List<Image>();
        private readonly List<TextMeshProUGUI> _labels = new List<TextMeshProUGUI>();
        private readonly List<Color> _labelColors = new List<Color>();
        private TextMeshProUGUI _time;
        private UiFactory _ui;
        private UiSkin _skin;
        private GameObject _root;
        private RectTransform _window;
        private RectTransform _content;
        private ClearNodeView _view;
        private float _elapsed;
        private float _total;
        private float _skipArm;
        private bool _playing;

        // 도착 모드: 같은 창을 "새 노드가 켜지는" 도착 연출로 쓴다(Hold: 머무름, Lift: 위로 올라가며 사라짐).
        private enum ArrivalPhase {
            None,
            Hold,
            Lift
        }

        private ArrivalPhase _arrival;
        private UiSlideIn _slide;
        private CanvasGroup _group;
        private Image _dot;
        private float _liftElapsed;

        public bool IsPlaying => _playing;

        // 도착 연출의 머무름 중이다(입력 잠금을 유지하는 구간). 올라가기 시작하면 false.
        public bool ArrivalHolding => _arrival == ArrivalPhase.Hold;

        // 도착 연출이 아직 화면에 남아 있다(머무름 + 올라가는 중)
        public bool ArrivalActive => _arrival != ArrivalPhase.None;

        // 끝까지 재생했거나 건너뛰었다. Play를 다시 부르면 false로 돌아간다.
        public bool Finished { get; private set; }

        // 마지막 재생이 Enter/Space로 건너뛰어 끝났다
        public bool Skipped { get; private set; }

        public void Build(UiSkin skin) {
            _skin = skin;
            _ui = new UiFactory(skin);
            var canvas = UiFactory.CreateCanvas("ClearNodeCanvas", 950, transform);
            _root = canvas.gameObject;

            // 뒤 UI가 눌리지 않게 막는다. 로딩 창(1000)보다 아래라 다음 씬 로딩이 시작되면 그 위로 로딩 창이 뜬다.
            var blocker = _ui.Solid("Blocker", canvas.transform, new Color(0f, 0f, 0f, 0.25f));
            blocker.raycastTarget = true;
            UiFactory.Stretch(blocker.rectTransform);

            _window = _ui.Panel("Window", canvas.transform).rectTransform;
            _window.anchorMin = _window.anchorMax = _window.pivot = new Vector2(0.5f, 0.5f);
            _window.sizeDelta = new Vector2(Width, Height);
            _slide = _window.gameObject.AddComponent<UiSlideIn>();
            _group = _window.gameObject.AddComponent<CanvasGroup>();
            _root.SetActive(false);
        }

        public void Play(ClearNodeView view, float seconds, float skipArmSeconds) {
            if (_root == null) return;
            _arrival = ArrivalPhase.None;
            _group.alpha = 1f;
            _view = view;
            _total = seconds;
            _skipArm = skipArmSeconds;
            _elapsed = 0f;
            Finished = false;
            Skipped = false;
            BuildContent(view);
            _playing = true;
            _root.SetActive(true); // UiSlideIn이 켜질 때 내려오기 시작한다
            Render(ClearNodeProgress.At(0f, _total, LinkCells));
        }

        // 재생 중이었다면 즉시 닫는다(닫는 즉시 정리되어야 해서 사라지는 움직임은 없다).
        public void Stop() {
            _playing = false;
            _arrival = ArrivalPhase.None;
            if (_root != null) _root.SetActive(false);
        }

        // 도착 연출: 점이 이미 새 노드(view.ToIndex) 위에 있고 그 노드가 켜진다. 노드 아래에 stageName을 보인다.
        // holdSeconds가 지나면(또는 건너뛰면) 위로 올라가며 사라진다. 올라가기 시작하는 순간 ArrivalHolding이 false가 된다.
        public void PlayArrival(ClearNodeView view, string stageName, float holdSeconds, float skipArmSeconds) {
            if (_root == null) return;
            _playing = false;
            _view = view;
            _total = holdSeconds;
            _skipArm = skipArmSeconds;
            _elapsed = 0f;
            _liftElapsed = 0f;
            Finished = false;
            Skipped = false;
            _group.alpha = 1f;
            BuildContent(view);
            _time.text = stageName;
            _time.enabled = true;
            BuildArrivalDot(view.ToIndex);
            _arrival = ArrivalPhase.Hold;
            _root.SetActive(true); // UiSlideIn이 켜질 때 내려오기 시작한다
            RenderArrival(ArrivalNodeProgress.At(0f, _total, UiMotion.Seconds));
        }

        private void Update() {
            if (_arrival != ArrivalPhase.None) {
                UpdateArrival();
                return;
            }

            if (!_playing) return;
            _elapsed += Mathf.Min(Time.unscaledDeltaTime, MaxStep);
            var frame = ClearNodeProgress.At(_elapsed, _total, LinkCells);
            if (!frame.Finished && SkipPressed() && ClearNodeProgress.CanSkip(_elapsed, _skipArm)) {
                Skipped = true;
                frame = ClearNodeProgress.At(_total, _total, LinkCells);
            }

            Render(frame);
            if (frame.Finished) {
                _playing = false;
                Finished = true;
            }
        }

        private void UpdateArrival() {
            if (_arrival == ArrivalPhase.Lift) {
                // 올라가는 움직임은 UiSlideIn이 맡는다. 여기서는 칸 단위로 번갈아 보이며 사라지는 깜빡임만 낸다.
                _liftElapsed += Mathf.Min(Time.unscaledDeltaTime, MaxStep);
                _group.alpha = ArrivalNodeProgress.LiftVisible(_liftElapsed) ? 1f : 0f;
                return;
            }

            _elapsed += Mathf.Min(Time.unscaledDeltaTime, MaxStep);
            var frame = ArrivalNodeProgress.At(_elapsed, _total, UiMotion.Seconds);
            if (!frame.LiftDue && SkipPressed() && ArrivalNodeProgress.CanSkip(_elapsed, _skipArm)) {
                Skipped = true;
                frame = ArrivalNodeProgress.At(_total, _total, UiMotion.Seconds);
            }

            RenderArrival(frame);
            if (frame.LiftDue) BeginLift();
        }

        private void BeginLift() {
            _arrival = ArrivalPhase.Lift;
            _liftElapsed = 0f;
            _slide.PlayExit(FinishArrival);
        }

        private void FinishArrival() {
            _arrival = ArrivalPhase.None;
            Finished = true;
            _group.alpha = 1f;
            if (_root != null) _root.SetActive(false);
        }

        private void RenderArrival(ArrivalNodeFrame frame) {
            if (_view == null) return;
            for (var i = 0; i < _nodeLit.Count; i++) {
                var lit = i == _view.ToIndex && frame.NodeLit;
                _nodeLit[i].enabled = lit;
                _labels[i].color = lit ? _skin.selectionText : _labelColors[i];
            }
        }

        // 새 노드 바로 아래, 스테이지 이름 위에 점을 찍는다(클리어 창의 이동 점과 같은 흰색 칸).
        private void BuildArrivalDot(int index) {
            var count = _view.Labels.Count;
            var left = Mathf.Floor((Width - ((count - 1) * NodePitch + NodeSize)) * 0.5f);
            var x = left + index * NodePitch + Mathf.Floor((NodeSize - CellSize) * 0.5f);
            _dot = _ui.Solid("ArrivalDot", _content, _skin.titleText);
            UiFactory.Place(_dot.rectTransform, x, NodesTop + NodeSize + 3f, CellSize, CellSize);
        }

        private static bool SkipPressed() {
            var keyboard = Keyboard.current;
            return keyboard != null && (keyboard.enterKey.wasPressedThisFrame ||
                                        keyboard.numpadEnterKey.wasPressedThisFrame ||
                                        keyboard.spaceKey.wasPressedThisFrame);
        }

        private void Render(ClearNodeFrame frame) {
            if (_view == null) return;
            for (var i = 0; i < _nodeLit.Count; i++) {
                var lit = i == _view.FromIndex || (i == _view.ToIndex && frame.NextLit);
                _nodeLit[i].enabled = lit;
                _labels[i].color = lit ? _skin.selectionText : _labelColors[i];
            }

            if (_time != null) _time.enabled = frame.TimeShown;
            var white = _skin.titleText;
            for (var c = 0; c < _cells.Count; c++) {
                var color = _skin.disabled;
                if (c < frame.FilledCells) color = _skin.selection;
                if (c == frame.DotCell) color = white;
                _cells[c].color = color;
            }
        }

        private void BuildContent(ClearNodeView view) {
            if (_content != null) Destroy(_content.gameObject);
            _nodeLit.Clear();
            _cells.Clear();
            _labels.Clear();
            _labelColors.Clear();

            _content = UiFactory.Stretch(UiFactory.Rect("Content", _window));
            var title = _ui.WindowTitleBar(_content, view.Title, out _);
            _ui.TitleButtonImage(title.transform, WindowChrome.TitleButton.Close);

            var caption = _ui.NewText("Caption", _content, view.Caption, null, TextAlignmentOptions.Center);
            UiFactory.Place(caption.rectTransform, 10f, 20f, Width - 20f, 14f);

            var count = view.Labels.Count;
            var left = Mathf.Floor((Width - ((count - 1) * NodePitch + NodeSize)) * 0.5f);
            var cellsLeft = Mathf.Floor((NodePitch - NodeSize - ((LinkCells - 1) * CellStep + CellSize)) * 0.5f);
            for (var i = 0; i < count; i++) {
                var x = left + i * NodePitch;
                BuildNode(i, x, view);
                if (i == count - 1) continue;
                // _cells에는 이동 구간의 칸만 담는다. 나머지 연결선은 정지 상태.
                var linkIsMove = i == view.FromIndex && i + 1 == view.ToIndex;
                for (var c = 0; c < LinkCells; c++) {
                    var cell = _ui.Solid("Cell" + i + "_" + c, _content, _skin.disabled);
                    UiFactory.Place(cell.rectTransform, x + NodeSize + cellsLeft + c * CellStep,
                        NodesTop + Mathf.Floor((NodeSize - CellSize) * 0.5f), CellSize, CellSize);
                    if (linkIsMove) _cells.Add(cell);
                    else if (view.Cleared[i] && view.Cleared[i + 1]) cell.color = _skin.selection;
                }
            }

            _time = _ui.NewText("Time", _content, view.TimeText, null, TextAlignmentOptions.Center);
            UiFactory.Place(_time.rectTransform, 10f, NodesTop + NodeSize + 10f, Width - 20f, 14f);
            _time.enabled = false; // 앞 머무름이 끝나면 나타난다(ClearNodeFrame.TimeShown)
            var hint = _ui.NewText("Hint", _content, "Enter / Space  건너뛰기", _skin.disabled,
                TextAlignmentOptions.Center);
            UiFactory.Place(hint.rectTransform, 10f, Height - 22f, Width - 20f, 14f);
        }

        private void BuildNode(int index, float x, ClearNodeView view) {
            var frame = _ui.Panel("Node" + index, _content);
            UiFactory.Place(frame.rectTransform, x, NodesTop, NodeSize, NodeSize);

            var lit = _ui.Solid("Lit", frame.transform, _skin.selection);
            UiFactory.Stretch(lit.rectTransform, 2f, 2f, 2f, 2f);
            lit.enabled = false;
            _nodeLit.Add(lit);

            var cleared = view.Cleared[index] || index == view.FromIndex;
            var baseColor = cleared ? _skin.text : _skin.disabled;
            var label = _ui.NewText("Label", frame.transform, view.Labels[index], baseColor,
                TextAlignmentOptions.Center);
            UiFactory.Stretch(label.rectTransform);
            _labels.Add(label);
            _labelColors.Add(baseColor);
        }
    }
}
