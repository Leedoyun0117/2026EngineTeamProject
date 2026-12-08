using System.Collections.Generic;
using System.IO;
using System.Linq;
using LDY.StageImport;
using LDY.StageImport.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LDY.StageImportEditor {
    // Dry Run이면 계획만
    internal sealed class AreaFillReport {
        public string Marker;
        public AreaFillKind Kind;
        public string PrefabPath;
        public bool WorldVariant;
        public List<GridRect> Pieces = new List<GridRect>();
        public int Create, Keep, Remove, Labels;

        // 신호 묶음(UsesSignalGroup)일 때만: 부모 이름, 초기 상태, 기존 여부, 옛 자리(영역 바로 아래)에서 옮긴 수
        public string GroupName;
        public bool StartsActive = true;
        public bool GroupExisted;
        public int Moved;
        public bool StateChanged;

        // 같은 이름 버튼문 영역끼리 부모 공유 여부(AreaBundleRules). 공유 부모는 영역 아래가 아니라 Imported Areas 바로 아래
        public bool Shared;

        // Apply 후: 묶음 부모, 채운 오브젝트(신규 + 유지)
        public GameObject Group;
        public List<GameObject> Placed = new List<GameObject>();
        public string Error;

        public bool UsesGroup => GroupName != null;
        public bool Changed => Create + Remove + Labels + Moved > 0 || StateChanged || (UsesGroup && !GroupExisted);

        public string Describe(bool applied) {
            var labels = Labels > 0 ? $", 이름표 {Labels}개 {(applied ? "Scene 뷰 전용으로 바꿈" : "Scene 뷰 전용으로 바꿀 것")}" : "";
            if (Kind == AreaFillKind.None) return $"{Marker}: 채우지 않음(대응 규칙 없음){labels}";
            var what = Path.GetFileNameWithoutExtension(PrefabPath) + (WorldVariant ? "(월드 Variant)" : "");
            var where = string.Join(" ", Pieces.Select(r => r.Width == 1 && r.Height == 1 ? $"({r.X},{r.Y})" : r.ToString()));
            var verb = applied ? "새로 놓음" : "새로 놓을 것";
            var moved = Moved > 0 ? $", 묶음으로 옮김 {Moved}" : "";
            return $"{Marker}: {Kind} → {what} {Pieces.Count}개 [{where}] — {verb} {Create}, 그대로 {Keep}, 지움 {Remove}{moved}{labels}";
        }
    }

    // 부모 공유 정보. Siblings = 같은 부모 쓰는 다른 영역들의 자리 이름(삭제·카운트 제외용)
    internal sealed class AreaBundle {
        public string GroupName;
        public bool Shared;
        public HashSet<string> Siblings = new HashSet<string>();
    }

    // Imported Areas 아래 영역을 기믹 프리팹으로 채움(규칙: AreaFillRules). 영역 오브젝트는 유지하고 그 자식으로 배치
    // 신호 블록·버튼 문은 SignalGroup_{영역 이름} 부모로 묶어 스위치·버튼 door에 연결(SignalGroupLinker)
    // 자식 이름이 자리마다 고정(AreaFill_{종류}_{x}_{y}_{w}x{h})이라 재실행해도 빠진 것만 배치
    internal static class AreaFiller {
        public const string RootName = "Imported Areas";

        // 타일맵(3)·오브젝트 위에 그려야 가려짐. 원본 Blind는 0이라 땅 타일 밑에 깔려서 인스턴스에서만 올림
        public const int BlindSortingOrder = 20;
        private const string EditorOnlyTag = "EditorOnly";

        public static List<GameObject> Markers(Scene scene) {
            var list = new List<GameObject>();
            foreach (var root in scene.GetRootGameObjects()) {
                if (root.name != RootName) continue;
                foreach (Transform child in root.transform)
                    if (child.GetComponent<StageArea>() != null)
                        list.Add(child.gameObject);
            }

            return list;
        }

        // StageArea.Label(툴 이름) 우선, 없으면 오브젝트 이름에서 "_Area_N" 제거
        public static string AreaName(GameObject marker) {
            var area = marker.GetComponent<StageArea>();
            return area != null && !string.IsNullOrEmpty(area.Label) ? area.Label : AreaFillRules.AreaNameOf(marker.name);
        }

        public static AreaFillKind KindOf(GameObject marker) {
            var area = marker.GetComponent<StageArea>();
            if (area != null && area.Kind != StageAreaKind.Custom) return AreaFillKind.None;
            return AreaFillRules.KindFor(AreaName(marker));
        }

        // 트리거 사각형(월드 좌표, 칸 단위 반올림). 임포터가 칸 덮는 사각형마다 하나씩 붙여 둠
        public static List<GridRect> RectsOf(GameObject marker) {
            var rects = new List<GridRect>();
            var scale = marker.transform.lossyScale;
            foreach (var box in marker.GetComponents<BoxCollider2D>()) {
                var center = marker.transform.TransformPoint(box.offset);
                var w = box.size.x * Mathf.Abs(scale.x);
                var h = box.size.y * Mathf.Abs(scale.y);
                rects.Add(new GridRect(Mathf.RoundToInt(center.x - w * 0.5f), Mathf.RoundToInt(center.y - h * 0.5f),
                    Mathf.RoundToInt(w), Mathf.RoundToInt(h)));
            }

            return rects;
        }

        public static AreaFillReport Plan(GameObject marker, IReadOnlyCollection<GridPoint> cells, int world, AreaBundle bundle = null) {
            var kind = KindOf(marker);
            var report = new AreaFillReport { Marker = marker.name, Kind = kind, Labels = TextLabels(marker).Count };
            if (kind == AreaFillKind.None) return report;

            report.PrefabPath = PrefabPath(kind, AreaName(marker), world, out report.WorldVariant);
            report.Pieces = AreaFillRules.Pieces(kind, cells);
            if (AreaFillRules.UsesSignalGroup(kind)) {
                report.GroupName = bundle != null ? bundle.GroupName : AreaFillRules.GroupName(marker.name);
                report.Shared = bundle != null && bundle.Shared;
                report.StartsActive = AreaFillRules.StartsActive(kind);
                var group = FindGroup(HostOf(marker, report.Shared), report.GroupName);
                report.GroupExisted = group != null;
                report.StateChanged = group != null && group.activeSelf != report.StartsActive;
                report.Moved = OldPieces(marker, report.Shared).Count;
            }

            var siblings = bundle != null ? bundle.Siblings : null;
            var diff = AreaFillRules.Diff(PieceChildren(marker, report).Select(c => c.name).Where(n => siblings == null || !siblings.Contains(n)),
                report.Pieces.Select(p => AreaFillRules.PieceName(kind, p)));
            report.Create = diff.Create.Count;
            report.Keep = diff.Keep.Count;
            report.Remove = diff.Remove.Count;
            return report;
        }

        public static AreaFillReport Apply(GameObject marker, IReadOnlyCollection<GridPoint> cells, int world, AreaBundle bundle = null) {
            var report = Plan(marker, cells, world, bundle);
            foreach (var mesh in TextLabels(marker)) ToSceneViewLabel(mesh);
            if (report.Kind == AreaFillKind.None) return report;

            // 씬마다 재로드(앞 씬에서 Variant 생성·재임포트됐어도 최신 것 사용)
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(report.PrefabPath);
            if (prefab == null) {
                report.Error = "프리팹을 불러오지 못함: " + report.PrefabPath;
                return report;
            }

            var parent = marker.transform;
            if (report.UsesGroup) {
                var oldGroup = report.Shared ? FindGroup(marker, AreaFillRules.GroupName(marker.name)) : null;
                report.Group = EnsureGroup(HostOf(marker, report.Shared), report.GroupName);
                parent = report.Group.transform;
                // 배치 중엔 켜 둬야 함 - 꺼진 부모 아래면 렌더러 범위가 비어 그림 맞춤이 틀어짐. 초기 상태는 마지막에 결정
                report.Group.SetActive(true);
                foreach (var old in OldPieces(marker, report.Shared))
                    old.transform.SetParent(parent, true);
                // 영역별로 따로 만들던 옛 부모는 비었으면 삭제(버튼 door에 있었다면 빈 칸이 돼서 재연결됨)
                if (oldGroup != null && oldGroup != report.Group && oldGroup.transform.childCount == 0) Object.DestroyImmediate(oldGroup);
            }

            var planned = new HashSet<string>(report.Pieces.Select(p => AreaFillRules.PieceName(report.Kind, p)));
            var existing = new Dictionary<string, GameObject>();
            foreach (var child in Children(parent.gameObject).ToList()) {
                if (!AreaFillRules.IsPieceName(child.name)) continue;
                if (bundle != null && bundle.Siblings.Contains(child.name) && !planned.Contains(child.name)) continue; // 같은 부모 쓰는 다른 영역 것
                if (planned.Contains(child.name) && !existing.ContainsKey(child.name)) existing[child.name] = child;
                else Object.DestroyImmediate(child);
            }

            foreach (var rect in report.Pieces) {
                var name = AreaFillRules.PieceName(report.Kind, rect);
                if (!existing.TryGetValue(name, out var go)) {
                    go = Spawn(prefab, report.Kind, rect, parent, report.WorldVariant);
                    go.name = name;
                }

                report.Placed.Add(go);
            }

            if (report.UsesGroup) report.Group.SetActive(report.StartsActive);
            report.Error = Verify(marker, report, world, bundle);
            return report;
        }

        // 영역 하나면 그 영역 아래, 여러 영역 공유면 Imported Areas 바로 아래
        private static GameObject HostOf(GameObject marker, bool shared) =>
            shared && marker.transform.parent != null ? marker.transform.parent.gameObject : marker;

        public static GameObject FindGroup(GameObject host, string groupName) {
            var t = host.transform.Find(groupName);
            return t != null && t.parent == host.transform ? t.gameObject : null;
        }

        private static GameObject EnsureGroup(GameObject host, string groupName) {
            var group = FindGroup(host, groupName);
            if (group != null) return group;
            group = new GameObject(groupName);
            SceneManager.MoveGameObjectToScene(group, host.scene);
            group.transform.SetParent(host.transform, false);
            return group;
        }

        // 묶음으로 옮길 옛 오브젝트: 영역 바로 아래 + (공유 부모로 바꿀 때) 영역별 옛 부모 아래
        private static List<GameObject> OldPieces(GameObject marker, bool shared) {
            var list = Children(marker).Where(c => AreaFillRules.IsPieceName(c.name)).ToList();
            if (!shared) return list;
            var old = FindGroup(marker, AreaFillRules.GroupName(marker.name));
            if (old != null) list.AddRange(Children(old).Where(c => AreaFillRules.IsPieceName(c.name)));
            return list;
        }

        private static GameObject Spawn(GameObject prefab, AreaFillKind kind, GridRect rect, Transform parent, bool variant) {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent.gameObject.scene);
            go.transform.SetParent(parent, false);
            var center = SceneContext.RectCenter(rect);
            switch (kind) {
                case AreaFillKind.Blind:
                    FitStretch(go, rect, center);
                    RaiseBlind(go);
                    break;
                case AreaFillKind.ButtonDoor:
                    if (variant) FitTiled(go, rect, center);
                    else FitStretch(go, rect, center);
                    break;
                default:
                    FitDoor(go, center, variant);
                    break;
            }

            PrefabUtility.RecordPrefabInstancePropertyModifications(go.transform);
            return go;
        }

        // HES 원본은 1x3.03이라 1x1로 되돌리고, 월드 Variant는 그림 크기(ArtBounds) 유지한 채 그림 중심을 칸 중심에
        private static void FitDoor(GameObject go, Vector3 center, bool variant) {
            if (!variant) go.transform.localScale = Vector3.one;
            PrefabAligner.Center(go, center);
        }

        // 스케일로 늘림. Blind는 1칸 스프라이트 + 같은 크기 트리거라 스케일 하나로 그림·트리거가 같이 커짐
        // 월드 1 버튼 문(Variant 없음 → HES StandardDoor 원본)도 동일. 원본 그림에 9-슬라이스 테두리가 없어 Tiled 불가
        private static void FitStretch(GameObject go, GridRect rect, Vector3 center) {
            var renderer = go.GetComponent<SpriteRenderer>();
            var size = renderer != null && renderer.sprite != null ? (Vector2)renderer.sprite.bounds.size : Vector2.one;
            if (size.x <= 0f || size.y <= 0f) size = Vector2.one;
            if (renderer != null && renderer.drawMode != SpriteDrawMode.Simple) size = renderer.size;
            go.transform.position = center;
            go.transform.localScale = new Vector3(rect.Width / size.x, rect.Height / size.y, 1f);
        }

        private static void RaiseBlind(GameObject go) {
            var renderer = go.GetComponent<SpriteRenderer>();
            if (renderer == null || renderer.sortingOrder >= BlindSortingOrder) return;
            renderer.sortingOrder = BlindSortingOrder;
            PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
        }

        // 버튼 문 Variant(9-슬라이스 Tiled, 스케일 1): 그림·콜라이더를 사각형 크기로, 중심 맞춤
        private static void FitTiled(GameObject go, GridRect rect, Vector3 center) {
            go.transform.localScale = Vector3.one;
            go.transform.position = center;
            var size = new Vector2(rect.Width, rect.Height);
            var renderer = go.GetComponent<SpriteRenderer>();
            if (renderer != null) {
                renderer.drawMode = SpriteDrawMode.Tiled;
                renderer.tileMode = SpriteTileMode.Continuous;
                renderer.size = size;
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                var off = center - renderer.bounds.center;
                if (renderer.bounds.size != Vector3.zero) go.transform.position += new Vector3(off.x, off.y, 0f);
            }

            if (go.TryGetComponent<BoxCollider2D>(out var box)) {
                box.size = size;
                box.offset = go.transform.InverseTransformPoint(center);
                PrefabUtility.RecordPrefabInstancePropertyModifications(box);
            }
        }

        // 저장 전 검증: 자리마다 정확히 1개, 해당 이름의 프리팹 인스턴스(원본 또는 월드 Variant). 묶음이면 초기 상태까지
        private static string Verify(GameObject marker, AreaFillReport report, int world, AreaBundle bundle) {
            var pieces = PieceChildren(marker, report).ToList();
            // 부모 공유 영역이면 다른 영역 몫까지 합산
            var expected = new HashSet<string>(report.Pieces.Select(p => AreaFillRules.PieceName(report.Kind, p)));
            if (bundle != null) expected.UnionWith(bundle.Siblings);
            if (pieces.Count != expected.Count) return $"채운 오브젝트 {pieces.Count}개, 계획 {expected.Count}개";
            if (report.UsesGroup) {
                var stray = Children(marker).Count(c => AreaFillRules.IsPieceName(c.name));
                if (stray > 0) return $"묶음 밖(영역 바로 아래)에 채운 오브젝트 {stray}개";
                if (report.Group.activeSelf != report.StartsActive) return $"{report.GroupName} 처음 상태가 {(report.StartsActive ? "켜짐" : "꺼짐")}이 아님";
            }

            var accepted = AcceptedPaths(report.Kind, AreaName(marker), world);
            foreach (var rect in report.Pieces) {
                var name = AreaFillRules.PieceName(report.Kind, rect);
                var found = pieces.Where(p => p.name == name).ToList();
                if (found.Count != 1) return $"{name}: {found.Count}개";
                var path = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(found[0]);
                if (!accepted.Contains(path)) return $"{name}: 다른 프리팹({path})";
            }

            return null;
        }

        private static string PrefabPath(AreaFillKind kind, string areaName, int world, out bool variant) {
            var basePath = AreaFillRules.PrefabPathFor(kind);
            variant = false;
            if (kind == AreaFillKind.Blind) return basePath;
            var cell = WorldCell(kind, areaName, basePath, world);
            if (cell == null || !WorldObjectAssets.Ready(cell)) return basePath;
            variant = true;
            return cell.VariantPath;
        }

        // 유지한 것이 이후 World Objects Rebind로 Variant가 됐어도 정상 처리
        private static HashSet<string> AcceptedPaths(AreaFillKind kind, string areaName, int world) {
            var basePath = AreaFillRules.PrefabPathFor(kind);
            var set = new HashSet<string> { basePath };
            var cell = kind == AreaFillKind.Blind ? null : WorldCell(kind, areaName, basePath, world);
            if (cell != null) set.Add(cell.VariantPath);
            return set;
        }

        // 버튼문 영역 이름("버튼문 테스트 열림")이 월드 표 custom 이름("버튼 문")과 달라서 종류로 직접 조회
        private static WorldObjectCell WorldCell(AreaFillKind kind, string areaName, string basePath, int world) {
            if (kind != AreaFillKind.ButtonDoor) return WorldObjectRules.FindCell(areaName, basePath, world);
            return WorldObjectMap.TryGet(WorldObjectKind.ButtonDoor, world, out var cell) ? cell : null;
        }

        private static IEnumerable<GameObject> Children(GameObject parent) {
            foreach (Transform child in parent.transform) yield return child.gameObject;
        }

        // 영역 바로 아래(Blind, 구버전 실행분) + 묶음 아래
        private static IEnumerable<GameObject> PieceChildren(GameObject marker, AreaFillReport report) {
            var direct = OldPieces(marker, report.Shared);
            var group = report.GroupName == null ? null : FindGroup(HostOf(marker, report.Shared), report.GroupName);
            return group == null ? direct : direct.Concat(Children(group).Where(c => AreaFillRules.IsPieceName(c.name)));
        }

        // 11-28 이전 임포터 이름표(TextMesh + MeshRenderer, EditorOnly) - 플레이 중 Game 뷰에 보이던 원인
        private static List<TextMesh> TextLabels(GameObject marker) =>
            marker.GetComponentsInChildren<TextMesh>(true)
                .Where(m => m.CompareTag(EditorOnlyTag) && !PrefabUtility.IsPartOfPrefabInstance(m))
                .ToList();

        // StageLabel(Scene 뷰 기즈모 전용)로 교체. 글자·위치·EditorOnly 유지
        private static void ToSceneViewLabel(TextMesh mesh) {
            var go = mesh.gameObject;
            var text = mesh.text;
            var renderer = go.GetComponent<MeshRenderer>();
            Object.DestroyImmediate(mesh);
            if (renderer != null) Object.DestroyImmediate(renderer);
            go.tag = EditorOnlyTag;
            var label = go.GetComponent<StageLabel>();
            if (label == null) label = go.AddComponent<StageLabel>();
            label.SetText(text);
        }
    }

    // [미사용] 12-02 의승 답변 이후 스위치·버튼 door 방식(SignalGroupLinker)으로 변경. 호출처 없음, 참고용
    // 신호 문 → HES Receiver.receivers. HES 신호는 씬당 Receiver(싱글턴) + Semaphore(닿을 때마다 response 반전)뿐
    // 버튼·레버·스위치(NormalButton.door 등)는 Receiver를 안 거쳐서 신호원이 못 됨
    // Semaphore 있을 때만 연결(없으면 Receiver에 넣어도 신호가 안 와서 나타나는 블록이 영영 안 보임)
    internal static class SignalLink {
        private const string SemaphoreType = "HES.Script.Object.Semaphore";
        private const string ReceiverType = "HES.Script.Object.Receiver";
        private const string ReceiverField = "receivers";
        private const string ReceiverPrefab = WorldObjectPaths.Hes + "Receiver.prefab";

        public static bool HasSource(Scene scene) => Find(scene, SemaphoreType).Count > 0;

        public static string Describe(Scene scene, int doorCount) {
            if (doorCount == 0) return null;
            var semaphores = Find(scene, SemaphoreType).Count;
            if (semaphores == 0) return NoSource(doorCount);
            var receivers = Find(scene, ReceiverType).Count;
            return $"신호 문 {doorCount}개 → Semaphore {semaphores}개 / " +
                   (receivers > 0 ? "씬 Receiver 목록에 넣을 것" : "HES Receiver를 새로 놓고 목록에 넣을 것");
        }

        // changed: 씬 변경 여부, error: 연결 후 목록에 빠진 문이 있을 때
        public static string Apply(Scene scene, IReadOnlyList<GameObject> doors, out bool changed, out string error) {
            changed = false;
            error = null;
            if (doors.Count == 0) return null;
            if (Find(scene, SemaphoreType).Count == 0) return NoSource(doors.Count);

            var receivers = Find(scene, ReceiverType);
            var note = receivers.Count > 1 ? $" (Receiver가 {receivers.Count}개, 첫 번째 {receivers[0].name}에 넣음)" : "";
            var receiver = receivers.FirstOrDefault();
            if (receiver == null) {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ReceiverPrefab);
                if (prefab == null) {
                    error = "Receiver 프리팹을 불러오지 못함: " + ReceiverPrefab;
                    return error;
                }

                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                receiver = go.GetComponents<MonoBehaviour>().FirstOrDefault(b => b != null && b.GetType().FullName == ReceiverType);
                if (receiver == null) {
                    error = "Receiver 프리팹에 Receiver 스크립트가 없음";
                    return error;
                }

                note += " (HES Receiver 새로 놓음)";
                changed = true;
            }

            var so = new SerializedObject(receiver);
            var list = so.FindProperty(ReceiverField);
            if (list == null || !list.isArray) {
                error = $"Receiver.{ReceiverField} 필드를 찾지 못함";
                return error;
            }

            // 빈 칸이 있으면 Receiver.Update에서 null.CompareTag로 매 프레임 예외(원본 프리팹에 빈 칸 3개 있음)
            var nulls = 0;
            for (var i = list.arraySize - 1; i >= 0; i--) {
                if (list.GetArrayElementAtIndex(i).objectReferenceValue != null) continue;
                list.DeleteArrayElementAtIndex(i);
                nulls++;
            }

            var present = new HashSet<Object>();
            for (var i = 0; i < list.arraySize; i++) present.Add(list.GetArrayElementAtIndex(i).objectReferenceValue);
            var added = 0;
            foreach (var door in doors.Where(d => d != null && !present.Contains(d))) {
                list.arraySize++;
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = door;
                added++;
            }

            if (added + nulls > 0) {
                so.ApplyModifiedPropertiesWithoutUndo();
                changed = true;
            }

            so.Update();
            var final = new HashSet<Object>();
            for (var i = 0; i < list.arraySize; i++) final.Add(list.GetArrayElementAtIndex(i).objectReferenceValue);
            var missing = doors.Count(d => !final.Contains(d));
            if (missing > 0) error = $"Receiver 목록에 신호 문 {missing}개가 빠짐";
            return $"신호 문 {doors.Count}개 → {receiver.name}.receivers: 새로 넣음 {added}, 이미 있음 {doors.Count - added}, 빈 칸 지움 {nulls}{note}";
        }

        private static string NoSource(int doorCount) =>
            $"신호 문 {doorCount}개: 씬에 Semaphore(신호원)가 없어 Receiver에 넣지 않음 → 사용자 확인 필요(놓기만 함, 나타나는 블록은 처음부터 보임)";

        private static List<MonoBehaviour> Find(Scene scene, string fullName) =>
            scene.GetRootGameObjects()
                .SelectMany(r => r.GetComponentsInChildren<MonoBehaviour>(true))
                .Where(b => b != null && b.GetType().FullName == fullName)
                .ToList();
    }
}
