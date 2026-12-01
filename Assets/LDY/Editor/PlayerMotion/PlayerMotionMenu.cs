using System.IO;
using LDY.PlayerMerge;
using LDY.PlayerMotion;
using UnityEditor;
using UnityEngine;

namespace LDY.Script.Editor {
    internal static class PlayerMotionMenu {
        private const string Root = "LDY/Player/Movement/";
        private const string Folder = "Assets/LDY/Resources";
        internal const string AssetPath = Folder + "/" + PlayerMoveSettings.ResourceName + ".asset";

        [MenuItem(Root + "1. Create Settings Asset")]
        private static void CreateSettingsAsset() {
            var existing = AssetDatabase.LoadAssetAtPath<PlayerMoveSettings>(AssetPath);
            if (existing != null) {
                Debug.Log($"[PlayerMotion] 이미 있음: {AssetPath}");
                Selection.activeObject = existing;
                return;
            }

            Directory.CreateDirectory(Folder);
            AssetDatabase.Refresh();
            var asset = ScriptableObject.CreateInstance<PlayerMoveSettings>();
            AssetDatabase.CreateAsset(asset, AssetPath);
            AssetDatabase.SaveAssets();
            Selection.activeObject = asset;
            Debug.Log($"[PlayerMotion] 생성: {AssetPath}");
        }

        [MenuItem(Root + "2. Set Player Interpolation (Interpolate)")]
        private static void SetInterpolation() {
            var root = PrefabUtility.LoadPrefabContents(PlayerPrefabPaths.Final);
            try {
                if (!root.TryGetComponent<Rigidbody2D>(out var body)) {
                    Debug.LogError($"[PlayerMotion] {PlayerPrefabPaths.Final}에 Rigidbody2D 없음");
                    return;
                }

                var before = body.interpolation;
                body.interpolation = RigidbodyInterpolation2D.Interpolate;
                PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPaths.Final);
                Debug.Log($"[PlayerMotion] {PlayerPrefabPaths.Final} 보간 {before} → {body.interpolation} " +
                          $"(충돌 감지 {body.collisionDetectionMode}, 머티리얼 {Describe(body.sharedMaterial)})");
            }
            finally {
                PrefabUtility.UnloadPrefabContents(root);
            }

            LogCopyOverride();
        }

        private static void LogCopyOverride() {
            var copy = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPaths.Copy);
            if (copy == null || !copy.TryGetComponent<Rigidbody2D>(out var body))
                return;

            Debug.Log($"[PlayerMotion] {PlayerPrefabPaths.Copy} 보간 = {body.interpolation}" +
                      (body.interpolation == RigidbodyInterpolation2D.Interpolate ? "" : " (Variant 오버라이드 확인 필요)"));
        }

        private static string Describe(PhysicsMaterial2D material) =>
            material == null ? "없음" : $"{material.name} 마찰 {material.friction} / {material.frictionCombine}";
    }
}
