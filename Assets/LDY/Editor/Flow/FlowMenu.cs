using LDY.Flow;
using UnityEditor;

namespace LDY.FlowEditor {
    internal static class FlowMenu {
        [MenuItem("LDY/Flow/Build Flow Assets", priority = 0)]
        private static void BuildFlowAssets() {
            var log = new FlowLog("[Flow] Build Flow Assets");
            try {
                var catalog = StageCatalogBuilder.Build(log);
                var skin = UiSkinBuilder.Build(log);
                FlowSettingsBuilder.Build(catalog, skin, log);
            }
            finally {
                AssetDatabase.SaveAssets();
                log.Print();
            }
        }

        [MenuItem("LDY/Flow/Build Stage Select Scene", priority = 1)]
        private static void BuildStageSelectScene() {
            var log = new FlowLog("[Flow] Build Stage Select Scene");
            StageSelectSceneBuilder.Build(log);
            log.Print();
        }

        [MenuItem("LDY/Flow/Sync Stage Catalog (Dry Run)", priority = 3)]
        private static void SyncCatalogDryRun() => SyncCatalog(false);

        [MenuItem("LDY/Flow/Sync Stage Catalog (Apply)", priority = 4)]
        private static void SyncCatalogApply() => SyncCatalog(true);

        [MenuItem("LDY/Flow/Sync Build Settings (Dry Run)", priority = 5)]
        private static void SyncBuildSettingsDryRun() => SyncBuildSettings(false);

        [MenuItem("LDY/Flow/Sync Build Settings (Apply)", priority = 6)]
        private static void SyncBuildSettingsApply() => SyncBuildSettings(true);

        private static void SyncCatalog(bool apply) {
            var log = new FlowLog($"[Flow] Sync Stage Catalog ({(apply ? "Apply" : "Dry Run")})");
            StageCatalogSync.Run(AssetDatabase.LoadAssetAtPath<StageCatalog>(FlowPaths.Catalog), apply, log);
            log.Print();
        }

        private static void SyncBuildSettings(bool apply) {
            var log = new FlowLog($"[Flow] Sync Build Settings ({(apply ? "Apply" : "Dry Run")})");
            BuildSettingsSync.Run(AssetDatabase.LoadAssetAtPath<StageCatalog>(FlowPaths.Catalog), log, apply);
            log.Print();
        }

        [MenuItem("LDY/Flow/Connect Title To Stage Select", priority = 2)]
        private static void ConnectTitle() {
            var log = new FlowLog("[Flow] Connect Title");
            TitleConnector.Run(log);
            log.Print();
        }

        [MenuItem("LDY/Flow/Unlock All", priority = 20)]
        private static void UnlockAll() => ProgressDebugActions.UnlockAll();

        [MenuItem("LDY/Flow/Reset Progress", priority = 21)]
        private static void ResetProgress() => ProgressDebugActions.Reset();
    }
}
