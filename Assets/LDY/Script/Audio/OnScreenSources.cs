using System.Collections.Generic;
using System.Diagnostics;
using LDY.Audio.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LDY.Audio {
    // 화면 안에 있을 때만 소리를 내야 하는 키(예: 대포)의 발사 지점을 찾아 둔다. 팀원 Cannon 코드는 고치지 않고
    // 타입 이름(Cannon, CannonFor)으로 씬에서 찾는다. 찾은 것이 없으면 평소처럼 재생한다.
    internal static class OnScreenSources {
        private static readonly List<Transform> Cannons = new List<Transform>();
        private static int _scannedScene = -1;
        private static float _scannedAt = -100f;
        private static float _loggedAt = -100f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() {
            Cannons.Clear();
            _scannedScene = -1;
            _scannedAt = -100f;
        }

        public static bool AllowPlay(SfxKey key) {
            if (!SfxTuning.NeedsOnScreenSource(key))
                return true;

            var camera = Camera.main;
            if (camera == null)
                return true;

            Refresh();
            var seen = 0;
            for (var i = 0; i < Cannons.Count; i++) {
                var source = Cannons[i];
                if (source == null || !source.gameObject.activeInHierarchy)
                    continue;

                seen++;
                var view = camera.WorldToViewportPoint(source.position);
                if (SfxTuning.IsOnScreen(view.x, view.y, view.z, SfxTuning.ScreenMargin))
                    return true;
            }

            // 대포를 하나도 못 찾았으면(다른 종류의 호출) 막지 않는다.
            if (seen > 0)
                LogMuted(key, seen);
            return seen == 0;
        }

        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        private static void LogMuted(SfxKey key, int sources) {
            if (Time.unscaledTime - _loggedAt < 2f)
                return;

            _loggedAt = Time.unscaledTime;
            UnityEngine.Debug.Log("[FixDbg] " + key + " muted: none of " + sources + " source(s) on screen");
        }

        private static void Refresh() {
            var scene = SceneManager.GetActiveScene().handle;
            var stale = Time.unscaledTime - _scannedAt > 2f;
            if (scene == _scannedScene && !(Cannons.Count == 0 && stale))
                return;

            _scannedScene = scene;
            _scannedAt = Time.unscaledTime;
            Cannons.Clear();
            foreach (var behaviour in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
                if (behaviour == null)
                    continue;
                var name = behaviour.GetType().Name;
                if (name == "Cannon" || name == "CannonFor")
                    Cannons.Add(behaviour.transform);
            }
        }
    }
}
