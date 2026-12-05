using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using LDY.Piston;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace LDY.PistonEditor {
    // 2-2 전용: 씬의 모든 Piston_LDY를 표로 보고하고(Log), 머리가 받침에 닿은 채 놓여 움직일 거리가 0에 가까운(또는 마운트가 천장에서 떨어져 떠 있는)
    // 피스톤을 "마운트 면에서 위로 접힌 위치에서 시작해 내려찍는" 배치로 고친다(Dry Run/Apply).
    // 씬 인스턴스 값만 바꾼다(Piston_LDY 프리팹은 그대로). Apply는 씬을 저장하지 않는다. Down 방향만 고친다(Up은 표에만 나온다).
    internal static class PistonStartFixMenu {
        private const string Root = "LDY/Objects/";
        private const string SceneNamePrefix = "Stage2-2_";
        private const string GroundName = "Ground";
        private const string GateSettingsPath = "Assets/LDY/Data/Piston/PistonSettings_2-2_Gate.asset";
        private const string DefaultSettingsPath = "Assets/LDY/Data/Piston/PistonSettings_Default.asset";
        private const float SensorWidthRatio = 0.9f;
        private const float DesignHeadHeight = 3f;   // 맵 툴 칸 기준 기본 머리 높이(3x3)

        [MenuItem(Root + "Log 2-2 Piston Table", priority = 98)]
        public static void LogTable() => Run(plan: false, apply: false);

        [MenuItem(Root + "Fix 2-2 Piston Start (Dry Run)", priority = 99)]
        public static void DryRun() => Run(plan: true, apply: false);

        [MenuItem(Root + "Fix 2-2 Piston Start (Apply)", priority = 100)]
        public static void Apply() => Run(plan: true, apply: true);

        private sealed class Info {
            public PistonRig Rig;
            public PistonMotor Motor;
            public Rect Head;
            public float Surface = float.NaN;
            public string SurfaceText;
            public float Stroke;
            public float MountFace = float.NaN;
            public float Retract;
            public StartFixPlan Plan;
            public bool HasPlan;
            public string Note;
            public bool GateReset;   // 예전 Gate 메뉴로 붙은 전용 설정·1.2칸 머리: 3x3 기본으로 되돌린다
        }

        private static void Run(bool plan, bool apply) {
            var log = new StringBuilder(apply ? "[PistonStart] Apply (씬 저장 안 함)\n" : plan ? "[PistonStart] Dry Run (아무것도 바꾸지 않음)\n" : "[PistonStart] 2-2 피스톤 표 (아무것도 바꾸지 않음)\n");
            var scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || !scene.name.StartsWith(SceneNamePrefix)) {
                Debug.LogError(log.AppendLine($"중단: 2-2 전용 메뉴다. 지금 씬: '{scene.name}'. Stage2-2_2-2 를 열고 실행할 것.").ToString());
                return;
            }

            var ground = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Tilemap>(true)).FirstOrDefault(m => m.gameObject.name == GroundName);
            if (ground == null) {
                Debug.LogError(log.AppendLine($"중단: '{GroundName}' 타일맵을 찾지 못했다.").ToString());
                return;
            }

            var infos = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<PistonRig>(true))
                .OrderBy(r => r.transform.position.x).ThenBy(r => r.transform.position.y).Select(r => Analyze(r, ground)).ToList();
            log.AppendLine($"씬: {scene.path}  Piston_LDY {infos.Count}개\n");

            foreach (var i in infos) AppendRow(log, i);

            if (!plan) {
                Debug.Log(log.ToString());
                return;
            }

            var work = infos.Where(i => i.HasPlan && i.Plan.Needed && i.Plan.Possible).ToList();
            var impossible = infos.Where(i => i.HasPlan && i.Plan.Needed && !i.Plan.Possible).ToList();
            log.AppendLine($"\n요약: 고칠 피스톤 {work.Count}개, 고칠 수 없는 피스톤 {impossible.Count}개, 그대로 둘 피스톤 {infos.Count - work.Count - impossible.Count}개");
            foreach (var i in impossible)
                log.AppendLine($"  ✗ '{i.Rig.name}': 접어도 찍는 거리가 {i.Plan.StrokeAfter:0.##}칸뿐이다 → 머리 높이를 줄이거나 위치를 직접 옮길 것(옮기지 않음)");

            if (!apply) {
                log.AppendLine("문제 없으면 (Apply) 실행 → 확인 후 직접 Ctrl+S.");
                if (impossible.Count > 0) Debug.LogWarning(log.ToString()); else Debug.Log(log.ToString());
                return;
            }

            if (work.Count == 0) {
                Debug.Log(log.AppendLine("고칠 것이 없다.").ToString());
                return;
            }

            if (!EditorUtility.DisplayDialog("2-2 피스톤 시작 위치", $"피스톤 {work.Count}개를 마운트 면에서 위로 접힌 위치로 옮깁니다.\nCtrl+Z 한 번으로 되돌릴 수 있고, 씬은 저장하지 않습니다.", "적용", "취소")) return;

            Undo.IncrementCurrentGroup();
            var group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Fix 2-2 Piston Start");
            var gate = AssetDatabase.LoadAssetAtPath<PistonSettings>(GateSettingsPath);
            var standard = AssetDatabase.LoadAssetAtPath<PistonSettings>(DefaultSettingsPath);

            foreach (var i in work) {
                var rig = i.Rig;
                Undo.RegisterFullObjectHierarchyUndo(rig.gameObject, "Fix 2-2 Piston Start");
                var rod = rig.RodLength;
                var size = i.GateReset ? new Vector2(rig.HeadSize.x, DesignHeadHeight) : rig.HeadSize;
                rig.transform.position = new Vector3(rig.transform.position.x, i.Plan.Mount, rig.transform.position.z);
                rig.Configure(size, rod, PistonDirection.Down);

                // 예전 Gate 메뉴로 붙은 전용 설정이 있으면 기본 설정으로 되돌린다.
                if (gate != null && standard != null)
                    foreach (var type in new[] { typeof(PistonMotor), typeof(PistonStopSensor), typeof(PistonCrush) }) {
                        var comp = rig.GetComponentInChildren(type, true);
                        if (comp == null) continue;
                        var so = new SerializedObject(comp);
                        var prop = so.FindProperty("settings");
                        if (prop != null && prop.objectReferenceValue == gate) {
                            prop.objectReferenceValue = standard;
                            so.ApplyModifiedProperties();
                        }
                    }

                foreach (var component in rig.GetComponentsInChildren<Component>(true))
                    if (component != null)
                        PrefabUtility.RecordPrefabInstancePropertyModifications(component);
                log.AppendLine($"  적용: '{rig.name}' 마운트 y {i.Plan.Mount:0.###}, 머리 y {i.Plan.RestBase - size.y:0.###}~{i.Plan.RestBase:0.###}(접힌 위치), 찍는 거리 {i.Plan.StrokeAfter:0.##}");
            }

            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(scene);
            log.AppendLine("씬은 저장하지 않았다(확인 후 Ctrl+S, 되돌리려면 Ctrl+Z).");
            Debug.Log(log.ToString());
        }

        private static Info Analyze(PistonRig rig, Tilemap ground) {
            var info = new Info { Rig = rig, Motor = rig.GetComponentInChildren<PistonMotor>(true), Head = rig.HeadWorldRect() };
            if (rig.Direction != PistonDirection.Down) {
                info.Note = "Up 방향은 표만 낸다(고치지 않음)";
                return info;
            }

            var head = info.Head;
            var x0 = Mathf.FloorToInt(head.center.x - head.width * SensorWidthRatio * 0.5f);
            var x1 = Mathf.FloorToInt(head.center.x + head.width * SensorWidthRatio * 0.5f);
            info.Surface = FindFloor(ground, x0, x1, head.yMin, out var surfaceText);
            info.SurfaceText = surfaceText;
            info.Stroke = float.IsNaN(info.Surface) ? 8f : Mathf.Max(0f, head.yMin - info.Surface);

            // 마운트(루트)가 붙을 천장 아랫면과 그 타일 두께: 루트 x 한 칸에서 루트 높이부터 위로 처음 만나는 타일.
            var mount = rig.transform.position;
            var column = Mathf.FloorToInt(mount.x);
            for (var y = Mathf.FloorToInt(mount.y - 0.05f); y < Mathf.FloorToInt(mount.y) + 30; y++) {
                if (!ground.HasTile(new Vector3Int(column, y, 0))) continue;
                info.MountFace = y;
                var t = 0;
                while (ground.HasTile(new Vector3Int(column, y + t, 0))) t++;
                info.Retract = t;
                break;
            }

            if (float.IsNaN(info.MountFace)) {
                info.Note = "마운트 위쪽에서 천장 타일을 찾지 못함 → 고치지 않음";
                return info;
            }

            var floor = float.IsNaN(info.Surface) ? head.yMin - 8f : info.Surface;
            var settings = info.Motor != null ? new SerializedObject(info.Motor).FindProperty("settings")?.objectReferenceValue : null;
            info.GateReset = settings != null && AssetDatabase.GetAssetPath(settings) == GateSettingsPath;
            // GateReset이면 머리 3칸 기본 크기로 다시 계획한다(마운트가 떨어져 있는 것으로 넘겨 고침이 필요하게 만든다).
            info.Plan = info.GateReset
                ? PistonStartFix.Plan(info.MountFace - 1f, info.MountFace - 1f, DesignHeadHeight, floor, info.MountFace, info.Retract)
                : PistonStartFix.Plan(mount.y, head.yMax, head.height, floor, info.MountFace, info.Retract);
            info.HasPlan = true;
            return info;
        }

        private static void AppendRow(StringBuilder log, Info i) {
            var rig = i.Rig;
            var head = i.Head;
            var go = rig.gameObject;
            var headGo = rig.Head != null ? rig.Head.gameObject : go;
            var rb = headGo.GetComponent<Rigidbody2D>();
            var col = headGo.GetComponent<BoxCollider2D>();
            var resizable = headGo.GetComponents<MonoBehaviour>().Where(b => b != null).Select(b => b.GetType().Name).ToList();
            var canResize = resizable.Contains("ReScaleObject_HTY") && resizable.Contains("Object_HTY");
            var settings = i.Motor != null ? new SerializedObject(i.Motor).FindProperty("settings")?.objectReferenceValue : null;

            log.AppendLine($"■ '{rig.name}' ({(go.activeSelf ? "켜짐" : "꺼짐")})");
            log.AppendLine($"   방향 {rig.Direction}, 루트(마운트) ({rig.transform.position.x:0.###}, {rig.transform.position.y:0.###}), 기둥 길이 {rig.RodLength:0.##}, 머리 설정 크기 {rig.HeadSize.x:0.##}x{rig.HeadSize.y:0.##} × 현재 배율 {headGo.transform.localScale.y:0.##}");
            log.AppendLine($"   머리 사각형 x {head.xMin:0.##}~{head.xMax:0.##}, y {head.yMin:0.##}~{head.yMax:0.##}");
            log.AppendLine($"   확대·축소 대상: {(canResize ? "예" : "아니오")} ({string.Join(", ", resizable)})");
            if (rb != null)
                log.AppendLine($"   Rigidbody2D: {rb.bodyType}, simulated {rb.simulated}, interpolation {rb.interpolation}, collision {rb.collisionDetectionMode}, constraints {rb.constraints}, gravity {rb.gravityScale}, fullKinematicContacts {rb.useFullKinematicContacts}");
            if (col != null)
                log.AppendLine($"   콜라이더(머리): BoxCollider2D size {col.size.x:0.##}x{col.size.y:0.##}, offset ({col.offset.x:0.##}, {col.offset.y:0.##}), trigger {col.isTrigger}, 레이어 {LayerMask.LayerToName(headGo.layer)}, 월드 크기 {col.bounds.size.x:0.##}x{col.bounds.size.y:0.##}");
            log.AppendLine($"   기둥·고정부 콜라이더: {rig.GetComponentsInChildren<Collider2D>(true).Count(c => c.gameObject != headGo)}개(장식, 없는 것이 정상). 설정 에셋: {(settings != null ? settings.name : "?")}");
            if (i.Note != null) log.AppendLine($"   ※ {i.Note}");
            if (!i.HasPlan) {
                log.AppendLine();
                return;
            }

            log.AppendLine($"   찍는 쪽 멈춤 면: {i.SurfaceText} → 지금 움직일 수 있는 거리 {i.Stroke:0.##}칸" + (i.Stroke < PistonStartFix.StuckStroke ? "  ⚠ 거의 안 움직임" : ""));
            log.AppendLine($"   마운트가 붙을 천장: 아랫면 y {i.MountFace:0.##}, 타일 두께 {i.Retract:0.##} → 마운트와 천장 간격 {i.MountFace - rig.transform.position.y:0.##}" + (i.MountFace - rig.transform.position.y > PistonStartFix.StuckStroke ? "  ⚠ 마운트가 천장에서 떠 있음" : ""));
            if (i.Plan.Needed)
                log.AppendLine($"   → {(i.GateReset ? "(예전 Gate 설정 되돌림, 머리 3칸) " : "")}고침 계획: 마운트 y {i.Plan.Mount:0.###}(천장 안쪽으로 {i.Plan.Raise:0.##} 접음), 머리 대기 y {i.Plan.RestBase - i.Head.height:0.###}~{i.Plan.RestBase:0.###}, 찍는 거리 {i.Plan.StrokeBefore:0.##} → {i.Plan.StrokeAfter:0.##}칸 {(i.Plan.Possible ? "✓" : "✗ 부족")}");
            log.AppendLine();
        }

        // 머리 아랫변 아래로 가장 가까운 Ground 타일 윗면(머리 안쪽에 들어온 타일은 제외).
        private static float FindFloor(Tilemap ground, int x0, int x1, float faceY, out string text) {
            for (var y = Mathf.FloorToInt(faceY - 0.001f); y > Mathf.FloorToInt(faceY) - 60; y--)
                for (var x = x0; x <= x1; x++) {
                    if (!ground.HasTile(new Vector3Int(x, y, 0))) continue;
                    var edge = y + 1f;
                    if (edge > faceY + 0.01f) continue;
                    text = $"Ground 타일 ({x}, {y}) 윗면 y {edge:0.##}";
                    return edge;
                }

            text = "Ground 타일 없음";
            return float.NaN;
        }
    }
}
