using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LDY.BackgroundEditor {
    internal static class WallpaperMenu {
        private const string ReplaceOpenTitle = "Replace With Wallpaper (Open Scene)";
        private const string ReplaceAllTitle = "Replace With Wallpaper (Imported All)";

        [MenuItem("LDY/Background/Build Wallpapers")]
        private static void BuildWallpapers() {
            var log = new BackgroundBuildLog();
            new WallpaperArtImporter().ImportAll(log);
            new WallpaperPrefabBuilder().BuildAll(log);
            AssetDatabase.SaveAssets();
            log.Print("LDY Wallpaper Build");
        }

        // Stage{1,2,3}_Wallpaper의 바탕 띠 층을 "가로만 반복, 세로는 화면 고정"으로 바꾼다. 씬에 놓인 인스턴스는 프리팹을 따라간다.
        [MenuItem("LDY/Background/Wallpaper Pattern: Fit Screen Vertically")]
        private static void PatternFitScreen() {
            var log = new BackgroundBuildLog();
            new WallpaperPrefabBuilder().ApplyPatternFitScreen(log);
            AssetDatabase.SaveAssets();
            log.Print("LDY Wallpaper Pattern Fit Screen");
        }

        [MenuItem("LDY/Background/" + ReplaceOpenTitle)]
        private static void ReplaceOpenScene() {
            var scene = SceneManager.GetActiveScene();
            if (!scene.path.StartsWith(WallpaperPaths.OwnSceneRoot) && !EditorUtility.DisplayDialog(ReplaceOpenTitle,
                    $"{scene.path}은(는) {WallpaperPaths.OwnSceneRoot} 밖의 씬이다. 이 씬의 주인이 맞나?", "진행", "취소"))
                return;

            var result = WallpaperSceneReplacer.Replace(scene, out var detail);
            if (result == ReplaceResult.Replaced) EditorSceneManager.MarkSceneDirty(scene);
            Report(scene, result, detail, "저장은 Ctrl+S");
        }

        [MenuItem("LDY/Background/" + ReplaceAllTitle)]
        private static void ReplaceImportedAll() {
            var paths = Directory.GetFiles(WallpaperPaths.ImportedSceneFolder, "*.unity")
                .Select(p => p.Replace('\\', '/')).OrderBy(p => p).ToList();
            if (paths.Count == 0) {
                Debug.LogWarning($"[Wallpaper] {WallpaperPaths.ImportedSceneFolder}에 씬이 없다");
                return;
            }

            var list = string.Join("\n", paths.Select(Path.GetFileNameWithoutExtension));
            if (!EditorUtility.DisplayDialog(ReplaceAllTitle,
                    $"아래 {paths.Count}개 씬의 창 배경을 끄고 Wallpaper를 넣은 뒤 저장한다.\n(Wallpaper가 이미 있는 씬은 건너뜀)\n\n{list}",
                    "진행", "취소"))
                return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var setup = EditorSceneManager.GetSceneManagerSetup();
            try {
                for (var i = 0; i < paths.Count; i++) {
                    EditorUtility.DisplayProgressBar(ReplaceAllTitle, paths[i], (float)i / paths.Count);
                    var scene = EditorSceneManager.OpenScene(paths[i], OpenSceneMode.Single);
                    var result = WallpaperSceneReplacer.Replace(scene, out var detail);
                    if (result == ReplaceResult.Replaced) EditorSceneManager.SaveScene(scene);
                    Report(scene, result, detail, result == ReplaceResult.Replaced ? "저장함" : "");
                }
            }
            finally {
                EditorUtility.ClearProgressBar();
                if (setup.Length > 0 && setup.All(s => !string.IsNullOrEmpty(s.path)))
                    EditorSceneManager.RestoreSceneManagerSetup(setup);
            }
        }

        private static void Report(Scene scene, ReplaceResult result, string detail, string tail) {
            var message = $"[Wallpaper] {scene.path}: ";
            switch (result) {
                case ReplaceResult.Replaced:
                    Debug.Log(message + $"교체 ({detail}) {tail}");
                    break;
                case ReplaceResult.AlreadyHasWallpaper:
                    Debug.Log(message + "이미 Wallpaper 있음, 건너뜀");
                    break;
                case ReplaceResult.UnknownWorld:
                    Debug.LogWarning(message + "월드 번호를 알 수 없음 (씬 이름 Stage{n}... 또는 기존 창 배경 필요), 건너뜀");
                    break;
                case ReplaceResult.NoPrefab:
                    Debug.LogWarning(message + $"프리팹 없음 {detail}. LDY/Background/Build Wallpapers 먼저 실행");
                    break;
            }
        }
    }
}
