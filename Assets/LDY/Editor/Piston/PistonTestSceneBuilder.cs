using System.Text;
using LDY.Piston;
using LDY.PlayerMerge;
using LDY.StageImport.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LDY.PistonEditor {
    // 바닥(y=0)·천장(y=8) 사이에 피스톤 셋: 1x1 / 2x2(축소하면 1칸 틈) / 4x3 거대(아래 상자 위에서 멈춤). 새 씬으로 만들어 저장한다.
    internal static class PistonTestSceneBuilder {
        private const float CeilingY = 8f;
        private const float RodLength = 1f;

        public static void Build(StringBuilder report) {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PistonPaths.Prefab);
            if (prefab == null) {
                report.AppendLine("중단: 피스톤 프리팹 없음 → 'LDY/Objects/Create Piston Prefabs' 먼저 실행");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            Camera();
            var square = AssetDatabase.LoadAssetAtPath<Sprite>(PistonPaths.FloorSprite);
            Block("Floor", new Rect(-15f, -1f, 34f, 1f), square);
            Block("Ceiling", new Rect(-15f, CeilingY, 34f, 1f), square);
            Block("WallLeft", new Rect(-16f, -1f, 1f, 10f), square);
            Block("WallRight", new Rect(19f, -1f, 1f, 10f), square);

            Piston(prefab, "Piston_1x1", -7f, new Vector2(1f, 1f));
            Piston(prefab, "Piston_2x2_ShrinkToPass", -2f, new Vector2(2f, 2f));
            Piston(prefab, "Piston_4x3_Giant", 8f, new Vector2(4f, 3f));
            Instantiate(WorldBoxMap.PathFor(2, out _), new Vector3(8f, 0.5f, 0f), report);
            Instantiate(PlayerPrefabPaths.Final, new Vector3(-12f, 0.5f, 0f), report);

            EditorSceneManager.SaveScene(scene, PistonPaths.TestScene);
            report.AppendLine("테스트 씬 저장: " + PistonPaths.TestScene);
        }

        private static void Camera() {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            go.transform.position = new Vector3(2f, 4f, -10f);
            var camera = go.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 6f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.16f, 0.18f, 0.22f);
        }

        private static void Block(string name, Rect rect, Sprite sprite) {
            var go = new GameObject(name) { layer = LayerMask.NameToLayer(PistonPaths.GroundLayer) };
            go.transform.position = rect.center;
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = new Color(0.45f, 0.5f, 0.58f);
            var unit = sprite != null ? (Vector2)sprite.bounds.size : Vector2.one;
            go.transform.localScale = new Vector3(rect.width / unit.x, rect.height / unit.y, 1f);
            go.AddComponent<BoxCollider2D>().size = unit;
        }

        private static void Piston(GameObject prefab, string name, float x, Vector2 size) {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.name = name;
            go.transform.position = new Vector3(x, CeilingY, 0f);
            go.GetComponent<PistonRig>().Configure(size, RodLength);
            foreach (var component in go.GetComponentsInChildren<Component>(true))
                PrefabUtility.RecordPrefabInstancePropertyModifications(component);
        }

        private static void Instantiate(string path, Vector3 position, StringBuilder report) {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) {
                report.AppendLine("⚠ 프리팹 없음(건너뜀): " + path);
                return;
            }

            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.transform.position = position;
        }
    }
}
