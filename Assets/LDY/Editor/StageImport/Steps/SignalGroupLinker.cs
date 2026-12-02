using System.Collections.Generic;
using System.Linq;
using LDY.StageImport.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LDY.StageImportEditor {
    internal sealed class SignalLinkResult {
        // 묶음 이름 → 한 줄("블록 N개 → 부모 → 스위치(이름·위치·거리) [상태] · 처음 켜짐/꺼짐").
        public readonly Dictionary<string, string> PerGroup = new Dictionary<string, string>();

        // 영역과 상관없는 줄(이 씬 스위치·버튼의 door 동작, 기존 "사라지는 블록" 묶음 계획).
        public readonly List<string> Extra = new List<string>();
        public bool Changed;
        public string Error;
    }

    // 신호 묶음(SignalGroup_*) → 가장 가까운 HES 스위치·버튼의 door 필드(ButtonBox는 receiver 목록). 배정 규칙: SignalLinkRules.
    // 이미 다른 오브젝트가 들어 있는 필드는 덮어쓰지 않는다. 씬 인스턴스 필드만 바꾸고 HES 프리팹·코드는 건드리지 않는다.
    internal static class SignalGroupLinker {
        private static readonly (string type, SignalSourceKind kind, string field)[] Types = {
            ("HES.Script.Object.Switch", SignalSourceKind.Switch, "door"),
            ("HES.Script.Object.NormalButton", SignalSourceKind.NormalButton, "door"),
            ("HES.Script.Object.LongPressButton", SignalSourceKind.LongPressButton, "door"),
            ("HES.Script.Object.ButtonBox", SignalSourceKind.ButtonBox, "receiver")
        };

        // CustomPlacer가 만든 기존 묶음("{custom 이름}_group") 중 사라지는 블록. 계획만 보이고 연결하지 않는다.
        private const string ExistingGroupSuffix = "_group";

        public static SignalLinkResult Run(Scene scene, IReadOnlyList<AreaFillReport> reports, bool apply) {
            var result = new SignalLinkResult();
            var groups = reports.Where(r => r.UsesGroup && r.Kind != AreaFillKind.None).ToList();
            var existing = ExistingGroups(scene);
            if (groups.Count == 0 && existing.Count == 0) return result;

            var found = FindSources(scene);
            var sources = found.Select(f => f.source).ToList();
            var components = found.ToDictionary(f => f.source.Id, f => f.component);
            foreach (var kind in sources.Select(s => s.Kind).Distinct().OrderBy(k => k))
                result.Extra.Add("door 동작 — " + SignalLinkRules.Behavior(kind));
            var empty = sources.Where(s => s.Linked.Count == 0).ToList();
            if (empty.Count > 0)
                result.Extra.Add($"door가 빈 스위치·버튼 {empty.Count}개(연결 전): {string.Join(", ", empty.Select(s => s.ToString()))}");

            var claimed = new Dictionary<int, string>();
            var requests = groups.Select(r => new SignalRequest(r.GroupName, r.Kind, r.Pieces)).ToList();
            var plans = SignalLinkRules.Assign(requests, sources, claimed);
            foreach (var plan in plans) {
                var report = groups.First(r => r.GroupName == plan.Request.Group);
                if (apply && plan.Status == SignalLinkStatus.Link) {
                    if (report.Group == null) {
                        Fail(result, $"{report.GroupName}: 묶음 오브젝트가 없어 연결하지 못함");
                    }
                    else {
                        Link(components[plan.Source.Id], plan.Source.Kind, report.Group);
                        result.Changed = true;
                    }
                }

                if (apply && plan.Status != SignalLinkStatus.NeedsUser && report.Group != null &&
                    !Contains(components[plan.Source.Id], plan.Source.Kind, report.Group))
                    Fail(result, $"{report.GroupName}: 연결 뒤 {plan.Source.Name}.{FieldOf(plan.Source.Kind)}에 들어 있지 않음");

                var parent = report.GroupExisted ? "있음" : apply ? "새로 만듦" : "새로 만들 것";
                result.PerGroup[report.GroupName] =
                    $"블록 {report.Pieces.Count}개 → {report.GroupName}({parent}) → {plan.DescribeSource()} " +
                    $"[{plan.DescribeStatus(apply)}] · 처음 {(report.StartsActive ? "켜짐" : "꺼짐")}";
            }

            // 기존 "신호가 가면 사라지는 블록" 묶음: 연결 계획만(자동 적용 안 함). 위 배정이 차지한 스위치는 그대로 본다.
            foreach (var (go, cells) in existing) {
                var request = new SignalRequest(go.name, AreaFillKind.DisappearDoor, cells.Select(GridRect.Cell).ToList());
                var plan = SignalLinkRules.Assign(new[] { request }, sources, new Dictionary<int, string>(claimed))[0];
                var clusters = Clusters(cells).Select(c => {
                    var nearest = SignalLinkRules.Assign(new[] { new SignalRequest(go.name, AreaFillKind.DisappearDoor, c.Select(GridRect.Cell).ToList()) },
                        sources, new Dictionary<int, string>())[0];
                    var box = $"x{c.Min(p => p.X)}~{c.Max(p => p.X)} y{c.Min(p => p.Y)}~{c.Max(p => p.Y)}";
                    return $"{box} {c.Count}칸 → {nearest.DescribeSource()}";
                });
                result.Extra.Add($"[계획만, 적용 안 함] {go.name} 블록 {cells.Count}개 → {plan.DescribeSource()} [{plan.DescribeStatus(false)}]" +
                                 $" / 덩어리별 가장 가까운 것: {string.Join(" | ", clusters)}");
            }

            return result;
        }

        private static void Fail(SignalLinkResult result, string message) {
            if (result.Error == null) result.Error = message;
        }

        private static List<(SignalSource source, MonoBehaviour component)> FindSources(Scene scene) {
            var list = new List<(SignalSource, MonoBehaviour)>();
            var id = 0;
            foreach (var root in scene.GetRootGameObjects())
            foreach (var b in root.GetComponentsInChildren<MonoBehaviour>(true)) {
                if (b == null) continue;
                var name = b.GetType().FullName;
                foreach (var (type, kind, _) in Types) {
                    if (name != type) continue;
                    var p = b.transform.position;
                    list.Add((new SignalSource(id++, kind, b.gameObject.name, p.x, p.y, LinkedNames(b, kind)), b));
                }
            }

            return list;
        }

        private static string FieldOf(SignalSourceKind kind) => Types.First(t => t.kind == kind).field;

        private static List<Object> Values(MonoBehaviour component, SignalSourceKind kind, out SerializedObject so, out SerializedProperty prop) {
            so = new SerializedObject(component);
            prop = so.FindProperty(FieldOf(kind));
            var values = new List<Object>();
            if (prop == null) return values;
            if (prop.isArray) {
                for (var i = 0; i < prop.arraySize; i++) values.Add(prop.GetArrayElementAtIndex(i).objectReferenceValue);
            }
            else values.Add(prop.objectReferenceValue);

            return values;
        }

        private static List<string> LinkedNames(MonoBehaviour component, SignalSourceKind kind) =>
            Values(component, kind, out _, out _).Where(v => v != null).Select(v => v.name).ToList();

        private static bool Contains(MonoBehaviour component, SignalSourceKind kind, GameObject group) =>
            Values(component, kind, out _, out _).Contains(group);

        // 빈 필드에만 넣는다(배정 규칙이 이미 걸렀다). 목록이면 빈 칸을 지우고 하나 넣는다(빈 칸은 ButtonBox가 null.SetActive로 예외).
        private static void Link(MonoBehaviour component, SignalSourceKind kind, GameObject group) {
            Values(component, kind, out var so, out var prop);
            if (prop == null) return;
            if (prop.isArray) {
                for (var i = prop.arraySize - 1; i >= 0; i--)
                    if (prop.GetArrayElementAtIndex(i).objectReferenceValue == null)
                        prop.DeleteArrayElementAtIndex(i);
                prop.arraySize++;
                prop.GetArrayElementAtIndex(prop.arraySize - 1).objectReferenceValue = group;
            }
            else prop.objectReferenceValue = group;

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // 씬 어디든 "{이름}_group"이고 이름이 사라지는 블록 규칙에 맞는 것. 칸 = 자식 위치를 내림.
        private static List<(GameObject go, List<GridPoint> cells)> ExistingGroups(Scene scene) {
            var list = new List<(GameObject, List<GridPoint>)>();
            foreach (var root in scene.GetRootGameObjects())
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) {
                var name = t.name;
                if (!name.EndsWith(ExistingGroupSuffix)) continue;
                var kind = AreaFillRules.KindFor(name.Substring(0, name.Length - ExistingGroupSuffix.Length));
                if (kind != AreaFillKind.DisappearDoor || t.childCount == 0) continue;
                var cells = new HashSet<GridPoint>();
                foreach (Transform child in t)
                    cells.Add(new GridPoint(Mathf.FloorToInt(child.position.x), Mathf.FloorToInt(child.position.y)));
                list.Add((t.gameObject, cells.OrderBy(p => p.Y).ThenBy(p => p.X).ToList()));
            }

            return list;
        }

        // 8방향으로 이어진 칸 덩어리.
        private static List<List<GridPoint>> Clusters(List<GridPoint> cells) {
            var left = new HashSet<GridPoint>(cells);
            var result = new List<List<GridPoint>>();
            while (left.Count > 0) {
                var start = left.First();
                left.Remove(start);
                var cluster = new List<GridPoint>();
                var queue = new Queue<GridPoint>();
                queue.Enqueue(start);
                while (queue.Count > 0) {
                    var p = queue.Dequeue();
                    cluster.Add(p);
                    for (var dx = -1; dx <= 1; dx++)
                    for (var dy = -1; dy <= 1; dy++) {
                        var n = new GridPoint(p.X + dx, p.Y + dy);
                        if (left.Remove(n)) queue.Enqueue(n);
                    }
                }

                result.Add(cluster);
            }

            return result;
        }
    }
}
