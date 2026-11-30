using System.Text;
using LDY.Piston;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LDY.PistonEditor {
    // Piston_LDY (루트 = 천장 고정점, PistonRig)
    //   Mount: SpriteRenderer(Simple). 천장 면에 한 번
    //   Rod  : SpriteRenderer(Tiled) + PistonRod. 콜라이더 없음
    //   Head : 원점 = 머리 윗변. Kinematic Rigidbody2D, BoxCollider2D, SpriteRenderer(Tiled), Motor·Sensor·Crush, Object_HTY(CanResize)·ReScaleObject_HTY
    // 이미 있으면 그 에셋을 열어 갱신한다(같은 경로 → GUID 유지).
    internal static class PistonPrefabBuilder {
        private const string RootName = "Piston_LDY";

        public static bool Build(PistonArt art, PistonSettings settings, StringBuilder report) {
            PistonAssets.EnsureFolder(System.IO.Path.GetDirectoryName(PistonPaths.Prefab)?.Replace('\\', '/'));
            var existed = AssetDatabase.LoadAssetAtPath<GameObject>(PistonPaths.Prefab) != null;
            var preview = existed ? default : EditorSceneManager.NewPreviewScene();
            var root = existed ? PrefabUtility.LoadPrefabContents(PistonPaths.Prefab) : NewRoot(preview);
            try {
                if (!Assemble(root, art, settings, report)) return false;
                PrefabUtility.SaveAsPrefabAsset(root, PistonPaths.Prefab, out var saved);
                if (!saved) {
                    report.AppendLine("중단: 프리팹 저장 실패");
                    return false;
                }

                report.AppendLine((existed ? "갱신: " : "생성: ") + PistonPaths.Prefab);
                return true;
            } finally {
                if (existed) PrefabUtility.UnloadPrefabContents(root);
                else EditorSceneManager.ClosePreviewScene(preview);
            }
        }

        private static GameObject NewRoot(Scene preview) {
            var root = new GameObject(RootName);
            SceneManager.MoveGameObjectToScene(root, preview);
            return root;
        }

        private static bool Assemble(GameObject root, PistonArt art, PistonSettings settings, StringBuilder report) {
            var ground = LayerMask.NameToLayer(PistonPaths.GroundLayer);
            if (ground < 0) {
                report.AppendLine($"중단: '{PistonPaths.GroundLayer}' 레이어가 없음");
                return false;
            }

            var rig = GetOrAdd<PistonRig>(root);
            var mount = Child(root, "Mount");
            var rod = Child(root, "Rod");
            var head = Child(root, "Head");
            head.layer = ground;

            var mountRenderer = GetOrAdd<SpriteRenderer>(mount);
            mountRenderer.sprite = art.mountBaked;
            mountRenderer.drawMode = SpriteDrawMode.Simple;
            mountRenderer.sortingOrder = art.sortingOrder - 1;
            mount.transform.localPosition = Vector3.zero;

            var rodRenderer = GetOrAdd<SpriteRenderer>(rod);
            rodRenderer.sprite = art.rodBaked;
            rodRenderer.sortingOrder = art.sortingOrder - 2;
            Set(GetOrAdd<PistonRod>(rod), "head", head.transform);

            var headRenderer = GetOrAdd<SpriteRenderer>(head);
            headRenderer.sprite = art.headBaked;
            headRenderer.sortingOrder = art.sortingOrder;
            var box = GetOrAdd<BoxCollider2D>(head);
            var body = GetOrAdd<Rigidbody2D>(head);
            body.bodyType = RigidbodyType2D.Kinematic;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            Set(GetOrAdd<PistonStopSensor>(head), "settings", settings);
            Set(GetOrAdd<PistonMotor>(head), "settings", settings);
            Set(GetOrAdd<PistonCrush>(head), "settings", settings);
            if (!HtyResizeBinder.Apply(head, report)) return false;

            var rodWidth = art.rodBaked != null ? art.rodBaked.bounds.size.x : 0.3f;
            rig.Bind(head.transform, headRenderer, box, rodRenderer, rodWidth);
            rig.Configure(Vector2.one, 0f);
            report.AppendLine($"머리 Tiled({headRenderer.tileMode}) 1x1, 기둥 Tiled 너비 {rodWidth:0.###}, 고정부 {(art.mountBaked != null ? art.mountBaked.name : "없음")}");
            ReportShrinkAnchor(head.transform, headRenderer, report);
            if (art.headBaked == null || art.rodBaked == null || art.mountBaked == null)
                report.AppendLine("⚠ 머리·기둥 그림이 비어 있음 → " + PistonPaths.Art + "의 원본 그림을 지정하고 다시 실행");
            return true;
        }

        // HTY처럼 localScale을 0.5배로 바꿔 머리 윗변이 그대로인지 재고 되돌린다.
        private static void ReportShrinkAnchor(Transform head, SpriteRenderer renderer, StringBuilder report) {
            if (renderer.sprite == null) return;
            var scale = head.localScale;
            var before = renderer.bounds;
            head.localScale = scale * 0.5f;
            var after = renderer.bounds;
            head.localScale = scale;
            var kept = Mathf.Abs(after.max.y - before.max.y) < 0.001f;
            report.AppendLine($"축소 확인(0.5배): 윗변 {before.max.y:0.###} → {after.max.y:0.###}, 아랫변 {before.min.y:0.###} → {after.min.y:0.###} " +
                              (kept ? "✓ 위쪽 기준" : "✗ 윗변이 움직임"));
        }

        private static GameObject Child(GameObject parent, string name) {
            var found = parent.transform.Find(name);
            if (found != null) return found.gameObject;
            var child = new GameObject(name);
            child.transform.SetParent(parent.transform, false);
            return child;
        }

        private static T GetOrAdd<T>(GameObject go) where T : Component {
            var component = go.GetComponent<T>();
            return component != null ? component : go.AddComponent<T>();
        }

        private static void Set(Object target, string field, Object value) {
            var so = new SerializedObject(target);
            so.FindProperty(field).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
