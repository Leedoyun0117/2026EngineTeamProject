using System.Collections.Generic;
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
        NoPrefab,
        Blocked
    }

    // 기존 창 배경(StageBackground)은 삭제 대신 비활성화만 하고 월드에 맞는 Wallpaper 추가
    // Wallpaper가 이미 있으면 씬 통째로 스킵(사람이 다시 켠 창 배경 보존)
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

            var disabled = DisableOldBackgrounds(scene);
            WallpaperPlacement.AddTo(scene, prefab);
            detail = $"World {world}, 창 배경 {disabled}개 끔";
            return ReplaceResult.Replaced;
        }

        // 씬에 해당 월드 Wallpaper 정확히 1개 + 바탕 띠 FitScreen 보장
        // 다른 월드·월드 불명·중복 Wallpaper는 삭제, 창 배경은 끄기만. prefab은 호출부가 새로 로드해서 넘길 것
        public static ReplaceResult EnsureWorld(Scene scene, int world, GameObject prefab, out string detail) {
            detail = "";
            if (prefab == null) {
                detail = WallpaperPaths.Prefab(world);
                return ReplaceResult.NoPrefab;
            }

            var instances = WallpaperSceneState.Instances(scene);
            var keep = instances.FirstOrDefault(i => i.World == world).Root;
            var removeRoots = instances.Where(i => i.Root != keep).Select(i => RemovableRoot(i.Root)).Distinct().ToList();
            if (removeRoots.Any(r => r == null)) {
                detail = "다른 프리팹 안에 든 Wallpaper가 있어 지우지 못함";
                return ReplaceResult.Blocked;
            }

            var notes = new List<string>();
            foreach (var root in removeRoots) {
                notes.Add($"{root.name}(World {WallpaperSceneState.WorldOf(root)}) 지움");
                Undo.DestroyObjectImmediate(root);
            }

            if (keep == null) {
                var disabled = DisableOldBackgrounds(scene);
                if (WallpaperPlacement.AddTo(scene, prefab) != PlacementResult.Added) {
                    detail = "Wallpaper를 넣지 못함";
                    return ReplaceResult.Blocked;
                }

                keep = WallpaperSceneState.Instances(scene).FirstOrDefault(i => i.World == world).Root;
                notes.Add($"Stage{world}_Wallpaper 넣음, 창 배경 {disabled}개 끔");
            }

            var fitBefore = WallpaperSceneState.Instances(scene).FirstOrDefault(i => i.Root == keep).PatternFitScreen;
            if (!WallpaperSceneState.EnsurePatternFitScreen(keep)) {
                detail = "바탕 띠를 FitScreen으로 바꾸지 못함";
                return ReplaceResult.Blocked;
            }

            if (!fitBefore) notes.Add("바탕 띠 FitScreen으로");
            detail = string.Join(", ", notes);
            return notes.Count > 0 ? ReplaceResult.Replaced : ReplaceResult.AlreadyHasWallpaper;
        }

        // 씬 루트 or 최상위 프리팹 인스턴스 루트만 반환. 다른 프리팹 안에 중첩돼 있으면 지울 수 없어서 null
        private static GameObject RemovableRoot(GameObject go) {
            if (!PrefabUtility.IsPartOfPrefabInstance(go)) return go;
            var nearest = PrefabUtility.GetNearestPrefabInstanceRoot(go);
            return nearest == PrefabUtility.GetOutermostPrefabInstanceRoot(go) ? nearest : null;
        }

        private static int DisableOldBackgrounds(Scene scene) {
            var disabled = 0;
            foreach (var background in OldBackgrounds(scene)) {
                var go = background.gameObject;
                if (!go.activeSelf) continue;
                Undo.RecordObject(go, "Disable Window Background");
                go.SetActive(false);
                disabled++;
            }

            return disabled;
        }

        private static StageBackground[] OldBackgrounds(Scene scene) =>
            scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<StageBackground>(true)).ToArray();

        // 씬 이름(Stage2-1_2-1) 우선, 없으면 기존 창 배경 이름(Stage2_FileExplorer_BG)에서 월드 번호 추출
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
