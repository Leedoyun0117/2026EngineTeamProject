using System;
using LDY.Ending.Core;
using LDY.Flow;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LDY.Ending {
    // 엔딩 한 번을 돌리는 진행자. 진행(EndingRun) · 화면(EndingCanvas) · 입력(EndingSkipInput) · 잠금(EndingGameLock)을 잇기만 한다.
    // 흐름: 재생 → 끝(또는 건너뛰기 후 암전) → 시청 표시 → 검은 화면 유지한 채 선택 화면 복귀 요청 → 새 씬이 열리면 정리.
    // 어디서든 예외가 나면 남은 연출을 버리고 같은 복귀 경로로 간다. 진행 기록은 건드리지 않는다.
    internal sealed class EndingDirector : MonoBehaviour {
        // 복귀 요청이 거절될 때(로더가 바쁨) 다시 시도하는 최대 시간, 요청 뒤 새 씬을 기다리는 최대 시간(초, 실제 시간)
        private const float ReturnRetrySeconds = 5f;
        private const float LoadTimeoutSeconds = 20f;

        private enum Stage {
            Playing,
            Returning
        }

        private SceneFlow _flow;
        private EndingRun _run;
        private EndingCanvas _view;
        private EndingGameLock _lock;
        private Stage _stage;
        private bool _returnRequested;
        private float _returnWaited;
        private bool _cleaned;

        public static EndingDirector Current { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Current = null;

        // 시작하지 못하면 null(호출한 쪽이 선택 화면 복귀로 폴백한다).
        public static EndingDirector Begin(SceneFlow flow, EndingSettings settings, float delaySeconds, bool preview) {
            if (Current != null || settings == null) return null;
            var go = new GameObject("[LDY Ending]");
            DontDestroyOnLoad(go);
            var director = go.AddComponent<EndingDirector>();
            try {
                director.Setup(flow, settings, delaySeconds, preview);
                return director;
            }
            catch (Exception e) {
                Debug.LogException(e);
                director.Cleanup();
                Destroy(go);
                return null;
            }
        }

        private void Setup(SceneFlow flow, EndingSettings settings, float delaySeconds, bool preview) {
            Current = this;
            _flow = flow;
            var skin = EndingSprites.Skin(flow);
            if (skin == null) throw new InvalidOperationException("[Ending] UiSkin을 찾지 못했다(FlowSettings).");
            if (settings.script == null) Debug.LogWarning("[Ending] EndingSettings.script가 비어 글 없이 재생한다.");

            var cleared = EndingRecords.ClearedCount(flow);
            var icons = EndingLook.IconCount(cleared, settings.maxIcons);
            var iconSprite = EndingSprites.FileIcon(settings, skin);
            var character = EndingSprites.Character(settings);

            _lock = new EndingGameLock();
            _lock.Acquire();
            _view = new EndingCanvas(transform, settings, settings.script, skin, iconSprite, character, icons);
            _run = new EndingRun(settings.BuildTimeline(Mathf.Max(0f, delaySeconds)), settings.skipHoldSeconds);
            _view.Apply(_run.Frame, _run.Skip.Progress, _run.CanSkip);
            SceneManager.sceneLoaded += HandleSceneLoaded;
            Debug.Log($"[Ending] 시작{(preview ? "(Preview)" : "")}: 클리어 {cleared}개 → 아이콘 {icons}개, " +
                      $"길이 {_run.Timeline.Total:0.0}s, 아이콘 그림={(iconSprite != null ? iconSprite.name : "없음")}, " +
                      $"캐릭터 그림={(character != null ? character.name : "없음")}, 이전 시청={EndingSeen.Value}");
        }

        private void Update() {
            try {
                if (_stage == Stage.Playing) TickPlaying();
                else TickReturning(Time.unscaledDeltaTime);
            }
            catch (Exception e) {
                Debug.LogException(e);
                Abort();
            }
        }

        private void LateUpdate() => _lock?.HoldPointerHidden();

        private void TickPlaying() {
            _run.Tick(Time.unscaledDeltaTime, EndingSkipInput.Pressed());
            _view.Apply(_run.Frame, _run.Skip.Progress, _run.CanSkip);
            if (!_run.Finished) return;
            EndingSeen.Mark();
            Debug.Log($"[Ending] 끝{(_run.Skipped ? "(건너뜀)" : "")}. 시청 기록 {EndingSeen.Key}=1, 선택 화면으로 간다.");
            BeginReturn();
        }

        // 남은 연출 없이 검게 덮고 복귀한다(예외 경로). 시청 기록은 남기지 않는다.
        private void Abort() {
            if (_stage == Stage.Returning) {
                Close();
                return;
            }

            Debug.LogWarning("[Ending] 오류로 엔딩을 끊고 선택 화면으로 간다.");
            try {
                _view?.ShowBlack();
            }
            catch (Exception e) {
                Debug.LogException(e);
            }

            BeginReturn();
        }

        private void BeginReturn() {
            _view?.ShowBlack();
            _stage = Stage.Returning;
            _returnWaited = 0f;
            TickReturning(0f);
        }

        // 화면은 검게 덮인 채다. 로딩 창(정렬 1000)은 이 오버레이(960) 위에 그려진다.
        private void TickReturning(float dt) {
            if (_flow == null) {
                Close();
                return;
            }

            _returnWaited += dt;
            if (_returnRequested) {
                if (_returnWaited <= LoadTimeoutSeconds) return;
                Debug.LogWarning("[Ending] 선택 화면이 열리지 않아 오버레이를 걷는다.");
                Close();
                return;
            }

            if (_flow.ReturnToSelect()) {
                _returnRequested = true;
                _returnWaited = 0f;
                return;
            }

            if (_returnWaited <= ReturnRetrySeconds) return;
            Debug.LogWarning("[Ending] 선택 화면 복귀 요청이 계속 거절돼 이 씬에 머문다.");
            Close();
        }

        // 복귀를 요청한 뒤 열린 씬만 끝으로 친다(Preview 중 재시작 등으로 다른 씬이 열려도 연출은 이어진다).
        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode) {
            if (mode == LoadSceneMode.Single && _returnRequested) Close();
        }

        private void Close() {
            Cleanup();
            Destroy(gameObject);
        }

        private void Cleanup() {
            if (_cleaned) return;
            _cleaned = true;
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            _lock?.Release();
            if (Current == this) Current = null;
        }

        private void OnDestroy() => Cleanup();
    }
}
