using System.Collections.Generic;
using System.Linq;
using LDY.StageImport;
using LDY.StageImport.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LDY.StageImportEditor {
    internal sealed class SignalLinkResult {
        // 묶음 이름 → 요약 한 줄("블록 N개 → 부모 → 스위치(이름·위치·거리) [상태] · 초기 켜짐/꺼짐")
        public readonly Dictionary<string, string> PerGroup = new Dictionary<string, string>();

        // 영역과 무관한 줄(스위치·버튼 door 동작, 신호 중계 계획, 기존 "사라지는 블록" 묶음 계획)
        public readonly List<string> Extra = new List<string>();
        public bool Changed;
        public string Error;
    }

    // SignalGroup_* → 가장 가까운 HES 스위치·버튼 door(ButtonBox는 receiver 목록). 배정 규칙은 SignalLinkRules
    // 나타남 영역은 SignalRelay로 연결(규칙: SignalRelayRules): 버튼 → 중계 → 켤 묶음(나타남) + 끌 묶음(연한 블록, 같은 버튼의 버튼 문)
    // 이미 찬 필드는 유지. 씬 인스턴스 필드만 수정, HES 프리팹·코드는 손대지 않음
    internal static class SignalGroupLinker {
        private static readonly (string type, SignalSourceKind kind, string field)[] Types = {
            ("HES.Script.Object.Switch", SignalSourceKind.Switch, "door"),
            ("LDY.LockSwitch.HorizontalLockSwitch", SignalSourceKind.Switch, "door"),
            ("HES.Script.Object.NormalButton", SignalSourceKind.NormalButton, "door"),
            // 필드명이 NormalButton과 같은 door라 같은 종류로 처리
            ("LDY.BoxButton.BoxOnlyButton", SignalSourceKind.NormalButton, "door"),
            ("HES.Script.Object.LongPressButton", SignalSourceKind.LongPressButton, "door"),
            ("HES.Script.Object.ButtonBox", SignalSourceKind.ButtonBox, "receiver")
        };

        // CustomPlacer가 만든 기존 묶음("{custom 이름}_group") 중 사라지는 블록
        private const string ExistingGroupSuffix = "_group";

        // AreaBundleRules(버튼문 영역 묶기)에서 사용
        public static int CountSources(Scene scene) => FindSources(scene).Count;

        // 같은 부모를 쓰는 영역 보고서를 합친 단위
        private sealed class Bundle {
            public string GroupName;
            public AreaFillKind Kind;
            public bool StartsActive;
            public bool Existed;
            public bool Shared;
            public GameObject Group;
            public readonly List<GridRect> Pieces = new List<GridRect>();
        }

        // Dry Run에선 Go가 아직 없을 수 있음
        private sealed class Item {
            public RelayMember Member;
            public GameObject Go;
            public bool Created;
        }

        public static SignalLinkResult Run(Scene scene, IReadOnlyList<AreaFillReport> reports, bool apply, string stageId) {
            var result = new SignalLinkResult();
            var bundles = Bundles(reports);
            var allExisting = ExistingGroups(scene);
            // 고정 연결(SignalFixedLinks, 1-5)에 걸리는 기존 "사라지는 블록" 묶음은 버튼 중계 말고 지정 스위치·버튼에 직접 연결
            // 한 "사라지는 블록_group" 안에 서로 다른 스위치가 맡을 덩어리가 섞여 있을 수 있어서(1-5: 드래그 UI 앞 + 자르기 UI 앞)
            // 해당 덩어리는 SignalGroup_ 하위 묶음으로 쪼개 각각 연결. 이미 쪼개져 있으면 재사용
            var pinnedExisting = new List<(GameObject sub, GameObject holder, string name, List<GridPoint> cells, (float x, float y) pin)>();
            var existing = new List<(GameObject go, List<GridPoint> cells)>();
            foreach (var (go, cells) in allExisting) {
                var rest = new List<GridPoint>();
                foreach (var cluster in Clusters(cells)) {
                    if (!SignalFixedLinks.TryPin(stageId, cluster.Select(GridRect.Cell).ToList(), out var pin)) {
                        rest.AddRange(cluster);
                        continue;
                    }

                    var name = SubGroupName(go, cluster);
                    var sub = apply ? EnsureSubGroup(go, name, cluster, result) : FindSubGroup(go, name);
                    pinnedExisting.Add((sub, go, name, cluster, pin));
                }

                if (rest.Count > 0) existing.Add((go, rest));
            }
            if (bundles.Count == 0 && allExisting.Count == 0) return result;

            var found = FindSources(scene);
            var sources = found.Select(f => f.source).ToList();
            var components = found.ToDictionary(f => f.source.Id, f => f.component);
            foreach (var kind in sources.Select(s => s.Kind).Distinct().OrderBy(k => k))
                result.Extra.Add("door 동작 — " + SignalLinkRules.Behavior(kind));
            var empty = sources.Where(s => s.Linked.Count == 0).ToList();
            if (empty.Count > 0)
                result.Extra.Add($"door가 빈 스위치·버튼 {empty.Count}개(연결 전): {string.Join(", ", empty.Select(s => s.ToString()))}");

            var claimed = new Dictionary<int, string>();

            // ---- 신호 중계: 나타남 묶음이 있는 씬 ----
            var appear = bundles.Where(b => b.Kind == AreaFillKind.AppearDoor).ToList();
            RelayPlan relay = null;
            var items = new List<Item>();
            var joined = new HashSet<Bundle>();
            if (appear.Count > 0) {
                foreach (var b in appear) items.Add(new Item { Member = Member(b, RelayRole.ShowOnPress), Go = b.Group });
                foreach (var (go, cells) in existing)
                    items.Add(new Item { Member = new RelayMember(go.name, RelayRole.HideOnPress, cells.Select(GridRect.Cell).ToList(), go.transform.childCount), Go = go });

                var members = items.Select(i => i.Member).ToList();
                (float x, float y)? pick = stageId != null && SignalRelayRules.ButtonPicks.TryGetValue(stageId, out var p) ? p : ((float, float)?)null;
                relay = SignalRelayRules.Plan(SignalRelayRules.RelayName(stageId ?? scene.name), members, sources, claimed, pick);

                // 버튼 door가 하나뿐이라, 같은 버튼이 가장 가까운 버튼 문·사라짐 묶음은 같은 중계가 끔
                foreach (var b in bundles.Where(b => b.Kind != AreaFillKind.AppearDoor)) {
                    var request = Request(b, stageId);
                    if (!SignalRelayRules.JoinsRelay(request, relay, sources)) continue;
                    joined.Add(b);
                    var item = new Item { Member = Member(b, RelayRole.HideOnPress), Go = b.Group };
                    items.Add(item);
                    members.Add(item.Member);
                }
            }

            var relayGo = relay != null && relay.Status != SignalLinkStatus.NeedsUser && apply ? EnsureRelay(scene, relay, items, result) : null;

            // ---- 나머지 묶음: 가장 가까운 스위치·버튼 door ----
            var direct = bundles.Where(b => b.Kind != AreaFillKind.AppearDoor && !joined.Contains(b)).ToList();
            var plans = SignalLinkRules.Assign(direct.Select(b => Request(b, stageId)).ToList(), sources, claimed);
            foreach (var plan in plans) {
                var bundle = direct.First(b => b.GroupName == plan.Request.Group);
                if (apply && plan.Status == SignalLinkStatus.Link) {
                    if (bundle.Group == null) Fail(result, $"{bundle.GroupName}: 묶음 오브젝트가 없어 연결하지 못함");
                    else {
                        Link(components[plan.Source.Id], plan.Source.Kind, bundle.Group);
                        result.Changed = true;
                    }
                }

                if (apply && plan.Status != SignalLinkStatus.NeedsUser && bundle.Group != null &&
                    !Contains(components[plan.Source.Id], plan.Source.Kind, bundle.Group))
                    Fail(result, $"{bundle.GroupName}: 연결 뒤 {plan.Source.Name}.{FieldOf(plan.Source.Kind)}에 들어 있지 않음");

                result.PerGroup[bundle.GroupName] = BundleLine(bundle, apply, $"{plan.DescribeSource()} [{plan.DescribeStatus(apply)}]");
            }

            // ---- 중계 연결·검증·보고 ----
            if (relay != null) {
                if (apply && relay.Status == SignalLinkStatus.Link) {
                    if (relayGo == null) Fail(result, $"{relay.RelayName}: 중계 오브젝트를 만들지 못함");
                    else {
                        Link(components[relay.Source.Id], relay.Source.Kind, relayGo);
                        result.Changed = true;
                    }
                }

                if (apply && relay.Status != SignalLinkStatus.NeedsUser) VerifyRelay(relay, relayGo, items, components, result);

                var via = $"중계 {relay.RelayName} → {relay.DescribeSource()} [{relay.DescribeStatus(apply)}]";
                foreach (var b in appear) result.PerGroup[b.GroupName] = BundleLine(b, apply, via);
                foreach (var b in joined) result.PerGroup[b.GroupName] = BundleLine(b, apply, via + " (끄면 꺼짐)");
                result.Extra.AddRange(DescribeRelay(relay, items, apply));
            }

            // 신호 가면 사라지는 기존 묶음 중 중계에 안 들어간 것은 계획만(자동 적용 안 함). 위 배정이 차지한 스위치는 반영
            if (relay == null || relay.Status == SignalLinkStatus.NeedsUser) {
                foreach (var (go, cells) in existing) {
                    var request = new SignalRequest(go.name, AreaFillKind.DisappearDoor, cells.Select(GridRect.Cell).ToList());
                    var plan = SignalLinkRules.Assign(new[] { request }, sources, new Dictionary<int, string>(claimed))[0];
                    var clusters = Clusters(cells).Select(c => {
                        var nearest = SignalLinkRules.Assign(new[] { new SignalRequest(go.name, AreaFillKind.DisappearDoor, c.Select(GridRect.Cell).ToList()) },
                            sources, new Dictionary<int, string>())[0];
                        var box = $"x{c.Min(q => q.X)}~{c.Max(q => q.X)} y{c.Min(q => q.Y)}~{c.Max(q => q.Y)}";
                        return $"{box} {c.Count}칸 → {nearest.DescribeSource()}";
                    });
                    result.Extra.Add($"[계획만, 적용 안 함] {go.name} 블록 {cells.Count}개 → {plan.DescribeSource()} [{plan.DescribeStatus(false)}]" +
                                     $" / 덩어리별 가장 가까운 것: {string.Join(" | ", clusters)}");
                }
            }

            // ---- 고정 연결(SignalFixedLinks): 사라지는 블록 묶음 → 정해 둔 위치의 스위치 ----
            foreach (var (sub, holder, name, cells, pin) in pinnedExisting) {
                var rects = cells.Select(GridRect.Cell).ToList();
                var request = new SignalRequest(name, AreaFillKind.DisappearDoor, rects, false, pin);
                var plan = SignalLinkRules.Assign(new[] { request }, sources, claimed)[0];
                if (apply && plan.Status == SignalLinkStatus.Link) {
                    if (sub == null) Fail(result, $"{name}: 하위 묶음 오브젝트가 없어 연결하지 못함");
                    else {
                        Link(components[plan.Source.Id], plan.Source.Kind, sub);
                        result.Changed = true;
                    }
                }

                if (apply && sub != null && plan.Status != SignalLinkStatus.NeedsUser && !Contains(components[plan.Source.Id], plan.Source.Kind, sub))
                    Fail(result, $"{name}: 연결 뒤 {plan.Source.Name}.{FieldOf(plan.Source.Kind)}에 들어 있지 않음");
                result.PerGroup[name] = $"{holder.name} 중 블록 {cells.Count}개({CellBox(cells)}) → {name} → {plan.DescribeSource()} [{plan.DescribeStatus(apply)}] (고정 연결 {pin.x:0.#},{pin.y:0.#})";
            }

            return result;
        }

        private static List<Bundle> Bundles(IReadOnlyList<AreaFillReport> reports) {
            var list = new List<Bundle>();
            foreach (var r in reports.Where(r => r.UsesGroup && r.Kind != AreaFillKind.None)) {
                var b = list.FirstOrDefault(x => x.GroupName == r.GroupName);
                if (b == null) {
                    b = new Bundle {
                        GroupName = r.GroupName, Kind = r.Kind, StartsActive = r.StartsActive,
                        Existed = r.GroupExisted, Shared = r.Shared, Group = r.Group
                    };
                    list.Add(b);
                }

                b.Pieces.AddRange(r.Pieces);
                if (b.Group == null) b.Group = r.Group;
            }

            return list;
        }

        private static SignalRequest Request(Bundle b, string stageId) =>
            SignalFixedLinks.TryPin(stageId, b.Pieces, out var pin)
                ? new SignalRequest(b.GroupName, b.Kind, b.Pieces, b.Shared, pin)
                : new SignalRequest(b.GroupName, b.Kind, b.Pieces, b.Shared);

        private static RelayMember Member(Bundle b, RelayRole role) => new RelayMember(b.GroupName, role, b.Pieces, b.Pieces.Count);

        private static string BundleLine(Bundle b, bool apply, string tail) {
            var parent = b.Existed ? "있음" : apply ? "새로 만듦" : "새로 만들 것";
            var shared = b.Shared ? ", 영역 여럿이 같이 씀" : "";
            return $"블록 {b.Pieces.Count}개 → {b.GroupName}({parent}{shared}) → {tail} · 처음 {(b.StartsActive ? "켜짐" : "꺼짐")}";
        }

        private static IEnumerable<string> DescribeRelay(RelayPlan relay, List<Item> items, bool apply) {
            string Names(RelayRole role) => string.Join(", ", relay.Members.Where(m => m.Role == role).Select(m => $"{m.Group}({m.Blocks})"));
            yield return $"[신호 중계] {relay.RelayName} → {relay.DescribeSource()} [{relay.DescribeStatus(apply)}]";
            yield return $"  켜질 묶음(처음 꺼짐) {relay.Groups(RelayRole.ShowOnPress)}개·블록 {relay.Blocks(RelayRole.ShowOnPress)}개: {Names(RelayRole.ShowOnPress)}";
            yield return $"  끄면 꺼질 묶음(처음 켜짐) {relay.Groups(RelayRole.HideOnPress)}개·블록 {relay.Blocks(RelayRole.HideOnPress)}개: {Names(RelayRole.HideOnPress)}";
            yield return "  버튼 후보(켜질 묶음까지의 거리): " + string.Join(" | ", relay.Candidates.Select(c =>
                $"{c.Source.Kind} '{c.Source.Name}' @({c.Source.X:0.##},{c.Source.Y:0.##}) {c.Distance:0.##}칸{(c.Source.Id == relay.Source?.Id ? " ←선택" : "")}"));
            if (relay.Picked) yield return "  버튼은 SignalRelayRules.ButtonPicks로 정한 것";
            else if (relay.Close) yield return "  ※ 가까운 버튼이 둘 이상: 사용자가 정해야 연결한다(SignalRelayRules.ButtonPicks)";
            else yield return "  ※ 가장 가까운 버튼을 골랐다. 맞는지 확인한 뒤 Apply";
        }

        // Imported Areas 아래 중계(없으면 생성 + SignalRelay). 빠진 묶음만 추가하고 초기 상태 맞춤
        private static GameObject EnsureRelay(Scene scene, RelayPlan relay, List<Item> items, SignalLinkResult result) {
            var root = scene.GetRootGameObjects().FirstOrDefault(r => r.name == AreaFiller.RootName);
            if (root == null) {
                Fail(result, $"{relay.RelayName}: '{AreaFiller.RootName}' 오브젝트가 없음");
                return null;
            }

            var t = root.transform.Find(relay.RelayName);
            GameObject go;
            if (t != null) go = t.gameObject;
            else {
                go = new GameObject(relay.RelayName);
                SceneManager.MoveGameObjectToScene(go, scene);
                go.transform.SetParent(root.transform, false);
                result.Changed = true;
            }

            var component = go.GetComponent<SignalRelay>();
            if (component == null) {
                component = go.AddComponent<SignalRelay>();
                result.Changed = true;
            }

            var so = new SerializedObject(component);
            var dirty = false;
            foreach (var item in items) {
                if (item.Go == null) continue;
                // 중계가 묶음 안에 있으면 묶음 끌 때 자기도 같이 꺼지는 문제 방지
                if (go.transform.IsChildOf(item.Go.transform)) {
                    Fail(result, $"{relay.RelayName}: {item.Go.name} 아래에 있어 안 됨");
                    continue;
                }

                var hide = item.Member.Role == RelayRole.HideOnPress;
                dirty |= AddIfMissing(so.FindProperty(hide ? "hideOnPress" : "showOnPress"), item.Go);
                var want = hide;
                if (item.Go.activeSelf != want) {
                    item.Go.SetActive(want);
                    result.Changed = true;
                }
            }

            if (dirty) {
                so.ApplyModifiedPropertiesWithoutUndo();
                result.Changed = true;
            }

            if (!go.activeSelf) {
                go.SetActive(true);
                result.Changed = true;
            }

            return go;
        }

        private static bool AddIfMissing(SerializedProperty list, Object value) {
            if (list == null || !list.isArray) return false;
            for (var i = list.arraySize - 1; i >= 0; i--) {
                var current = list.GetArrayElementAtIndex(i).objectReferenceValue;
                if (current == value) return false;
            }

            list.arraySize++;
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = value;
            return true;
        }

        private static void VerifyRelay(RelayPlan relay, GameObject relayGo, List<Item> items,
            Dictionary<int, MonoBehaviour> components, SignalLinkResult result) {
            if (relayGo == null) return;
            var component = relayGo.GetComponent<SignalRelay>();
            if (component == null) {
                Fail(result, $"{relay.RelayName}: SignalRelay 컴포넌트가 없음");
                return;
            }

            if (!relayGo.activeSelf) Fail(result, $"{relay.RelayName}: 처음에 꺼져 있음");
            if (!Contains(components[relay.Source.Id], relay.Source.Kind, relayGo))
                Fail(result, $"{relay.RelayName}: 연결 뒤 {relay.Source.Name}.{FieldOf(relay.Source.Kind)}에 들어 있지 않음");
            foreach (var item in items) {
                if (item.Go == null) {
                    Fail(result, $"{relay.RelayName}: {item.Member.Group} 묶음 오브젝트가 없음");
                    continue;
                }

                var hide = item.Member.Role == RelayRole.HideOnPress;
                var list = hide ? component.HideOnPress : component.ShowOnPress;
                if (!list.Contains(item.Go)) Fail(result, $"{relay.RelayName}: {item.Member.Group}가 {(hide ? "끄면 꺼질" : "켜질")} 목록에 없음");
                if (item.Go.activeSelf != hide) Fail(result, $"{item.Member.Group}: 처음 상태가 {(hide ? "켜짐" : "꺼짐")}이 아님");
            }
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

        // 빈 필드에만(배정 규칙에서 이미 거름). 목록이면 빈 칸 정리 후 추가 - 빈 칸은 ButtonBox에서 null.SetActive 예외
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

        // 씬 전체에서 "{이름}_group"이면서 사라지는 블록 규칙에 맞는 것. 칸 = 자식 위치 내림
        private static List<(GameObject go, List<GridPoint> cells)> ExistingGroups(Scene scene) {
            var list = new List<(GameObject, List<GridPoint>)>();
            foreach (var root in scene.GetRootGameObjects())
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) {
                var name = t.name;
                if (!name.EndsWith(ExistingGroupSuffix)) continue;
                var kind = AreaFillRules.KindFor(name.Substring(0, name.Length - ExistingGroupSuffix.Length));
                if (kind != AreaFillKind.DisappearDoor || t.childCount == 0) continue;
                var cells = new HashSet<GridPoint>();
                foreach (Transform child in t) {
                    // 이미 쪼갠 하위 묶음(SignalGroup_…)은 내부 인스턴스로 카운트
                    if (child.name.StartsWith(AreaFillRules.GroupPrefix)) {
                        foreach (Transform inner in child)
                            cells.Add(new GridPoint(Mathf.FloorToInt(inner.position.x), Mathf.FloorToInt(inner.position.y)));
                        continue;
                    }

                    cells.Add(new GridPoint(Mathf.FloorToInt(child.position.x), Mathf.FloorToInt(child.position.y)));
                }
                list.Add((t.gameObject, cells.OrderBy(p => p.Y).ThenBy(p => p.X).ToList()));
            }

            return list;
        }

        private static string CellBox(List<GridPoint> c) =>
            $"x{c.Min(q => q.X)}~{c.Max(q => q.X)} y{c.Min(q => q.Y)}~{c.Max(q => q.Y)}";

        // 좌하단 칸 기준이라 재실행해도 이름 동일
        private static string SubGroupName(GameObject holder, List<GridPoint> cluster) =>
            $"{AreaFillRules.GroupPrefix}{holder.name}_x{cluster.Min(p => p.X)}_y{cluster.Min(p => p.Y)}";

        private static GameObject FindSubGroup(GameObject holder, string name) {
            var t = holder.transform.Find(name);
            return t != null ? t.gameObject : null;
        }

        // 하위 묶음 생성(없으면) 후 덩어리 인스턴스를 그 아래로 이동. 월드 위치 유지
        private static GameObject EnsureSubGroup(GameObject holder, string name, List<GridPoint> cluster, SignalLinkResult result) {
            var sub = FindSubGroup(holder, name);
            if (sub == null) {
                sub = new GameObject(name);
                SceneManager.MoveGameObjectToScene(sub, holder.scene);
                sub.transform.SetParent(holder.transform, false);
                result.Changed = true;
            }

            var set = new HashSet<GridPoint>(cluster);
            var move = new List<Transform>();
            foreach (Transform child in holder.transform) {
                if (child == sub.transform || child.name.StartsWith(AreaFillRules.GroupPrefix)) continue;
                if (set.Contains(new GridPoint(Mathf.FloorToInt(child.position.x), Mathf.FloorToInt(child.position.y)))) move.Add(child);
            }

            foreach (var child in move) {
                child.SetParent(sub.transform, true);
                result.Changed = true;
            }

            return sub;
        }

        // 8방향 연결 기준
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
