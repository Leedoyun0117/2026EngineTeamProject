using LDY.Flow.Core;
using UnityEngine;

namespace LDY.Flow {
    // 어느 씬에서 시작해도 첫 씬 로드 전에 흐름 서비스 1개 생성
    internal static class FlowBootstrap {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Create() {
            if (SceneFlow.Instance != null) return;
            var settings = Resources.Load<FlowSettings>(FlowSettings.ResourcePath);
            if (settings == null || settings.catalog == null || settings.skin == null) {
                Debug.LogWarning("[Flow] Resources/" + FlowSettings.ResourcePath +
                                 " 설정이 없거나 비어서 흐름 서비스를 만들지 않았다. LDY/Flow/Build Flow Assets 실행 필요");
                return;
            }

            var go = new GameObject("[LDY Flow]");
            Object.DontDestroyOnLoad(go);
            var window = go.AddComponent<LoadingWindow>();
            UiMotion.Configure(settings.uiSlideSeconds, settings.uiSlidePixels);
            window.Build(settings.skin, settings.loadingSlide);
            var tv = go.AddComponent<TvScreen>();
            tv.Build(settings);
            var loader = go.AddComponent<SceneLoadRunner>();
            loader.Initialize(window, settings.loadingMinSeconds, tv);
            var progress = new ProgressService(new JsonProgressStore(ProgressService.DefaultPath));
            var clearWindow = go.AddComponent<ClearNodeWindow>();
            clearWindow.Build(settings.skin);
            var flash = go.AddComponent<ScreenFlash>();
            flash.Build(settings.clearFlashColor);
            go.AddComponent<SceneFlow>().Initialize(settings, progress, loader, clearWindow, flash);
        }
    }
}
