using LDY.Audio;
using LDY.Audio.Core;
using LDY.PlayerLocate;
using UnityEngine;

namespace LDY.Script {
    // StagePlayerAnimBootstrap이 플레이어 루트에 런타임 부착(프리팹 수정 없음)
    // 접지 + 수평 속도 > MoveThreshold일 때 재생, 멈추거나 공중이면 FadeOutSeconds 동안 감소
    // 복사 플레이어가 같이 걸어도 소리 겹침 방지로 본체(PrimaryPlayerLocator 기준)만
    // 볼륨은 SoundBank MoveLoop 엔트리 volume(기본 0.4)
    [DisallowMultipleComponent]
    public sealed class PlayerMoveLoop : MonoBehaviour {
        private const float MoveThreshold = 0.1f;
        private const float FadeInSeconds = 0.05f;
        private const float FadeOutSeconds = 0.1f;
        private const float PrimaryRefreshSeconds = 0.5f;
        private const float DbgSeconds = 0.5f;

        // 이동 사운드.mp3(38.1초) ffmpeg 측정: 앞 무음 0.42초, 26초 이후는 1.4~1.8초 무음 반복 빈 구간
        // 0.40초 시작 → 26.45초(마지막 걸음 뒤 약 0.45초)에서 0.40초로 루프 → 걸음 간격 0.5~0.6초 유지
        private const float ClipStart = 0.40f;
        private const float ClipLoopEnd = 26.45f;

        // 원본이 매우 작음(걸음 피크 중앙값 -25dB, 평균 -48dB, 다른 효과음보다 30dB 이상 작음). AudioSource.volume 상한이 1이라
        // 필터로 +8dB(×2.5). 실제 크기 조절은 SoundBank MoveLoop volume(0.4)으로
        private const float ClipBoost = 2.5f;

        private IPlayerMotionSource _motion;
        private SfxLoop _loop;
        private bool _unavailable;
        private bool _isPrimary = true;
        private float _primaryRefresh;
        private float _dbgClock;
        private bool _dbgWasMoving;

        private void Start() {
            _motion = GetComponent<IPlayerMotionSource>();
            if (_motion == null) {
                Debug.LogWarning("[PlayerMoveLoop] IPlayerMotionSource가 없어 이동 사운드를 끈다", this);
                enabled = false;
            }
        }

        private void Update() {
            if (_motion == null || _unavailable)
                return;

            RefreshPrimary(Time.unscaledDeltaTime);
            var moving = _isPrimary && LoopGain.IsMoving(_motion.IsGrounded, _motion.Velocity.x, MoveThreshold);
            if (_loop == null) {
                if (!moving)
                    return;

                _loop = SfxLoop.Create(SfxKey.MoveLoop, this);
                if (_loop == null) {
                    _unavailable = true;
                    return;
                }

                _loop.FadeIn = FadeInSeconds;
                _loop.FadeOut = FadeOutSeconds;
                _loop.StartTime = ClipStart;
                _loop.LoopEnd = ClipLoopEnd;
                _loop.Boost = ClipBoost;
            }

            _loop.transform.position = transform.position;
            _loop.Active = moving;
            DbgState(moving);
        }

        // 걷기 시작·멈춤 순간 + 걷는 동안 0.5초마다 한 줄
        [System.Diagnostics.Conditional("UNITY_EDITOR"), System.Diagnostics.Conditional("DEVELOPMENT_BUILD")]
        private void DbgState(bool moving) {
            var changed = moving != _dbgWasMoving;
            _dbgWasMoving = moving;
            _dbgClock -= Time.unscaledDeltaTime;
            if (!changed && (!moving || _dbgClock > 0f))
                return;

            _dbgClock = DbgSeconds;
            var v = _motion.Velocity;
            Debug.Log($"[SfxDbg] MoveLoop 접지={(_motion.IsGrounded ? "O" : "X")} 속도x={v.x:0.00} 본체={(_isPrimary ? "O" : "X")} 이동={(moving ? "O" : "X")} {_loop.DebugState}");
        }

        private void RefreshPrimary(float deltaTime) {
            _primaryRefresh -= deltaTime;
            if (_primaryRefresh > 0f)
                return;

            _primaryRefresh = PrimaryRefreshSeconds;
            _isPrimary = PrimaryPlayerLocator.IsPrimary(gameObject);
        }

        // 사망 등으로 꺼지면 즉시 페이드아웃
        private void OnDisable() {
            if (_loop != null)
                _loop.Active = false;
        }

        private void OnDestroy() {
            if (_loop != null)
                _loop.Release();
            _loop = null;
        }
    }
}
