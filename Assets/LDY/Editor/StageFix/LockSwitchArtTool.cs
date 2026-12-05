using System.Collections.Generic;
using System.Text;
using LDY.ObjectAnimEditor;
using UnityEditor;
using UnityEngine;

namespace LDY.StageFixTools {
    // 1-5 LockSwitch_LDY 프리팹의 그림을 lockswitch_w1.aseprite로 바꾸고(그림만 교체, 컴포넌트·참조는 그대로), ObjectAnim 라이브러리를 다시 굽는다.
    // 상태(꺼짐/점등/눌림)별 태그 재생은 런타임에 LockSwitchSpriteDriver가 한다. 씬은 열어 읽기만 하고 고치지 않는다.
    // Dry Run은 아무것도 바꾸지 않고 보고만 한다.
    internal static class LockSwitchArtTool {
        private const string PrefabPath = "Assets/LDY/Prefab/Objects/LockSwitch_LDY.prefab";
        private const string ArtPath = "Assets/LDY/Sprites/stage1_music_objects/lockswitch_w1.aseprite";
        private const float ExpectedPpu = 40f;
        private const string PpuProperty = "textureImporterSettings.spritePixelsToUnits";

        public static List<string> Run(bool apply) {
            var lines = new List<string>();
            var frames = LoadFrames();
            if (frames.Count == 0) {
                lines.Add("중단: " + ArtPath + " 에서 Frame_n 스프라이트를 못 읽음(가져오기 확인)");
                return lines;
            }

            var importer = AssetImporter.GetAtPath(ArtPath);
            var ppu = ReadPpu(importer);
            lines.Add("그림: 프레임 " + frames.Count + "개, 현재 PPU " + (ppu > 0f ? ppu.ToString("0.###") : "읽지 못함") + " (기준 " + ExpectedPpu + ")");
            if (ppu > 0f && Mathf.Abs(ppu - ExpectedPpu) > 0.001f) {
                lines.Add("  PPU가 달라 라이브러리 빌드가 거부됨 -> Apply가 이 그림 가져오기 설정의 PPU만 " + ExpectedPpu + "로 바꿈");
                if (apply) lines.Add(SetPpu(importer) ? "  PPU 변경·가져오기 다시 함(이 파일 하나)" : "  PPU를 바꾸지 못함: 인스펙터에서 Pixels Per Unit을 40으로 직접 설정");
                frames = LoadFrames();
            }

            var first = frames.Find(f => f.name == "Frame_0");
            if (first != null)
                lines.Add("Frame_0: " + first.rect.width + "x" + first.rect.height + "px, 피벗 (" + (first.pivot.x / first.rect.width).ToString("0.##") + ", "
                    + (first.pivot.y / first.rect.height).ToString("0.##") + "), 월드 크기 " + first.bounds.size.x.ToString("0.###") + "x" + first.bounds.size.y.ToString("0.###"));

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null || first == null) {
                lines.Add("중단: 프리팹 " + PrefabPath + " 또는 Frame_0 없음(프리팹은 LDY/Objects/Create Lock Switch Prefab 로 먼저 만든다)");
                return lines;
            }

            var current = prefab.GetComponent<SpriteRenderer>();
            lines.Add("프리팹 그림: " + (current != null && current.sprite != null ? current.sprite.name + " (" + AssetDatabase.GetAssetPath(current.sprite) + ")" : "없음")
                + " -> " + first.name + " (" + ArtPath + ")");
            lines.Add("콜라이더: 크기 " + first.bounds.size.x.ToString("0.###") + "x" + first.bounds.size.y.ToString("0.###") + ", 오프셋 (0, " + first.bounds.center.y.ToString("0.###") + ") 로 맞춤(피벗이 아래 가운데)");

