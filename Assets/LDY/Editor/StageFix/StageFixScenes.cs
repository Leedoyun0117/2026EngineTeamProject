using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LDY.StageFixTools {
    // 씬 열기·닫기 도우미. 메뉴는 씬을 저장하지 않는다(적용 뒤 사용자가 저장).
    internal static class StageFixScenes {
        public const string Stage14 = "Assets/LDY/Scenes/Imported/Stage1-4.unity";
        public const string Stage15 = "Assets/LDY/Scenes/Imported/Stage1-5_1-5.unity";
        public const string ImportedFolder = "Assets/LDY/Scenes/Imported";

        public static Scene Open(string path, out bool openedHere) {
            for (var i = 0; i < SceneManager.sceneCount; i++) {
                var loaded = SceneManager.GetSceneAt(i);
                if (loaded.path == path && loaded.isLoaded) {
                    openedHere = false;
                    return loaded;
                }
            }

            openedHere = true;
            return EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        }

        public static void CloseIfOpenedHere(Scene scene, bool openedHere) {
            if (openedHere && scene.IsValid() && SceneManager.sceneCount > 1)
                EditorSceneManager.CloseScene(scene, true);
        }

        // 파일 안에 가이드가 들어 있는 스테이지 씬 경로(씬을 열지 않고 걸러 낸다).
        public static List<string> ScenesContaining(string guid) {
            var result = new List<string>();
            foreach (var file in Directory.GetFiles(ImportedFolder, "*.unity")) {
                var text = File.ReadAllText(file);
                if (text.Contains(guid))
                    result.Add(file.Replace('\\', '/'));
            }

            return result;
        }

        public static string GuidOf(string assetPath) => AssetDatabase.AssetPathToGUID(assetPath);

        public static T[] Find<T>(Scene scene) where T : Component {
            var result = new List<T>();
            foreach (var root in scene.GetRootGameObjects())
                result.AddRange(root.GetComponentsInChildren<T>(true));
            return result.ToArray();
        }

        public static string HierarchyPath(Transform t) {
            var path = t.name;
            while (t.parent != null) {
                t = t.parent;
                path = t.name + "/" + path;
            }

            return path;
        }

        public static void Print(string title, IEnumerable<string> lines) {
            var text = "## " + title + "\n" + string.Join("\n", lines);
            EditorGUIUtility.systemCopyBuffer = text;
            Debug.Log(text + "\n(클립보드에 복사됨)");
        }

        public static bool Confirm(string title, string message) =>
            EditorUtility.DisplayDialog(title, message, "적용", "취소");

        public static string Pos(Vector3 p) => "(" + p.x.ToString("0.###") + ", " + p.y.ToString("0.###") + ")";

        public static Func<string, string> Indent => s => "  " + s;
    }
}
