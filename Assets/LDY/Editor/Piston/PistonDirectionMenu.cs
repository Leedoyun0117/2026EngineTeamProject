using System.Collections.Generic;
using System.Linq;
using System.Text;
using LDY.Piston;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace LDY.PistonEditor {
    /// <summary>
    /// 씬에서 선택한 피스톤(PistonRig)의 방향을 바꾼다. 기본은 머리를 지금 월드 자리(칸) 그대로 두고, 고정점만 새 방향의 면으로 옮긴다.
    /// "+ Head To Floor/Ceiling"은 머리도 찍는 반대쪽 고정면에 붙도록 세로로 옮긴다(Up이면 바닥 위, Down이면 천장 아래).
    ///   Down: 루트 = 머리 위로 처음 만나는 Ground 아랫면(천장), Up: 루트 = 머리 아래로 처음 만나는 Ground 윗면(바닥). 씬 'Ground' 타일맵 기준.
    /// 씬에서 직접 회전·스케일한 피스톤(예: 위로 찍게 하려고 180° 돌린 것)은 회전 0·스케일 1로 되돌리고 방향 옵션으로 바꾼다.
    /// 기둥·고정부(복제본 포함)는 월드 x를 유지한다. Apply는 Undo 한 번으로 되돌릴 수 있고 씬을 저장하지 않는다.
    /// </summary>
    internal static class PistonDirectionMenu {
        private const string Root = "LDY/Objects/Set Selected Piston Direction/";
        private const string GroundName = "Ground";
        private const float Epsilon = 0.001f;

        [MenuItem(Root + "Up (Dry Run)", priority = 95)]
        private static void UpDry() => Run(PistonDirection.Up, false, false);

        [MenuItem(Root + "Up (Apply)", priority = 96)]
        private static void UpApply() => Run(PistonDirection.Up, true, false);

        [MenuItem(Root + "Down (Dry Run)", priority = 97)]
        private static void DownDry() => Run(PistonDirection.Down, false, false);

        [MenuItem(Root + "Down (Apply)", priority = 98)]
        private static void DownApply() => Run(PistonDirection.Down, true, false);

        // 머리 자리 지정: 찍는 반대쪽으로 머리를 밀어 고정면에 붙인다(Up이면 바닥 위, Down이면 천장 아래). 머리 폭 전체 열 기준.
        [MenuItem(Root + "Up + Head To Floor (Dry Run)", priority = 110)]
        private static void UpSeatDry() => Run(PistonDirection.Up, false, true);

        [MenuItem(Root + "Up + Head To Floor (Apply)", priority = 111)]
        private static void UpSeatApply() => Run(PistonDirection.Up, true, true);

        [MenuItem(Root + "Down + Head To Ceiling (Dry Run)", priority = 112)]
        private static void DownSeatDry() => Run(PistonDirection.Down, false, true);

        [MenuItem(Root + "Down + Head To Ceiling (Apply)", priority = 113)]
        private static void DownSeatApply() => Run(PistonDirection.Down, true, true);

        private sealed class Plan {
            public PistonRig Rig;
            public Rect HeadRect;          // 바꾼 뒤 머리 자리
            public Rect OriginalRect;      // 지금 머리 자리
            public float Shift;            // 머리 세로 이동(칸)
            public Vector2 HeadSize;
            public float AnchorY;
            public float RodLength;
            public int Stroke;
            public List<(Transform t, float worldX)> Parts = new List<(Transform, float)>();
            public List<string> Fixes = new List<string>();
            public List<string> Warnings = new List<string>();
            public bool NoChange;
        }

        private static void Run(PistonDirection target, bool apply, bool seat) {
            var mode = seat ? (target == PistonDirection.Up ? " + 머리를 바닥에" : " + 머리를 천장에") : "";
            var log = new StringBuilder($"[PistonDirection] → {target}{mode} " + (apply ? "(Apply, 씬 저장 안 함)\n" : "(Dry Run, 아무것도 바꾸지 않음)\n"));
            var rigs = Selection.gameObjects.Select(g => g.GetComponentInParent<PistonRig>()).Where(r => r != null).Distinct().ToList();
            if (rigs.Count == 0) {
                log.AppendLine("중단: 선택에 피스톤(PistonRig)이 없다. 하이어라키에서 Piston_LDY(또는 그 자식)를 선택할 것.");
                Debug.LogWarning(log.ToString());
                return;
            }

            var plans = new List<Plan>();
            foreach (var rig in rigs) {
                var plan = Build(rig, target, seat);
                plans.Add(plan);
                Report(plan, target, log);
            }

            var work = plans.Where(p => !p.NoChange && p.Rig.Head != null).ToList();
            if (!apply) {
                log.AppendLine($"\n요약: 바꿀 피스톤 {work.Count}개 / 선택 {plans.Count}개. 문제 없으면 같은 선택으로 (Apply) → 확인 후 직접 Ctrl+S.");
                if (plans.Any(p => p.Warnings.Count > 0)) Debug.LogWarning(log.ToString()); else Debug.Log(log.ToString());
                return;
            }

            if (work.Count == 0) {
                log.AppendLine("\n바꿀 것 없음.");
                Debug.Log(log.ToString());
                return;
            }

            if (!EditorUtility.DisplayDialog("피스톤 방향", $"피스톤 {work.Count}개를 {target}{mode}로 바꿉니다" +
                                                       (seat ? "(머리 이동, 고정점·기둥 다시 맞춤).\n" : "(머리 자리는 그대로, 고정점·기둥 다시 맞춤).\n") +
                                                       "Ctrl+Z 한 번으로 되돌릴 수 있고, 씬은 저장하지 않습니다.", "적용", "취소")) return;

            Undo.IncrementCurrentGroup();
            var group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName($"Set Piston Direction {target}");
            foreach (var plan in work) ApplyPlan(plan, target);
            Undo.CollapseUndoOperations(group);
            foreach (var scene in work.Select(p => p.Rig.gameObject.scene).Distinct()) EditorSceneManager.MarkSceneDirty(scene);

            log.AppendLine($"\n결과: {work.Count}개를 {target}로 바꿈. 씬은 저장하지 않았다(확인 후 Ctrl+S, 되돌리려면 Ctrl+Z).");
            Debug.Log(log.ToString());
        }

        private static Plan Build(PistonRig rig, PistonDirection target, bool seat) {
            var plan = new Plan { Rig = rig };
            var root = rig.transform;
            var head = rig.Head;
            if (head == null) {
                plan.Warnings.Add("Head 참조가 없다 → 건너뜀 (Create Piston Prefabs로 프리팹을 다시 만들 것)");
                plan.NoChange = true;
                return plan;
            }

            // 지금 월드 자리(회전·스케일 포함)를 먼저 잰다. 이 자리를 그대로 유지한다.
            var r = rig.HeadWorldRect();
            plan.HeadRect = Rect.MinMaxRect(Round(r.xMin), Round(r.yMin), Round(r.xMax), Round(r.yMax));
            plan.HeadSize = plan.HeadRect.size;

            if (Quaternion.Angle(root.localRotation, Quaternion.identity) > 0.01f) plan.Fixes.Add($"루트 회전 {root.localEulerAngles} → 0");
            if ((root.localScale - Vector3.one).sqrMagnitude > 1e-6f) plan.Fixes.Add($"루트 스케일 {root.localScale} → (1,1,1)");
            if (Quaternion.Angle(head.localRotation, Quaternion.identity) > 0.01f) plan.Fixes.Add($"머리 회전 {head.localEulerAngles} → 0");
            if ((head.localScale - Vector3.one).sqrMagnitude > 1e-6f) plan.Fixes.Add($"머리 스케일 {head.localScale} → (1,1,1) (월드 크기 {plan.HeadSize.x:0.##}×{plan.HeadSize.y:0.##}를 머리 크기로)");
            if (Mathf.Abs(head.localPosition.x) > Epsilon) plan.Fixes.Add($"머리 x 어긋남 {head.localPosition.x:0.###} → 0 (루트를 머리 가운데로)");
            if (Mathf.Abs(root.position.x - plan.HeadRect.center.x) > Epsilon) plan.Fixes.Add($"루트 x {root.position.x:0.###} → 머리 가운데 {plan.HeadRect.center.x:0.###}");
            if (Mathf.Abs(plan.HeadSize.x - rig.HeadSize.x) > Epsilon || Mathf.Abs(plan.HeadSize.y - rig.HeadSize.y) > Epsilon)
                plan.Warnings.Add($"머리 크기 {rig.HeadSize.x:0.##}×{rig.HeadSize.y:0.##} → 월드 크기 {plan.HeadSize.x:0.##}×{plan.HeadSize.y:0.##}로 맞춤");

            // 기둥·고정부(루트 바로 아래, 머리 제외) 월드 x
            foreach (Transform child in root)
                if (child != head && child.GetComponent<SpriteRenderer>() != null)
                    plan.Parts.Add((child, child.position.x));
            var rodXs = plan.Parts.Where(p => p.t.GetComponent<PistonRod>() != null).Select(p => p.worldX).ToList();
            if (rodXs.Count == 0) rodXs.Add(plan.HeadRect.center.x);

            var ground = FindGround(rig.gameObject.scene);

            // 머리 자리 지정: 찍는 반대쪽 고정면에 붙인다
            plan.OriginalRect = plan.HeadRect;
            if (seat) {
                if (ground == null) plan.Warnings.Add($"'{GroundName}' 타일맵이 없어 머리를 옮기지 않음");
                else {
                    var shift = SeatShift(ground, plan.HeadRect, target, plan.Warnings);
                    plan.Shift = shift;
                    plan.HeadRect = new Rect(plan.HeadRect.x, plan.HeadRect.y + shift, plan.HeadRect.width, plan.HeadRect.height);
                    if (Mathf.Abs(shift) > Epsilon) plan.Fixes.Add($"머리 y {plan.OriginalRect.yMin:0.##}~{plan.OriginalRect.yMax:0.##} → {plan.HeadRect.yMin:0.##}~{plan.HeadRect.yMax:0.##} ({shift:+0.##;-0.##}칸)");
                }
            }

            // 새 고정점
            if (ground == null) {
                plan.Warnings.Add($"씬에 '{GroundName}' 타일맵이 없다 → 고정점을 머리 {(target == PistonDirection.Up ? "아랫변" : "윗변")}에 둠(기둥 0)");
                plan.AnchorY = target == PistonDirection.Up ? plan.HeadRect.yMin : plan.HeadRect.yMax;
            }
            else plan.AnchorY = Anchor(ground, plan.HeadRect, rodXs, target, plan.Warnings);

            plan.RodLength = Mathf.Max(0f, target == PistonDirection.Up ? plan.HeadRect.yMin - plan.AnchorY : plan.AnchorY - plan.HeadRect.yMax);
            plan.Stroke = ground == null ? -1 : Stroke(ground, plan.HeadRect, target);
            if (plan.Stroke == 0)
                plan.Warnings.Add($"움직일 거리 0칸: 머리 {(target == PistonDirection.Up ? "위" : "아래")}가 바로 Ground라 피스톤이 움직이지 않는다. 머리 크기·자리·맵을 확인할 것");

            var anchorSame = Mathf.Abs(root.position.y - plan.AnchorY) < Epsilon && Mathf.Abs(rig.RodLength - plan.RodLength) < Epsilon;
            plan.NoChange = rig.Direction == target && plan.Fixes.Count == 0 && anchorSame;
            return plan;
        }

        private static void Report(Plan plan, PistonDirection target, StringBuilder log) {
            var rig = plan.Rig;
            log.AppendLine($"\n'{rig.name}' ({rig.gameObject.scene.name})");
            if (rig.Head != null) {
                var h = plan.HeadRect;
                log.AppendLine($"   지금: {rig.Direction}, 루트 ({rig.transform.position.x:0.##}, {rig.transform.position.y:0.##}), 기둥 {rig.RodLength:0.##}");
                var o = plan.OriginalRect;
                var moved = Mathf.Abs(plan.Shift) > Epsilon;
                log.AppendLine($"   머리 자리{(moved ? "" : "(유지)")}: x {o.xMin:0.##}~{o.xMax:0.##}, y {o.yMin:0.##}~{o.yMax:0.##} ({plan.HeadSize.x:0.##}×{plan.HeadSize.y:0.##})" +
                               (moved ? $" → y {h.yMin:0.##}~{h.yMax:0.##} (이동 {plan.Shift:+0.##;-0.##}칸)" : ""));
                if (plan.NoChange) log.AppendLine($"   ✓ 이미 {target}, 회전·위치 정상 → 바꿀 것 없음");
                else {
                    log.AppendLine($"   바꾼 뒤: {target}, 루트({(target == PistonDirection.Up ? "바닥" : "천장")} 고정점) ({h.center.x:0.##}, {plan.AnchorY:0.##}), 기둥 {plan.RodLength:0.##}" +
                                   (plan.Stroke >= 0 ? $", 찍는 거리 {plan.Stroke}칸" : ""));
                    log.AppendLine($"   기둥·고정부 x(유지): {string.Join(", ", plan.Parts.Select(p => $"{p.t.name} {p.worldX:0.##}"))}");
                    foreach (var f in plan.Fixes) log.AppendLine("   ↺ " + f);
                }
            }

            foreach (var w in plan.Warnings) log.AppendLine("   ⚠ " + w);
        }

        private static void ApplyPlan(Plan plan, PistonDirection target) {
            var rig = plan.Rig;
            var root = rig.transform;
            var head = rig.Head;
            var touched = new List<Object> { rig, rig.gameObject, root, head };
            touched.AddRange(head.GetComponents<Component>().Where(c => c is SpriteRenderer || c is BoxCollider2D));
            foreach (var (t, _) in plan.Parts) {
                touched.Add(t);
                touched.AddRange(t.GetComponents<SpriteRenderer>());
            }

            Undo.RecordObjects(touched.ToArray(), "Set Piston Direction");

            root.localRotation = Quaternion.identity;
            root.localScale = Vector3.one;
            head.localRotation = Quaternion.identity;
            head.localScale = Vector3.one;
            var rootX = plan.HeadRect.center.x;
            root.position = new Vector3(rootX, plan.AnchorY, root.position.z);
            rig.Configure(plan.HeadSize, plan.RodLength, target);
            foreach (var (t, worldX) in plan.Parts) {
                var p = t.localPosition;
                t.localPosition = new Vector3(worldX - rootX, 0f, p.z);
            }

            if (!rig.name.Contains(target.ToString()))
                rig.name = rig.name.Replace(" Down", "").Replace(" Up", "").Replace("Piston_LDY", $"Piston_LDY {target}");
            foreach (var o in touched)
                if (o is Component c && PrefabUtility.IsPartOfPrefabInstance(c))
                    PrefabUtility.RecordPrefabInstancePropertyModifications(c);
            if (PrefabUtility.IsPartOfPrefabInstance(rig.gameObject)) PrefabUtility.RecordPrefabInstancePropertyModifications(rig.gameObject);
        }

        // Down: 기둥 열마다 머리 윗변 위로 처음 만나는 Ground 칸의 아랫변 중 가장 낮은 것. Up: 머리 아랫변 아래로 처음 만나는 Ground 칸의 윗변 중 가장 높은 것.
        private static float Anchor(Tilemap ground, Rect head, List<float> rodXs, PistonDirection target, List<string> warnings) {
            var b = ground.cellBounds;
            var found = false;
            var best = target == PistonDirection.Up ? float.MinValue : float.MaxValue;
            foreach (var x in rodXs.Select(v => Mathf.FloorToInt(v)).Distinct()) {
                if (target == PistonDirection.Up) {
                    for (var y = Mathf.CeilToInt(head.yMin - Epsilon) - 1; y >= b.yMin; y--) {
                        if (!ground.HasTile(new Vector3Int(x, y, 0))) continue;
                        best = Mathf.Max(best, y + 1);
                        found = true;
                        break;
                    }
                }
                else {
                    for (var y = Mathf.FloorToInt(head.yMax + Epsilon); y < b.yMax; y++) {
                        if (!ground.HasTile(new Vector3Int(x, y, 0))) continue;
                        best = Mathf.Min(best, y);
                        found = true;
                        break;
                    }
                }
            }

            if (found) return best;
            warnings.Add($"기둥 열에서 {(target == PistonDirection.Up ? "아래 바닥" : "위 천장")} Ground를 찾지 못함 → 고정점을 머리 {(target == PistonDirection.Up ? "아랫변" : "윗변")}에 둠(기둥 0)");
            return target == PistonDirection.Up ? head.yMin : head.yMax;
        }

        // Up: 머리를 아래로 밀어 머리 폭 전체 열 중 가장 높은 바닥 윗면에 아랫변을 붙인다. Down: 위로 밀어 가장 낮은 천장 아랫면에 윗변을 붙인다.
        private static float SeatShift(Tilemap ground, Rect head, PistonDirection target, List<string> warnings) {
            var b = ground.cellBounds;
            var found = false;
            var best = target == PistonDirection.Up ? float.MinValue : float.MaxValue;
            for (var x = Mathf.FloorToInt(head.xMin + Epsilon); x < Mathf.CeilToInt(head.xMax - Epsilon); x++) {
                if (target == PistonDirection.Up) {
                    for (var y = Mathf.CeilToInt(head.yMin - Epsilon) - 1; y >= b.yMin; y--) {
                        if (!ground.HasTile(new Vector3Int(x, y, 0))) continue;
                        best = Mathf.Max(best, y + 1);
                        found = true;
                        break;
                    }
                }
                else {
                    for (var y = Mathf.FloorToInt(head.yMax + Epsilon); y < b.yMax; y++) {
                        if (!ground.HasTile(new Vector3Int(x, y, 0))) continue;
                        best = Mathf.Min(best, y);
                        found = true;
                        break;
                    }
                }
            }

            if (!found) {
                warnings.Add($"머리 {(target == PistonDirection.Up ? "아래 바닥" : "위 천장")} Ground를 찾지 못해 머리를 옮기지 않음");
                return 0f;
            }

            return target == PistonDirection.Up ? best - head.yMin : best - head.yMax;
        }

        // 찍는 쪽으로 머리 폭 전체 열 중 가장 가까운 Ground까지 빈 칸 수. 찾지 못하면 타일맵 끝까지.
        private static int Stroke(Tilemap ground, Rect head, PistonDirection target) {
            var b = ground.cellBounds;
            var best = int.MaxValue;
            for (var x = Mathf.FloorToInt(head.xMin + Epsilon); x < Mathf.CeilToInt(head.xMax - Epsilon); x++) {
                var n = 0;
                if (target == PistonDirection.Up)
                    for (var y = Mathf.FloorToInt(head.yMax + Epsilon); y < b.yMax && !ground.HasTile(new Vector3Int(x, y, 0)); y++) n++;
                else
                    for (var y = Mathf.CeilToInt(head.yMin - Epsilon) - 1; y >= b.yMin && !ground.HasTile(new Vector3Int(x, y, 0)); y--) n++;
                best = Mathf.Min(best, n);
            }

            return best == int.MaxValue ? 0 : best;
        }

        private static float Round(float v) => Mathf.Round(v * 1000f) / 1000f;

        private static Tilemap FindGround(UnityEngine.SceneManagement.Scene scene) {
            foreach (var root in scene.GetRootGameObjects())
            foreach (var map in root.GetComponentsInChildren<Tilemap>(true))
                if (map.gameObject.name == GroundName)
                    return map;
            return null;
        }
    }
}
