using LDY.FloorDark;
using UnityEditor;
using UnityEngine;

namespace LDY.Script.Editor {
    // 3-2 층별 어둠 프리팹 1회 생성. 손으로 고친 값 보호 때문에 기존 프리팹은 덮어쓰지 않음
    // 씬은 안 건드림. 3-2 씬 원점(0,0,0)에 배치는 씬 담당자 몫
    public static class FloorDarkPrefabBuilder {
        public const string PrefabPath = "Assets/LDY/Prefab/FloorDark/FloorDark_3-2.prefab";
        private const string UnlitMaterialPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";

        // 3-2 타일맵(Platform) 기준 월드 좌표. 프리팹은 원점에 둔다는 전제
        // 층 경계는 바닥 슬래브 중간(y=17.5, 22.5). 어둠 판은 오른쪽 어두운 구간(x 11~34, 벽 포함)만
        // 층 구간은 왼쪽 통로(x 6~)까지 포함 - 통로를 빼려면 zone x를 11로
        private static readonly (string name, float top, float bottom)[] Bands = {
            ("1층", 17.5f, 13f),
            ("2층", 22.5f, 17.5f),
            ("3층", 27f, 22.5f)
        };

        private const float ZoneLeft = 6f;
        private const float ZoneRight = 34f;
        private const float PlateLeft = 11f;
        private const float PlateRight = 34f;

        [MenuItem("LDY/Build/FloorDark/Create 3-2 Prefab")]
        public static void CreateMenu() {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (existing != null) {
                Debug.Log($"FloorDark 프리팹이 이미 있다(덮어쓰지 않음): {PrefabPath}", existing);
                Selection.activeObject = existing;
                return;
            }

            EnsureFolder("Assets/LDY/Prefab", "FloorDark");

            var root = new GameObject("FloorDark_3-2");
            try {
                var controller = root.AddComponent<FloorDarkController>();
                var plates = new SpriteRenderer[Bands.Length];
                for (var i = 0; i < Bands.Length; i++)
                    plates[i] = NewPlate(root.transform, i);

                Wire(controller, plates);
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            } finally {
                Object.DestroyImmediate(root);
            }

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Debug.Log($"FloorDark 프리팹을 만들었다: {PrefabPath}\n3-2 씬 원점(0,0,0)에 끌어다 놓고 Scene 뷰에서 층 구간(색 박스)과 판(검정 박스)을 확인한다.", prefab);
            Selection.activeObject = prefab;
        }

        private static SpriteRenderer NewPlate(Transform parent, int index) {
            var band = Bands[index];
            var height = band.top - band.bottom;
            var go = new GameObject($"Plate_{index + 1}F");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3((PlateLeft + PlateRight) * 0.5f, (band.top + band.bottom) * 0.5f, -1f);
            go.transform.localScale = new Vector3(PlateRight - PlateLeft, height, 1f);

            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.color = new Color(0f, 0f, 0f, FloorDarkSettings.DefaultDarkAlpha);
            renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(UnlitMaterialPath);
            renderer.sortingOrder = 4;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return renderer;
        }

        private static void Wire(FloorDarkController controller, SpriteRenderer[] plates) {
            var serialized = new SerializedObject(controller);
            var floors = serialized.FindProperty("floors");
            floors.arraySize = Bands.Length;
            for (var i = 0; i < Bands.Length; i++) {
                var band = Bands[i];
                var entry = floors.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("name").stringValue = band.name;
                entry.FindPropertyRelative("zone").rectValue =
                    new Rect(ZoneLeft, band.bottom, ZoneRight - ZoneLeft, band.top - band.bottom);
                entry.FindPropertyRelative("plate").objectReferenceValue = plates[i];
            }

            serialized.FindProperty("plateMaterial").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<Material>(UnlitMaterialPath);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void EnsureFolder(string parent, string name) {
            if (!AssetDatabase.IsValidFolder($"{parent}/{name}"))
                AssetDatabase.CreateFolder(parent, name);
        }
    }
}
