using System;
using LDY.Audio;
using LDY.Audio.Core;
using LDY.Flow;
using LDY.KeyGuide.Core;
using LDY.Pause.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LDY.KeyGuide {
    // 첫 호출 시 1회 생성 + 씬 유지(씬 배치 없음, 일시정지 메뉴와 같은 방식)
    // 상태 KeyGuidePager, 그리기 KeyGuideView/ArrowView, 키 입력 KeyGuideInput, 저장 KeyGuideSeenStore
    // 여기선 열고 닫기·입력 전달·화살표 눌림/깜빡임 시간만 관리. 전부 unscaled
    public sealed class KeyGuideOverlay : MonoBehaviour {
        private const int SortingOrder = 920; // 일시정지(900) 위, 클리어 창(950)·TV(2000) 아래

        // 선택 화면 진입 연출과 안 겹치게 잠깐 뒤에 열기
        private const float FirstRunDelay = 0.2f;

        private static KeyGuideOverlay _instance;
        private static int _closedFrame = -1;
        private static bool _warnedData;
        private static bool _warnedSkin;

        // 타이틀 시작 전환(CRT 켜짐 등) 진행 여부. KeyGuideEntryHook이 주입, 비면 대기 안 함
        public static Func<bool> EntryBusy;

        private readonly KeyGuideView _view = new KeyGuideView();
        private readonly KeyGuidePressFlash _previousFlash = new KeyGuidePressFlash();
        private readonly KeyGuidePressFlash _nextFlash = new KeyGuidePressFlash();
        private KeyGuideData _data;
        private KeyGuideSkin _skin;
        private KeyGuidePager _pager;
        private Canvas _canvas;
        private CanvasScaler _scaler;
        private EventSystem _ownEventSystem;
        private bool _built;
        private bool _open;
        private bool _pendingFirstRun;
        private float _readyFor;
        private double _openedAt;

        public static bool IsOpen => _instance != null && _instance._open;

        // 닫힌 그 프레임까지 포함 - 닫을 때 쓴 Enter/ESC가 뒤 화면에 또 전달되지 않게
        public static bool BlocksInput => IsOpen || _closedFrame == Time.frameCount;

        public static event Action Closed;

        // 이미 봤으면 무시
        public static void ShowFirstRunIfNeeded() {
            if (KeyGuideSeenStore.HasSeen) return;
            var overlay = GetOrCreate();
            if (overlay == null || overlay._open) return;
            overlay._pendingFirstRun = true;
            overlay._readyFor = 0f;
        }

        // 설정 창 "조작 가이드" 버튼용. 아무 장에서나 ESC로 닫기 가능
        public static bool OpenReview() {
            var overlay = GetOrCreate();
            return overlay != null && overlay.Open(KeyGuideOpenMode.Review);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() {
            _instance = null;
            _closedFrame = -1;
            _warnedData = false;
            _warnedSkin = false;
            Closed = null;
            // EntryBusy는 Title 쪽이 BeforeSceneLoad에서 다시 주입
        }

        private static KeyGuideOverlay GetOrCreate() {
            if (_instance != null) return _instance;
            var data = Resources.Load<KeyGuideData>(KeyGuideData.ResourcePath);
            if (data == null) {
                if (!_warnedData)
                    Debug.LogWarning("[KeyGuide] Resources/" + KeyGuideData.ResourcePath +
                                     " 이 없어 키 가이드를 열지 않았다. 메뉴 LDY/Title/Key Guide Setup (Apply) 실행 필요");
                _warnedData = true;
                return null;
            }

            var go = new GameObject("[LDY KeyGuide]");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<KeyGuideOverlay>();
            _instance._data = data;
            _instance._skin = Resources.Load<KeyGuideSkin>(KeyGuideSkin.ResourcePath);
            if (_instance._skin == null) {
                if (!_warnedSkin)
                    Debug.Log("[KeyGuide] KeyGuideSkin이 없어 기본값(글자 화살표)으로 그린다.");
                _warnedSkin = true;
                _instance._skin = ScriptableObject.CreateInstance<KeyGuideSkin>();
            }

            return _instance;
        }

        private void OnEnable() => SceneManager.sceneLoaded += HandleSceneLoaded;

        private void OnDisable() => SceneManager.sceneLoaded -= HandleSceneLoaded;

        private void OnDestroy() {
            if (_instance == this) _instance = null;
        }

        // 다른 씬으로 넘어가면 대기 중인 첫 실행 표시 취소, 열린 창은 "봤음" 저장 없이 닫음(다음에 다시 뜸)
        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode) {
            if (mode != LoadSceneMode.Single) return;
            _pendingFirstRun = false;
            if (_open) Hide(false);
        }

        private void Update() {
            if (!_open) {
                UpdatePending();
                UpdateEventSystem(false);
                return;
            }

            UpdateEventSystem(true);
            _scaler.scaleFactor = PauseScale.Factor(Screen.width, Screen.height);
            var input = KeyGuideInput.Read();
            var now = Time.unscaledTimeAsDouble;

            if (input.Cancel && _pager.CanCancel) {
                Close();
                return;
            }

            if (input.Confirm && _pager.CanClose) {
                Close();
                return;
            }

            if (input.Previous) Step(-1, now, true);
            if (input.Next) Step(1, now, true);
            RenderArrows(now);
        }

        private void UpdatePending() {
            if (!_pendingFirstRun) return;
            if (KeyGuideSeenStore.HasSeen) {
                _pendingFirstRun = false;
                return;
            }

            if (!SceneReady()) {
                _readyFor = 0f;
                return;
            }

            _readyFor += Time.unscaledDeltaTime;
            if (_readyFor < FirstRunDelay) return;
            _pendingFirstRun = false;
            Open(KeyGuideOpenMode.FirstRun);
        }

        private static bool SceneReady() {
            var flow = SceneFlow.Instance;
            if (flow != null && (flow.IsBusy || flow.InStage || (flow.Tv != null && !flow.Tv.IsOpen))) return false;
            var entry = EntryBusy;
            return entry == null || !entry();
        }

        private bool Open(KeyGuideOpenMode mode) {
            if (_open) return false;
            if (!EnsureBuilt()) return false;
            _pager = new KeyGuidePager(_data.Count);
            _pager.Reset(mode);
            _previousFlash.Clear();
            _nextFlash.Clear();
            _openedAt = Time.unscaledTimeAsDouble;
            _open = true;
            KeyGuideView.ClearSelection(); // 뒤 화면 버튼이 선택된 채 Enter/Space 제출을 받지 않게
            _scaler.scaleFactor = PauseScale.Factor(Screen.width, Screen.height);
            _canvas.gameObject.SetActive(true);
            _view.Root.SetActive(true);
            _view.Show(_data, _pager);
            RenderArrows(_openedAt);
            SfxPlayer.Play(SfxKey.MenuClick);
            return true;
        }

        private void Close() {
            if (!_open) return;
            SfxPlayer.Play(SfxKey.MenuClick);
            Hide(true);
        }

        private void Hide(bool completed) {
            var firstRun = _pager != null && _pager.Mode == KeyGuideOpenMode.FirstRun;
            _open = false;
            _closedFrame = Time.frameCount;
            if (_view.Root != null) _view.Root.SetActive(false);
            if (_canvas != null) _canvas.gameObject.SetActive(false);
            KeyGuideView.ClearSelection();
            if (completed && firstRun) KeyGuideSeenStore.MarkSeen();
            if (completed) Closed?.Invoke();
        }

        // 방향키 이동이면 화살표를 잠깐 눌림으로. 끝에선 무시(눌림도 안 보임)
        private void Step(int direction, double now, bool keyboard) {
            if (!_open || !_pager.Move(direction)) return;
            if (keyboard) (direction < 0 ? _previousFlash : _nextFlash).Trigger(now, _skin.pressSeconds);
            SfxPlayer.Play(SfxKey.MenuMove);
            _view.Show(_data, _pager);
        }

        private void RenderArrows(double now) {
            var previousOn = KeyGuideArrowRule.PreviousEnabled(_pager);
            var nextOn = KeyGuideArrowRule.NextEnabled(_pager);
            _view.Previous.SetEnabled(previousOn);
            _view.Next.SetEnabled(nextOn);

            var previousState = KeyGuideArrowRule.StateOf(previousOn,
                _previousFlash.IsOn(now) || _view.Previous.PointerHeld);
            var nextState = KeyGuideArrowRule.StateOf(nextOn, _nextFlash.IsOn(now) || _view.Next.PointerHeld);
            var nextAlpha = KeyGuideArrowRule.NextBlinks(_pager)
                ? KeyGuideBlink.Alpha(now - _openedAt, _skin.blinkPeriod, _skin.blinkMinAlpha)
                : 1f;
            _view.Previous.Apply(previousState, 1f);
            _view.Next.Apply(nextState, nextAlpha);
        }

        private bool EnsureBuilt() {
            if (_built) return true;
            var flow = SceneFlow.Instance;
            var uiSkin = flow != null ? flow.Skin : null;
            if (uiSkin == null) {
                Debug.LogWarning("[KeyGuide] UiSkin이 없어 키 가이드를 만들지 못했다. LDY/Flow/Build Flow Assets 확인");
                return false;
            }

            _canvas = UiFactory.CreateCanvas("KeyGuideCanvas", SortingOrder, transform);
            _scaler = _canvas.GetComponent<CanvasScaler>();
            _scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            _scaler.scaleFactor = 1f;

            _view.Build(new UiFactory(uiSkin), _skin, _canvas.transform);
            _view.Previous.Clicked += () => Step(-1, Time.unscaledTimeAsDouble, false);
            _view.Next.Clicked += () => Step(1, Time.unscaledTimeAsDouble, false);
            _view.CloseClicked += () => {
                if (_open && _pager.CanClose) Close();
            };
            _view.CancelClicked += () => {
                if (_open && _pager.CanCancel) Close();
            };
            _canvas.gameObject.SetActive(false);
            _built = true;
            return true;
        }

        // 마우스 클릭엔 EventSystem 필요. 씬에 없을 때만 임시 생성, 다른 게 생기거나 닫히면 제거
        private void UpdateEventSystem(bool needed) {
            var current = EventSystem.current;
            if (!needed || (current != null && current != _ownEventSystem)) {
                if (_ownEventSystem == null) return;
                Destroy(_ownEventSystem.gameObject);
                _ownEventSystem = null;
                return;
            }

            if (current != null) return;
            var go = new GameObject("[LDY KeyGuide EventSystem]");
            go.transform.SetParent(transform, false);
            _ownEventSystem = go.AddComponent<EventSystem>();
            go.AddComponent<InputSystemUIInputModule>();
        }
    }
}
