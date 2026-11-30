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

        [MenuItem("LDY/Flow/Fill Stage1 Scene Parts (Dry Run)", priority = 7)]
        private static void FillStage1PartsDryRun() => FillParts(1, false);

        [MenuItem("LDY/Flow/Fill Stage1 Scene Parts (Apply)", priority = 8)]
        private static void FillStage1PartsApply() => FillParts(1, true);

        private static void FillParts(int world, bool apply) {
            var log = new FlowLog($"[Flow] Fill Stage{world} Scene Parts ({(apply ? "Apply" : "Dry Run")})");
            StageScenePartsRunner.Run(world, apply, log);
            log.Print();
        }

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

        [MenuItem("LDY/Flow/Unlock All For Demo", priority = 20)]
        private static void UnlockAllForDemo() => DemoUnlockActions.UnlockAll();

        [MenuItem("LDY/Flow/Undo Unlock All For Demo", priority = 21)]
        private static void UndoUnlockAllForDemo() => DemoUnlockActions.Undo();

        [MenuItem("LDY/Flow/Undo Unlock All For Demo", true)]
        private static bool CanUndoUnlockAllForDemo() => DemoUnlockActions.CanUndo();

        [MenuItem("LDY/Flow/Reset Progress", priority = 22)]
        private static void ResetProgress() => ProgressDebugActions.Reset();
    }
}
