using LDY.Flow;
using LDY.StageSelect;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
using LDY.PlayerMotion;
#endif

namespace LDY.Script {
    // OS 마우스 포인터(UnityEngine.Cursor.visible)를 화면 상태에 맞춰 숨기거나 보인다. 런타임에 한 번 만들어 씬을 넘어 남는다.
    // 판단은 다른 코드의 상태(일시정지 창, Alt 단계, 스테이지 선택 화면, 스테이지 진행 여부)를 읽기만 한다.
    // lockState는 건드리지 않는다: Confined/Locked는 Alt+클릭 위치 계산(MouseWorldPointer, MonitorPointerSource)을 깨뜨릴 수 있다.
    public sealed class CursorVisibilityPolicy : MonoBehaviour {
        public enum Reason {
            Hidden,
            DebugOverlay,
            PauseMenu,
            StageSelect,
            AltCursorCharacter,
            MouseActivity
        }

        public struct State {
            public bool DebugOverlay;
            public bool PauseOpen;
            public bool StageSelect;
            public bool AltActive;
            public bool StageHudClickable;
            public bool RecentMouseActivity;
        }

        // 스테이지 중 마우스를 움직이거나 누른 뒤 포인터를 보여 주는 시간(unscaled 초). 오른쪽 위 톱니 버튼을 누를 수 있게 한다.
        private const float MouseActivityShowSeconds = 2.5f;

        // 씬 안의 AltModeController / StageSelectScreen을 다시 찾는 간격(unscaled 초). 복제 플레이어처럼 나중에 생기는 것도 잡는다.
        private const float RescanInterval = 0.5f;

        // 마우스가 이만큼(픽셀) 움직여야 활동으로 친다. 미세한 떨림은 무시.
        private const float MouseMoveThreshold = 2f;

        private static CursorVisibilityPolicy _instance;

        private AltModeController[] _alts = new AltModeController[0];
        private StageSelectScreen _stageSelect;
        private float _rescanTimer;
        private float _activityTimer;
        private Vector2 _lastMouse;
        private bool _hasLastMouse;
        private bool _applied;
        private bool _hasApplied;

        public static Reason Current { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() {
            _instance = null;
            Current = Reason.Hidden;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create() {
            if (_instance != null) return;
            var go = new GameObject("[LDY CursorVisibility]");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<CursorVisibilityPolicy>();
        }

        // 우선순위 순서대로 판단한다. Alt 중에는 플레이어(커서 캐릭터)가 마우스 위치에 그려지므로 OS 포인터는 숨긴다.
        public static Reason Decide(in State s) {
            if (s.DebugOverlay) return Reason.DebugOverlay;
            if (s.PauseOpen) return Reason.PauseMenu;
            if (s.StageSelect) return Reason.StageSelect;
            if (s.AltActive) return Reason.AltCursorCharacter;
            if (s.StageHudClickable && s.RecentMouseActivity) return Reason.MouseActivity;
            return Reason.Hidden;
        }

        public static bool IsShown(Reason reason) =>
            reason != Reason.Hidden && reason != Reason.AltCursorCharacter;

        private void OnEnable() => SceneManager.sceneLoaded += HandleSceneLoaded;

        private void OnDisable() => SceneManager.sceneLoaded -= HandleSceneLoaded;

        private void OnDestroy() {
            if (_instance == this) _instance = null;
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode) {
            Rescan();
            ResetActivity();
            _hasApplied = false;
        }

        // 창 포커스가 돌아오면 OS가 바꿔 놓았을 수 있는 표시 상태를 다시 적용한다.
        private void OnApplicationFocus(bool focused) {
            if (!focused) return;
            ResetActivity();
            _hasApplied = false;
        }

        private void Update() {
            var dt = Time.unscaledDeltaTime;
            _rescanTimer -= dt;
            if (_rescanTimer <= 0f) Rescan();

            var altActive = AnyAltActive();
            var flow = SceneFlow.Instance;
            var pause = PauseMenu.Instance;
            var pauseOpen = pause != null && pause.IsOpen;
            var stageHud = flow != null && flow.InStage && !flow.IsBusy && !pauseOpen &&
                           (pause == null || !pause.HoldsRestart);

            TrackMouseActivity(dt, stageHud && !altActive);

            var state = new State {
                DebugOverlay = DebugOverlayVisible(),
                PauseOpen = pauseOpen,
                StageSelect = _stageSelect != null && _stageSelect.isActiveAndEnabled,
                AltActive = altActive,
                StageHudClickable = stageHud,
                RecentMouseActivity = _activityTimer > 0f
            };

            Current = Decide(state);
            Apply(IsShown(Current));
        }

        private void Apply(bool visible) {
            if (_hasApplied && _applied == visible && UnityEngine.Cursor.visible == visible) return;
            UnityEngine.Cursor.visible = visible;
            _applied = visible;
            _hasApplied = true;
        }

        private void Rescan() {
            _rescanTimer = RescanInterval;
            _alts = FindObjectsByType<AltModeController>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            _stageSelect = FindAnyObjectByType<StageSelectScreen>(FindObjectsInactive.Exclude);
        }

        private bool AnyAltActive() {
            for (var i = 0; i < _alts.Length; i++) {
                var alt = _alts[i];
                if (alt != null && alt.isActiveAndEnabled && alt.Phase != AltPhase.Normal) return true;
            }

            return false;
        }

        // 포커스가 없을 때는 OS가 포인터를 다루므로 활동으로 치지 않는다.
        private void TrackMouseActivity(float dt, bool enabled) {
            var mouse = Mouse.current;
            if (!enabled || mouse == null || !Application.isFocused) {
                ResetActivity();
                return;
            }

            var position = mouse.position.ReadValue();
            var moved = _hasLastMouse && (position - _lastMouse).sqrMagnitude >= MouseMoveThreshold * MouseMoveThreshold;
            _lastMouse = position;
            _hasLastMouse = true;

            // 오른쪽 버튼은 복제 배치 취소(CopyPlayer_HTY)에 쓰여 활동으로 치지 않는다.
            var pressed = mouse.leftButton.wasPressedThisFrame;
            if (moved || pressed) _activityTimer = MouseActivityShowSeconds;
            else if (_activityTimer > 0f) _activityTimer -= dt;
        }

        private void ResetActivity() {
            _activityTimer = 0f;
            _hasLastMouse = false;
        }

        private static bool DebugOverlayVisible() {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            return MotionTuningOverlay.IsVisible;
#else
            return false;
#endif
        }
    }
}
