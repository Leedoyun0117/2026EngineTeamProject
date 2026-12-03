using System;
using LDY.Flow;
using LDY.Pause.Core;
using LDY.PlayerLocate;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LDY.Script {
    public enum PauseSound {
        Open,
        Close,
        Move,
        Confirm,
        Volume
    }

    // 스테이지 중 ESC로 여는 일시정지 메뉴. 런타임에 한 번 만들어 씬을 넘어 남고, 스테이지 세션이 있을 때만 열린다.
    // 정지는 TimeFreeze, 플레이어·능력 입력 차단은 PlayerInputLock 토큰으로만 한다.
    public sealed class PauseMenu : MonoBehaviour {
        private const string VolumeKey = "Settings.Volume.Master"; // 타이틀/선택 화면 설정과 같은 키
        private const float Width = 232f;
        private const float Height = 134f;
        private const float RowHeight = 18f;
        private const float BarSegment = 9f;
        private const string Title = "일시정지";
        private const string Hint = "위/아래 선택   Enter 실행   ESC 닫기";
        private static readonly string[] Labels = { "계속하기", "다시 시작", "스테이지 선택", "소리" };

        private readonly PauseMenuModel _model = new PauseMenuModel(PauseMenuModel.VolumeSteps);
        private readonly Row[] _rows = new Row[4];
        private readonly Image[] _segments = new Image[PauseMenuModel.VolumeSteps];
        private Canvas _canvas;
        private CanvasScaler _scaler;
        private GameObject _root;
        private TextMeshProUGUI _percent;
        private UiSkin _skin;
        private IDisposable _inputToken;
        private bool _warnedSkin;
        private bool _dbgFirstFrame; // [PauseDbg] 임시

        public static PauseMenu Instance { get; private set; }
        public bool IsOpen => _model.IsOpen;

        private struct Row {
            public Image Back;
            public TextMeshProUGUI Label;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create() {
            if (Instance != null) {
                Debug.Log("[PauseDbg] Create: 이미 있음");
                return;
            }

            var go = new GameObject("[LDY Pause]");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<PauseMenu>();
            Debug.Log("[PauseDbg] Create: 생성함");
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;

        private void OnEnable() => SceneManager.sceneLoaded += HandleSceneLoaded;

        private void OnDisable() {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            Release();
        }

        // 새 씬이 열리면 열려 있던 메뉴는 정지와 잠금을 풀고 닫는다(TimeFreeze도 Single 로드에서 요청을 비운다).
        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode) {
            if (mode == LoadSceneMode.Single) CloseMenu(false);
        }

        private void Update() {
            var flow = SceneFlow.Instance;
            var keyboard = Keyboard.current;
            if (!_dbgFirstFrame) {
                _dbgFirstFrame = true;
                Debug.Log($"[PauseDbg] Update 첫 프레임: flow null={flow == null}, keyboard null={keyboard == null}");
            }

            if (flow == null || keyboard == null) return;

            if (keyboard.escapeKey.wasPressedThisFrame)
                Debug.Log($"[PauseDbg] ESC 감지: InStage={flow.InStage}, IsBusy={flow.IsBusy}, IsOpen={_model.IsOpen}");
            if (keyboard.escapeKey.wasPressedThisFrame && TryToggle(flow)) return;
            if (!_model.IsOpen) return;

            if (!flow.InStage) {
                CloseMenu(false);
                return;
            }

            if (_scaler != null) _scaler.scaleFactor = PauseScale.Factor(Screen.width, Screen.height);
            if (keyboard.upArrowKey.wasPressedThisFrame) Move(-1);
            if (keyboard.downArrowKey.wasPressedThisFrame) Move(1);
            if (keyboard.leftArrowKey.wasPressedThisFrame) Adjust(-1);
            if (keyboard.rightArrowKey.wasPressedThisFrame) Adjust(1);
            if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame) Activate(flow);
        }

        private bool TryToggle(SceneFlow flow) {
            if (!PauseMenuModel.CanToggle(_model.IsOpen, flow.InStage, flow.IsBusy)) {
                Debug.Log("[PauseDbg] TryToggle 거절: " + (flow.IsBusy ? "IsBusy=true(씬 전환 중)" : "InStage=false(스테이지 세션 없음)"));
                return false;
            }

            if (_model.IsOpen) {
                CloseMenu(true);
                return true;
            }

            return OpenMenu();
        }

        private bool OpenMenu() {
            Debug.Log("[PauseDbg] OpenMenu 진입");
            var built = EnsureBuilt();
            Debug.Log($"[PauseDbg] EnsureBuilt={built}, Skin null={_skin == null}");
            if (!built) return false;
            _model.Open();
            _model.SetVolume(AudioListener.volume);
            if (!TimeFreeze.Holds(this)) TimeFreeze.Hold(this);
            var player = PrimaryPlayerLocator.Find(this);
            var gate = player != null ? player.GetComponent<PlayerInputLock>() : null;
            if (gate != null) _inputToken = gate.Lock.Acquire();
            else Debug.LogWarning("[Pause] PlayerInputLock이 붙은 플레이어를 찾지 못해 입력 잠금 없이 시간만 멈춘다.");
            _scaler.scaleFactor = PauseScale.Factor(Screen.width, Screen.height);
            _root.SetActive(true);
            Refresh();
            PlaySound(PauseSound.Open);
            Debug.Log($"[PauseDbg] OpenMenu 끝: 플레이어 찾음={player != null}, 입력 토큰={_inputToken != null}, " +
                      $"Hold={TimeFreeze.Holds(this)}, timeScale={Time.timeScale}");
            return true;
        }

        // 정지와 입력 잠금은 여기서만 푼다. 닫는 길(계속하기, ESC, 씬 전환)이 모두 이리로 온다.
        private void CloseMenu(bool sound, [System.Runtime.CompilerServices.CallerMemberName] string from = "") {
            var wasOpen = _model.IsOpen;
            if (wasOpen) Debug.Log($"[PauseDbg] CloseMenu 사유(호출 위치)={from}");
            _model.Close();
            Release();
            if (_root != null) _root.SetActive(false);
            if (!wasOpen) return;
            PlayerPrefs.Save();
            if (sound) PlaySound(PauseSound.Close);
        }

        private void Release() {
            if (TimeFreeze.Holds(this)) TimeFreeze.Release(this);
            _inputToken?.Dispose();
            _inputToken = null;
        }

        private void Move(int direction) {
            _model.Move(direction);
            Refresh();
            PlaySound(PauseSound.Move);
        }

        private void Adjust(int direction) {
            if (!_model.AdjustVolume(direction)) return;
            AudioListener.volume = _model.Volume;
            PlayerPrefs.SetFloat(VolumeKey, _model.Volume);
            Refresh();
            PlaySound(PauseSound.Volume);
        }

        private void Activate(SceneFlow flow) {
            var action = _model.Activate();
            if (action == PauseAction.None) return;
            PlaySound(PauseSound.Confirm);
            switch (action) {
                case PauseAction.Resume:
                    CloseMenu(false);
                    break;
                case PauseAction.Restart:
                    flow.RequestRestart();
                    CloseMenu(false);
                    break;
                case PauseAction.StageSelect:
                    if (flow.ReturnToSelect()) CloseMenu(false);
                    break;
            }
        }

        // 효과음 훅. 사운드 시트가 생기면 여기서 재생한다.
        private static void PlaySound(PauseSound sound) { }

        private bool EnsureBuilt() {
            if (_root != null) return true;
            var flow = SceneFlow.Instance;
            _skin = flow != null ? flow.Skin : null;
            if (_skin == null) {
                if (!_warnedSkin) Debug.LogWarning("[Pause] UiSkin이 없어 메뉴를 만들지 못했다. LDY/Flow/Build Flow Assets 확인");
                _warnedSkin = true;
                return false;
            }

            Build(new UiFactory(_skin));
            return true;
        }

        private void Build(UiFactory ui) {
            _canvas = UiFactory.CreateCanvas("PauseCanvas", 900, transform);
            _scaler = _canvas.GetComponent<CanvasScaler>();
            _scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize; // 640x360 기준, 배율은 정수만
            _scaler.scaleFactor = 1f;
            _root = _canvas.gameObject;

            var blocker = ui.Solid("Blocker", _canvas.transform, new Color(0f, 0f, 0f, 0.35f));
            blocker.raycastTarget = true;
            UiFactory.Stretch(blocker.rectTransform);

            var window = ui.Panel("Window", _canvas.transform).rectTransform;
            window.anchorMin = window.anchorMax = window.pivot = new Vector2(0.5f, 0.5f);
            window.sizeDelta = new Vector2(Width, Height);

            var bar = ui.WindowTitleBar(window, Title, out _);
            ui.TitleButtonImage(bar.transform, WindowChrome.TitleButton.Close);

            var list = ui.Sunken("List", window).rectTransform;
            UiFactory.Place(list, 8f, 24f, Width - 16f, RowHeight * Labels.Length + 8f);
            for (var i = 0; i < Labels.Length; i++) {
                var back = ui.Solid("Row" + i, list, Color.clear);
                UiFactory.Place(back.rectTransform, 4f, 4f + i * RowHeight, Width - 24f, RowHeight);
                var label = ui.NewText("Label", back.transform, Labels[i]);
                UiFactory.Stretch(label.rectTransform, 6f, 0f, 6f, 0f);
                _rows[i] = new Row { Back = back, Label = label };
            }

            BuildVolumeBar(ui, _rows[(int)PauseItem.Volume].Back.rectTransform);

            var hint = ui.NewText("Hint", window, Hint, _skin.disabled);
            UiFactory.Place(hint.rectTransform, 10f, Height - 20f, Width - 20f, 14f);
            _root.SetActive(false);
        }

        private void BuildVolumeBar(UiFactory ui, RectTransform row) {
            var barWidth = BarSegment * PauseMenuModel.VolumeSteps + 6f;
            var bar = ui.Sunken("VolumeBar", row).rectTransform;
            UiFactory.Place(bar, Width - 24f - barWidth - 44f, 1f, barWidth, RowHeight - 2f);
            for (var i = 0; i < _segments.Length; i++) {
                var segment = ui.NewImage("Seg" + i, bar, _skin.progressSegment, _skin.selection);
                UiFactory.Place(segment.rectTransform, 3f + i * BarSegment, 3f, BarSegment - 2f, RowHeight - 8f);
                _segments[i] = segment;
            }

            _percent = ui.NewText("Percent", row, "", null, TextAlignmentOptions.Right);
            UiFactory.Place(_percent.rectTransform, Width - 24f - 40f, 0f, 36f, RowHeight);
        }

        private void Refresh() {
            for (var i = 0; i < _rows.Length; i++) {
                var on = i == (int)_model.Selected;
                _rows[i].Back.color = on ? _skin.selection : Color.clear;
                _rows[i].Label.color = on ? _skin.selectionText : _skin.text;
            }

            var volumeRowOn = _model.Selected == PauseItem.Volume;
            _percent.color = volumeRowOn ? _skin.selectionText : _skin.text;
            _percent.text = Mathf.RoundToInt(_model.Volume * 100f) + "%";
            for (var i = 0; i < _segments.Length; i++) _segments[i].enabled = i < _model.VolumeStep;
        }
    }
}
