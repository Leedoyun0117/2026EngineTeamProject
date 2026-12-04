using System;
using System.IO;
using System.Linq;
using LDY.Hive;
using LDY.Spider;
using LDY.TrapSpawn;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LDY.HiveEditor {
    internal static class HivePaths {
        public const string Prefabs = "Assets/LDY/Prefabs/Stage2";
        public const string Data = "Assets/LDY/Data/Hive";
        public const string SettingsPath = Data + "/HiveSettings.asset";
        public const string HivePrefab = Prefabs + "/Hive.prefab";
        public const string BeePrefab = Prefabs + "/Bee.prefab";
        public const string ButtonPrefab = Prefabs + "/TrapSpawnButton.prefab";
        public const string TrapPrefab = Prefabs + "/MouseTrap.prefab";
        public const string WorldTwoButtonPrefab = "Assets/LDY/Prefab/Objects/BoxButtonStage2_LDY.prefab";
        public const string HiveArt = "Assets/LDY/Sprites/beehive.aseprite";
        public const string BeeArt = "Assets/LDY/Sprites/bee.aseprite";

        public static void EnsureFolder(string path) {
            if (AssetDatabase.IsValidFolder(path))
                return;

            var parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }

    internal static class SerializedWire {
        public static void Ref(Object target, string field, Object value) {
            var so = new SerializedObject(target);
            var property = so.FindProperty(field);
            if (property == null)
                throw new InvalidOperationException($"{target.GetType().Name}.{field} 필드를 못 찾음");

            property.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void Refs(Object target, string field, Object[] values) {
            var so = new SerializedObject(target);
            var property = so.FindProperty(field);
            if (property == null)
                throw new InvalidOperationException($"{target.GetType().Name}.{field} 필드를 못 찾음");

            property.arraySize = values.Length;
            for (var i = 0; i < values.Length; i++)
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void Int(Object target, string field, int value) {
            var so = new SerializedObject(target);
            so.FindProperty(field).intValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    // 벌집·벌·곰덫 생성 버튼 프리팹과 설정 에셋을 만든다. 메뉴 실행은 사용자가 한다.
    internal static class HivePrefabBuilder {
        // 프로젝트 기준 PPU(1칸 = 40픽셀). 그림 파일은 PPU 100으로 임포트돼 있어 보이는 크기를 이 비율로 맞춘다.
        private const float ProjectPpu = 40f;
        // beehive.aseprite 캔버스 40x80픽셀 = 1x2칸, bee.aseprite 16x16픽셀 = 0.4칸
        private static readonly Vector2 HiveCanvasPixels = new Vector2(40f, 80f);
        // 캔버스를 읽어 확인한 그림 영역(위 줄기 8줄 제외): 몸통 34x67픽셀, 몸통 아래 끝이 캔버스 아래에서 5픽셀 위.
        // 모든 프레임 스프라이트의 피벗은 캔버스 아래 가운데라서, 그림은 프레임 오브젝트 위치에서 위로 자란다.
        private static readonly Vector2 HiveBodyPixels = new Vector2(34f, 67f);
        private const float HiveBodyBottomPixels = 5f;
        private const int HiveFrames = 6; // 태그: idle 0-1, fall 2, break 3-5 (파일에서 읽어 확인한 값)
        private const int BeeFrames = 2;  // 태그: fly_ 0-1
        private const float BeeRadius = 0.15f;

        [MenuItem("LDY/Stage2/2-3 Hive/Build Prefabs")]
        public static void Run() {
            if (!TryLoadFrames(HivePaths.HiveArt, HiveFrames, out var hiveFrames) ||
                !TryLoadFrames(HivePaths.BeeArt, BeeFrames, out var beeFrames))
                return;

            var trap = AssetDatabase.LoadAssetAtPath<GameObject>(HivePaths.TrapPrefab);
            if (trap == null) {
                Debug.LogError("[Hive] MouseTrap 프리팹이 없습니다: " + HivePaths.TrapPrefab + " (LDY/Stage2/Build Spider And Trap 필요)");
                return;
            }

            var settings = LoadOrCreateSettings();
            var bee = BuildBee(beeFrames, settings);
            var hive = BuildHive(hiveFrames, bee, settings);
            var button = BuildButton(trap);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[Hive] 만듦: {AssetDatabase.GetAssetPath(hive)}, {AssetDatabase.GetAssetPath(bee)}, " +
                      $"{(button != null ? AssetDatabase.GetAssetPath(button) : "(버튼 실패)")}, {HivePaths.SettingsPath}");
        }

        private static HiveSettings LoadOrCreateSettings() {
            var existing = AssetDatabase.LoadAssetAtPath<HiveSettings>(HivePaths.SettingsPath);
            if (existing != null)
                return existing;

            HivePaths.EnsureFolder(HivePaths.Data);
            var created = ScriptableObject.CreateInstance<HiveSettings>();
            AssetDatabase.CreateAsset(created, HivePaths.SettingsPath);
            return created;
        }

        // 임포터가 만든 프레임 스프라이트(이름 끝 숫자 = 프레임 번호)를 번호 순으로 읽는다.
        private static bool TryLoadFrames(string path, int expected, out Sprite[] frames) {
            frames = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>()
                .OrderBy(s => FrameIndex(s.name)).ToArray();
            if (frames.Length == expected)
                return true;

            Debug.LogError($"[Hive] {path}: 프레임 {frames.Length}개(기대 {expected}개). 그림이 바뀌었으면 HivePrefabBuilder의 프레임 표를 고쳐야 합니다.");
            return false;
        }

        private static int FrameIndex(string spriteName) {
            var cut = spriteName.LastIndexOf('_');
            return cut >= 0 && int.TryParse(spriteName.Substring(cut + 1), out var n) ? n : int.MaxValue;
        }

        private static GameObject BuildBee(Sprite[] frames, HiveSettings settings) {
            var root = new GameObject("Bee");
            var body = root.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.gravityScale = 0f;

            var circle = root.AddComponent<CircleCollider2D>();
            circle.isTrigger = true;
            circle.radius = BeeRadius;
            circle.enabled = false; // 장식 벌은 무해. 추격 벌이 될 때 BeeView.SetHarmful(true)가 켠다

            var visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            visual.transform.localScale = Vector3.one * (frames[0].pixelsPerUnit / ProjectPpu);
            var renderer = visual.AddComponent<SpriteRenderer>();
            renderer.sprite = frames[0];
            renderer.sortingOrder = 6;

            var view = root.AddComponent<BeeView>();
            SerializedWire.Ref(view, "beeRenderer", renderer);
            SerializedWire.Refs(view, "flapSprites", frames.Cast<Object>().ToArray());
            var killer = root.AddComponent<NeedleKiller>(); // 닿으면 플레이어를 죽인다(거미 바늘과 같은 컴포넌트를 재사용)
            killer.enabled = false;
            SerializedWire.Ref(view, "hitbox", circle);
            SerializedWire.Ref(view, "killer", killer);

            HivePaths.EnsureFolder(HivePaths.Prefabs);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, HivePaths.BeePrefab);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildHive(Sprite[] frames, GameObject beePrefab, HiveSettings settings) {
            var root = new GameObject("Hive");
            var body = root.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.gravityScale = 0f;

            // 루트 = 캔버스 한가운데(로프 끝에서 캔버스 절반만큼 아래). 콜라이더는 줄기를 뺀 몸통 그림 영역에, 그림은 캔버스 아래 끝이 콜라이더 아래 끝 -5px에 오게 내린다.
            var size = HiveCanvasPixels / ProjectPpu;
            var box = root.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = HiveBodyPixels / ProjectPpu;
            box.offset = new Vector2(0f, (-HiveCanvasPixels.y * 0.5f + HiveBodyBottomPixels + HiveBodyPixels.y * 0.5f) / ProjectPpu);

            var visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            visual.transform.localPosition = new Vector3(0f, -size.y * 0.5f, 0f);
            visual.transform.localScale = Vector3.one * (frames[0].pixelsPerUnit / ProjectPpu);
            var renderer = visual.AddComponent<SpriteRenderer>();
            renderer.sprite = frames[0];
            renderer.sortingOrder = 3;

            // 매달린 동안만 켜져, 플레이어가 바닥에 서 있을 때 닿으면 죽인다(HiveController가 끄고 켬)
            var killer = root.AddComponent<HiveContactKiller>();
            SerializedWire.Ref(killer, "settings", settings);
            var killerSo = new SerializedObject(killer);
            killerSo.FindProperty("groundMask").intValue = LayerMask.GetMask("Ground");
            killerSo.ApplyModifiedPropertiesWithoutUndo();

            var swarm = root.AddComponent<BeeSwarm>();
            SerializedWire.Ref(swarm, "beePrefab", beePrefab);

            var controller = root.AddComponent<HiveController>();
            SerializedWire.Ref(controller, "settings", settings);
            SerializedWire.Ref(controller, "bodyCollider", box);
            SerializedWire.Ref(controller, "hangingKiller", killer);
            SerializedWire.Ref(controller, "swarm", swarm);
            SerializedWire.Ref(controller, "bodyRenderer", renderer);
            SerializedWire.Refs(controller, "idleSprites", frames.Skip(0).Take(2).Cast<Object>().ToArray());
            SerializedWire.Refs(controller, "fallSprites", frames.Skip(2).Take(1).Cast<Object>().ToArray());
            SerializedWire.Refs(controller, "breakSprites", frames.Skip(3).Take(3).Cast<Object>().ToArray());
            var so = new SerializedObject(controller);
            so.FindProperty("groundMask").intValue = LayerMask.GetMask("Ground");
            so.FindProperty("hangOffset").floatValue = size.y * 0.5f;
            so.ApplyModifiedPropertiesWithoutUndo();

            HivePaths.EnsureFolder(HivePaths.Prefabs);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, HivePaths.HivePrefab);
            Object.DestroyImmediate(root);
            return prefab;
        }

        // 그림과 트리거 모양은 월드 2 버튼(BoxButtonStage2_LDY)에서 그대로 가져온다. 그림이 같아야 ObjectAnim 규칙이 눌림 표시를 붙인다.
        private static GameObject BuildButton(GameObject trapPrefab) {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(HivePaths.WorldTwoButtonPrefab);
            var sourceRenderer = source != null ? source.GetComponentInChildren<SpriteRenderer>(true) : null;
            if (sourceRenderer == null || sourceRenderer.sprite == null) {
                Debug.LogError("[Hive] 월드 2 버튼 그림을 못 읽음: " + HivePaths.WorldTwoButtonPrefab);
                return null;
            }

            var root = new GameObject("TrapSpawnButton");
            var renderer = root.AddComponent<SpriteRenderer>();
            renderer.sprite = sourceRenderer.sprite;
            renderer.sortingLayerID = sourceRenderer.sortingLayerID;
            renderer.sortingOrder = sourceRenderer.sortingOrder;
            root.transform.localScale = sourceRenderer.transform.localScale;

            var copied = 0;
            foreach (var collider in sourceRenderer.GetComponents<BoxCollider2D>()) {
                var copy = root.AddComponent<BoxCollider2D>();
                copy.isTrigger = collider.isTrigger;
                copy.size = collider.size;
                copy.offset = collider.offset;
                copied++;
            }

            if (!root.GetComponents<BoxCollider2D>().Any(c => c.isTrigger)) {
                var bounds = sourceRenderer.sprite.bounds;
                var trigger = root.AddComponent<BoxCollider2D>();
                trigger.isTrigger = true;
                trigger.size = new Vector2(bounds.size.x, 0.4f);
                trigger.offset = new Vector2(bounds.center.x, bounds.min.y + 0.2f);
                Debug.LogWarning("[Hive] 월드 2 버튼에 트리거 콜라이더가 없어 기본 트리거를 만들었습니다(복사 " + copied + "개).");
            }

            var button = root.AddComponent<TrapSpawnButton>();
            SerializedWire.Ref(button, "trapPrefab", trapPrefab);

            HivePaths.EnsureFolder(HivePaths.Prefabs);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, HivePaths.ButtonPrefab);
            Object.DestroyImmediate(root);
            return prefab;
        }
    }
}
