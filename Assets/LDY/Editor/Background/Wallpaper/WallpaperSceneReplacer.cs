using System.Linq;
using LDY.Background;
using LDY.Background.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LDY.BackgroundEditor {
    public enum ReplaceResult {
        Replaced,
        AlreadyHasWallpaper,
        UnknownWorld,
        NoPrefab
    }

    // 기존 창 배경(StageBackground 루트)은 지우지 않고 끄기만 한 뒤 월드 번호에 맞는 Wallpaper를 넣는다.
    // Wallpaper가 이미 있으면 씬 전체를 건너뛴다(사람이 다시 켠 창 배경도 그대로 둔다).
    public static class WallpaperSceneReplacer {
        public static ReplaceResult Replace(Scene scene, out string detail) {
            detail = "";
            if (WallpaperPlacement.HasWallpaper(scene)) return ReplaceResult.AlreadyHasWallpaper;
            if (!TryWorld(scene, out var world)) return ReplaceResult.UnknownWorld;
            var prefab = WallpaperPlacement.PrefabForWorld(world);
            if (prefab == null) {
                detail = WallpaperPaths.Prefab(world);
                return ReplaceResult.NoPrefab;
            }

            var disabled = 0;
            foreach (var background in OldBackgrounds(scene)) {
                var go = background.gameObject;
                if (!go.activeSelf) continue;
                Undo.RecordObject(go, "Disable Window Background");
                go.SetActive(false);
                disabled++;
            }

            WallpaperPlacement.AddTo(scene, prefab);
            detail = $"World {world}, 창 배경 {disabled}개 끔";
            return ReplaceResult.Replaced;
        }

        private static StageBackground[] OldBackgrounds(Scene scene) =>
            scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<StageBackground>(true)).ToArray();

        // 씬 이름(Stage2-1_2-1) → 없으면 기존 창 배경 이름(Stage2_FileExplorer_BG)에서 월드 번호를 읽는다.
        private static bool TryWorld(Scene scene, out int world) {
            if (BackgroundWorld.TryFromAssetName(scene.name, out world)) return true;
            foreach (var background in OldBackgrounds(scene)) {
                var source = PrefabUtility.GetCorrespondingObjectFromSource(background.gameObject);
                var name = source != null ? source.name : background.gameObject.name;
                if (BackgroundWorld.TryFromAssetName(name, out world)) return true;
            }

            return false;
        }
    }
}
