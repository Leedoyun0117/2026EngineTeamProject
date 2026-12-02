using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace LDY.Crt.Editor {
    // 메뉴는 순서대로 사용자가 직접 누른다. 2번은 팀이 같이 쓰는 렌더러 에셋을 고치므로 확인 창을 띄운다.
    internal static class CrtMenu {
        private const string Root = "LDY/Crt/";
        private const string Folder = "Assets/LDY/Resources";
        private const string SettingsPath = Folder + "/" + CrtSettings.ResourceName + ".asset";
        private const string RendererPath = "Assets/Settings/Renderer2D.asset";
        private const string ShaderName = "LDY/CrtPost";

        [MenuItem(Root + "1. Create Settings Asset")]
        private static void CreateSettingsAsset() {
            var asset = EnsureSettings();
            Selection.activeObject = asset;
        }

        [MenuItem(Root + "2. Register Renderer Feature (Renderer2D 수정)")]
        private static void Register() {
            var renderer = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(RendererPath);
            if (renderer == null) {
                Debug.LogError($"[Crt] {RendererPath} 를 찾을 수 없음");
                return;
            }

            if (FindFeature(renderer) != null) {
                Debug.Log("[Crt] 이미 등록되어 있음");
                Selection.activeObject = renderer;
                return;
            }

            var shader = Shader.Find(ShaderName);
            if (shader == null) {
                Debug.LogError($"[Crt] {ShaderName} 셰이더를 찾을 수 없음. 셰이더 컴파일 에러를 확인하세요.");
                return;
            }

            if (!EditorUtility.DisplayDialog("CRT 렌더러 피처 등록",
                    $"{RendererPath} 는 모든 팀원이 같이 쓰는 렌더러입니다.\n" +
                    "CRT 피처 하나(+서브에셋)가 추가되고 이 파일이 변경됩니다.\n" +
                    "커밋 전에 팀원과 합의했는지 확인하세요. 계속할까요?", "등록", "취소"))
                return;

            EnsureSettings();

            var feature = ScriptableObject.CreateInstance<CrtRendererFeature>();
            feature.name = nameof(CrtRendererFeature);
            var featureSo = new SerializedObject(feature);
            featureSo.FindProperty("shader").objectReferenceValue = shader;
            featureSo.ApplyModifiedPropertiesWithoutUndo();

            AssetDatabase.AddObjectToAsset(feature, renderer);
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out _, out long localId);

            var so = new SerializedObject(renderer);
            var features = so.FindProperty("m_RendererFeatures");
            var map = so.FindProperty("m_RendererFeatureMap");
            features.arraySize++;
            features.GetArrayElementAtIndex(features.arraySize - 1).objectReferenceValue = feature;
            map.arraySize++;
            map.GetArrayElementAtIndex(map.arraySize - 1).longValue = localId;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(renderer);
            EditorUtility.SetDirty(feature);
            AssetDatabase.SaveAssets();
            Debug.Log("[Crt] Renderer2D에 CRT 피처 등록 완료. 끄려면 F4 또는 메뉴 3");
        }

        [MenuItem(Root + "3. Unregister Renderer Feature (완전 제거)")]
        private static void Unregister() {
            var renderer = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(RendererPath);
            var feature = renderer != null ? FindFeature(renderer) : null;
            if (feature == null) {
                Debug.Log("[Crt] 등록된 CRT 피처가 없음");
                return;
            }

            var so = new SerializedObject(renderer);
            var features = so.FindProperty("m_RendererFeatures");
            var map = so.FindProperty("m_RendererFeatureMap");
            for (var i = features.arraySize - 1; i >= 0; i--) {
                var element = features.GetArrayElementAtIndex(i);
                if (element.objectReferenceValue != feature) continue;
                element.objectReferenceValue = null;
                features.DeleteArrayElementAtIndex(i);
                if (i < map.arraySize) map.DeleteArrayElementAtIndex(i);
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.RemoveObjectFromAsset(feature);
            Object.DestroyImmediate(feature, true);
            EditorUtility.SetDirty(renderer);
            AssetDatabase.SaveAssets();
            Debug.Log("[Crt] CRT 피처 제거 완료");
        }

        private static CrtRendererFeature FindFeature(ScriptableRendererData renderer) {
            foreach (var f in renderer.rendererFeatures)
                if (f is CrtRendererFeature crt) return crt;
            return null;
        }

        private static CrtSettings EnsureSettings() {
            var existing = AssetDatabase.LoadAssetAtPath<CrtSettings>(SettingsPath);
            if (existing != null) return existing;

            Directory.CreateDirectory(Folder);
            AssetDatabase.Refresh();
            var asset = ScriptableObject.CreateInstance<CrtSettings>();
            AssetDatabase.CreateAsset(asset, SettingsPath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Crt] 생성: {SettingsPath}");
            return asset;
        }
    }
}
