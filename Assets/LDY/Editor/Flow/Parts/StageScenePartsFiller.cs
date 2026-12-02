using LDY.BackgroundEditor;
using LDY.Flow.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LDY.FlowEditor {
    // 씬 하나에 쓸 월드 에셋. 씬을 열 때마다 Load로 새로 읽는다(앞 씬에서 읽은 것을 재사용하지 않음).
    internal readonly struct StageSceneAssets {
        private StageSceneAssets(int world, GameObject hud, GameObject wallpaper, Color32 top) {
            World = world;
            Hud = hud;
            Wallpaper = wallpaper;
            WallpaperTop = top;
        }

        public int World { get; }
        public GameObject Hud { get; }
        public GameObject Wallpaper { get; }
        public Color32 WallpaperTop { get; }

        public static bool TryLoad(int world, out StageSceneAssets assets, out string missing) {
            assets = default;
            var hud = AssetDatabase.LoadAssetAtPath<GameObject>(FlowPaths.HudPrefab);
            if (hud == null) {
                missing = FlowPaths.HudPrefab + " 없음. LDY/HUD/Run 1-3 먼저 실행";
                return false;
            }

            var wallpaper = WallpaperPlacement.PrefabForWorld(world);
            if (wallpaper == null) {
                missing = WallpaperPaths.Prefab(world) + " 없음. LDY/Background/Build Wallpapers 먼저 실행";
                return false;
            }

            if (!WallpaperSceneState.TryTopColor(world, out var top)) {
                missing = WallpaperPaths.PatternTexture(world) + "에서 바탕 띠 맨 위 색을 읽지 못함";
                return false;
            }

            missing = "";
            assets = new StageSceneAssets(world, hud, wallpaper, top);
            return true;
        }
    }

    // 2스테이지 씬과 같은 방법으로 넣는다: HUD는 HUD 프리팹 인스턴스를 루트에 하나,
    // Wallpaper는 월드 매핑(WallpaperPaths.Prefab)의 프리팹 하나(다른 월드 것은 지우고, 기존 창 배경은 끄기만).
    internal static class StageScenePartsFiller {
        public static bool Fill(Scene scene, string part, StageSceneAssets assets, FlowLog log) {
            switch (part) {
                case StageSceneParts.Names.Hud: return AddHud(scene, assets, log);
                case StageSceneParts.Names.Wallpaper: return EnsureWallpaper(scene, assets, log);
                case StageSceneParts.Names.CameraColor: return MatchCameraColor(scene, assets, log);
                default:
                    log.Warn($"{scene.name}: 채울 수 없는 항목 {part}");
                    return false;
            }
        }

        private static bool AddHud(Scene scene, StageSceneAssets assets, FlowLog log) {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(assets.Hud, scene);
            Undo.RegisterCreatedObjectUndo(instance, "Add HUD");
            log.Info($"{scene.name}: HUD 추가");
            return true;
        }

        private static bool EnsureWallpaper(Scene scene, StageSceneAssets assets, FlowLog log) {
            var result = WallpaperSceneReplacer.EnsureWorld(scene, assets.World, assets.Wallpaper, out var detail);
            switch (result) {
                case ReplaceResult.Replaced:
                    log.Info($"{scene.name}: Wallpaper ({detail})");
                    return true;
                case ReplaceResult.AlreadyHasWallpaper:
                    return false;
                default:
                    log.Warn($"{scene.name}: Wallpaper 못 맞춤 ({result} {detail})");
                    return false;
            }
        }

        private static bool MatchCameraColor(Scene scene, StageSceneAssets assets, FlowLog log) {
            var camera = StageScenePartsScanner.MainCamera(scene);
            if (camera == null) return false;
            var before = (Color32)camera.backgroundColor;
            Undo.RecordObject(camera, "Match Camera Background");
            camera.backgroundColor = assets.WallpaperTop;
            PrefabUtility.RecordPrefabInstancePropertyModifications(camera);
            log.Info($"{scene.name}: 카메라 배경색 #{Hex(before)} → #{Hex(assets.WallpaperTop)}");
            return true;
        }

        private static string Hex(Color32 c) => $"{c.r:X2}{c.g:X2}{c.b:X2}";
    }
}