            if (apply && current != null && Mathf.Abs(ReadPpu(AssetImporter.GetAtPath(ArtPath)) - ExpectedPpu) < 0.001f) {
                var contents = PrefabUtility.LoadPrefabContents(PrefabPath);
                try {
                    var renderer = contents.GetComponent<SpriteRenderer>();
                    renderer.sprite = first;
                    var box = contents.GetComponent<BoxCollider2D>();
                    if (box != null) {
                        box.size = first.bounds.size;
                        box.offset = first.bounds.center;
                    }

                    PrefabUtility.SaveAsPrefabAsset(contents, PrefabPath);
                    lines.Add("프리팹 저장함");
                }
                finally {
                    PrefabUtility.UnloadPrefabContents(contents);
                }

                ObjectAnimLibraryBuilder.Build();
                lines.Add("ObjectAnim 라이브러리를 다시 구움(콘솔의 [ObjectAnim] w1.lockswitch 거부 메시지가 없어야 함)");
            }
            else if (apply) {
                lines.Add("프리팹을 바꾸지 않음: PPU가 아직 기준과 다름");
            }

            ReportSceneOverrides(lines);
            return lines;
        }

        private static List<Sprite> LoadFrames() {
            var result = new List<Sprite>();
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(ArtPath))
                if (asset is Sprite sprite)
                    result.Add(sprite);
            result.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            return result;
        }

        private static float ReadPpu(AssetImporter importer) {
            if (importer == null) return -1f;
            var property = new SerializedObject(importer).FindProperty(PpuProperty);
            return property != null ? property.floatValue : -1f;
        }

        private static bool SetPpu(AssetImporter importer) {
            if (importer == null) return false;
            var so = new SerializedObject(importer);
            var property = so.FindProperty(PpuProperty);
            if (property == null) return false;
            property.floatValue = ExpectedPpu;
            so.ApplyModifiedPropertiesWithoutUndo();
            importer.SaveAndReimport();
            return true;
        }

        // 1-5 씬 인스턴스의 오버라이드(읽기만). 위치도 함께 적는다: 피벗이 가운데에서 아래 가운데로 바뀌어 그림이 0.5칸 가량 위로 올라간다.
        private static void ReportSceneOverrides(List<string> lines) {
            var scene = StageFixScenes.Open(StageFixScenes.Stage15, out var openedHere);
            var found = 0;
            foreach (var root in scene.GetRootGameObjects())
                foreach (var t in root.GetComponentsInChildren<Transform>(true)) {
                    if (!PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject)) continue;
                    var source = PrefabUtility.GetCorrespondingObjectFromSource(t.gameObject);
                    if (source == null || AssetDatabase.GetAssetPath(source) != PrefabPath) continue;

                    found++;
                    var overrides = new StringBuilder();
                    foreach (var o in PrefabUtility.GetObjectOverrides(t.gameObject, false)) {
                        var so = new SerializedObject(o.instanceObject);
                        var it = so.GetIterator();
                        while (it.Next(true))
                            if (it.prefabOverride && !it.isDefaultOverride && it.propertyPath != "m_Name")
                                overrides.Append(o.instanceObject.GetType().Name).Append('.').Append(it.propertyPath).Append(' ');
                    }

                    var sr = t.GetComponent<SpriteRenderer>();
                    lines.Add("1-5 인스턴스 " + StageFixScenes.HierarchyPath(t) + " 위치" + StageFixScenes.Pos(t.position)
                        + " 오버라이드: " + (overrides.Length > 0 ? overrides.ToString().Trim() : "없음")
                        + (sr != null && sr.color != Color.white ? " / SpriteRenderer.color=" + sr.color : ""));
                }

            if (found == 0) lines.Add("1-5에서 LockSwitch_LDY 인스턴스를 못 찾음");
            lines.Add("씬은 바꾸지 않았다. 그림 바닥 기준이 바뀌었으니 Play로 위치를 확인하고, 어긋나면 인스턴스 Y를 직접 맞춘다.");
            StageFixScenes.CloseIfOpenedHere(scene, openedHere);
        }
    }
}
