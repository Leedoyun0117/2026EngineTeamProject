using System.Collections;
using LDY.Audio;
using LDY.Audio.Core;
using LDY.Death;
using LDY.Flow.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LDY.Flow {
    // 선택 화면 → 스테이지 → 클리어/종료 → 선택 화면. 스테이지 씬을 바로 실행해도 동작
    public sealed class SceneFlow : MonoBehaviour, IStageRestarter {
        private readonly StageSession _session = new StageSession();
        private readonly StageEndGate _end = new StageEndGate();
        private FlowSettings _settings;
        private SceneLoadRunner _loader;
        private ConflictingManagers _managers;
        private string _pendingStageId;
        private string _loadFailureId;
        private bool _sceneEventHandled;
        private ClearNodeWindow _clearWindow;
        private ScreenFlash _flash;
        private bool _transitioning;
        private IEndingEntry _ending;

        public static SceneFlow Instance { get; private set; }

        // 마지막 스테이지 클리어 후 진입점. 등록된 엔딩(EndingEntries.Factory)이 없거나 null이면 기본(선택 화면 복귀)
        public IEndingEntry Ending {
            get => _ending ??= EndingEntries.Create(this);
            set => _ending = value;
        }

        public StageCatalog Catalog => _settings.catalog;
        public UiSkin Skin => _settings.skin;
        public ProgressService Progress { get; private set; }
        public string CurrentStageId => _session.StageId;
        public string LastStageId { get; private set; }

        // 다른 스테이지 진입이나 타이틀 이동 시 초기화
        public string LastClearedId { get; private set; }
        // 씬 로딩 중 or 클리어 노드 연출 중. 일시정지·빠른 재시작·사망 재시작·클리어 재처리 전부 이걸로 차단
        public bool IsBusy => _loader.IsBusy || _transitioning;

        // Backspace 빠른 재시작 필요 홀드 시간(초)
        public float QuickRestartHoldSeconds => _settings.quickRestartHoldSeconds;

        // 이보다 짧게 스친 Backspace엔 로딩 창 안 띄움(초)
        public float QuickRestartShowDelaySeconds => _settings.quickRestartShowDelaySeconds;

        public LoadingWindow Loading => _loader.Window;

        // 브라운관 TV 재시작 연출. 없으면 null
        public TvScreen Tv => _loader.Tv;

        // 새 세션 시작 시 0, 시도가 끝나도 값 유지(기록 저장용)
        // 진행은 StageTimerHud 담당: 일시정지·TimeFreeze·전환 중엔 멈춤
        // StageTimer가 LDY.Flow.Core 소속이라 Assembly-CSharp에선 안 보임 → 아래 창구만 공개
        internal StageTimer Clock { get; } = new StageTimer();

        // 외부 어셈블리(StageTimerHud 등)용, 기본 타입만 노출
        public double ClockSeconds => Clock.Elapsed;
        public long ClockTenths => StageTimeFormat.Tenths(Clock.Elapsed);
        public string ClockText => StageTimeFormat.Format(Clock.Elapsed);
        public bool TickClock(float deltaSeconds, bool running) => Clock.Tick(deltaSeconds, running);

        // 사망 직후 ~ 새 씬 열릴 때까지
        public bool StageEnding => _end.Claimed != StageEnd.None;

        // 일시정지 메뉴가 스테이지 씬에서만 열리는 기준(ESC 처리는 그쪽)
        public bool InStage => _session.IsActive;

        public void Initialize(FlowSettings settings, ProgressService progress, SceneLoadRunner loader,
            ClearNodeWindow clearWindow = null, ScreenFlash flash = null) {
            Instance = this;
            _clearWindow = clearWindow;
            _flash = flash;
            _settings = settings;
            Progress = progress;
            _loader = loader;
            FlowDbg.Log($"Initialize 설정값: loadingMin={settings.loadingMinSeconds}, restartDelay={settings.restartDelaySeconds}, " +
                        $"tv(off/on/hold)={settings.tvOffSeconds}/{settings.tvOnSeconds}/{settings.tvBlackHoldSeconds}, " +
                        $"uiSlide={settings.uiSlideSeconds}s/{settings.uiSlidePixels}px, quickRestart={settings.quickRestartHoldSeconds}/{settings.quickRestartShowDelaySeconds}, " +
                        $"clear(auto/node/skipArm/flash/wait/arrivalTv)={settings.clearAutoAdvance}/{settings.clearNodeSeconds}/{settings.clearSkipArmSeconds}/{settings.clearFlashSeconds}/{settings.clearPreloadWaitSeconds}/{settings.clearArrivalTv}, 도착노드={settings.clearArrivalNode}/{settings.clearArrivalNodeSeconds}s, 플래시색={ColorUtility.ToHtmlStringRGB(settings.clearFlashColor)}, 로딩슬라이드={settings.loadingSlide}, " +
                        $"노드창={(clearWindow != null ? "있음" : "없음")}, flash={(flash != null ? "있음" : "없음")}, tv={(loader.Tv != null ? "있음" : "없음")}");
            _managers = new ConflictingManagers(settings.conflictingManagerTypes, settings.similarManagerHint);
            SceneManager.sceneLoaded += HandleSceneLoaded;
            StageSignals.Cleared += HandleCleared;
            StageSignals.PlayerLost += HandlePlayerLost;
        }

        private void OnDestroy() {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            StageSignals.Cleared -= HandleCleared;
            StageSignals.PlayerLost -= HandlePlayerLost;
            ClearTransitionSignals.Set(false);
            if (Instance == this) Instance = null;
        }

        public StageStatus StatusOf(string id) {
            var index = Catalog.IndexOf(id);
            return index < 0 ? StageStatus.NotReady : UnlockPolicy.StatusOf(Catalog.Slots(), index, Progress.Model);
        }

        public bool TryEnterStage(string id) {
            var entry = Catalog.Find(id);
            var status = StatusOf(id);
            if (entry == null || (status != StageStatus.Open && status != StageStatus.Cleared)) return false;
            if (!_loader.Load(entry.scenePath, entry.fileName + " 실행 중...")) return false;
            SfxPlayer.Play(SfxKey.StageRun);
            _pendingStageId = id;
            LastStageId = id;
            LastClearedId = null;
            return true;
        }

        public bool ReturnToSelect(float delay = 0f) =>
            _loader.Load(_settings.selectScenePath, "스테이지 선택.exe 실행 중...", delay);

        public bool ReturnToTitle() {
            if (!_loader.Load(_settings.titleScenePath, "타이틀.exe 실행 중...")) return false;
            LastClearedId = null;
            return true;
        }

        public void ReloadProgress() => Progress.Reload();

        // 진입 실패로 선택 화면에 돌아왔으면 그 id를 1회 반환(선택 화면이 안내 창 표시)
        public bool TryTakeLoadFailure(out string stageId) {
            stageId = _loadFailureId;
            _loadFailureId = null;
            return stageId != null;
        }

        // 에디터에서 스테이지 씬 바로 Play하면 로드 이벤트를 놓칠 수 있어서 첫 프레임에 뒤늦게 1회 판정
        private void Start() {
            var scene = SceneManager.GetActiveScene();
            var run = SceneCatchUp.ShouldRun(_sceneEventHandled, _session.IsActive, IsBusy, _pendingStageId != null,
                scene.path, _settings.selectScenePath, _settings.titleScenePath);
            Debug.Log($"[PauseDbg] catch-up: 씬={scene.name}, 로드 이벤트 처리됨={_sceneEventHandled}, 실행={run}");
            if (run) EvaluateScene(scene, "catch-up");
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode) {
            if (mode != LoadSceneMode.Single) return;
            _sceneEventHandled = true;
            EvaluateScene(scene, "sceneLoaded");
        }

        // 로드 이벤트와 뒤늦은 판정이 같은 규칙을 쓰도록 한 곳에 모음
        private void EvaluateScene(Scene scene, string source) {
            _end.Reset();
            var requested = _pendingStageId != null;
            var entry = requested ? Catalog.Find(_pendingStageId) : StandaloneEntry(scene);
            var id = entry != null ? entry.id : RootId(scene);
            _pendingStageId = null;
            if (entry != null && entry.UsesSubRoot && !SubStageLoader.Prepare(scene, entry, Catalog, requested, _managers) &&
                requested) {
                FailBackToSelect(entry.id);
                Debug.Log($"[PauseDbg] {source}: 씬={scene.name}, stageId={id ?? "(null)"}, InStage={InStage} (하위 스테이지 준비 실패)");
                return;
            }

            if (string.IsNullOrEmpty(id)) {
                _session.End();
                Debug.Log($"[PauseDbg] {source}: 씬={scene.name}, stageId=(없음), InStage={InStage}, requested={requested}");
                return;
            }

            _session.Begin(id);
            Clock.Reset();
            Debug.Log($"[PauseDbg] {source}: 씬={scene.name}, stageId={id}, InStage={InStage}, requested={requested}");
        }

        // 다중 스테이지 루트 못 찾음 → 멈추지 않고 선택 화면 복귀
        private void FailBackToSelect(string stageId) {
            _session.End();
            _loadFailureId = stageId;
            StartCoroutine(ReturnToSelectWhenIdle());
        }

        // sceneLoaded 시점엔 로더가 아직 바빠서 Load가 거절됨 → 끝난 뒤 열기
        private IEnumerator ReturnToSelectWhenIdle() {
            while (IsBusy) yield return null;
            if (!ReturnToSelect()) Debug.LogWarning("[Flow] 선택 화면을 열 수 없어 이 씬에 머문다.");
        }

        // 바로 실행한 씬: StageRoot id → 씬 단일 항목 → 켜진 다중 스테이지 루트 순으로 탐색
        private StageEntry StandaloneEntry(Scene scene) {
            var rootId = RootId(scene);
            if (rootId != null) return Catalog.Find(rootId);
            return Catalog.FindWholeScene(scene.path) ?? SubStageLoader.DetectActive(scene, Catalog);
        }

        private static string RootId(Scene scene) =>
            StageRoot.Current != null && StageRoot.Current.gameObject.scene == scene ? StageRoot.Current.StageId : null;

        // RecordClear는 동기라 전환 요청보다 먼저 끝남. 기록 규칙(session.Elapsed)은 그대로
        // 골에 계속 닿아 신호가 여러 번 와도 IsBusy + StageEndGate 이중으로 차단
        private void HandleCleared() {
            FlowDbg.Log($"HandleCleared 진입 IsBusy={IsBusy}, claimed={_end.Claimed}, 세션={(_session.IsActive ? _session.StageId : "(없음)")}, 카탈로그에 있음={(_session.IsActive && Catalog.Find(_session.StageId) != null)}");
            if (IsBusy || !_end.TryClaim(StageEnd.Cleared)) return;
            SfxPlayer.Play(SfxKey.FileClear);
            string clearedId = null;
            if (_session.IsActive && Catalog.Find(_session.StageId) != null) {
                clearedId = _session.StageId;
                var seconds = _session.Elapsed;
                var improved = Progress.RecordClear(clearedId, seconds);
                LastStageId = clearedId;
                LastClearedId = clearedId;
                Debug.Log($"[Flow] {clearedId} 클리어 {StageNaming.FormatTime(seconds)}{(improved ? " (최고 기록)" : "")}");
            }
            else {
                Debug.Log("[Flow] 카탈로그에 없는 씬에서 골 도착. 기록 없이 선택 화면으로 간다.");
            }

            _session.End();
            if (IsFinalStage(clearedId)) {
                EnterEnding(clearedId);
                return;
            }

            var next = DecideNext(clearedId);
            if (next.Advances) {
                // 연출 시작 시점에 다음 씬을 백그라운드 미리 로드(활성화는 연출 끝난 뒤)
                var entry = Catalog.Entries[next.NextIndex];
                var preload = _loader.BeginPreload(entry.scenePath);
                FlowDbg.Log($"BeginPreload {entry.id} path={entry.scenePath} → {(preload != null ? "성공" : "null(선택 화면 폴백)")}");
                if (preload != null) {
                    StartCoroutine(PlayClearTransition(clearedId, entry, preload));
                    return;
                }

                Debug.LogWarning($"[Flow] {entry.id}을(를) 미리 열지 못해 선택 화면으로 간다.");
            }

            ReturnToSelectAfterClear();
        }

        private bool IsFinalStage(string clearedId) =>
            clearedId != null && NextStageRule.IsFinal(Catalog.Slots(), Catalog.IndexOf(clearedId));

        // 엔딩 진입 실패·예외 시에도 흐름이 멈추지 않게 선택 화면 복귀
        private void EnterEnding(string clearedId) {
            var ending = Ending;
            Debug.Log($"[Flow] 마지막 스테이지 {clearedId} 클리어 → 엔딩 진입({ending.GetType().Name})");
            try {
                if (ending.Enter(clearedId, _settings.clearReturnDelaySeconds)) return;
                Debug.LogWarning("[Flow] 엔딩 진입이 시작되지 않아 선택 화면으로 간다.");
            }
            catch (System.Exception e) {
                Debug.LogException(e);
            }

            ReturnToSelectAfterClear();
        }

        private void ReturnToSelectAfterClear() {
            if (ReturnToSelect(_settings.clearReturnDelaySeconds)) return;
            _end.Reset();
            Debug.LogWarning("[Flow] 선택 화면을 열 수 없어 이 씬에 머문다.");
        }

        // 기록 저장 후 호출해야 함(방금 기록으로 다음 칸 해금 판단). 안 이어 가는 이유는 로그로
        private NextStageDecision DecideNext(string clearedId) {
            FlowDbg.Log($"DecideNext clearedId={clearedId ?? "(null)"}, clearAutoAdvance={_settings.clearAutoAdvance}, 노드창={(_clearWindow != null ? "있음" : "없음")}, 연출={_settings.clearNodeSeconds}s, 번쩍임={_settings.clearFlashSeconds}s, 대기임계={_settings.clearPreloadWaitSeconds}s");
            if (!_settings.clearAutoAdvance || _clearWindow == null)
                return new NextStageDecision(NextStageReason.NotInCatalog, -1);
            var decision = NextStageRule.Decide(Catalog.Slots(), clearedId != null ? Catalog.IndexOf(clearedId) : -1,
                Progress.Model);
            FlowDbg.Log($"DecideNext 결과 reason={decision.Reason}, nextIndex={decision.NextIndex}");
            if (!decision.Advances) Debug.Log($"[Flow] 다음 스테이지로 이어 가지 않는다({decision.Reason}). 선택 화면으로 간다.");
            return decision;
        }

        // 골 도착 → (기록 저장 완료) → 노드 이동 연출(+다음 씬 미리 로드) → [미리 로드 늦으면 대기] →
        // 흰 번쩍임 → 최대 밝기 순간에 노드 창 닫고 씬 활성화 → 번쩍임 감소와 함께 새 스테이지
        // 이 경로엔 로딩 창·TV 미사용(미리 로드 대기가 0.3초 넘을 때만 로딩 창)
        // 연출 중 IsBusy라 일시정지·재시작 차단, 플레이어 입력은 ClearTransitionSignals 구독 쪽이 잠금
        // timeScale은 안 멈춤. 대기는 전부 unscaled라 timeScale 0이어도 진행
        private IEnumerator PlayClearTransition(string clearedId, StageEntry next, ScenePreload preload) {
            _transitioning = true;
            ClearTransitionSignals.Set(true);
            _clearWindow.Play(BuildNodeView(clearedId, next), _settings.clearNodeSeconds, _settings.clearSkipArmSeconds);
            FlowDbg.Log($"노드 연출 시작 {clearedId}→{next.id}, playing={_clearWindow.IsPlaying}, preload={preload.Progress:0.00}");
            while (_clearWindow.IsPlaying) yield return null;
            FlowDbg.Log($"노드 연출 끝(건너뜀={_clearWindow.Skipped}), 미리 로드 준비={preload.Ready} ({preload.Progress:0.00})");

            // 미리 로드 대기. 임계값 넘을 때만 로딩 창 표시(번쩍임 전이라 가려지지 않음)
            var waited = 0f;
            var loadingShown = false;
            while (!preload.Ready) {
                waited += Time.unscaledDeltaTime;
                if (!loadingShown && waited > _settings.clearPreloadWaitSeconds) {
                    loadingShown = true;
                    Loading.Show(next.fileName + " 실행 중...", preload.Progress);
                }

                if (loadingShown) Loading.SetProgress(preload.Progress);
                yield return null;
            }

            FlowDbg.Log($"번쩍임 시작 flash={(_flash != null ? "있음" : "없음")}, 로딩창 표시={loadingShown}, 기다린 시간={waited:0.00}s");
            if (_flash != null) {
                _flash.Rise(_settings.clearFlashSeconds);
                while (!_flash.AtPeak) yield return null;
                FlowDbg.Log("번쩍임 정점 도달 → 활성화");
            }

            // 최대 밝기 순간: 창 정리 후 씬 활성화. 활성화 시 sceneLoaded → EvaluateScene으로 세션·타이머(0부터) 시작
            if (loadingShown) Loading.Hide();
            _clearWindow.Stop();
            Time.timeScale = 1f;
            // 흰 화면 아래에 TV를 꺼진 상태로 깔아 둠(안 보임). 새 장면 렌더 후 TV 켜짐과 번쩍임 하강을 동시에 시작
            var arrival = _settings.clearArrivalTv && Tv != null;
            if (arrival) Tv.SnapClose();
            _pendingStageId = next.id;
            LastStageId = next.id;
            LastClearedId = null;
            Debug.Log($"[Flow] 미리 연 {next.id} 활성화(sceneLoaded 로그가 이 줄 뒤에 나와야 한다)");
            preload.Activate();
            while (!preload.IsDone) yield return null;

            // 새 씬 첫 Update + 렌더 1회 후에 하강 시작 - 활성화로 멈췄던 프레임이 알파 변화를 먹어 버리는 것 방지
            yield return null;
            yield return new WaitForEndOfFrame();
            FlowDbg.Log($"활성화 완료 isDone={preload.IsDone}, 새 장면 렌더됨, 세션={(_session.IsActive ? _session.StageId : "(없음)")}, 도착 TV={arrival}");
            if (arrival) Tv.Open();
            if (_flash != null) _flash.Release();

            // 도착 연출 끝날 때까지 IsBusy·입력 잠금 유지. 타이머는 IsBusy·TV 켜짐 조건이라 그 뒤부터 0에서 시작
            var arrivalWaited = 0f;
            while ((arrival && !Tv.IsOpen) || (_flash != null && _flash.IsActive)) {
                arrivalWaited += Time.unscaledDeltaTime;
                if (arrivalWaited > ArrivalTimeoutSeconds) {
                    Debug.LogWarning("[Flow] 도착 연출이 너무 오래 걸려 강제로 끝낸다.");
                    if (arrival) Tv.SnapOpen();
                    if (_flash != null) _flash.Cancel();
                    break;
                }

                yield return null;
            }

            FlowDbg.Log($"도착 연출 끝({arrivalWaited:0.00}s)");

            // 번쩍임·TV 켜짐 직후 새 노드 점등 창 표시. 머무는 동안 IsBusy·입력 잠금 유지,
            // 창이 올라가기 시작할 때 둘 다 해제. 타이머는 IsBusy 해제 후부터 0에서 흐름(세션 시작 때 이미 0으로 리셋)
            // 자동 이동 코루틴에서만 도달하는 경로라 선택 화면 진입·재시작에선 안 뜸
            if (_settings.clearArrivalNode && _clearWindow != null && _settings.clearArrivalNodeSeconds > 0f) {
                _clearWindow.PlayArrival(BuildArrivalView(next), ArrivalName(next), _settings.clearArrivalNodeSeconds,
                    _settings.clearSkipArmSeconds);
                FlowDbg.Log($"도착 노드 창 시작 {next.id}, 머무름={_settings.clearArrivalNodeSeconds}s");
                var holdWaited = 0f;
                while (_clearWindow.ArrivalHolding) {
                    holdWaited += Time.unscaledDeltaTime;
                    if (holdWaited > _settings.clearArrivalNodeSeconds + ArrivalTimeoutSeconds) {
                        Debug.LogWarning("[Flow] 도착 노드 창이 너무 오래 걸려 강제로 닫는다.");
                        _clearWindow.Stop();
                        break;
                    }

                    yield return null;
                }

                FlowDbg.Log($"도착 노드 창 올라가기 시작({holdWaited:0.00}s, 건너뜀={_clearWindow.Skipped})");
            }

            FlowDbg.Log("IsBusy·입력 잠금 해제");
            _transitioning = false;
            ClearTransitionSignals.Set(false);
        }

        // 도착 스테이지 월드의 노드들(숨긴 칸 제외). 점이 이미 새 노드 위라 이동 구간(FromIndex) 없음
        private ClearNodeView BuildArrivalView(StageEntry next) {
            var world = Catalog.World(next.world);
            var view = new ClearNodeView {
                Title = world != null ? world.FolderPath : "노드 이동",
                Caption = "도착",
                TimeText = "",
                FromIndex = -1
            };
            foreach (var entry in Catalog.Entries) {
                if (entry.world != next.world || entry.IsHidden) continue;
                if (entry.id == next.id) view.ToIndex = view.Labels.Count;
                view.Labels.Add(entry.number == StageNaming.TutorialNumber ? "T" : entry.number.ToString());
                view.Cleared.Add(Progress.Model.IsCleared(entry.id));
            }

            return view;
        }

        // 카탈로그 파일명에서 확장자 뺀 것(예: "1-3", "튜토리얼"). 비면 id
        private static string ArrivalName(StageEntry entry) {
            var name = string.IsNullOrEmpty(entry.fileName)
                ? null
                : System.IO.Path.GetFileNameWithoutExtension(entry.fileName);
            return string.IsNullOrEmpty(name) ? entry.id : name;
        }

        // 안전장치 - TV 켜짐 0.25초·번쩍임 하강보다 훨씬 길게
        private const float ArrivalTimeoutSeconds = 3f;

        // 방금 깬 스테이지 월드의 노드들(숨긴 칸 제외)
        private ClearNodeView BuildNodeView(string clearedId, StageEntry next) {
            var from = Catalog.Find(clearedId);
            var world = Catalog.World(from.world);
            var view = new ClearNodeView {
                Title = world != null ? world.FolderPath : "노드 이동",
                Caption = from.fileName + "  >  " + next.fileName,
                TimeText = "클리어 시간 " + StageTimeFormat.Format(Clock.Elapsed)
            };
            foreach (var entry in Catalog.Entries) {
                if (entry.world != from.world || entry.IsHidden) continue;
                if (entry.id == from.id) view.FromIndex = view.Labels.Count;
                if (entry.id == next.id) view.ToIndex = view.Labels.Count;
                view.Labels.Add(entry.number == StageNaming.TutorialNumber ? "T" : entry.number.ToString());
                view.Cleared.Add(Progress.Model.IsCleared(entry.id));
            }

            return view;
        }

        // 사망 연출이 끝난 뒤의 요청이라 추가 대기 없이 바로 재시작(PlayerDeath·DeathPuppet이 IStageRestarter로 호출)
        // 사망 재시작은 TV 꺼진 검은 화면 위에 로딩 창. ESC "다시 시작"·Backspace는 TryRestartNow라 Tv 스타일 그대로
        // StageSignals.PlayerLost는 발생시키는 곳이 없어서 HandlePlayerLost는 사실상 미호출(실제 사망 경로는 여기)
        public void RequestRestart() {
            FlowDbg.Log($"RequestRestart(사망 재시작) 호출, IsBusy={IsBusy}, claimed={_end.Claimed}");
            Restart(0f, 0f, LoadStyle.TvWindow);
        }

        // Backspace 빠른 재시작용. 홀드 중 떠 있던 로딩 창(막대 startProgress)은 두고 그 위로 TV가 꺼짐
        // (TV 없으면 예전처럼 창 이어받기). 시작 실패 시 false, 창 정리는 호출부 몫
        public bool TryRestartNow(float startProgress) => Restart(0f, startProgress);

        public string RestartCaption {
            get {
                var entry = _session.IsActive ? Catalog.Find(_session.StageId) : null;
                return (entry != null ? entry.fileName : SceneManager.GetActiveScene().name) + " 다시 실행 중...";
            }
        }

        // 사망 재시작만 로딩 창 표시: 연출 대기 → TV 꺼짐 → 검은 화면 위 로딩 창 → 로드 → 창 닫힘 → TV 켜짐
        private void HandlePlayerLost() {
            FlowDbg.Log("HandlePlayerLost(StageSignals.PlayerLost) 호출됨 — 이 줄이 보이면 사망이 이 경로로도 들어온 것");
            Restart(_settings.restartDelaySeconds, 0f, LoadStyle.TvWindow);
        }

        private bool Restart(float delay, float startProgress = 0f, LoadStyle style = LoadStyle.Tv) {
            FlowDbg.Log($"Restart 진입 style={style}, delay={delay}, startProgress={startProgress}, IsBusy={IsBusy}, claimed={_end.Claimed}, tv={(Tv != null ? "있음" : "없음")}");
            if (IsBusy || !_end.TryClaim(StageEnd.Restart)) return false;
            _pendingStageId = _session.StageId;
            if (_loader.Load(SceneManager.GetActiveScene().path, RestartCaption, delay, startProgress, style))
                return true;
            FlowDbg.Log("Restart: loader.Load가 false를 돌려줌(씬을 열 수 없음/로더 바쁨)");
            _pendingStageId = null;
            _end.Reset();
            return false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;
    }
}
