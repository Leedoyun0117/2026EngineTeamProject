using System;
using System.Collections.Generic;
using System.Linq;
using LDY.Audio;
using LDY.Audio.Core;
using LDY.Flow;
using LDY.Pause.Core;
using LDY.PlayerLocate;
using LDY.StageSelect;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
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

    // 스테이지 중 ESC(또는 오른쪽 위 톱니 버튼)로 여는 일시정지 메뉴. 런타임에 한 번 만들어 씬을 넘어 남는다.
    // 창 순서는 PauseWindowStack(메뉴 → 설정 / 키 가이드)이 정하고, 정지(TimeFreeze)와 PlayerInputLock은
    // "스택이 열려 있는 동안"만 건다. 어느 창에서 나가든 스택이 비면 ApplyWindows가 둘 다 푼다.
    public sealed class PauseMenu : MonoBehaviour {
        private const string SettingsBackCaption = "뒤로 가기";

        private readonly PauseWindowStack _stack = new PauseWindowStack();
        private readonly PauseMenuModel _model = new PauseMenuModel();
        // 개발 키(F4 등)는 일반 키 가이드에서 숨긴다.
        private static readonly IReadOnlyList<KeyEntry> GuideEntries =
            KeyGuideFilter.Visible(KeyGuideTable.Entries, KeyGuideTable.ShowDeveloperKeys);

        private readonly KeyGuideModel _guide = new KeyGuideModel(GuideEntries);
        private readonly PauseMainView _main = new PauseMainView();
        private readonly PauseKeyGuideView _keys = new PauseKeyGuideView();
        private readonly PauseHudButton _hudButton = new PauseHudButton();
        private Canvas _canvas;
        private Canvas _hudCanvas;
        private CanvasScaler _scaler;
        private CanvasScaler _hudScaler;
        private SettingsDialogView _settingsView;
        private PauseSettingsService _settings;
        private EventSystem _ownEventSystem;
        private UiSkin _skin;
        private IDisposable _inputToken;
        private bool _built;
        private bool _warnedSkin;
        private bool _warnedLock;
        private RestartHold _restart;
        private float _restartWait;

        // ESC 메뉴의 "다시 시작"이 확정된 뒤의 정지/입력 잠금 유지 단계.
        // Closing: 옛 씬에서 TV가 꺼지고 새 씬이 열리는 동안. Opening: 새 씬에서 TV가 켜지는 동안.
        private enum RestartHold {
            None,
            Closing,
            Opening
        }

        // 안전장치: 새 씬에서 TV가 다 켜지길 기다리는 최대 시간(unscaled 초). 넘으면 정지와 잠금을 풀고 경고한다.
        private const float RestartHoldTimeout = 3f;

        public static PauseMenu Instance { get; private set; }
        public bool IsOpen => _stack.IsOpen;

        // 재시작 중이라 정지/입력 잠금을 쥐고 있다(메뉴 자체는 닫혀 있다). 빠른 재시작·ESC가 끼어들지 못하게 한다.
        public bool HoldsRestart => _restart != RestartHold.None;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create() {
            if (Instance != null) return;
            var go = new GameObject("[LDY Pause]");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<PauseMenu>();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;

        private void OnEnable() => SceneManager.sceneLoaded += HandleSceneLoaded;

        private void OnDisable() {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            _restart = RestartHold.None;
            _stack.CloseAll();
            Release();
        }

        // 새 씬이 열리면 열려 있던 메뉴는 정지와 잠금을 풀고 닫는다(TimeFreeze도 Single 로드에서 요청을 비운다).
        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode) {
            if (mode != LoadSceneMode.Single) return;
            DropEventSystem();
            if (_restart == RestartHold.Closing) {
                // 재시작으로 새 씬이 열렸다. 옛 플레이어의 잠금 토큰은 버리고(정지 목록은 TimeFreeze가 비운다),
                // TV가 다 켜질 때까지 새 씬에서 다시 건다(UpdateRestartHold).
                _inputToken?.Dispose();
                _inputToken = null;
                _restart = RestartHold.Opening;
                _restartWait = 0f;
                return;
            }

            _restart = RestartHold.None;
            CloseAll(false);
        }

        private void Update() {
            var flow = SceneFlow.Instance;
            if (flow == null) {
                if (_restart != RestartHold.None) EndRestartHold();
                return;
            }

            UpdateRestartHold(flow);
            var hudVisible = flow.InStage && !flow.IsBusy && !_stack.IsOpen && _restart == RestartHold.None &&
                             EnsureBuilt();
            if (_hudButton.Root != null) {
                _hudButton.Root.SetActive(hudVisible);
                if (hudVisible) _hudScaler.scaleFactor = PauseScale.Factor(Screen.width, Screen.height);
            }

            UpdateEventSystem(hudVisible || _stack.IsOpen);

            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.escapeKey.wasPressedThisFrame && HandleEscape(flow)) return;
            if (!_stack.IsOpen) return;

            if (!flow.InStage) {
                CloseAll(false);
                return;
            }

            _scaler.scaleFactor = PauseScale.Factor(Screen.width, Screen.height);
            var up = keyboard.upArrowKey.wasPressedThisFrame;
            var down = keyboard.downArrowKey.wasPressedThisFrame;
            var left = keyboard.leftArrowKey.wasPressedThisFrame;
            var right = keyboard.rightArrowKey.wasPressedThisFrame;
            var enter = keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame;
            switch (_stack.Current) {
                case PauseWindow.Menu:
                    if (up) MoveMenu(-1);
                    if (down) MoveMenu(1);
                    if (enter) Activate(flow, _model.Activate());
                    break;
                case PauseWindow.Settings:
                    UpdateSettings(up, down, left, right, enter);
                    break;
                case PauseWindow.KeyGuide:
                    UpdateKeyGuide(up, down, left, right, enter);
                    break;
            }
        }

        // ESC: 닫혀 있으면 열고, 열려 있으면 한 단계 뒤로. 처리했으면 true
        private bool HandleEscape(SceneFlow flow) {
            if (_restart != RestartHold.None) return false;
            if (!PauseWindowStack.CanToggle(_stack.IsOpen, flow.InStage, flow.IsBusy)) return false;
            if (_stack.IsOpen) {
                Back();
                return true;
            }

            return OpenMenu();
        }

        // 톱니 버튼
        private void OnHudButtonClicked() {
            var flow = SceneFlow.Instance;
            if (flow == null || _stack.IsOpen || _restart != RestartHold.None) return;
            if (PauseWindowStack.CanToggle(false, flow.InStage, flow.IsBusy)) OpenMenu();
        }

        private bool OpenMenu() {
            if (!EnsureBuilt()) return false;
            if (!_stack.Open()) return false;
            _model.Reset();
            _scaler.scaleFactor = PauseScale.Factor(Screen.width, Screen.height);
            ApplyWindows();
            PlaySound(PauseSound.Open);
            return true;
        }

        private void Back() {
            var result = _stack.Back();
            if (result == PauseBack.None) return;
            ApplyWindows();
            if (result == PauseBack.Closed) PlayerPrefs.Save();
            PlaySound(PauseSound.Close);
        }

        // 계속하기, 다시 시작, 스테이지 선택, 씬 전환이 모두 이리로 온다. 어느 창에서든 스택이 비면 정지와 잠금이 풀린다.
        private void CloseAll(bool sound) {
            var wasOpen = _stack.IsOpen;
            _stack.CloseAll();
            ApplyWindows();
            if (!wasOpen) return;
            PlayerPrefs.Save();
            if (sound) PlaySound(PauseSound.Close);
        }

        // 스택 상태를 화면, 정지, 입력 잠금에 맞춘다. 창 순서가 바뀔 때마다 부른다.
        private void ApplyWindows() {
            var open = _stack.IsOpen;
            if (open) Acquire();
            else Release();
            if (_canvas != null) _canvas.gameObject.SetActive(open);
            if (!open) {
                if (_settingsView != null) _settingsView.Hide();
                return;
            }

            var current = _stack.Current;
            _main.Root.SetActive(current == PauseWindow.Menu);
            _keys.Root.SetActive(current == PauseWindow.KeyGuide);
            if (current == PauseWindow.Menu) _main.Show(_model.Selected);
            if (current == PauseWindow.KeyGuide) _keys.Show(_guide);
            if (current == PauseWindow.Settings) {
                if (!_settingsView.IsOpen) ShowSettings();
            }
            else {
                _settingsView.Hide();
            }
        }

        private void Acquire() {
            if (!TimeFreeze.Holds(this)) TimeFreeze.Hold(this);
            if (_inputToken != null) return;
            if (!TryAcquireLock() && !_warnedLock) {
                _warnedLock = true;
                Debug.LogWarning("[Pause] PlayerInputLock이 붙은 플레이어를 찾지 못해 입력 잠금 없이 시간만 멈춘다.");
            }
        }

        private bool TryAcquireLock() {
            var player = PrimaryPlayerLocator.Find(this);
            var gate = player != null ? player.GetComponent<PlayerInputLock>() : null;
            if (gate == null) return false;
            _inputToken = gate.Lock.Acquire();
            return true;
        }

        // "다시 시작"이 확정됐다. 메뉴는 닫지만 정지와 입력 잠금은 놓지 않고 이어 간다(풀면 TV가 꺼지는 동안 월드가 움직인다).
        private void CloseForRestart() {
            _stack.CloseAll();
            if (_canvas != null) _canvas.gameObject.SetActive(false);
            if (_settingsView != null) _settingsView.Hide();
            PlayerPrefs.Save();
            _restart = RestartHold.Closing;
            _restartWait = 0f;
        }

        // 재시작 유지 단계를 진행하고 끝낸다. 끝나는 경로는 모두 EndRestartHold 하나로 모인다.
        private void UpdateRestartHold(SceneFlow flow) {
            switch (_restart) {
                case RestartHold.Closing:
                    // 로더가 이미 끝났는데 새 씬 이벤트가 없었다 = 로드를 시작하지 못했거나 실패했다. 멈춘 채 남지 않게 푼다.
                    if (!flow.IsBusy) EndRestartHold();
                    break;
                case RestartHold.Opening:
                    _restartWait += Time.unscaledDeltaTime;
                    if (!TimeFreeze.Holds(this)) TimeFreeze.Hold(this);
                    if (_inputToken == null) TryAcquireLock();
                    var tvOpen = flow.Tv == null || flow.Tv.IsOpen;
                    var timedOut = _restartWait > RestartHoldTimeout;
                    if (timedOut) Debug.LogWarning("[Pause] 재시작 뒤 화면이 켜지길 기다리다 시간이 넘어 정지와 입력 잠금을 풀었다.");
                    if (timedOut || !flow.InStage || (!flow.IsBusy && tvOpen)) EndRestartHold();
                    break;
            }
        }

        private void EndRestartHold() {
            _restart = RestartHold.None;
            Release();
        }

        private void Release() {
            if (TimeFreeze.Holds(this)) TimeFreeze.Release(this);
            _inputToken?.Dispose();
            _inputToken = null;
        }

        private void MoveMenu(int direction) {
            _model.Move(direction);
            _main.Show(_model.Selected);
            PlaySound(PauseSound.Move);
        }

        private void Activate(SceneFlow flow, PauseAction action) {
            if (action == PauseAction.None) return;
            PlaySound(PauseSound.Confirm);
            switch (action) {
                case PauseAction.Resume:
                    CloseAll(false);
                    break;
                case PauseAction.OpenSettings:
                    if (_stack.Push(PauseWindow.Settings)) ApplyWindows();
                    break;
                case PauseAction.OpenKeyGuide:
                    _guide.Reset();
                    if (_stack.Push(PauseWindow.KeyGuide)) ApplyWindows();
                    break;
                case PauseAction.Restart:
                    // 시작됐으면 정지/잠금을 이어 간다. 이미 다른 전환 중이라 못 시작했으면 예전처럼 메뉴만 닫는다.
                    if (flow.TryRestartNow(0f)) {
                        SfxPlayer.Play(SfxKey.Restart);
                        CloseForRestart();
                    }
                    else CloseAll(false);
                    break;
                case PauseAction.StageSelect:
                    if (flow.ReturnToSelect()) CloseAll(false);
                    break;
            }
        }

        private void ShowSettings() {
            _settings.Reload();
            _settingsView.Open();
            _settingsView.SetFocus(0);
        }

        private void UpdateSettings(bool up, bool down, bool left, bool right, bool enter) {
            if (up || down) {
                _settingsView.MoveFocus(up ? -1 : 1);
                PlaySound(PauseSound.Move);
            }

            if (left || right) {
                _settingsView.AdjustFocused(left ? -1 : 1);
                PlaySound(PauseSound.Volume);
            }

            if (enter) {
                PlaySound(PauseSound.Confirm);
                _settingsView.ActivateFocused(); // 닫기 줄이면 Closed 이벤트로 Back이 불린다
            }
        }

        private void UpdateKeyGuide(bool up, bool down, bool left, bool right, bool enter) {
            if (left || right) {
                if (_guide.MoveTab(left ? -1 : 1)) {
                    _keys.Show(_guide);
                    PlaySound(PauseSound.Move);
                }
            }

            if (up || down) {
                _guide.MoveFocus(up ? -1 : 1);
                _keys.Show(_guide);
                PlaySound(PauseSound.Move);
            }

            if (enter && _guide.BackFocused) {
                PlaySound(PauseSound.Confirm);
                Back();
            }
        }

        // 마우스 클릭 입구들
        private void OnMainClicked(PauseItem item) {
            var flow = SceneFlow.Instance;
            if (flow == null || !_stack.IsOpen || _stack.Current != PauseWindow.Menu) return;
            _model.Select(item);
            Activate(flow, PauseMenuModel.ActionOf(item));
        }

        private void OnTabClicked(KeyTab tab) {
            _guide.SetTab(tab);
            _keys.Show(_guide);
            PlaySound(PauseSound.Move);
        }

        private void OnRowClicked(int index) {
            _guide.SetFocus(index);
            _keys.Show(_guide);
            PlaySound(PauseSound.Move);
        }

        // 설정 창의 확인(뒤로 가기)/닫기(X)를 눌렀을 때. Hide로 숨길 때는 오지 않는다.
        private void OnSettingsClosed() {
            if (_stack.IsOpen && _stack.Current == PauseWindow.Settings) Back();
        }

        // 마우스로 누르려면 EventSystem이 필요한데 스테이지 씬에는 없을 수 있다. 없을 때만 임시로 만들고,
        // 다른 EventSystem이 생기거나 쓸 일이 없으면 바로 없앤다.
        private void UpdateEventSystem(bool needed) {
            if (!needed) {
                DropEventSystem();
                return;
            }

            var current = EventSystem.current;
            if (_ownEventSystem != null) {
                if (current != null && current != _ownEventSystem) DropEventSystem();
                return;
            }

            if (current != null) return;
            var go = new GameObject("[LDY Pause EventSystem]");
            go.transform.SetParent(transform, false);
            _ownEventSystem = go.AddComponent<EventSystem>();
            go.AddComponent<InputSystemUIInputModule>();
        }

        private void DropEventSystem() {
            if (_ownEventSystem == null) return;
            Destroy(_ownEventSystem.gameObject);
            _ownEventSystem = null;
        }

        // 효과음 훅. 열기/닫기/확인은 메뉴 클릭·뒤로 소리, 이동/음량 조절은 작은 이동 소리.
        private static void PlaySound(PauseSound sound) {
            switch (sound) {
                case PauseSound.Move:
                case PauseSound.Volume:
                    SfxPlayer.Play(SfxKey.MenuMove);
                    break;
                default:
                    SfxPlayer.Play(SfxKey.MenuClick);
                    break;
            }
        }

        private bool EnsureBuilt() {
            if (_built) return true;
            var flow = SceneFlow.Instance;
            _skin = flow != null ? flow.Skin : null;
            if (_skin == null) {
                if (!_warnedSkin) Debug.LogWarning("[Pause] UiSkin이 없어 메뉴를 만들지 못했다. LDY/Flow/Build Flow Assets 확인");
                _warnedSkin = true;
                return false;
            }

            Build(new UiFactory(_skin));
            _built = true;
            return true;
        }

        private void Build(UiFactory ui) {
            _canvas = NewCanvas("PauseCanvas", 900, out _scaler);
            var blocker = ui.Solid("Blocker", _canvas.transform, new Color(0f, 0f, 0f, 0.35f));
            blocker.raycastTarget = true;
            UiFactory.Stretch(blocker.rectTransform);

            _main.Build(ui, _canvas.transform);
            _main.Clicked += OnMainClicked;

            var maxRows = Enum.GetValues(typeof(KeyTab)).Cast<KeyTab>()
                .Max(tab => GuideEntries.Count(entry => entry.Tab == tab));
            _keys.Build(ui, _canvas.transform, maxRows);
            _keys.TabClicked += OnTabClicked;
            _keys.RowClicked += OnRowClicked;
            _keys.BackClicked += Back;

            // 타이틀/선택 화면과 같은 설정 UI(선택 화면의 설정.ini 창)와 같은 음량·화면 모드 구현을 쓴다.
            _settings = PauseSettingsService.Create(transform);
            var settingsRoot = UiFactory.Stretch(UiFactory.Rect("Settings", _canvas.transform));
            _settingsView = settingsRoot.gameObject.AddComponent<SettingsDialogView>();
            _settingsView.Build(ui, _settings.Settings);
            _settingsView.SetCloseCaption(SettingsBackCaption);
            _settingsView.Closed += OnSettingsClosed;

            _hudCanvas = NewCanvas("PauseHudCanvas", 110, out _hudScaler);
            _hudButton.Build(ui, _hudCanvas.transform, OnHudButtonClicked);
            _canvas.gameObject.SetActive(false);
        }

        // 640x360 기준, 배율은 정수만
        private Canvas NewCanvas(string name, int order, out CanvasScaler scaler) {
            var canvas = UiFactory.CreateCanvas(name, order, transform);
            scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            scaler.scaleFactor = 1f;
            return canvas;
        }
    }
}
