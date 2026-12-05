using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using LDY.Cannonball;
using LDY.Piston;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace LDY.CannonballEditor {
    // 2-2 기획 피드백: 레버 하나를 "포탄에 맞으면 작동하는 스위치(BulletSwitch)"로 바꾼다.
    //  - Create BulletSwitch Prefab: 프리팹이 없을 때만 만든다(월드 2 레버 그림을 임시로 쓴다).
    //  - Replace 2-2 Lever (Dry Run/Apply): 2-2 씬 전용. 대상 레버와 같은 위치·회전·door 연결로 BulletSwitch를 놓고,
    //    원래 레버는 지우지 않고 비활성으로 남긴다(Ctrl+Z 또는 원래 레버를 다시 켜고 BulletSwitch를 지우면 되돌아간다).
    // Apply는 씬을 저장하지 않는다. 팀원 컴포넌트(Switch, CannonFor, Bullet)는 타입 이름 문자열과 SerializedObject로만 읽는다.
    internal static class BulletSwitchMenu {
        private const string Root = "LDY/Objects/";
        private const string PrefabPath = "Assets/LDY/Prefab/Objects/BulletSwitch.prefab";
        private const string LeverPrefabPath = "Assets/LDY/Prefab/Objects/LeverStage2_LDY.prefab";
        private const string SceneNamePrefix = "Stage2-2_";
        private const string LeverType = "HES.Script.Object.Switch";
        private const string CannonLeverType = "HES.Script.Object.For2_2.Switch";
        private const string CannonType = "HES.Script.Object.For2_2.CannonFor";
        private const string BulletType = "HES.Script.Object.Bullet";
        private const string GroundName = "Ground";

        // 교체 대상 레버: 방 안 오른쪽 벽에 붙은 레버(위층 바닥 아래, 오른쪽 세로 벽 옆).
        private static readonly Vector2 TargetPosition = new Vector2(103.5f, 6.5f);
        private const float TargetTolerance = 0.6f;
        private const float BulletRadius = 0.13f;   // Bullet.FixedUpdate의 지면 판정 원 반지름

        [MenuItem(Root + "Create BulletSwitch Prefab", priority = 95)]
        public static void CreatePrefab() {
            var log = new StringBuilder("[BulletSwitch] Create Prefab\n");
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null) {
                Debug.Log(log.AppendLine($"{PrefabPath} 가 이미 있다 → 아무것도 하지 않음.").ToString());
                return;
            }

            var lever = AssetDatabase.LoadAssetAtPath<GameObject>(LeverPrefabPath);
            var leverSr = lever != null ? lever.GetComponentInChildren<SpriteRenderer>(true) : null;
            if (leverSr == null || leverSr.sprite == null) {
                Debug.LogError(log.AppendLine($"중단: {LeverPrefabPath} 에서 W2 레버 그림을 읽지 못했다.").ToString());
                return;
            }

            var leverCol = lever.GetComponentInChildren<BoxCollider2D>(true);
            var go = new GameObject("BulletSwitch");
            try {
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = leverSr.sprite;   // 임시: W2 레버 그림(과녁 그림 필요). off/on은 ObjectAnim이 바꾼다. color는 건드리지 않는다.
                sr.drawMode = leverSr.drawMode;
                if (leverSr.drawMode != SpriteDrawMode.Simple) sr.size = leverSr.size;
                sr.sortingLayerID = leverSr.sortingLayerID;
                sr.sortingOrder = leverSr.sortingOrder;

                var col = go.AddComponent<BoxCollider2D>();
                col.isTrigger = true;
                col.size = leverCol != null ? leverCol.size : new Vector2(0.9f, 0.9f);
                col.offset = leverCol != null ? leverCol.offset : Vector2.zero;

                go.AddComponent<BulletSwitch>();
                PrefabUtility.SaveAsPrefabAsset(go, PrefabPath);
            }
            finally {
                UnityEngine.Object.DestroyImmediate(go);
            }

            Debug.Log(log.AppendLine($"만듦: {PrefabPath} (그림: {leverSr.sprite.name}, PPU {leverSr.sprite.pixelsPerUnit:0.##}, 콜라이더 트리거). 그림 필요: 월드 2 과녁").ToString());
        }

        [MenuItem(Root + "Replace 2-2 Lever With BulletSwitch (Dry Run)", priority = 96)]
        public static void DryRun() => Run(apply: false);

        [MenuItem(Root + "Replace 2-2 Lever With BulletSwitch (Apply)", priority = 97)]
        public static void Apply() => Run(apply: true);

        private static void Run(bool apply) {
            var log = new StringBuilder(apply ? "[BulletSwitch] Apply (씬 저장 안 함)\n" : "[BulletSwitch] Dry Run (아무것도 바꾸지 않음)\n");
            var scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || !scene.name.StartsWith(SceneNamePrefix)) {
                Debug.LogError(log.AppendLine($"중단: 이 메뉴는 2-2 전용이다. 지금 씬: '{scene.name}'. Stage2-2_2-2 를 열고 실행할 것.").ToString());
                return;
            }

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null || prefab.GetComponent<BulletSwitch>() == null) {
                Debug.LogError(log.AppendLine($"중단: {PrefabPath} 가 없다. 먼저 LDY/Objects/Create BulletSwitch Prefab 을 실행할 것.").ToString());
                return;
            }

            // ---- 레버 목록 ----
            var all = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).Select(t => t.gameObject).ToList();
            var levers = new List<LeverInfo>();
            foreach (var go in all) {
                var comps = go.GetComponents<MonoBehaviour>().Where(b => b != null).Select(b => b.GetType().FullName).ToList();
                var isDoorLever = comps.Contains(LeverType);
                var isCannonLever = comps.Contains(CannonLeverType);
                var fromLeverPrefab = PrefabUtility.GetCorrespondingObjectFromSource(go) != null &&
                                      AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromSource(go)) == LeverPrefabPath &&
                                      PrefabUtility.IsOutermostPrefabInstanceRoot(go);
                if (!isDoorLever && !isCannonLever && !fromLeverPrefab) continue;
                var info = new LeverInfo { Go = go, Components = comps, IsDoorLever = isDoorLever, IsCannonLever = isCannonLever };
                if (isDoorLever) {
                    var comp = go.GetComponents<MonoBehaviour>().First(b => b != null && b.GetType().FullName == LeverType);
                    info.Door = new SerializedObject(comp).FindProperty("door")?.objectReferenceValue as GameObject;
                }

                levers.Add(info);
            }

            log.AppendLine($"씬: {scene.path}\n레버 {levers.Count}개:");
            foreach (var l in levers) {
                var p = l.Go.transform.position;
                var kind = l.IsDoorLever ? $"문 레버(HES Switch, door={(l.Door != null ? $"'{l.Door.name}' @ ({l.Door.transform.position.x:0.##}, {l.Door.transform.position.y:0.##})" : "없음")})"
                    : l.IsCannonLever ? "대포 발사 트리거(For2_2.Switch → CannonFor, 플레이어가 닿으면 포탄 1발)"
                    : "그림만 레버(연결 컴포넌트 없음)";
                log.AppendLine($"  - '{l.Go.name}' 위치 ({p.x:0.##}, {p.y:0.##}), 회전 z {l.Go.transform.eulerAngles.z:0.#}, {(l.Go.activeSelf ? "켜짐" : "꺼짐")}: {kind}");
            }

            // ---- 대상 ----
            var candidates = levers.Where(l => l.IsDoorLever && l.Go.activeSelf && Vector2.Distance(l.Go.transform.position, TargetPosition) <= TargetTolerance).ToList();
            var already = all.Where(g => g.GetComponent<BulletSwitch>() != null && Vector2.Distance(g.transform.position, TargetPosition) <= TargetTolerance).ToList();
            if (already.Count > 0) {
                log.AppendLine($"\n이미 교체됨: BulletSwitch {string.Join(", ", already.Select(g => $"'{g.name}'"))} 가 대상 자리에 있다 → 할 일 없음.");
                Debug.Log(log.ToString());
                return;
            }

            if (candidates.Count != 1) {
                Debug.LogError(log.AppendLine($"\n중단: 대상 자리 ({TargetPosition.x}, {TargetPosition.y}) ±{TargetTolerance} 안의 켜진 문 레버가 {candidates.Count}개다(1개여야 함). 위 목록을 확인할 것.").ToString());
                return;
            }

            var target = candidates[0];
            if (target.Door == null) {
                Debug.LogError(log.AppendLine($"\n중단: '{target.Go.name}'의 door가 비어 있다.").ToString());
                return;
            }

            var tp = target.Go.transform;
            log.AppendLine($"\n교체 대상: '{target.Go.name}' 위치 ({tp.position.x:0.##}, {tp.position.y:0.##}), 회전 z {tp.eulerAngles.z:0.#}, 부모 '{(tp.parent != null ? tp.parent.name : "(씬 루트)")}'");
            log.AppendLine($"  door 목록(포탄이 맞으면 꺼짐): '{target.Door.name}' @ ({target.Door.transform.position.x:0.##}, {target.Door.transform.position.y:0.##}), 지금 {(target.Door.activeSelf ? "켜짐" : "꺼짐")}");
            log.AppendLine("  → BulletSwitch(래치) 를 같은 위치·회전·부모로 놓고, 원래 레버는 비활성으로 남김(지우지 않음)");

            ReportBulletPath(log, all, scene, tp.position);

            if (!apply) {
                log.AppendLine("\n요약: 레버 1개 → BulletSwitch 교체. 문제 없으면 (Apply) 실행 → 확인 후 직접 Ctrl+S.");
                Debug.Log(log.ToString());
                return;
            }

            if (!EditorUtility.DisplayDialog("2-2 레버 → 포탄 스위치", $"'{target.Go.name}' 을(를) BulletSwitch로 교체합니다.\n원래 레버는 비활성으로 남고, 씬은 저장하지 않습니다.", "적용", "취소")) return;

            Undo.IncrementCurrentGroup();
            var group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Replace Lever With BulletSwitch");

            var created = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            created.name = $"BulletSwitch ({target.Go.name})";
            created.transform.SetParent(tp.parent, false);
            created.transform.SetPositionAndRotation(tp.position, tp.rotation);
            created.transform.localScale = tp.localScale;

            var so = new SerializedObject(created.GetComponent<BulletSwitch>());
            var doorList = so.FindProperty("door");
            doorList.arraySize = 1;
            doorList.GetArrayElementAtIndex(0).objectReferenceValue = target.Door;
            so.FindProperty("latch").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
            Undo.RegisterCreatedObjectUndo(created, "Create BulletSwitch");

            Undo.RecordObject(target.Go, "Disable original lever");
            target.Go.SetActive(false);
            EditorUtility.SetDirty(target.Go);

            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(scene);
            Selection.activeGameObject = created;
            log.AppendLine($"\n결과: '{created.name}' 을(를) 놓고 '{target.Go.name}' 을(를) 껐다. 씬은 저장하지 않았다(확인 후 Ctrl+S, 되돌리려면 Ctrl+Z).");
            Debug.Log(log.ToString());
        }

        // 대포에서 나온 포탄이 스위치 위치까지 가는지 씬 배치로 계산한다: 발사 높이의 Ground 타일, 켜진 피스톤 머리, 비행 시간.
        private static void ReportBulletPath(StringBuilder log, List<GameObject> all, Scene scene, Vector3 switchPos) {
            log.AppendLine("\n포탄 경로 확인:");
            var cannon = all.SelectMany(g => g.GetComponents<MonoBehaviour>()).FirstOrDefault(b => b != null && b.GetType().FullName == CannonType);
            if (cannon == null) {
                log.AppendLine("  CannonFor를 가진 대포를 찾지 못해 계산하지 않음.");
                return;
            }

            var cso = new SerializedObject(cannon);
            var firePos = cso.FindProperty("firePos")?.objectReferenceValue as Transform;
            var bulletPrefab = cso.FindProperty("bulletPrefab")?.objectReferenceValue as GameObject;
            if (firePos == null) {
                log.AppendLine("  firePos가 비어 있어 계산하지 않음.");
                return;
            }

            var origin = (Vector2)firePos.position;
            Vector2 dir = cannon.transform.right;
            var speed = 0f;
            var bullet = bulletPrefab != null ? bulletPrefab.GetComponents<MonoBehaviour>().FirstOrDefault(b => b != null && b.GetType().FullName == BulletType) : null;
            if (bullet != null) speed = new SerializedObject(bullet).FindProperty("speed")?.floatValue ?? 0f;
            log.AppendLine($"  대포 '{cannon.name}' 발사점 ({origin.x:0.###}, {origin.y:0.###}), 방향 ({dir.x:0.##}, {dir.y:0.##}), 포탄 속도 {speed:0.##}");

            if (Mathf.Abs(dir.y) > 0.01f || dir.x <= 0f) {
                log.AppendLine("  수평 오른쪽 발사가 아니라 자동 계산을 생략함. 직접 확인할 것.");
                return;
            }

            var ground = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Tilemap>(true)).FirstOrDefault(m => m.gameObject.name == GroundName);
            var endX = switchPos.x;
            var blockX = float.PositiveInfinity;
            string blocker = null;
            if (ground != null) {
                var rowLow = Mathf.FloorToInt(origin.y - BulletRadius);
                var rowHigh = Mathf.FloorToInt(origin.y + BulletRadius);
                for (var x = Mathf.FloorToInt(origin.x); x <= Mathf.CeilToInt(endX); x++)
                    for (var y = rowLow; y <= rowHigh; y++)
                        if (ground.HasTile(new Vector3Int(x, y, 0)) && x + 1f > origin.x && x - BulletRadius < blockX) {
                            blockX = Mathf.Max(origin.x, x - BulletRadius);
                            blocker = $"Ground 타일 ({x}, {y})";
                        }
            }
            else log.AppendLine("  Ground 타일맵을 찾지 못해 타일은 확인하지 못함.");

            foreach (var rig in all.Select(g => g.GetComponent<PistonRig>()).Where(r => r != null && r.gameObject.activeInHierarchy)) {
                var r = rig.HeadWorldRect();
                if (r.yMax < origin.y - BulletRadius || r.yMin > origin.y + BulletRadius || r.xMax < origin.x) continue;
                var x = Mathf.Max(origin.x, r.xMin - BulletRadius);
                if (x < blockX) {
                    blockX = x;
                    blocker = $"켜진 피스톤 '{rig.name}' 머리 (x {r.xMin:0.##}~{r.xMax:0.##}, y {r.yMin:0.##}~{r.yMax:0.##})";
                }
            }

            var inactive = all.Select(g => g.GetComponent<PistonRig>()).Where(r => r != null && !r.gameObject.activeInHierarchy).ToList();
            foreach (var rig in inactive) {
                var r = rig.HeadWorldRect();
                if (r.yMax < origin.y - BulletRadius || r.yMin > origin.y + BulletRadius || r.xMax < origin.x || r.xMin > endX) continue;
                log.AppendLine($"  ⚠ 꺼진 피스톤 '{rig.name}' 머리 (x {r.xMin:0.##}~{r.xMax:0.##}, y {r.yMin:0.##}~{r.yMax:0.##}) 가 포탄 높이 {origin.y:0.##} 에 걸쳐 있다. 이 피스톤을 켜면 포탄이 여기서 막힌다(머리는 Ground 레이어).");
            }

            if (blockX < endX) {
                log.AppendLine($"  ✗ 막힘: x {blockX:0.##} 에서 {blocker} 에 막혀 스위치(x {endX:0.##})에 닿지 못한다.");
                log.AppendLine($"    제안: 스위치를 막힌 x({blockX:0.##}) 앞쪽, 포탄 높이({origin.y:0.##}) 근처(예: x {Mathf.Floor(blockX) - 0.5f:0.#}, y {Mathf.Floor(origin.y) + 0.5f:0.#})에 두거나, 막는 피스톤을 끈 채로 둘 것. (옮기지는 않음)");
            }
            else if (speed > 0f) {
                log.AppendLine($"  ✓ 발사 높이 y {origin.y:0.##} 에 막는 Ground 타일·켜진 피스톤 머리 없음. 스위치(x {endX:0.##})까지 {endX - origin.x:0.##}칸, 약 {(endX - origin.x - 0.5f) / speed:0.#}초 뒤 닿는다(발사는 플레이어가 대포 트리거 레버에 닿을 때 1발).");
            }
            else log.AppendLine($"  ✓ 막는 것 없음(속도를 읽지 못해 시간은 생략).");

            log.AppendLine("  (Ground 타일맵과 PistonRig 머리만 확인. 다른 콜라이더·Object 레이어는 확인하지 못함)");
        }

        private sealed class LeverInfo {
            public GameObject Go;
            public List<string> Components;
            public bool IsDoorLever;
            public bool IsCannonLever;
            public GameObject Door;
        }
    }
}
