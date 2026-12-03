using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LDY.Flow {
    // 씬을 여는 동안 화면에 무엇을 보여 줄지
    public enum LoadStyle {
        Window, // Win95 로딩 창(일반 씬 전환)
        Tv, // 브라운관 TV가 꺼지고, 씬이 열리면 켜진다(Backspace·ESC 재시작). 로딩 창은 TV가 꺼지기 전에만 보일 수 있다.
        TvWindow // TV가 꺼진 검은 화면 위에 로딩 창을 띄운다 → 로드 → 창 닫힘 → TV 켜짐(사망 재시작)
    }

    // 미리 열어 두고 활성화만 보류한 씬. SceneLoadRunner.BeginPreload가 만든다.
    // allowSceneActivation=false인 동안 Unity는 로드를 progress 0.9에서 멈춘다. 씬의 오브젝트(Awake/Start)는 활성화 때 깨어난다.
    // 보류 중인 비동기 로드가 있으면 뒤에 요청한 다른 비동기 로드도 같이 밀리므로, 만든 쪽은 반드시 Activate로 끝낸다.
    public sealed class ScenePreload {
        private const float ReadyProgress = 0.9f;
        private readonly AsyncOperation _operation;

        internal ScenePreload(string scenePath, AsyncOperation operation) {
            ScenePath = scenePath;
            _operation = operation;
            _operation.allowSceneActivation = false;
        }

        public string ScenePath { get; }

        // 0..1. 활성화 직전(Ready)이 1
        public float Progress => Mathf.Clamp01(_operation.progress / ReadyProgress);

        // 활성화만 남았다
        public bool Ready => _operation.isDone || _operation.progress >= ReadyProgress - 0.001f;

        public bool IsDone => _operation.isDone;
        public bool Activated { get; private set; }

        public void Activate() {
            Activated = true;
            _operation.allowSceneActivation = true;
        }
    }

    // 빌드 설정에 있는 씬만 비동기로 연다. 로딩 창은 unscaled time으로 최소 시간만큼 보여 준다.
    // 재시작(LoadStyle.Tv)은 로딩 창 대신 TV 연출이 꺼짐 구간을 맡는다: 꺼짐 → (검은 화면에서) 씬 로드 → 켜짐.
    // LoadStyle.TvWindow는 같은 순서에 로딩 창을 검은 화면 위(TV보다 위 정렬)에 끼운다: 꺼짐 → 창 → 로드 → 창 닫힘 → 켜짐.
    // IsBusy는 씬이 열려 TV가 켜지기 시작하는 순간 끝난다. 켜지는 0.25초 동안은 일시정지·재시작·사망 처리가 막히지 않는다.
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

        // 에디터에서는 Build Settings에 없어도 경고만 하고 연다(단독 테스트용). 빌드에서는 실패.
        public static bool CanLoad(string scenePath) {
            if (InBuild(scenePath)) return true;
#if UNITY_EDITOR
            return !string.IsNullOrEmpty(scenePath) && System.IO.File.Exists(scenePath);
#else
            return false;
#endif
        }

        // startProgress > 0: 같은 문구로 이미 떠 있는 창을 이어받는다(막대가 그 칸에서 시작해 줄어들지 않는다).
        // Tv 스타일에서는 이미 떠 있는 창을 그대로 둔 채 TV가 그 위로 꺼지고, 화면이 완전히 꺼지면 창을 닫는다.
        public bool Load(string scenePath, string caption, float delay = 0f, float startProgress = 0f,
            LoadStyle style = LoadStyle.Window) {
            if (IsBusy) return false;
            if (!CanLoad(scenePath)) {
                Debug.LogWarning($"[Flow] 열 수 없는 씬: {scenePath}");
                return false;
            }

            if (!InBuild(scenePath)) Debug.LogWarning($"[Flow] Build Settings에 없는 씬, 에디터에서만 연다: {scenePath}");
            // TV가 없으면 어떤 TV 스타일이든 일반 로딩 창으로 연다.
            var requested = style;
            if (_tv == null) style = LoadStyle.Window;
            FlowDbg.Log($"Load 시작 path={scenePath}, 요청 스타일={requested}, 적용 스타일={style}, delay={delay}, 최소 표시={_minSeconds}s, tv={(_tv != null ? "있음" : "없음")}");
            StartCoroutine(Run(scenePath, caption, delay, startProgress, style));
            return true;
        }

        // 화면에 아무것도 띄우지 않고 씬을 미리 열어 활성화만 보류한다(클리어 후 노드 이동 연출 동안 쓴다).
        // 열 수 없으면 null: 부른 쪽이 기존 경로(선택 화면 복귀)로 간다. 로더의 IsBusy는 건드리지 않는다.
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
                // 꺼지는 동안 씬은 그대로 두고(정지 중이면 정지인 채로) 화면만 끈다. 켜진 채 남은 창은 꺼진 뒤에 닫는다.
                _tv.Close();
                while (!_tv.IsClosed) yield return null;
                if (_tv.BlackHoldSeconds > 0f) yield return new WaitForSecondsRealtime(_tv.BlackHoldSeconds);
                // TvWindow는 꺼진 검은 화면 위에 창을 새로 띄우므로 이어받던 창도 한 번 닫고 아래서 다시 연다.
                _window.Hide();
            }
            else {
                // 로딩 창은 TV 위에 그려지지 않으므로 켜지는 중이던 TV는 치운다.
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
