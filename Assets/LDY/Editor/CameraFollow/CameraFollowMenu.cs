using System.IO;
using System.Linq;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LDY.CameraFollow.Editor {
    internal static class CameraFollowMenu {
        private const string Root = "LDY/Camera/";
        private const string Folder = "Assets/LDY/Resources";
        private const string AssetPath = Folder + "/" + CameraFollowSettings.ResourceName + ".asset";
        private const string StageFolder = "Assets/LDY/Scenes/Imported";
        private const string RigName = "StageCamera";

        [MenuItem(Root + "1. Create Settings Asset")]
        private static void CreateSettingsAsset() {
            var existing = AssetDatabase.LoadAssetAtPath<CameraFollowSettings>(AssetPath);
            if (existing != null) {
                Debug.Log($"[CameraFollow] 이미 있음: {AssetPath}");
                Selection.activeObject = existing;
                return;
            }

            Directory.CreateDirectory(Folder);
            AssetDatabase.Refresh();
            var asset = ScriptableObject.CreateInstance<CameraFollowSettings>();
            AssetDatabase.CreateAsset(asset, AssetPath);
            AssetDatabase.SaveAssets();
            Selection.activeObject = asset;
            Debug.Log($"[CameraFollow] 생성: {AssetPath}");
        }

        [MenuItem(Root + "2. Apply Dead Zone Follow (Open Scene)")]
        private static void ApplyOpenScene() {
            var scene = SceneManager.GetActiveScene();
            var lines = ApplyTo(scene);
            if (lines > 0)
                EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log($"[CameraFollow] {scene.name}: {lines}개 카메라 처리 (저장은 직접)");
        }

        [MenuItem(Root + "3. Apply Dead Zone Follow (All Imported Stages)")]
        private static void ApplyAllStages() {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            var setup = EditorSceneManager.GetSceneManagerSetup();
            var paths = AssetDatabase.FindAssets("t:Scene", new[] { StageFolder })
                .Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p).ToList();
            try {
                for (var i = 0; i < paths.Count; i++) {
                    EditorUtility.DisplayProgressBar("Dead Zone Follow", paths[i], (float)i / paths.Count);
                    var scene = EditorSceneManager.OpenScene(paths[i], OpenSceneMode.Single);
                    if (ApplyTo(scene) > 0)
                        EditorSceneManager.SaveScene(scene);
                }
            }
            finally {
                EditorUtility.ClearProgressBar();
                if (setup.Length > 0)
                    EditorSceneManager.RestoreSceneManagerSetup(setup);
            }

            Debug.Log($"[CameraFollow] {StageFolder} 씬 {paths.Count}개 처리 끝");
        }

        private static int ApplyTo(Scene scene) {
            var settings = AssetDatabase.LoadAssetAtPath<CameraFollowSettings>(AssetPath);
            if (settings == null)
                Debug.LogWarning($"[CameraFollow] {AssetPath} 없음: 설정 칸을 비워 두고 Resources 기본값을 쓴다 (메뉴 1 먼저 실행 권장)");

            var count = 0;
            foreach (var root in scene.GetRootGameObjects())
            foreach (var cm in root.GetComponentsInChildren<CinemachineCamera>(true)) {
                if (cm.name != RigName)
                    continue;
                Debug.Log($"[CameraFollow] {scene.name} / {DeadZoneFollowInstaller.Apply(cm, settings)}");
                count++;
            }

            if (count == 0)
                Debug.LogWarning($"[CameraFollow] {scene.name}: {RigName}(CinemachineCamera)가 없어 건너뜀");
            return count;
        }
    }
}
