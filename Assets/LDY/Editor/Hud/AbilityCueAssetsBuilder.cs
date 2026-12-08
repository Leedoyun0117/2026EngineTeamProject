using System.Collections.Generic;
using LDY.Hud.Core;
using UnityEditor;
using UnityEngine;

namespace LDY.Hud.HudEditor {
    // AbilityCueSettings + 외곽선 머티리얼 생성. 기존 에셋은 빈 값만 채움(F2에서 바꾼 색·시간 보존)
    internal static class AbilityCueAssetsBuilder {
        public const string SettingsPath = "Assets/LDY/Resources/LDY/AbilityCueSettings.asset";
        public const string MaterialPath = HudPaths.Data + "/AbilityCueOutline.mat";
        public const string TintMaterialPath = HudPaths.Data + "/AbilityCueStopTint.mat";
        private const string ShaderName = "LDY/SpriteSilhouette";
        private const string TintShaderName = "LDY/SpriteStopTint";
        private static readonly AbilityId[] Outlined = { AbilityId.Pause, AbilityId.Cut, AbilityId.Drag, AbilityId.Alpha, AbilityId.Zoom };

        public static void Run(HudLog log) {
            var settings = AssetDatabase.LoadAssetAtPath<AbilityCueSettings>(SettingsPath);
            if (settings == null) {
                HudPaths.EnsureFolder("Assets/LDY/Resources/LDY");
                settings = ScriptableObject.CreateInstance<AbilityCueSettings>();
                AssetDatabase.CreateAsset(settings, SettingsPath);
                log.Info("새 설정 " + SettingsPath);
            }

            if (settings.outlineMaterial == null)
                settings.outlineMaterial = Material(log);
            if (settings.stopTintMaterial == null)
                settings.stopTintMaterial = TintMaterial(log);
            FillColors(settings, log);
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssetIfDirty(settings);
        }

        private static Material Material(HudLog log) {
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material != null)
                return material;

            var shader = Shader.Find(ShaderName);
            if (shader == null) {
                log.Warn($"셰이더 {ShaderName} 없음(Assets/LDY/Shader/SpriteSilhouette.shader 임포트 확인)");
                return null;
            }

            HudPaths.EnsureFolder(HudPaths.Data);
            material = new Material(shader) { name = "AbilityCueOutline" };
            AssetDatabase.CreateAsset(material, MaterialPath);
            log.Info("새 머티리얼 " + MaterialPath);
            return material;
        }

        private static Material TintMaterial(HudLog log) {
            var material = AssetDatabase.LoadAssetAtPath<Material>(TintMaterialPath);
            if (material != null)
                return material;

            var shader = Shader.Find(TintShaderName);
            if (shader == null) {
                log.Warn($"셰이더 {TintShaderName} 없음(Assets/LDY/Shader/SpriteStopTint.shader 임포트 확인)");
                return null;
            }

            HudPaths.EnsureFolder(HudPaths.Data);
            material = new Material(shader) { name = "AbilityCueStopTint" };
            AssetDatabase.CreateAsset(material, TintMaterialPath);
            log.Info("새 머티리얼 " + TintMaterialPath);
            return material;
        }

        // 빈 능력만 HudSkin 색으로 채움
        private static void FillColors(AbilityCueSettings settings, HudLog log) {
            var skin = AssetDatabase.LoadAssetAtPath<HudSkin>(HudPaths.Skin);
            var colors = new List<AbilityOutlineColor>(settings.outlineColors);
            foreach (var id in Outlined) {
                if (colors.Exists(c => c != null && c.id == id))
                    continue;

                var entry = skin != null ? skin.Find(id) : null;
                colors.Add(new AbilityOutlineColor { id = id, color = entry != null ? entry.color : Color.white });
                log.Info($"외곽선 색 {id} = #{ColorUtility.ToHtmlStringRGB(colors[colors.Count - 1].color)}");
            }

            settings.outlineColors = colors.ToArray();
        }
    }
}
