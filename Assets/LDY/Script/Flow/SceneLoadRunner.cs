using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LDY.Flow {
    public enum LoadStyle {
        Window, // 일반 씬 전환용 Win95 로딩 창
        Tv, // Backspace·ESC 재시작: TV 꺼짐 → 씬 열리면 켜짐. 로딩 창은 TV 꺼지기 전에만 보일 수 있음
        TvWindow // 사망 재시작: TV 꺼진 검은 화면 위 로딩 창 → 로드 → 창 닫힘 → TV 켜짐
    }

    // 미리 로드하고 활성화만 보류한 씬(BeginPreload로 생성)
    // allowSceneActivation=false 동안 progress 0.9에서 멈춤. Awake/Start는 활성화 시점에 실행
    // 보류 중인 비동기 로드가 있으면 다른 비동기 로드까지 밀리니 반드시 Activate로 마무리할 것
    public sealed class ScenePreload {
        private const float ReadyProgress = 0.9f;
        private readonly AsyncOperation _operation;

        internal ScenePreload(string scenePath, AsyncOperation operation) {
            ScenePath = scenePath;
            _operation = operation;
            _operation.allowSceneActivation = false;
        }

        public string ScenePath { get; }

        // 0..1, 활성화 직전(Ready)이 1
        public float Progress => Mathf.Clamp01(_operation.progress / ReadyProgress);

        // 활성화만 남은 상태
        public bool Ready => _operation.isDone || _operation.progress >= ReadyProgress - 0.001f;

        public bool IsDone => _operation.isDone;
        public bool Activated { get; private set; }

        public void Activate() {
            Activated = true;
            _operation.allowSceneActivation = true;
        }
    }

    // 빌드 설정에 있는 씬만 비동기 로드. 로딩 창은 unscaled 기준 최소 시간 보장
    // Tv 재시작은 로딩 창 대신 TV 연출이 담당: 꺼짐 → (검은 화면) 로드 → 켜짐
    // TvWindow는 같은 순서에 로딩 창을 TV 위 정렬로 끼움: 꺼짐 → 창 → 로드 → 창 닫힘 → 켜짐
    // IsBusy는 TV가 켜지기 시작하는 순간 해제. 켜지는 0.25초 동안 일시정지·재시작·사망 처리는 허용
    public sealed class SceneLoadRunner : MonoBehaviour {
        private const float ReadyProgress = 0.9f;

        private LoadingWindow _window;
        private TvScreen _tv;
        private float _minSeconds;

        public bool IsBusy { get; private set; }
        public LoadingWindow Window => _window;
        public TvScreen Tv => _tv;

        public void Initialize(LoadingWindow window, float minSeconds, TvScreen tv = null) {
            _window = window;
            _minSeconds = minSeconds;
            _tv = tv;
        }

        public static bool InBuild(string scenePath) =>
            !string.IsNullOrEmpty(scenePath) && SceneUtility.GetBuildIndexByScenePath(scenePath) >= 0;

        // 에디터에선 Build Settings에 없어도 경고만 하고 로드(단독 테스트용). 빌드에선 실패
        public static bool CanLoad(string scenePath) {
            if (InBuild(scenePath)) return true;
#if UNITY_EDITOR
            return !string.IsNullOrEmpty(scenePath) && System.IO.File.Exists(scenePath);
#else
            return false;
#endif
        }

        // startProgress > 0이면 같은 문구로 떠 있는 창 이어받기(막대가 줄어들지 않음)
        // Tv 스타일은 떠 있는 창 위로 TV가 꺼지고, 완전히 꺼진 뒤 창을 닫음
        public bool Load(string scenePath, string caption, float delay = 0f, float startProgress = 0f,
            LoadStyle style = LoadStyle.Window) {
            if (IsBusy) return false;
            if (!CanLoad(scenePath)) {
                Debug.LogWarning($"[Flow] 열 수 없는 씬: {scenePath}");
                return false;
            }

            if (!InBuild(scenePath)) Debug.LogWarning($"[Flow] Build Settings에 없는 씬, 에디터에서만 연다: {scenePath}");
            // TV 없으면 TV 스타일도 일반 로딩 창으로
            var requested = style;
            if (_tv == null) style = LoadStyle.Window;
            FlowDbg.Log($"Load 시작 path={scenePath}, 요청 스타일={requested}, 적용 스타일={style}, delay={delay}, 최소 표시={_minSeconds}s, tv={(_tv != null ? "있음" : "없음")}");
            StartCoroutine(Run(scenePath, caption, delay, startProgress, style));
            return true;
        }

        // 화면 표시 없이 미리 로드 + 활성화 보류(클리어 노드 연출 중 사용)
        // 실패 시 null → 호출부가 기존 경로(선택 화면 복귀)로. 로더 IsBusy는 안 건드림
        public ScenePreload BeginPreload(string scenePath) {
            if (IsBusy) return null;
            if (!CanLoad(scenePath)) {
                Debug.LogWarning($"[Flow] 미리 열 수 없는 씬: {scenePath}");
                return null;
            }

            if (!InBuild(scenePath)) Debug.LogWarning($"[Flow] Build Settings에 없는 씬, 에디터에서만 연다: {scenePath}");
            var operation = StartLoad(scenePath);
            return operation == null ? null : new ScenePreload(scenePath, operation);
        }

        private static AsyncOperation StartLoad(string scenePath) {
#if UNITY_EDITOR
            if (!InBuild(scenePath))
                return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(scenePath,
                    new LoadSceneParameters(LoadSceneMode.Single));
#endif
            return SceneManager.LoadSceneAsync(scenePath);
        }

        private IEnumerator Run(string scenePath, string caption, float delay, float startProgress, LoadStyle style) {
            IsBusy = true;
            var tv = style != LoadStyle.Window;
            var tvWindow = style == LoadStyle.TvWindow;
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);

            if (tv) {
                // 꺼지는 동안 씬은 그대로(정지 중이면 정지 유지), 화면만 끔. 켜진 채 남은 창은 꺼진 뒤에 닫음
                _tv.Close();
                while (!_tv.IsClosed) yield return null;
                if (_tv.BlackHoldSeconds > 0f) yield return new WaitForSecondsRealtime(_tv.BlackHoldSeconds);
                // TvWindow는 검은 화면 위에 창을 새로 띄우니 이어받던 창도 한 번 닫았다가 다시 염
                _window.Hide();
            }
            else {
                // 로딩 창은 TV 위에 안 그려지니 켜지던 TV는 치움
                if (_tv != null) _tv.SnapOpen();
            }

            Time.timeScale = 1f;
            var showWindow = !tv || tvWindow;
            if (showWindow) {
                _window.SetAboveTv(tvWindow); // 검은 TV 위에 보이도록
                _window.Show(caption, tvWindow ? 0f : startProgress);
                FlowDbg.Log($"로딩 창 Show caption='{caption}', 검은화면 위={tvWindow}, 보임={_window.IsVisible}, TV 닫힘={(_tv != null && _tv.IsClosed)}");
                yield return null;
            }
            else {
                FlowDbg.Log($"로딩 창 없이 로드(style={style})");
            }

            var operation = StartLoad(scenePath);
            operation.allowSceneActivation = false;
            var minSeconds = showWindow ? _minSeconds : 0f;
            var elapsed = 0f;
            while (operation.progress < ReadyProgress || elapsed < minSeconds) {
                elapsed += Time.unscaledDeltaTime;
                if (showWindow) {
                    var loaded = operation.progress / ReadyProgress;
                    var shown = minSeconds > 0f ? Mathf.Min(loaded, elapsed / minSeconds) : loaded;
                    _window.SetProgress(Mathf.Max(tvWindow ? 0f : startProgress, shown));
                }

                yield return null;
            }

            if (showWindow) _window.SetProgress(1f);
            FlowDbg.Log($"씬 활성화 직전 progress={operation.progress:0.00}, 창 표시 경과={elapsed:0.00}s");
            operation.allowSceneActivation = true;
            while (!operation.isDone) yield return null;
            yield return null;

            _window.Hide();
            _window.SetAboveTv(false);
            if (tv) _tv.Open();
            IsBusy = false;
        }
    }
}
