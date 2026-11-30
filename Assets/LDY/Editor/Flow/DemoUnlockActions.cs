using LDY.Flow;
using LDY.Flow.Core;
using UnityEditor;
using UnityEngine;

namespace LDY.FlowEditor {
    // 시연용 전부 해금. 해금 전에 progress.json을 .before-demo로 떠 두고, Undo가 그대로 돌려놓는다.
    internal static class DemoUnlockActions {
        public static void UnlockAll() {
            var catalog = AssetDatabase.LoadAssetAtPath<StageCatalog>(FlowPaths.Catalog);
            if (catalog == null) {
                Debug.LogWarning("[Flow] 카탈로그가 없다. LDY/Flow/Build Flow Assets 먼저 실행");
                return;
            }

            var snapshot = new ProgressSnapshot(ProgressService.DefaultPath);
            Debug.Log(snapshot.Take()
                ? $"[Flow] Unlock All For Demo: 지금 진행도를 떠 둠 {snapshot.Path}"
                : $"[Flow] Unlock All For Demo: 이미 떠 둔 백업이 있어 그대로 둔다 {snapshot.Path}");
            ProgressDebugActions.Apply("Unlock All For Demo", model => {
                foreach (var entry in catalog.Entries) model.ForceUnlock(entry.id);
            });
        }

        public static void Undo() {
            var snapshot = new ProgressSnapshot(ProgressService.DefaultPath);
            if (!snapshot.Restore()) {
                Debug.LogWarning($"[Flow] Undo Unlock All For Demo: 백업이 없다 {snapshot.Path}");
                return;
            }

            ProgressDebugActions.ReloadIfRunning();
            Debug.Log($"[Flow] Undo Unlock All For Demo: 시연 전 진행도로 되돌림 → {ProgressSummary.Describe(ProgressDebugActions.Current())}");
        }

        public static bool CanUndo() => new ProgressSnapshot(ProgressService.DefaultPath).Exists;
    }
}
