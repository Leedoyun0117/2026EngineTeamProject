using System;
using System.Collections.Generic;
using System.Linq;
using LDY.CameraFollow;
using LDY.Hive;
using LDY.Spider;
using LDY.TrapSpawn;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace LDY.HiveEditor {
    // 2-3 씬 배치를 돕는 메뉴. Dry Run은 바뀔 내용만 로그로 보이고, Apply는 열려 있는 2-3 씬을 Undo로 되돌릴 수 있게 고친다.
    // 저장은 하지 않는다. 결과를 확인하고 사용자가 씬을 저장한다. 실행도 사용자가 한다.
    internal static class Stage23Placement {
        private const string SceneName = "Stage2-3_2-3";

        // 툴 기준 위치(월드 좌표, 칸 중심 x+0.5, 19.5-y)
        // 거미 높이: 2-3 카메라(직교 5, 경계 y 0~20)는 플레이어가 바닥(y 2)에 있으면 화면 위가 y 10이다.
        // 몸 높이 2.25(반 1.125)가 위 여유 0.4 이상으로 들어오려면 y <= 8.475 → 8.4. 소켓 y 약 7.9~8.0이라 바닥(y 2)과 낙차 약 5.9~6.0, 다리 길이 10으로 충분히 닿는다.
        private static readonly Vector2 SpiderTarget = new Vector2(67f, 8.4f);
        // 공격 구역(월드): 벽 바로 앞, 바닥(y 2)에서 플레이어 키(0.61)+1칸
        private static readonly Vector2 ZoneMin = new Vector2(60f, 2f);
        private static readonly Vector2 ZoneMax = new Vector2(63.5f, 3.6f);
        private const float ZoneEntryDelay = 0.4f;
        private static readonly Vector2 RopeAnchor = new Vector2(44.5f, 10f);
        private static readonly Vector2 HiveCenter = new Vector2(44.5f, 5f);
        private static readonly Vector2 ButtonCenter = new Vector2(55.5f, 2.3375f);
        // 기획 확인 필요: 버튼이 곰덫을 만들 자리. 우선 벌집이 떨어질 쪽 바닥에 둔다. 씬의 TrapSpawnPoint를 옮겨 조절한다.
        private static readonly Vector2 DefaultTrapSpawn = new Vector2(57.5f, 2.5625f);
        // 거미 근처 카메라 축소 구역(월드). 직교 5 → 6, 카메라 중심 y 6.5(화면 y 0.5~12.5, 가로 반폭 약 10.7은 맵 끝 x 80 안)
        private static readonly Vector2 CameraZoneMin = new Vector2(55f, 0f);
        private static readonly Vector2 CameraZoneMax = new Vector2(70f, 20f);
        private const float CameraZoomSize = 6f;
        private const float CameraCenterY = 6.5f;
        private const string CameraZoneName = "SpiderCameraZone";
        // 거미 왼쪽 경계의 보이지 않는 벽. 플레이어 레이어만 막고, 거미가 처치되면 꺼진다.
        private const float WallX = 63.5f;
        private const float WallBottomY = 0f;
        private const float WallTopY = 24f;
        private const string WallName = "SpiderBlockWall";
        private const float RopeMatchRadius = 0.6f;
        private const float ButtonMatchRadius = 0.8f;

        [MenuItem("LDY/Stage2/2-3 Placement/Dry Run")]
        public static void DryRun() => Run(false);

        [MenuItem("LDY/Stage2/2-3 Placement/Apply")]
        public static void Apply() => Run(true);

        private static void Run(bool apply) {
            var scene = SceneManager.GetActiveScene();
            var log = new List<string>();
            var tag = apply ? "[적용]" : "[계획]";
            if (scene.name != SceneName) {
                Debug.LogError($"[Stage23] 열린 씬이 {SceneName}이 아닙니다(현재: {scene.name}). 2-3 씬을 연 뒤 다시 실행하세요.");
                return;
            }

            var hivePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(HivePaths.HivePrefab);
            var buttonPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(HivePaths.ButtonPrefab);
            if (hivePrefab == null || buttonPrefab == null) {
                Debug.LogError("[Stage23] 프리팹이 없습니다. 먼저 메뉴 LDY/Stage2/2-3 Hive/Build Prefabs 를 실행하세요.");
                return;
            }

            if (apply)
                Undo.IncrementCurrentGroup();
            var group = Undo.GetCurrentGroup();

            MoveSpider(apply, tag, log);
            var hiveParent = RemoveTempBlock(apply, tag, log);
            PlaceHive(apply, tag, log, scene, hivePrefab, hiveParent);
            ReplaceButton(apply, tag, log, scene, buttonPrefab);
            PlaceWall(apply, tag, log, scene);
            PlaceCameraZone(apply, tag, log, scene);

            if (apply) {
                Undo.SetCurrentGroupName("2-3 배치");
                Undo.CollapseUndoOperations(group);
                EditorSceneManager.MarkSceneDirty(scene);
                log.Add("[적용] 씬이 바뀌었습니다. 확인 후 저장하세요(Ctrl+Z로 되돌릴 수 있음).");
            }
            else {
                log.Add("[계획] 아무것도 바꾸지 않았습니다. 적용은 LDY/Stage2/2-3 Placement/Apply.");
            }

            Debug.Log("[Stage23] " + (apply ? "Apply" : "Dry Run") + "\n" + string.Join("\n", log));
        }

        private static void MoveSpider(bool apply, string tag, List<string> log) {
            var spiders = Object.FindObjectsByType<SpiderController>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (spiders.Length != 1) {
                log.Add($"[건너뜀] 거미: SpiderController가 {spiders.Length}개라 옮기지 않음(1개여야 함)");
                return;
            }

            var spider = spiders[0].transform;
            log.Add($"{tag} 거미 '{spider.name}' (부모 {ParentName(spider)}) {Format(spider.position)} → ({SpiderTarget.x}, {SpiderTarget.y}). " +
                    $"공격 구역 x {ZoneMin.x}~{ZoneMax.x}, y {ZoneMin.y}~{ZoneMax.y}, 구역 진입 대기 {ZoneEntryDelay}초");
            if (!apply)
                return;

            Undo.RecordObject(spider, "Move Spider");
            spider.position = new Vector3(SpiderTarget.x, SpiderTarget.y, spider.position.z);
            var so = new SerializedObject(spiders[0]);
            so.FindProperty("useAttackZone").boolValue = true;
            so.FindProperty("zoneMin").vector2Value = ZoneMin;
            so.FindProperty("zoneMax").vector2Value = ZoneMax;
            so.FindProperty("zoneEntryDelay").floatValue = ZoneEntryDelay;
            so.ApplyModifiedProperties();
        }

        // 분홍 임시 블록(Temp_공격하는 무언가?)을 지우고 그 부모(그룹)를 돌려준다.
        private static Transform RemoveTempBlock(bool apply, string tag, List<string> log) {
            var temps = AllTransforms().Where(t => t.name.StartsWith("Temp_") && t.name.Contains("공격하는")).ToList();
            if (temps.Count == 0) {
                log.Add("[건너뜀] 분홍 임시 블록: 'Temp_공격하는 무언가?'를 못 찾음(이미 지웠을 수 있음)");
                return null;
            }

            var parent = temps[0].parent;
            foreach (var temp in temps) {
                log.Add($"{tag} 분홍 임시 블록 삭제: '{temp.name}' {Format(temp.position)} (부모 {ParentName(temp)})");
                if (apply)
                    Undo.DestroyObjectImmediate(temp.gameObject);
            }

            return parent;
        }

        private static void PlaceHive(bool apply, string tag, List<string> log, Scene scene, GameObject prefab, Transform parent) {
            var existingHives = Object.FindObjectsByType<HiveController>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (existingHives.Length > 0) {
                // 이미 있으면 건너뛰지 않고 스케일만 1로 맞춘다(PPU 40이면 1이어야 한다).
                foreach (var placed in existingHives) {
                    if (placed.transform.localScale == Vector3.one)
                        continue;

                    log.Add($"{tag} 벌집 '{placed.name}' 스케일 {placed.transform.localScale} → (1, 1, 1)");
                    if (apply) {
                        Undo.RecordObject(placed.transform, "Fix Hive Scale");
                        placed.transform.localScale = Vector3.one;
                    }
                }

                log.Add("[건너뜀] 벌집: 씬에 이미 HiveController가 있음(스케일만 확인)");
                return;
            }

            var rope = FindRope();
            if (rope == null) {
                log.Add($"[건너뜀] 벌집: 로프 끝(월드 {Format(RopeAnchor)}) 근처에서 RopeHangController를 못 찾음");
                return;
            }

            var line = rope.GetComponentInChildren<LineRenderer>(true);
            if (line == null) {
                log.Add($"[건너뜀] 벌집: 로프 '{rope.name}'에 LineRenderer가 없음");
                return;
            }

            log.Add($"{tag} 벌집 프리팹을 {Format(HiveCenter)}에 놓고 ropeLine = 로프 '{rope.name}' {Format(rope.transform.position)}의 LineRenderer로 연결 (부모 {(parent != null ? parent.name : "씬 루트")})");
            if (!apply)
                return;

            var hive = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            Undo.RegisterCreatedObjectUndo(hive, "Create Hive");
            if (parent != null)
                hive.transform.SetParent(parent, false);
            hive.transform.position = new Vector3(HiveCenter.x, HiveCenter.y, 0f);
            SerializedWire.Ref(hive.GetComponent<HiveController>(), "ropeLine", line);
        }

        private static void ReplaceButton(bool apply, string tag, List<string> log, Scene scene, GameObject prefab) {
            var existingButtons = Object.FindObjectsByType<TrapSpawnButton>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (existingButtons.Length > 0) {
                // 이미 있으면 건너뛰지 않고 곰덫 생성 지점만 새 값으로 맞춘다.
                foreach (var placed in existingButtons) {
                    var so = new SerializedObject(placed);
                    var spawnTransform = so.FindProperty("spawnPoint").objectReferenceValue as Transform;
                    if (spawnTransform == null) {
                        log.Add($"[건너뜀] 버튼 '{placed.name}': spawnPoint가 비어 있음(씬에서 TrapSpawnPoint를 연결하세요)");
                        continue;
                    }

                    log.Add($"{tag} 버튼 '{placed.name}'의 곰덫 생성 지점 '{spawnTransform.name}' {Format(spawnTransform.position)} → {Format(DefaultTrapSpawn)}");
                    if (apply) {
                        Undo.RecordObject(spawnTransform, "Move TrapSpawnPoint");
                        spawnTransform.position = new Vector3(DefaultTrapSpawn.x, DefaultTrapSpawn.y, spawnTransform.position.z);
                    }
                }

                log.Add("[건너뜀] 버튼: 씬에 이미 TrapSpawnButton이 있음(생성 지점만 확인). 생성 지점 반경 0.3 안에 작동 전 곰덫이 있으면 버튼이 곰덫을 만들지 않는다");
                return;
            }

            var old = Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(m => m != null && m.GetType().Name == "NormalButton" &&
                            Vector2.Distance(m.transform.position, ButtonCenter) < ButtonMatchRadius)
                .Select(m => m.transform).FirstOrDefault();
            if (old == null) {
                log.Add($"[건너뜀] 버튼: 월드 {Format(ButtonCenter)} 근처에서 NormalButton을 못 찾음");
                return;
            }

            log.Add($"{tag} 버튼 교체: NormalButton '{old.name}' {Format(old.position)} (부모 {ParentName(old)}) 삭제 → TrapSpawnButton 프리팹을 같은 자리·같은 부모에 생성. " +
                    $"곰덫 생성 위치 표시용 빈 오브젝트 'TrapSpawnPoint'를 {Format(DefaultTrapSpawn)}에 만들어 spawnPoint에 연결(기획 확인 필요, 옮겨서 조절)");
            if (!apply)
                return;

            var parent = old.parent;
            var position = old.position;
            var button = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            Undo.RegisterCreatedObjectUndo(button, "Create TrapSpawnButton");
            button.transform.SetParent(parent, false);
            button.transform.position = position;

            var point = new GameObject("TrapSpawnPoint");
            Undo.RegisterCreatedObjectUndo(point, "Create TrapSpawnPoint");
            point.transform.SetParent(parent, false);
            point.transform.position = new Vector3(DefaultTrapSpawn.x, DefaultTrapSpawn.y, 0f);
            SerializedWire.Ref(button.GetComponent<TrapSpawnButton>(), "spawnPoint", point.transform);

            Undo.DestroyObjectImmediate(old.gameObject);
        }

        private static void PlaceWall(bool apply, string tag, List<string> log, Scene scene) {
            var existingWalls = Object.FindObjectsByType<SpiderBlockWall>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var spiders = Object.FindObjectsByType<SpiderController>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (spiders.Length != 1) {
                log.Add($"[건너뜀] 거미 뒤 벽: SpiderController가 {spiders.Length}개라 연결할 수 없음(1개여야 함)");
                return;
            }

            var verb = existingWalls.Length > 0 ? "갱신" : "생성";
            log.Add($"{tag} 거미 뒤 벽 '{WallName}' {verb}: x {WallX}, y {WallBottomY}~{WallTopY}, 모든 물체를 막는 단순한 고체(레이어 오버라이드 없음), 레이어 Default(Ground 아님), 거미 '{spiders[0].name}' 처치 시 꺼짐");
            if (!apply)
                return;

            GameObject wall;
            if (existingWalls.Length > 0) {
                wall = existingWalls[0].gameObject;
                Undo.RecordObject(wall, "Update SpiderBlockWall");
            }
            else {
                wall = new GameObject(WallName);
                Undo.RegisterCreatedObjectUndo(wall, "Create SpiderBlockWall");
                SceneManager.MoveGameObjectToScene(wall, scene);
                Undo.AddComponent<SpiderBlockWall>(wall);
            }

            wall.layer = 0;
            wall.transform.position = new Vector3(WallX, (WallBottomY + WallTopY) * 0.5f, 0f);
            var component = wall.GetComponent<SpiderBlockWall>();
            SerializedWire.Ref(component, "spider", spiders[0]);
            var so = new SerializedObject(component);
            so.FindProperty("wallX").floatValue = WallX;
            so.FindProperty("bottomY").floatValue = WallBottomY;
            so.FindProperty("topY").floatValue = WallTopY;
            so.ApplyModifiedPropertiesWithoutUndo();
            var box = wall.GetComponent<BoxCollider2D>();
            if (box != null) {
                Undo.RecordObject(box, "Update SpiderBlockWall");
                box.includeLayers = 0;
                box.excludeLayers = 0;
                box.isTrigger = false;
            }
        }

        private static void PlaceCameraZone(bool apply, string tag, List<string> log, Scene scene) {
            var existing = Object.FindObjectsByType<ZoneCameraAdjust>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var verb = existing.Length > 0 ? "갱신" : "생성";
            log.Add($"{tag} 카메라 구역 '{CameraZoneName}' {verb}: x {CameraZoneMin.x}~{CameraZoneMax.x}, 직교 크기 → {CameraZoomSize}(축소), 카메라 중심 y {CameraCenterY}");
            if (!apply)
                return;

            GameObject zone;
            if (existing.Length > 0) {
                zone = existing[0].gameObject;
            }
            else {
                zone = new GameObject(CameraZoneName);
                Undo.RegisterCreatedObjectUndo(zone, "Create SpiderCameraZone");
                SceneManager.MoveGameObjectToScene(zone, scene);
                Undo.AddComponent<ZoneCameraAdjust>(zone);
            }

            var component = zone.GetComponent<ZoneCameraAdjust>();
            Undo.RecordObject(component, "Update SpiderCameraZone");
            var so = new SerializedObject(component);
            so.FindProperty("zoneMin").vector2Value = CameraZoneMin;
            so.FindProperty("zoneMax").vector2Value = CameraZoneMax;
            so.FindProperty("zoomSize").floatValue = CameraZoomSize;
            so.FindProperty("centerY").floatValue = CameraCenterY;
            so.FindProperty("transitionSeconds").floatValue = 0.6f;
            so.ApplyModifiedProperties();
        }

        private static Transform FindRope() {
            return Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(m => m != null && m.GetType().Name == "RopeHangController" &&
                            Vector2.Distance(m.transform.position, RopeAnchor) < RopeMatchRadius)
                .Select(m => m.transform).FirstOrDefault();
        }

        private static IEnumerable<Transform> AllTransforms() {
            var scene = SceneManager.GetActiveScene();
            foreach (var root in scene.GetRootGameObjects())
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                    yield return t;
        }

        private static string ParentName(Transform t) => t.parent != null ? t.parent.name : "씬 루트";

        private static string Format(Vector3 v) => $"({v.x:0.###}, {v.y:0.###})";
    }
}
