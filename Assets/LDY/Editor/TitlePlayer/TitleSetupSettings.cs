using UnityEditor;
using UnityEngine;

namespace LDY.Script.Editor {
    // 팀원 에셋을 경로 문자열 대신 참조로 보관 - 파일명이 바뀌어도 GUID로 따라감
    // Editor 폴더라 빌드 제외
    public sealed class TitleSetupSettings : ScriptableObject {
        public const string Folder = "Assets/LDY/Editor/Settings";
        public const string AssetPath = Folder + "/TitleSetupSettings.asset";

        // 최초 생성 시 기본값: JJB 플레이어 물리 재질(현재 Assets/JJB/JJBPM2D.physicsMaterial2D)
        private const string DefaultPhysicsMaterialGuid = "019de775d98a4c648ace45e888bef39e";

        [Tooltip("AltPlayer Rigidbody2D의 물리 재질. 비우면 Setup Title Scene이 기존 재질을 덮어쓰지 않고 경고만 남긴다")]
        public PhysicsMaterial2D playerPhysicsMaterial;

        public static TitleSetupSettings LoadOrCreate() {
            var settings = AssetDatabase.LoadAssetAtPath<TitleSetupSettings>(AssetPath);
            if (settings != null) return settings;

            settings = CreateInstance<TitleSetupSettings>();
            var materialPath = AssetDatabase.GUIDToAssetPath(DefaultPhysicsMaterialGuid);
            settings.playerPhysicsMaterial = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(materialPath);
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/LDY/Editor", "Settings");
            AssetDatabase.CreateAsset(settings, AssetPath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Title] {AssetPath} 만듦. 물리 재질 = " +
                      (settings.playerPhysicsMaterial != null ? materialPath : $"없음(GUID {DefaultPhysicsMaterialGuid}를 찾지 못함)"));
            return settings;
        }
    }
}
