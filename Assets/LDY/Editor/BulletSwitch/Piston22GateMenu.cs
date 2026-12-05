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
    // 2-2 전용: Piston_LDY (3x3 @ 93,5)는 통로를 꽉 채워 내려찍을 수 없다. 그래서 "축소하면 포탄이 지나가는 고정 문"으로 바꾼다.
    //  1) 이 피스톤 인스턴스만 왕복을 끈다(PistonMotor·PistonCrush 비활성) 하고 위치를 고정한다. 확대·축소 대상(HTY)은 그대로 둔다.
    //  2) 크기 변경 기준점은 천장 쪽 머리 윗변이다: 머리 원점이 윗변이라 localScale이 줄면 윗변이 그대로 있고 아랫변이 올라온다.
    //  3) 대포(CannonFor)와 과녁 BulletSwitch를 각각 아래로 1칸 옮겨, 포탄이 원래 크기 머리에는 막히고 축소된 머리 밑으로는 지나가는지 계산해 출력한다.
    //  4) 레버(대포 발사 트리거)까지 축소 능력을 든 채로 갈 수 있는지 거리를 출력한다.
    // 씬 값만 바꾸고 저장하지 않는다. 다른 피스톤은 건드리지 않는다. 팀원 컴포넌트는 타입 이름 문자열과 SerializedObject로만 읽는다.
    internal static class Piston22GateMenu {
        private const string Root = "LDY/Objects/";
        private const string SceneNamePrefix = "Stage2-2_";
        private const string GroundName = "Ground";
        private const string CannonType = "HES.Script.Object.For2_2.CannonFor";
        private const string CannonLeverType = "HES.Script.Object.For2_2.Switch";
        private const string BulletType = "HES.Script.Object.Bullet";
        private const string ResizeType = "ReScaleObject_HTY";
        private const string SelectorType = "TargetSelector_HTY";

        // 대상 피스톤: 머리 사각형 중심이 이 근처(원래 y 5.03~8.03, x 93~96)인 Piston_LDY 하나.
        private static readonly Vector2 PistonHeadCenter = new Vector2(94.5f, 6.53f);
        private const float PistonTolerance = 0.6f;

        // 대포 루트와 과녁의 "옮기기 전 → 옮긴 뒤" y. 둘 다 아래로 1칸.
        private const float CannonYBefore = 6.625f, CannonYAfter = 5.625f;
        private static readonly Vector2 SwitchBefore = new Vector2(103.5f, 6.5f);
        private const float SwitchYAfter = 5.5f;
        private const float PosTolerance = 0.05f;
        private const float SwitchTolerance = 0.6f;

        private const float BulletRadius = 0.13f;   // Bullet.FixedUpdate의 지면 판정 원 반지름
        private const float FloorY = 5f;            // 통로 바닥(사용자 지정). 실제 타일 윗면은 아래에서 따로 읽는다.
        private const float DefaultDetectRange = 5f;

        [MenuItem(Root + "2-2 Piston Gate (Dry Run)", priority = 101)]
        public static void DryRun() => Run(apply: false);

        [MenuItem(Root + "2-2 Piston Gate (Apply)", priority = 102)]
        public static void Apply() => Run(apply: true);

        private static void Run(bool apply) {
            var log = new StringBuilder(apply ? "[PistonGate] Apply (씬 저장 안 함)\n" : "[PistonGate] Dry Run (아무것도 바꾸지 않음)\n");
            var scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || !scene.name.StartsWith(SceneNamePrefix)) {
                Debug.LogError(log.AppendLine($"중단: 2-2 전용 메뉴다. 지금 씬: '{scene.name}'. Stage2-2_2-2 를 열고 실행할 것.").ToString());
                return;
            }

            var roots = scene.GetRootGameObjects();
            var all = roots.SelectMany(r => r.GetComponentsInChildren<Transform>(true)).Select(t => t.gameObject).ToList();
            var ground = roots.SelectMany(r => r.GetComponentsInChildren<Tilemap>(true)).FirstOrDefault(m => m.gameObject.name == GroundName);
            if (ground == null) {
                Debug.LogError(log.AppendLine($"중단: '{GroundName}' 타일맵을 찾지 못했다.").ToString());
                return;
            }

            var errors = new List<string>();

            // ---- 피스톤 ----
            var rigs = roots.SelectMany(r => r.GetComponentsInChildren<PistonRig>(true)).ToList();
            var candidates = rigs.Where(r => {
                var rect = r.HeadWorldRect();
                return Mathf.Abs(rect.center.x - PistonHeadCenter.x) <= PistonTolerance && Mathf.Abs(rect.center.y - PistonHeadCenter.y) <= PistonTolerance;
            }).ToList();
            log.AppendLine($"씬: {scene.path}  Piston_LDY {rigs.Count}개 (이 메뉴는 머리 중심 ({PistonHeadCenter.x}, {PistonHeadCenter.y}) ±{PistonTolerance} 의 1개만 바꾼다)");
            if (candidates.Count != 1) {
                foreach (var r in rigs) {
                    var rect = r.HeadWorldRect();
                    log.AppendLine($"  - '{r.name}' 머리 x {rect.xMin:0.##}~{rect.xMax:0.##}, y {rect.yMin:0.##}~{rect.yMax:0.##}");
                }

                Debug.LogError(log.AppendLine($"\n중단: 대상 피스톤 후보가 {candidates.Count}개다(1개여야 함).").ToString());
                return;
            }

            var rig = candidates[0];
            var plan = PlanPiston(log, rig, ground, errors);

            // ---- 대포와 과녁 ----
            var cannon = all.SelectMany(g => g.GetComponents<MonoBehaviour>()).FirstOrDefault(b => b != null && b.GetType().FullName == CannonType);
            var bulletSwitch = all.Select(g => g.GetComponent<BulletSwitch>()).Where(b => b != null && b.gameObject.activeInHierarchy)
                .FirstOrDefault(b => Vector2.Distance(b.transform.position, SwitchBefore) <= SwitchTolerance ||
                                     Mathf.Abs(b.transform.position.x - SwitchBefore.x) <= SwitchTolerance && Mathf.Abs(b.transform.position.y - SwitchYAfter) <= SwitchTolerance);
            var cannonDelta = 0f;
            var switchDelta = 0f;
            Transform firePos = null;

            log.AppendLine("\n[대포·과녁]");
            if (cannon == null) errors.Add("CannonFor 를 가진 대포를 찾지 못함");
            else {
                firePos = new SerializedObject(cannon).FindProperty("firePos")?.objectReferenceValue as Transform;
                var y = cannon.transform.position.y;
                log.AppendLine($"  대포 '{cannon.name}' 루트 ({cannon.transform.position.x:0.###}, {y:0.###}), 발사점 {(firePos != null ? $"({firePos.position.x:0.###}, {firePos.position.y:0.###})" : "없음")}");
                if (firePos == null) errors.Add("대포 firePos 가 비어 있음");
                if (Mathf.Abs(y - CannonYBefore) <= PosTolerance) cannonDelta = -1f;
                else if (Mathf.Abs(y - CannonYAfter) <= PosTolerance) log.AppendLine("  이미 아래로 1칸 옮겨져 있다 → 옮기지 않음");
                else errors.Add($"대포 y {y:0.###} 가 예상({CannonYBefore} 또는 {CannonYAfter})과 다름");
            }

            if (bulletSwitch == null) errors.Add($"과녁 BulletSwitch(x {SwitchBefore.x}, y {SwitchBefore.y} 또는 {SwitchYAfter}) 를 찾지 못함 → 먼저 Replace 2-2 Lever With BulletSwitch 를 적용했는지 확인");
            else {
                var y = bulletSwitch.transform.position.y;
                log.AppendLine($"  과녁 '{bulletSwitch.name}' ({bulletSwitch.transform.position.x:0.###}, {y:0.###})");
                if (Mathf.Abs(y - SwitchBefore.y) <= PosTolerance) switchDelta = -1f;
                else if (Mathf.Abs(y - SwitchYAfter) <= PosTolerance) log.AppendLine("  이미 아래로 1칸 옮겨져 있다 → 옮기지 않음");
                else errors.Add($"과녁 y {y:0.###} 가 예상({SwitchBefore.y} 또는 {SwitchYAfter})과 다름");
            }

            if (errors.Count == 0) AnalyzeBulletPath(log, all, ground, cannon, firePos, bulletSwitch, cannonDelta, switchDelta, plan, rig, errors);
            ReportLever(log, all, plan, errors);

            if (errors.Count > 0) {
                log.AppendLine("\n✗ 문제:");
                foreach (var e in errors) log.AppendLine("  - " + e);
            }

            var changes = (plan.Needed ? 1 : 0) + (cannonDelta != 0f ? 1 : 0) + (switchDelta != 0f ? 1 : 0);
            log.AppendLine($"\n요약: 바꿀 것 {changes}개 (피스톤 {(plan.Needed ? "고정 문으로" : "이미 완료")}, 대포 {(cannonDelta != 0f ? "-1칸" : "그대로")}, 과녁 {(switchDelta != 0f ? "-1칸" : "그대로")})");

            if (!apply) {
                log.AppendLine(errors.Count == 0 ? "문제 없으면 (Apply) 실행 → 확인 후 직접 Ctrl+S." : "문제를 해결하기 전에는 Apply 가 중단된다.");
                if (errors.Count > 0) Debug.LogWarning(log.ToString()); else Debug.Log(log.ToString());
                return;
            }

            if (errors.Count > 0) {
                Debug.LogError(log.AppendLine("Apply 중단: 위 문제가 있어 아무것도 바꾸지 않았다.").ToString());
                return;
            }

            if (changes == 0) {
                Debug.Log(log.AppendLine("바꿀 것이 없다.").ToString());
                return;
            }

            if (!EditorUtility.DisplayDialog("2-2 피스톤 고정 문", $"'{rig.name}' 을(를) 왕복 없는 고정 문으로 바꾸고, 대포와 과녁을 아래로 1칸 옮깁니다.\nCtrl+Z 한 번으로 되돌릴 수 있고, 씬은 저장하지 않습니다.", "적용", "취소")) return;

            Undo.IncrementCurrentGroup();
            var group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("2-2 Piston Gate");

            if (plan.Needed) ApplyPiston(rig, plan, log);
            if (cannonDelta != 0f) Move(cannon.transform, cannonDelta, "Move Cannon Down");
            if (switchDelta != 0f) Move(bulletSwitch.transform, switchDelta, "Move BulletSwitch Down");

            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(scene);
            log.AppendLine("씬은 저장하지 않았다(확인 후 Ctrl+S, 되돌리려면 Ctrl+Z).");
            Debug.Log(log.ToString());
        }

        // ------------------------------------------------------------------ 피스톤

        private sealed class PistonPlan {
            public bool Needed;
            public Vector3 RootPosition;
            public Vector2 HeadSize;       // 기본 크기(스케일 1)의 머리 폭·높이
            public float CenterX;
            public float Top;              // 머리 윗변 y(천장 쪽 기준점)
            public float Small = 0.5f, Large = 1.5f;
            public GameObject HeadGo;

            // 윗변(Top)을 고정하고 s배로 줄거나 는 머리 사각형.
            public Rect RectAt(float s) => Rect.MinMaxRect(CenterX - HeadSize.x * s * 0.5f, Top - HeadSize.y * s, CenterX + HeadSize.x * s * 0.5f, Top);
        }

        private static PistonPlan PlanPiston(StringBuilder log, PistonRig rig, Tilemap ground, List<string> errors) {
            var head = rig.HeadWorldRect();
            var headGo = rig.Head != null ? rig.Head.gameObject : rig.gameObject;
            var motor = rig.GetComponentInChildren<PistonMotor>(true);
            var crush = rig.GetComponentInChildren<PistonCrush>(true);
            var scaleComp = headGo.GetComponents<MonoBehaviour>().FirstOrDefault(b => b != null && b.GetType().Name == ResizeType);
            var plan = new PistonPlan { HeadGo = headGo, HeadSize = rig.HeadSize, CenterX = head.center.x, Top = head.yMax };

            if (scaleComp != null) {
                var so = new SerializedObject(scaleComp);
                plan.Small = so.FindProperty("<_smallScale>k__BackingField")?.floatValue ?? 0.5f;
                plan.Large = so.FindProperty("<_largeScale>k__BackingField")?.floatValue ?? 1.5f;
            }

            if (Mathf.Abs(headGo.transform.localScale.y - 1f) > 0.001f) errors.Add($"머리 localScale 이 {headGo.transform.localScale.y:0.##} 로 1이 아님(씬에 저장된 크기 변경) → 1로 되돌린 뒤 실행");
            if (scaleComp == null) errors.Add($"머리에 {ResizeType} 가 없어 확대·축소 대상이 아님");
            if (rig.Direction != PistonDirection.Down) errors.Add($"피스톤 방향이 {rig.Direction} (Down이어야 윗변이 기준점)");

            var root = rig.transform;
            var rotated = Quaternion.Angle(root.rotation, Quaternion.identity) > 0.1f;
            var motorOff = motor == null || !motor.enabled;
            var crushOff = crush == null || !crush.enabled;
            var atTop = Mathf.Abs(root.position.y - plan.Top) <= 0.001f && rig.RodLength <= 0.001f;
            plan.RootPosition = new Vector3(root.position.x, plan.Top, root.position.z);
            plan.Needed = rotated || !motorOff || !crushOff || !atTop;

            log.AppendLine($"\n[피스톤] '{rig.name}'");
            log.AppendLine($"  지금: 루트 ({root.position.x:0.###}, {root.position.y:0.###}) 회전 z {root.eulerAngles.z:0.#}°, 기둥 길이 {rig.RodLength:0.##}, 머리 {plan.HeadSize.x:0.##}x{plan.HeadSize.y:0.##}, 머리 y {head.yMin:0.###}~{head.yMax:0.###}, 레이어 {LayerMask.LayerToName(headGo.layer)}");
            log.AppendLine($"  모터 {(motor == null ? "없음" : motor.enabled ? "켜짐" : "꺼짐")}, PistonCrush {(crush == null ? "없음" : crush.enabled ? "켜짐" : "꺼짐")}, 확대·축소 대상 {(scaleComp != null ? $"예(축소 {plan.Small:0.##}배, 확대 {plan.Large:0.##}배)" : "아니오")}");

            // 머리 윗변이 닿는 천장 아랫면(참고).
            var col = Mathf.FloorToInt(plan.CenterX);
            for (var y = Mathf.FloorToInt(plan.Top - 0.1f); y < Mathf.FloorToInt(plan.Top) + 10; y++)
                if (ground.HasTile(new Vector3Int(col, y, 0))) {
                    log.AppendLine($"  천장: 열 {col} 의 첫 Ground 타일 아랫면 y {y:0.##} (머리 윗변 {plan.Top:0.###} → {plan.Top - y:0.###} 겹침/접촉)");
                    break;
                }

            if (plan.Needed) {
                log.AppendLine($"  → 고침: 회전 0°, 루트 (x {plan.RootPosition.x:0.###}, y {plan.RootPosition.y:0.###}), 기둥 길이 0, 방향 Down(머리 원점 = 윗변), 모터·PistonCrush 끔");
                log.AppendLine($"    머리 사각형(월드 y): 기본 {plan.RectAt(1f).yMin:0.###}~{plan.Top:0.###}, 축소 {plan.RectAt(plan.Small).yMin:0.###}~{plan.Top:0.###}, 확대 {plan.RectAt(plan.Large).yMin:0.###}~{plan.Top:0.###}(확대하면 바닥 y {FloorY} 아래로 {FloorY - plan.RectAt(plan.Large).yMin:0.##} 파고든다)");
            }
            else log.AppendLine("  이미 고정 문 상태 → 바꾸지 않음");

            return plan;
        }

        private static void ApplyPiston(PistonRig rig, PistonPlan plan, StringBuilder log) {
            Undo.RegisterFullObjectHierarchyUndo(rig.gameObject, "2-2 Piston Gate");
            rig.transform.SetPositionAndRotation(plan.RootPosition, Quaternion.identity);
            rig.Configure(plan.HeadSize, 0f, PistonDirection.Down);
            foreach (var motor in rig.GetComponentsInChildren<PistonMotor>(true)) motor.enabled = false;
            foreach (var crush in rig.GetComponentsInChildren<PistonCrush>(true)) crush.enabled = false;
            foreach (var component in rig.GetComponentsInChildren<Component>(true))
                if (component != null)
                    PrefabUtility.RecordPrefabInstancePropertyModifications(component);
            EditorUtility.SetDirty(rig);
            var after = rig.HeadWorldRect();
            log.AppendLine($"  적용: 머리 사각형 x {after.xMin:0.###}~{after.xMax:0.###}, y {after.yMin:0.###}~{after.yMax:0.###} (예상 y {plan.RectAt(1f).yMin:0.###}~{plan.Top:0.###})");
        }

        private static void Move(Transform t, float deltaY, string label) {
            Undo.RecordObject(t, label);
            t.position += new Vector3(0f, deltaY, 0f);
            EditorUtility.SetDirty(t);
            PrefabUtility.RecordPrefabInstancePropertyModifications(t);
        }

        // ------------------------------------------------------------------ 포탄 경로

        private static void AnalyzeBulletPath(StringBuilder log, List<GameObject> all, Tilemap ground, MonoBehaviour cannon, Transform firePos,
            BulletSwitch bulletSwitch, float cannonDelta, float switchDelta, PistonPlan plan, PistonRig rig, List<string> errors) {
            log.AppendLine("\n[포탄 경로] (옮긴 뒤 기준)");
            var fire = (Vector2)firePos.position + new Vector2(0f, cannonDelta);
            var sw = (Vector2)bulletSwitch.transform.position + new Vector2(0f, switchDelta);
            Vector2 dir = cannon.transform.right;
            var bulletPrefab = new SerializedObject(cannon).FindProperty("bulletPrefab")?.objectReferenceValue as GameObject;
            var bullet = bulletPrefab != null ? bulletPrefab.GetComponents<MonoBehaviour>().FirstOrDefault(b => b != null && b.GetType().FullName == BulletType) : null;
            var speed = 0f;
            var mask = ~0;
            if (bullet != null) {
                var bso = new SerializedObject(bullet);
                speed = bso.FindProperty("speed")?.floatValue ?? 0f;
                var maskProp = bso.FindProperty("whatIsGround");
                if (maskProp != null) mask = maskProp.intValue;
            }

            log.AppendLine($"  발사점 ({fire.x:0.###}, {fire.y:0.###}), 방향 ({dir.x:0.##}, {dir.y:0.##}), 속도 {speed:0.##}, 과녁 ({sw.x:0.###}, {sw.y:0.###}), 포탄 반지름 {BulletRadius}");
            if (Mathf.Abs(dir.y) > 0.01f || dir.x <= 0f) {
                errors.Add("대포가 수평 오른쪽으로 쏘지 않아 자동 계산을 못 함");
                return;
            }

            var low = fire.y - BulletRadius;
            var high = fire.y + BulletRadius;
            var pathRect = Rect.MinMaxRect(fire.x, low, sw.x, high);

            // 1) Ground 타일: 포탄 원이 지나는 행에 타일이 있으면 막힌다.
            string tileBlock = null;
            var blockX = float.PositiveInfinity;
            for (var x = Mathf.FloorToInt(fire.x); x <= Mathf.CeilToInt(sw.x); x++)
                for (var y = Mathf.FloorToInt(low); y <= Mathf.FloorToInt(high); y++)
                    if (ground.HasTile(new Vector3Int(x, y, 0)) && x + 1f > fire.x && x - BulletRadius < blockX) {
                        blockX = Mathf.Max(fire.x, x - BulletRadius);
                        tileBlock = $"Ground 타일 ({x}, {y})";
                    }

            if (blockX < sw.x) errors.Add($"포탄 높이 y {low:0.###}~{high:0.###} 에서 x {blockX:0.##} 의 {tileBlock} 에 막혀 과녁에 닿지 못함(타일 때문이라 피스톤과 무관)");
            else log.AppendLine($"  ✓ 포탄 높이 y {low:0.###}~{high:0.###} 에 Ground 타일 없음(발사점~과녁)");

            // 2) 바닥과의 간격: 포탄 아랫면 아래로 가장 가까운 Ground 타일 윗면(경로 열마다 최소값).
            var minGap = float.PositiveInfinity;
            var minGapAt = "";
            for (var x = Mathf.FloorToInt(fire.x); x <= Mathf.FloorToInt(sw.x); x++)
                for (var y = Mathf.FloorToInt(low - 0.001f); y > Mathf.FloorToInt(low) - 20; y--) {
                    if (!ground.HasTile(new Vector3Int(x, y, 0))) continue;
                    var gap = low - (y + 1f);
                    if (gap < minGap) {
                        minGap = gap;
                        minGapAt = $"타일 ({x}, {y}) 윗면 y {y + 1f:0.##}";
                    }

                    break;
                }

            log.AppendLine(float.IsPositiveInfinity(minGap)
                ? "  바닥 간격: 경로 아래에 Ground 타일 없음"
                : $"  바닥 간격: 포탄 아랫면 y {low:0.###} − {minGapAt} = {minGap:0.###}칸 {(minGap > 0f ? "(바닥에 안 닿음)" : "✗ 바닥에 닿음")}");
            if (minGap <= 0f) errors.Add("포탄이 바닥에 닿는다");

            // 3) 피스톤 머리: 기본·축소·확대 크기에서 각각.
            var headLayerHit = (mask & (1 << plan.HeadGo.layer)) != 0;
            log.AppendLine($"  피스톤 머리 레이어 '{LayerMask.LayerToName(plan.HeadGo.layer)}' → 포탄 whatIsGround {(headLayerHit ? "포함(막는다)" : "미포함 ✗ 포탄이 머리를 그냥 통과한다")}");
            if (!headLayerHit) errors.Add("피스톤 머리 레이어가 포탄 whatIsGround 에 없어 포탄이 막히지 않음");
            foreach (var (label, s) in new[] { ("원래 크기", 1f), ("축소", plan.Small), ("확대", plan.Large) }) {
                var r = plan.RectAt(s);
                var overlapsX = r.xMax > fire.x && r.xMin < sw.x;
                var blocked = overlapsX && r.yMax >= low && r.yMin <= high;
                var clearance = r.yMin - high;   // 머리 아랫변 − 포탄 윗면
                log.AppendLine($"  - {label}(x{s:0.##}): 머리 y {r.yMin:0.###}~{r.yMax:0.###}, 포탄 y {low:0.###}~{high:0.###} → " +
                               (blocked ? $"막힘(겹침 {Mathf.Min(r.yMax, high) - Mathf.Max(r.yMin, low):0.###})" : $"통과(머리 아랫변과 포탄 윗면 간격 {clearance:0.###}, 바닥과 간격 {minGap:0.###})"));
                if (s == 1f && !blocked) errors.Add("원래 크기에서 머리가 포탄을 막지 못함");
                if (Mathf.Approximately(s, plan.Small) && blocked) errors.Add("축소해도 머리가 포탄을 막음(통과 못 함)");
            }

            // 4) 그 밖의 켜진 비트리거 콜라이더(Ground 레이어 계열)가 경로에 걸리는가(바운드 기준 근사).
            var others = all.SelectMany(g => g.GetComponents<Collider2D>())
                .Where(c => c != null && c.enabled && !c.isTrigger && c.gameObject.activeInHierarchy && !(c is TilemapCollider2D) && !(c is CompositeCollider2D) &&
                            c.GetComponentInParent<PistonRig>() != rig && (mask & (1 << c.gameObject.layer)) != 0 &&
                            Rect.MinMaxRect(c.bounds.min.x, c.bounds.min.y, c.bounds.max.x, c.bounds.max.y).Overlaps(pathRect))
                .ToList();
            foreach (var c in others)
                log.AppendLine($"  ⚠ 경로에 걸친 콜라이더 '{c.name}'({c.GetType().Name}) 바운드 x {c.bounds.min.x:0.##}~{c.bounds.max.x:0.##}, y {c.bounds.min.y:0.##}~{c.bounds.max.y:0.##} → 포탄을 막을 수 있음");
            if (others.Count == 0) log.AppendLine("  ✓ 경로에 걸친 다른 Ground 계열 콜라이더 없음(바운드 근사)");

            if (speed > 0f) log.AppendLine($"  비행: 발사점→과녁 {sw.x - fire.x:0.##}칸, 약 {(sw.x - fire.x - 0.5f) / speed:0.#}초");

            // 5) 옮긴 뒤 대포·과녁이 타일에 파묻히는가(경고만).
            WarnTiles(log, ground, cannon.transform, "대포", cannonDelta);
            WarnTiles(log, ground, bulletSwitch.transform, "과녁", switchDelta);
            var fireCell = ground.WorldToCell(new Vector3(fire.x, fire.y, 0f));
            if (ground.HasTile(fireCell)) errors.Add($"발사점 ({fire.x:0.##}, {fire.y:0.##}) 이 Ground 타일 {fireCell.x},{fireCell.y} 안이라 포탄이 태어나자마자 사라진다");
        }

        private static void WarnTiles(StringBuilder log, Tilemap ground, Transform t, string label, float deltaY) {
            var renderers = t.GetComponentsInChildren<SpriteRenderer>(true);
            if (renderers.Length == 0) return;
            var b = renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            var hits = new List<string>();
            for (var x = Mathf.FloorToInt(b.min.x + 0.1f); x <= Mathf.FloorToInt(b.max.x - 0.1f); x++)
                for (var y = Mathf.FloorToInt(b.min.y + deltaY + 0.1f); y <= Mathf.FloorToInt(b.max.y + deltaY - 0.1f); y++)
                    if (ground.HasTile(new Vector3Int(x, y, 0))) hits.Add($"({x},{y})");
            log.AppendLine(hits.Count == 0
                ? $"  ✓ {label} 그림 영역(옮긴 뒤 y {b.min.y + deltaY:0.##}~{b.max.y + deltaY:0.##})과 겹치는 Ground 타일 없음"
                : $"  ⚠ {label} 그림 영역(옮긴 뒤 y {b.min.y + deltaY:0.##}~{b.max.y + deltaY:0.##})이 Ground 타일 {string.Join(", ", hits)} 와 겹침 → 벽에 파묻혀 보일 수 있음(그림만 확인)");
        }

        // ------------------------------------------------------------------ 레버 동선

        private static void ReportLever(StringBuilder log, List<GameObject> all, PistonPlan plan, List<string> errors) {
            log.AppendLine("\n[레버 · 축소 능력을 든 채 발사 가능한가]");
            var lever = all.SelectMany(g => g.GetComponents<MonoBehaviour>()).FirstOrDefault(b => b != null && b.GetType().FullName == CannonLeverType);
            if (lever == null) {
                log.AppendLine("  대포 발사 레버(For2_2.Switch)를 찾지 못해 계산하지 않음.");
                return;
            }

            var selector = all.SelectMany(g => g.GetComponents<MonoBehaviour>()).FirstOrDefault(b => b != null && b.GetType().Name == SelectorType);
            var range = selector != null ? new SerializedObject(selector).FindProperty("_detectRange")?.floatValue ?? DefaultDetectRange : DefaultDetectRange;
            var lp = (Vector2)lever.transform.position;
            var col = lever.GetComponent<Collider2D>();
            var leverPoint = col != null ? (Vector2)col.bounds.center : lp;
            var head = plan.RectAt(1f);
            var nearest = new Vector2(Mathf.Clamp(leverPoint.x, head.xMin, head.xMax), Mathf.Clamp(leverPoint.y, head.yMin, head.yMax));
            var dist = Vector2.Distance(leverPoint, nearest);
            var dx = Mathf.Max(0f, Mathf.Max(head.xMin - leverPoint.x, leverPoint.x - head.xMax));
            var dy = Mathf.Max(0f, Mathf.Max(head.yMin - leverPoint.y, leverPoint.y - head.yMax));

            log.AppendLine($"  레버 '{lever.name}' ({lp.x:0.##}, {lp.y:0.##}), 머리(원래 크기) x {head.xMin:0.##}~{head.xMax:0.##}, y {head.yMin:0.##}~{head.yMax:0.##}");
            log.AppendLine($"  레버 ↔ 머리 직선거리 {dist:0.##}칸 (가로 {dx:0.##}, 세로 {dy:0.##}). 크기 조절 선택 범위 {range:0.##}칸({(selector != null ? "씬 값" : "코드 기본값")}, 플레이어 중심 원이 머리 콜라이더에 닿으면 선택).");
            if (dist <= range) log.AppendLine("  → 레버에 선 채로 머리를 선택해 줄일 수 있다(범위 안). 줄인 뒤 레버만 밟으면 된다.");
            else log.AppendLine($"  → 머리를 줄인 뒤 레버까지 최소 {dist - range:0.##}칸(직선) 이상 걸어야 한다. 줄이는 것은 범위 안에서만 되지만 줄어든 상태는 거리와 무관하게 유지된다.");
            log.AppendLine("  능력 해제(= 원래 크기 복귀)는 Q(SkillDrop) 또는 다른 능력 UI 흡수 때만 일어난다(ReScaleObjSkill.Exit → RestoreAll). 걷기·방 이동·거리로는 해제되지 않는다.");
            log.AppendLine("  단, 아래는 씬만으로 확인할 수 없어 직접 확인 필요: ① 머리 선택 위치에서 레버까지 실제로 걸어갈 수 있는 길(높이 차·벽), ② 걷는 동안 다른 능력 UI를 먹지 않는지, ③ 플레이어가 죽으면 능력·크기가 어떻게 되는지.");
            if (dy > 0.5f) log.AppendLine($"  ⚠ 레버가 머리보다 세로로 {dy:0.##}칸 {(leverPoint.y > head.yMax ? "위" : "아래")}에 있다 → 층이 다를 수 있어 동선을 직접 확인할 것.");
        }
    }
}
