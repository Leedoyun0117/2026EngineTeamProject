using LDY.BackgroundEditor;
using LDY.Flow.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LDY.FlowEditor {
    // 2스테이지 씬과 같은 방법으로 넣는다: HUD는 HUD 프리팹 인스턴스를 루트에 하나,
    // Wallpaper는 LDY/Background/Replace With Wallpaper와 같은 WallpaperSceneReplacer(기존 창 배경은 끄기만).
    internal static class StageScenePartsFiller {
        public static bool Fill(Scene scene, string part, FlowLog log) {
            switch (part) {
                case StageSceneParts.Names.Hud: return AddHud(scene, log);
                case StageSceneParts.Names.Wallpaper: return AddWallpaper(scene, log);
                default:
                    log.Warn($"{scene.name}: 채울 수 없는 항목 {part}");
                    return false;
            }
        }

        private static bool AddHud(Scene scene, FlowLog log) {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(FlowPaths.HudPrefab);
            if (prefab == null) {
                log.Warn(FlowPaths.HudPrefab + " 없음. LDY/HUD/Run 1-3 먼저 실행");
                return false;
            }

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            Undo.RegisterCreatedObjectUndo(instance, "Add HUD");
            log.Info($"{scene.name}: HUD 추가");
            return true;
        }

        private static bool AddWallpaper(Scene scene, FlowLog log) {
            var result = WallpaperSceneReplacer.Replace(scene, out var detail);
            switch (result) {
                case ReplaceResult.Replaced:
                    log.Info($"{scene.name}: Wallpaper 추가 ({detail})");
                    return true;
                case ReplaceResult.AlreadyHasWallpaper:
                    return false;
                case ReplaceResult.NoPrefab:
                    log.Warn($"{scene.name}: Wallpaper 프리팹 없음 {detail}. LDY/Background/Build Wallpapers 먼저 실행");
                    return false;
                default:
                    log.Warn($"{scene.name}: 월드 번호를 알 수 없어 Wallpaper를 넣지 않음");
                    return false;
            }
        }
    }
}
