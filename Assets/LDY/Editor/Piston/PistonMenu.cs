using System.Text;
using UnityEditor;
using UnityEngine;

namespace LDY.PistonEditor {
    internal static class PistonMenu {
        private const string Root = "LDY/Objects/";

        [MenuItem(Root + "Create Piston Prefabs", priority = 80)]
        private static void CreatePrefabs() {
            var report = new StringBuilder("[Piston] Create Piston Prefabs\n");
            var settings = PistonAssets.EnsureSettings(report);
            var art = PistonAssets.EnsureArt(report);
            var ok = PistonPrefabBuilder.Build(art, settings, report);
            if (ok) PistonStopperInstaller.Apply(report);
            AssetDatabase.SaveAssets();
            report.AppendLine(ok ? "\n결과: 성공" : "\n결과: 실패 (위 '중단:' 참고)");
            if (ok) Debug.Log(report.ToString());
            else Debug.LogError(report.ToString());
        }

        [MenuItem(Root + "Create Piston Test Scene", priority = 81)]
        private static void CreateTestScene() {
            var report = new StringBuilder("[Piston] Create Piston Test Scene\n");
            PistonTestSceneBuilder.Build(report);
            Debug.Log(report.ToString());
        }
    }
}
