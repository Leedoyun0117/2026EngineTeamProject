using System.Collections.Generic;
using System.Linq;
using JJB.Script.MovingBlock;
using LDY.StageFix;
using LDY.StageFix.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace LDY.StageFixTools {
    // 움직이는 발판(MovingBlockMotor)의 왕복 범위를 지형(Ground 타일맵, 정적 콜라이더)에서 계산해 PlatformRangeLimiter로 넣는다.
    internal static class PlatformRangeTool {
        private sealed class Result {
            public MovingBlockMotor Motor;
            public bool Vertical;
            public AxisRange Range;
            public float MoveDistance;
            public bool TouchesMapEdge;
            public PlatformRangeLimiter Existing;
            public bool Hole;
            public float FloorTop;
        }

        public static List<string> RunScene(string scenePath, bool apply) {
            var lines = new List<string>();
            var scene = StageFixScenes.Open(scenePath, out var openedHere);
            var results = Compute(scene);
            lines.Add(scenePath + ": 움직이는 발판 " + results.Count + "개");
            foreach (var r in results) {
                lines.Add(Describe(r));
                if (!apply)
                    continue;

                var limiter = r.Motor.GetComponent<PlatformRangeLimiter>();
                if (limiter == null)
                    limiter = Undo.AddComponent<PlatformRangeLimiter>(r.Motor.gameObject);
                Undo.RecordObject(limiter, "Platform Range");
                limiter.Configure(r.Vertical, r.Range.Min, r.Range.Max);
                EditorUtility.SetDirty(limiter);
                PrefabUtility.RecordPrefabInstancePropertyModifications(limiter);
            }

            if (apply && results.Count > 0) {
                EditorSceneManager.MarkSceneDirty(scene);
                lines.Add("적용함. 씬을 저장해야 반영된다(" + scenePath + ").");
            } else if (!apply) {
                StageFixScenes.CloseIfOpenedHere(scene, openedHere);
            }

            return lines;
        }

        public static List<string> ReportOtherStages(string exceptPath) {
            var lines = new List<string>();
            var guid = AssetDatabase.AssetPathToGUID("Assets/JJB/Script/MovingBlock/MovingBlockMotor.cs");
            foreach (var path in StageFixScenes.ScenesContaining(guid)) {
                if (path == exceptPath)
                    continue;

                var scene = StageFixScenes.Open(path, out var openedHere);
                var results = Compute(scene);
                lines.Add("- " + path + ": 발판 " + results.Count + "개");
                foreach (var r in results)
                    lines.Add("  " + Describe(r));
                StageFixScenes.CloseIfOpenedHere(scene, openedHere);
            }

            return lines;
        }

        private static string Describe(Result r) {
            var current = r.Existing != null && r.Existing.HasRange
                ? "현재 한계 [" + r.Existing.Min.ToString("0.###") + ", " + r.Existing.Max.ToString("0.###") + "] (월드 " + (r.Vertical ? "y" : "x") + ")"
                : "현재 한계 없음";
            var risk = r.TouchesMapEdge ? " [지형이 없어 맵 끝까지 감: 끝없이 가는 위험]" : "";
            var hole = r.Hole ? " [위층 바닥 구멍 기준: 바닥 윗면 y=" + r.FloorTop.ToString("0.###") + " = 발판 윗면]" : "";
            return "  - " + StageFixScenes.HierarchyPath(r.Motor.transform) + " " + StageFixScenes.Pos(r.Motor.transform.position) + " " +
                   (r.Vertical ? "세로" : "가로") + " 모터거리 " + r.MoveDistance + " -> 새 한계 [" + r.Range.Min.ToString("0.###") + ", " +
                   r.Range.Max.ToString("0.###") + "] (월드 " + (r.Vertical ? "y" : "x") + ") | " + current + hole + risk;
        }

        private static List<Result> Compute(Scene scene) {
            var results = new List<Result>();
            var motors = StageFixScenes.Find<MovingBlockMotor>(scene);
            if (motors.Length == 0)
                return results;

            var ground = StageFixScenes.Find<Tilemap>(scene).Where(t => t.name == "Ground").ToList();
            var solids = StaticSolids(scene);
            var limits = MapLimits(scene, ground);

            foreach (var motor in motors) {
                var serialized = new SerializedObject(motor);
                var dir = serialized.FindProperty("moveDirection").vector2Value;
                var distance = serialized.FindProperty("moveDistance").floatValue;
                if (dir == Vector2.zero)
                    continue;

                var vertical = Mathf.Abs(dir.y) >= Mathf.Abs(dir.x);
                var half = HalfSize(motor);
                var p = motor.transform.position;
                var minCell = vertical ? limits.yMin : limits.xMin;
                var maxCell = vertical ? limits.yMax : limits.xMax;

                bool IsSolid(int x, int y) {
                    var center = new Vector3(x + 0.5f, y + 0.5f, 0f);
                    foreach (var tilemap in ground)
                        if (tilemap.HasTile(tilemap.WorldToCell(center)))
                            return true;
                    foreach (var solid in solids)
                        if (solid.Collider != null && solid.Collider.gameObject != motor.gameObject && solid.Contains(center))
                            return true;
                    return false;
                }

                var hole = false;
                var floorTop = 0f;
                var range = vertical
                    ? PlatformRangeCalc.ComputeVertical(p.x, p.y, half.x, half.y, IsSolid, minCell, maxCell, 2, out hole, out floorTop)
                    : PlatformRangeCalc.Compute(false, p.x, p.y, half.x, half.y, IsSolid, minCell, maxCell);
                var edge = !hole && (vertical
                    ? range.Max >= maxCell + 1 - half.y - 0.1f || range.Min <= minCell + half.y + 0.1f
                    : range.Max >= maxCell + 1 - half.x - 0.1f || range.Min <= minCell + half.x + 0.1f);
                results.Add(new Result {
                    Motor = motor, Vertical = vertical, Range = range, MoveDistance = distance, TouchesMapEdge = edge,
                    Existing = motor.GetComponent<PlatformRangeLimiter>(),
                    Hole = hole,
                    FloorTop = floorTop
                });
            }

            return results;
        }

        private static Vector2 HalfSize(MovingBlockMotor motor) {
            var box = motor.GetComponent<BoxCollider2D>();
            var scale = motor.transform.lossyScale;
            if (box != null)
                return new Vector2(Mathf.Abs(box.size.x * scale.x), Mathf.Abs(box.size.y * scale.y)) * 0.5f;
            var any = motor.GetComponent<Collider2D>();
            return any != null ? (Vector2)any.bounds.extents : new Vector2(0.5f, 0.125f);
        }

        private readonly struct SolidBounds {
            public SolidBounds(Collider2D collider, Bounds bounds) {
                Collider = collider;
                Bounds = bounds;
            }

            public Collider2D Collider { get; }
            public Bounds Bounds { get; }

            public bool Contains(Vector3 point) {
                var b = Bounds;
                return point.x >= b.min.x && point.x <= b.max.x && point.y >= b.min.y && point.y <= b.max.y;
            }
        }

        private static List<SolidBounds> StaticSolids(Scene scene) {
            var list = new List<SolidBounds>();
            foreach (var collider in StageFixScenes.Find<Collider2D>(scene)) {
                if (!collider.enabled || collider.isTrigger || collider is TilemapCollider2D || collider is CompositeCollider2D)
                    continue;
                if (collider.GetComponentInParent<MovingBlockMotor>() != null || collider.CompareTag("Player"))
                    continue;
                var body = collider.attachedRigidbody;
                if (body != null && body.bodyType == RigidbodyType2D.Dynamic)
                    continue;
                list.Add(new SolidBounds(collider, collider.bounds));
            }

            return list;
        }

        // 맵 경계 칸 범위: Bounds 오브젝트의 콜라이더, 없으면 Ground 타일맵 범위.
        private static (int xMin, int xMax, int yMin, int yMax) MapLimits(Scene scene, List<Tilemap> ground) {
            Bounds? bounds = null;
            foreach (var root in scene.GetRootGameObjects())
                if (root.name == "Bounds" && root.TryGetComponent<Collider2D>(out var c))
                    bounds = c.bounds;

            if (bounds == null)
                foreach (var tilemap in ground) {
                    tilemap.CompressBounds();
                    var cell = tilemap.cellBounds;
                    var world = new Bounds(tilemap.CellToWorld(cell.min), Vector3.zero);
                    world.Encapsulate(tilemap.CellToWorld(cell.max));
                    if (bounds == null)
                        bounds = world;
                    else {
                        var merged = bounds.Value;
                        merged.Encapsulate(world);
                        bounds = merged;
                    }
                }

            var b = bounds ?? new Bounds(Vector3.zero, new Vector3(100f, 100f, 0f));
            return (Mathf.FloorToInt(b.min.x), Mathf.CeilToInt(b.max.x) - 1, Mathf.FloorToInt(b.min.y), Mathf.CeilToInt(b.max.y) - 1);
        }
    }
}
