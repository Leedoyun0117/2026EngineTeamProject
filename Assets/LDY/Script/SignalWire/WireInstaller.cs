using System.Collections.Generic;
using LDY.Flow;
using LDY.SignalWire.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LDY.SignalWire {
    // 씬이 로드될 때 씬·프리팹을 건드리지 않고 신호선 실행기를 붙인다(ObjectAnimInstaller와 같은 방식).
    internal static class WireInstaller {
        private static readonly HashSet<int> Installed = new HashSet<int>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Hook() {
            Installed.Clear();
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        // 처음 열린 씬은 sceneLoaded를 놓칠 수 있어 한 번 더 확인한다(같은 씬 핸들은 한 번만 설치한다).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void InstallFirstScene() => Install(SceneManager.GetActiveScene());

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Install(scene);

        private static void Install(Scene scene) {
            if (!scene.IsValid() || !scene.isLoaded) return;
            if (Installed.Contains(scene.handle)) return;

            var settings = Resources.Load<FlowSettings>(FlowSettings.ResourcePath);
            if (settings != null && !settings.showSignalWires) return;
            Installed.Add(scene.handle);

            var style = settings != null
                ? new WireStyle(PixelGrid.DefaultPixelsPerUnit, settings.wireThicknessPx, settings.wireTravelSeconds, settings.wireMergeGap,
                    settings.wireDepth, new WireRouteCosts(settings.wireGroundCost, settings.wireAirCost, settings.wireSurfaceExtraCost, settings.wireTurnPenalty))
                : WireStyle.Default;

            var go = new GameObject("[SignalWires]");
            SceneManager.MoveGameObjectToScene(go, scene);
            go.AddComponent<WireRunner>().Begin(WireStageId.Resolve(scene, settings), style, WireVisuals.Create(settings));
        }

    }
}
