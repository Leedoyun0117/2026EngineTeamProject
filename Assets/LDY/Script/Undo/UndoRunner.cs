using LDY.Audio;
using LDY.Audio.Core;
using LDY.Flow;
using LDY.Hud;
using LDY.Hud.Core;
using LDY.PlayerMotion;
using LDY.Rewind;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace LDY.Script {
    // Z 입력 → 안전한 이전 위치로 복귀(능력 되돌리기는 기능에서 제외했다).
    // 런타임에 한 번 만들어 씬을 넘어 남는다(씬·프리팹 수정 없음). 실행 순서를 늦춰 같은 프레임의 능력 입력이 먼저 기록되게 하고,
    // Z는 한 프레임 미뤄서 처리한다. 플레이어 몸은 LDY MotionReadouts로 얻는다(SkillManager가 없는 씬에서도 위치 복귀는 된다).
    [DefaultExecutionOrder(1000)]
    public sealed class UndoRunner : MonoBehaviour {
        private const float ToastSeconds = 1.6f;

        private readonly UndoPressQueue _queue = new UndoPressQueue();
        private readonly RewindTuning _tuning = RewindTuning.Default;
        private readonly SafeSpotSampler _sampler = new SafeSpotSampler();
        private readonly RewindCooldown _cooldown = new RewindCooldown();
        private SafeSpotBuffer _buffer;
        private Rigidbody2D _cachedBody;
        private PlayerInputLock _lock;
        private PlayerDeath _death;
        private AltModeController _alt;
        private bool _pendingStart = true;
        private bool _wasDying;
        private string _fallbackText;
        private float _fallbackUntil;


        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create() {
            if (FindFirstObjectByType<UndoRunner>() != null) return;
            var go = new GameObject("[LDY UndoRunner]");
            DontDestroyOnLoad(go);
            go.AddComponent<UndoRunner>();
            UndoDbg.Log("UndoRunner 생성됨");
        }

        private void Awake() {
            _buffer = new SafeSpotBuffer(_tuning.Capacity);
        }

        private void OnEnable() {
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDisable() {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode) {
            if (mode != LoadSceneMode.Single) return;
            ClearPosition();
            UndoDbg.Log($"씬 로드({scene.name}): 기록·버퍼 비움");
        }

        private void ClearPosition() {
            _queue.Reset();
            _buffer.Clear();
            _sampler.Reset();
            _cooldown.Reset();
            _cachedBody = null;
            _pendingStart = true;
        }

        private void Update() {

            var readout = MotionReadouts.Current;
            var body = readout != null ? readout.Body : null;
            if (body != _cachedBody) CachePlayer(body);

            var dying = _death != null && _death.IsDying;
            if (dying && !_wasDying) {
                _buffer.Clear();
                _pendingStart = true;
                UndoDbg.Log("사망 시작: 안전 위치 버퍼 비움");
            }

            _wasDying = dying;

            Sample(readout, dying);

            var keyboard = Keyboard.current;
            if (keyboard == null) return;

            var z = keyboard.zKey.wasPressedThisFrame;
            var ability = keyboard.cKey.isPressed || keyboard.rKey.wasPressedThisFrame || keyboard.qKey.wasPressedThisFrame ||
                          keyboard.eKey.wasPressedThisFrame || keyboard.fKey.wasPressedThisFrame || keyboard.tabKey.wasPressedThisFrame;
            if (z) UndoDbg.Log($"Z 입력 도달(능력 키 같은 프레임={ability}, 플레이어={(body != null ? body.name : "없음")})");

            var pendingBefore = _queue.Pending;
            if (!_queue.Step(z, ability)) {
                if (z && ability) UndoDbg.Log("Z 버림: 같은 프레임에 능력 키가 눌렸다");
                else if (pendingBefore && ability) UndoDbg.Log("Z 버림: 처리 프레임에 능력 키가 눌렸다");
                return;
            }

            Fire(readout, dying);
        }

        private void CachePlayer(Rigidbody2D body) {
            _cachedBody = body;
            _lock = body != null ? (body.GetComponentInParent<PlayerInputLock>() ?? body.GetComponentInChildren<PlayerInputLock>(true)) : null;
            _death = body != null ? (body.GetComponentInParent<PlayerDeath>() ?? body.GetComponentInChildren<PlayerDeath>(true) ?? FindFirstObjectByType<PlayerDeath>()) : null;
            _alt = body != null ? (body.GetComponentInParent<AltModeController>() ?? body.GetComponentInChildren<AltModeController>(true)) : null;
            UndoDbg.Log(body != null
                ? $"플레이어 몸 확인: {body.name} (InputLock={_lock != null}, Death={_death != null}, Alt={_alt != null})"
                : "플레이어 몸 없음(MotionReadouts.Current 비어 있음)");
        }

        // ── 안전 위치 기록 ──────────────────────────────────────────────

        private void Sample(IMotionReadout readout, bool dying) {
            if (readout == null || readout.Body == null) return;

            var now = Time.time;
            var flow = SceneFlow.Instance;
            if (_pendingStart) {
                if (dying || (flow != null && flow.IsBusy)) return;
                var pos = readout.Body.position;
                _buffer.Add(new SafeSpot(now, pos.x, pos.y));
                _pendingStart = false;
                UndoDbg.Log($"시작 위치를 버퍼 첫 항목으로 기록: ({pos.x:0.00}, {pos.y:0.00})");
                return;
            }

            if (!_sampler.Due(now, _tuning.SampleInterval)) return;
            _sampler.Mark(now);

            var alt = _alt != null && _alt.Phase != AltPhase.Normal;
            var facts = RewindWorld.Read(readout, _tuning, alt, dying, IsInputLocked(), IsFrozen());
            if (!SafeSpotRules.CanRecord(_tuning, facts)) return;

            var p = readout.Body.position;
            _buffer.Add(new SafeSpot(now, p.x, p.y));
        }

        private bool IsInputLocked() => _lock != null && _lock.Lock.IsLocked;

        private static bool IsFrozen() => TimeFreeze.IsFrozen || Time.timeScale <= 0f;

        // ── Z 실행 ─────────────────────────────────────────────────────

        private void Fire(IMotionReadout readout, bool dying) {
            var flow = SceneFlow.Instance;
            var menu = PauseMenu.Instance;
            var context = new RewindContext(
                readout != null && readout.Body != null,
                menu != null && (menu.IsOpen || menu.HoldsRestart),
                flow != null && flow.IsBusy,
                IsInputLocked(),
                dying,
                IsFrozen());

            var block = RewindGate.Evaluate(context);
            if (block != RewindBlock.None) {
                var feedback = RewindGate.FeedbackFor(block);
                UndoDbg.Log($"Z 막힘: {block} (소리={feedback.Sound}, 안내={feedback.Toast ?? "없음"})");
                if (feedback.Sound) Deny(feedback.Toast);
                return;
            }

            // Z는 안전한 이전 위치로 복귀만 한다. 능력 되돌리기(UndoService/UndoExecutors/UndoLedger)는 사용 안 함.
            RewindPosition(readout.Body);
        }

        private void RewindPosition(Rigidbody2D body) {
            var now = Time.time;
            if (!_cooldown.Ready(now)) {
                UndoDbg.Log("위치 복귀 쿨다운 중");
                SfxPlayer.Play(UndoSounds.Denied);
                return;
            }

            var pos = body.position;
            var result = SafeSpotSelector.Pick(_buffer, now, pos.x, pos.y, _tuning,
                spot => RewindWorld.IsDestinationFree(body, spot, _tuning), out var spotChosen);
            UndoDbg.Log($"위치 복귀 후보 선택: {result} (버퍼 {_buffer.Count}개)");
            if (result != PickResult.Found) {
                Deny(RewindGate.MessageFor(result));
                return;
            }

            RewindWorld.Warp(body, spotChosen);
            _buffer.ResetTo(new SafeSpot(now, spotChosen.X, spotChosen.Y));
            _sampler.Mark(now);
            _cooldown.Use(now, _tuning.Cooldown);
            SfxPlayer.Play(UndoSounds.Rewound);
            UndoDbg.Log($"위치 복귀: ({pos.x:0.00}, {pos.y:0.00}) → ({spotChosen.X:0.00}, {spotChosen.Y:0.00})");
        }

        private void Deny(string toast) {
            SfxPlayer.Play(UndoSounds.Denied);
            if (string.IsNullOrEmpty(toast)) return;

            var toasts = FindFirstObjectByType<HudToasts>();
            if (toasts != null) {
                toasts.Push(ToastKind.Warning, toast);
                return;
            }

            // HUD가 씬에 없을 때(에디터·개발 빌드): 화면 위쪽에 잠깐 글자로 보여 "아무 반응 없음"을 막는다.
            UndoDbg.Log($"HudToasts 없음 → 임시 글자로 표시: {toast}");
            _fallbackText = toast;
            _fallbackUntil = Time.unscaledTime + ToastSeconds;
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private void OnGUI() {
            if (string.IsNullOrEmpty(_fallbackText) || Time.unscaledTime > _fallbackUntil) return;
            var style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 20 };
            GUI.Label(new Rect(0f, 20f, Screen.width, 40f), _fallbackText, style);
        }
#endif

    }

    // 효과음 자리. 새 소리 파일이 생기면 여기 몇 줄만 바꾼다(SoundBank 재빌드가 필요한 새 SfxKey는 만들지 않았다).
    internal static class UndoSounds {
        public const SfxKey Done = SfxKey.AbilityTab;     // 사용 안 함(능력 되돌리기 성공용)
        public const SfxKey Rewound = SfxKey.AltReturn;   // 위치 복귀 성공
        public const SfxKey Denied = SfxKey.MenuClick;    // 거부
    }
}
