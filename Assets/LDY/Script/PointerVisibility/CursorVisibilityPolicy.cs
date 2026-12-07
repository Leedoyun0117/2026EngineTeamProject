using LDY.Flow;
using LDY.StageSelect;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
using LDY.PlayerMotion;
#endif

namespace LDY.Script {
    // OS 포인터(Cursor.visible)를 화면 상태에 맞춰 표시/숨김. 런타임 1회 생성 + 씬 유지
    // 판단은 다른 코드 상태(일시정지 창, Alt 단계, 스테이지 선택, 스테이지 진행) 읽기만
    // lockState 손대지 말 것: Confined/Locked는 Alt+클릭 위치 계산(MouseWorldPointer, MonitorPointerSource)을 깨뜨릴 수 있음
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

        // 톱니 버튼 누를 수 있게 마우스 활동 후 잠깐 표시(unscaled 초)
        private const float MouseActivityShowSeconds = 2.5f;

        // 복제 플레이어처럼 나중에 생기는 것도 잡으려고 주기적 재탐색
        private const float RescanInterval = 0.5f;

        // 미세한 떨림 무시용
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

        // 우선순위 순. Alt 중엔 커서 캐릭터가 마우스 위치에 그려져서 OS 포인터 숨김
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

        // 포커스 복귀 시 OS가 바꿔 놨을 수 있어서 재적용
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

        // 포커스 없을 땐 OS가 포인터를 다뤄서 활동으로 안 침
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

            // 오른쪽 버튼은 복제 배치 취소(CopyPlayer_HTY)용이라 활동에서 제외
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
