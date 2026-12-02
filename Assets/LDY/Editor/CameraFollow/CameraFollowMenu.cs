using System.IO;
using System.Linq;
using LDY.PlayerMerge;
using LDY.PlayerMotion;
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

        // 걷기 떨림 수정안(F2 "떨림" 탭에서 확인한 뒤 실행).
        //  A: 플레이어 프리팹의 그림만 1/40 스냅 (PlayerRenderer.pixelSnap)
        //  B: 카메라가 따라가는 중에는 플레이어 그림 기준으로 스냅 (CameraFollowSettings.followRelativeSnap)
        [MenuItem(Root + "4. Jitter Fix: Apply (Sprite Snap + Follow Snap)")]
        private static void ApplyJitterFix() => SetJitterFix(true);

        [MenuItem(Root + "5. Jitter Fix: Revert")]
        private static void RevertJitterFix() => SetJitterFix(false);

        // 맵이 보이는 범위가 세로 10칸 → 9칸으로 줄어든다. 360px 화면에서 그림 1px = 화면 1px가 된다.
        [MenuItem(Root + "6. Ortho 4.5 (Open Scene)")]
        private static void Ortho45() => SetOrtho(4.5f);

        [MenuItem(Root + "7. Ortho 5 (Open Scene)")]
        private static void Ortho5() => SetOrtho(5f);

        private static void SetJitterFix(bool on) {
            var title = on ? "떨림 수정안 적용" : "떨림 수정안 되돌리기";
            if (!EditorUtility.DisplayDialog(title,
                    $"{PlayerPrefabPaths.Final}: 그림 픽셀 스냅 = {on}\n{AssetPath}: 따라가는 중 플레이어 기준 스냅 = {on}\n\n두 파일을 저장한다.",
                    "진행", "취소"))
                return;

            var settings = AssetDatabase.LoadAssetAtPath<CameraFollowSettings>(AssetPath);
            if (settings == null) {
                Debug.LogError($"[CameraFollow] {AssetPath} 없음 (메뉴 1 먼저)");
                return;
            }

            var root = PrefabUtility.LoadPrefabContents(PlayerPrefabPaths.Final);
            try {
                var visuals = root.GetComponentsInChildren<MonoBehaviour>(true).OfType<IPlayerVisual>().ToList();
                if (visuals.Count == 0) {
                    Debug.LogError($"[CameraFollow] {PlayerPrefabPaths.Final}에 PlayerRenderer 없음");
                    return;
                }

                foreach (var visual in visuals) visual.PixelSnap = on;
                PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPaths.Final);
            }
            finally {
                PrefabUtility.UnloadPrefabContents(root);
            }

            settings.FollowRelativeSnap = on;
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssetIfDirty(settings);
            Debug.Log($"[CameraFollow] {title}: {PlayerPrefabPaths.Final} 그림 스냅 {on}, {AssetPath} 따라가기 스냅 {on}. " +
                      "씬의 플레이어가 이 값을 오버라이드하고 있으면 씬 쪽 값이 이긴다.");
        }

        private static void SetOrtho(float size) {
            var scene = SceneManager.GetActiveScene();
            var count = 0;
            foreach (var root in scene.GetRootGameObjects())
            foreach (var cm in root.GetComponentsInChildren<CinemachineCamera>(true)) {
                if (cm.name != RigName)
                    continue;
                Undo.RecordObject(cm, "Set Ortho");
                var before = cm.Lens.OrthographicSize;
                cm.Lens.OrthographicSize = size;
                Debug.Log($"[CameraFollow] {scene.name} / {cm.name}: ortho {before} → {size}");
                count++;
            }

            if (count == 0) {
                Debug.LogWarning($"[CameraFollow] {scene.name}: {RigName}(CinemachineCamera) 없음");
                return;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log($"[CameraFollow] {scene.name}: 저장은 직접 (Ctrl+S)");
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
