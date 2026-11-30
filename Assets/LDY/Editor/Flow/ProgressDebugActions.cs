using System;
using LDY.Flow;
using LDY.Flow.Core;
using UnityEditor;
using UnityEngine;

namespace LDY.FlowEditor {
    // 플레이 중이면 실행 중인 흐름 서비스에, 아니면 progress.json 파일에 바로 반영한다.
    internal static class ProgressDebugActions {
        public static bool IsRunning => Application.isPlaying && SceneFlow.Instance != null;

        public static ProgressModel Current() =>
            IsRunning ? SceneFlow.Instance.Progress.Model : new JsonProgressStore(ProgressService.DefaultPath).Load();

        // Dry Run으로 지울 내용을 먼저 보여 주고, 확인을 받아야 지운다.
        public static void Reset() {
            var before = ProgressSummary.Describe(Current());
            Debug.Log($"[Flow] Reset Progress (Dry Run)\n  파일: {ProgressService.DefaultPath}\n  지울 내용: {before}" +
                      (new ProgressSnapshot(ProgressService.DefaultPath).Exists
                          ? "\n  시연 해금 백업(.before-demo)은 그대로 둔다. Undo Unlock All For Demo를 누르면 그 상태로 돌아간다"
                          : ""));
            if (!EditorUtility.DisplayDialog("Reset Progress", $"진행도를 모두 지운다.\n\n{before}\n\n{ProgressService.DefaultPath}",
                    "초기화", "취소")) {
                Debug.Log("[Flow] Reset Progress 취소");
                return;
            }

            Apply("Reset Progress", model => model.Reset());
        }

        public static void Apply(string label, Action<ProgressModel> change) {
            if (IsRunning) {
                SceneFlow.Instance.Progress.Apply(change);
                Debug.Log($"[Flow] {label}: 실행 중인 진행도에 반영 → {ProgressSummary.Describe(SceneFlow.Instance.Progress.Model)}");
                return;
            }

            var store = new JsonProgressStore(ProgressService.DefaultPath);
            var model = store.Load();
            change(model);
            store.Save(model);
            Debug.Log($"[Flow] {label}: {store.Path} → {ProgressSummary.Describe(model)}");
        }

        // 파일을 바깥에서 바꾼 뒤 실행 중인 흐름 서비스가 다시 읽게 한다.
        public static void ReloadIfRunning() {
            if (IsRunning) SceneFlow.Instance.ReloadProgress();
        }
    }
}
