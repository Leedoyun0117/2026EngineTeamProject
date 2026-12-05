using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace LDY.StageFixTools {
    // 가시 4방향 스프라이트(tileset_stage1.png의 spike_up/down/left/right)에 사용자 지정 물리 모양(사각형)을 넣어 콜라이더를 줄인다.
    // 가시 타일(Stage1_spike_*.asset)은 콜라이더 종류가 Sprite라, 타일맵 콜라이더가 이 물리 모양을 그대로 쓴다 → 이 타일을 쓰는 모든 스테이지에 적용.
    // 크기는 "보이는 그림(알파 범위)"의 Ratio배. 뾰족한 끝 쪽 가장자리에 맞추고, 가로(끝과 직각 방향)는 가운데 맞춤.
    // 에디터 API(ISpritePhysicsOutlineDataProvider)로 가져오기 설정 값만 바꾼다(.meta의 guid·spriteID·internalID는 그대로). 씬은 열거나 저장하지 않는다.
    // 타일맵 콜라이더 모양은 씬에 저장되지 않고 로드 때 스프라이트 물리 모양으로 다시 만들어지므로 씬 재저장은 필요 없다.
    internal static class SpikeColliderTool {
        // 보이는 그림 대비 콜라이더 크기 비율. 여기 한 곳에서 조절.
        public const float Ratio = 0.6f;
        private const float AlphaThreshold = 0.04f;
        private const string TexturePath = "Assets/LDY/Sprites/stage1_music_objects/stage1_music_objects/tileset_stage1.png";
        private const string TileFolder = "Assets/LDY/Tiles/Stage1/";
        private const string ArtTestScene = "Assets/LDY/Scenes/Stage1_ArtTest.unity";
        private const string BackupPath = "UserSettings/LDYStageFix/spike_physics_backup.json";

        private enum Tip { Up, Down, Left, Right }

        private static readonly (string sprite, string tile, Tip tip)[] Targets = {
            ("spike_up", "Stage1_spike_up", Tip.Up),
            ("spike_down", "Stage1_spike_down", Tip.Down),
            ("spike_left", "Stage1_spike_left", Tip.Left),
            ("spike_right", "Stage1_spike_right", Tip.Right)
        };

        [Serializable]
        private sealed class SpikeOutline {
            public Vector2[] points = Array.Empty<Vector2>();
        }

        [Serializable]
        private sealed class SpikeEntry {
            public string name;
            public string spriteId;
            public float tessellation;
            public List<SpikeOutline> outlines = new List<SpikeOutline>();
        }

        [Serializable]
        private sealed class SpikeBackup {
            public string texture;
            public string savedAt;
            public List<SpikeEntry> entries = new List<SpikeEntry>();
        }

        public static List<string> Run(bool apply) {
            var lines = new List<string>();
            if (!TryOpen(out var importer, out var provider, out var physics, out var rects, lines))
                return lines;

            var pixels = LoadPixels(lines);
            if (pixels == null)
                return lines;

            lines.Add("기준: 보이는 그림의 " + (Ratio * 100f).ToString("0") + "%, 끝 쪽 정렬, 가로 가운데 (" + TexturePath + ")");
            var backup = new SpikeBackup { texture = TexturePath, savedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") };
            var changes = new List<(SpriteRect rect, List<Vector2[]> shape)>();
            foreach (var target in Targets) {
                var rect = rects.FirstOrDefault(r => r.name == target.sprite);
                if (rect == null) {
                    lines.Add("중단: 스프라이트 " + target.sprite + " 없음");
                    UnityEngine.Object.DestroyImmediate(pixels);
                    return lines;
                }

                var current = physics.GetOutlines(rect.spriteID) ?? new List<Vector2[]>();
                backup.entries.Add(new SpikeEntry {
                    name = rect.name,
                    spriteId = rect.spriteID.ToString(),
                    tessellation = physics.GetTessellationDetail(rect.spriteID),
                    outlines = current.Select(o => new SpikeOutline { points = o.ToArray() }).ToList()
                });

                if (!TryVisible(pixels, rect.rect, out var visible)) {
                    lines.Add("중단: " + rect.name + " 보이는 픽셀 없음");
                    UnityEngine.Object.DestroyImmediate(pixels);
                    return lines;
                }

                var box = Shrink(visible, target.tip);
                var shape = new List<Vector2[]> { ToOutline(box, rect.rect) };
                var same = current.Count == 1 && current[0].Length == 4 && current[0].SequenceEqual(shape[0]);
                lines.Add("[" + rect.name + "] 끝=" + target.tip + " 그림 " + rect.rect.width + "x" + rect.rect.height + "px, 보이는 범위 " + Px(visible)
                    + " | 현재 " + Describe(current, visible) + " → 변경 " + Px(box) + (same ? " (이미 적용됨)" : ""));
                if (!same)
                    changes.Add((rect, shape));
            }

            UnityEngine.Object.DestroyImmediate(pixels);
            lines.Add("이 가시 타일을 쓰는 씬:");
            foreach (var scene in ScenesUsingSpikes())
                lines.Add("  " + scene);
            lines.Add("타일맵 콜라이더 모양은 씬에 저장되지 않음 → 씬 재저장 불필요(열려 있는 씬은 다시 열거나 Play 하면 반영).");

            if (!apply) {
                lines.Insert(0, "Dry Run: 바꿀 스프라이트 " + changes.Count + "개(아무것도 바꾸지 않음)");
                return lines;
            }

            if (changes.Count == 0) {
                lines.Insert(0, "Apply: 바꿀 것 없음(이미 적용됨)");
                return lines;
            }

            if (File.Exists(BackupPath)) {
                lines.Add("백업 유지: " + BackupPath + " 가 이미 있어 덮어쓰지 않음(처음 모양 보존)");
            } else {
                Directory.CreateDirectory(Path.GetDirectoryName(BackupPath));
                File.WriteAllText(BackupPath, JsonUtility.ToJson(backup, true));
                lines.Add("백업 저장: " + BackupPath);
            }

            foreach (var (rect, shape) in changes)
                physics.SetOutlines(rect.spriteID, shape);
            provider.Apply();
            importer.SaveAndReimport();
            lines.Insert(0, "Apply: 스프라이트 " + changes.Count + "개 물리 모양 변경, 다시 가져옴(" + TexturePath + ")");
            return lines;
        }

        public static List<string> Revert() {
            var lines = new List<string>();
            if (!File.Exists(BackupPath)) {
                lines.Add("중단: 백업 없음(" + BackupPath + ")");
                return lines;
            }

            var backup = JsonUtility.FromJson<SpikeBackup>(File.ReadAllText(BackupPath));
            if (backup == null || backup.entries == null || backup.entries.Count == 0) {
                lines.Add("중단: 백업을 읽지 못함");
                return lines;
            }

            if (!TryOpen(out var importer, out var provider, out var physics, out var rects, lines))
                return lines;

            var restored = 0;
            foreach (var entry in backup.entries) {
                var rect = rects.FirstOrDefault(r => r.spriteID.ToString() == entry.spriteId);
                if (rect == null) {
                    lines.Add("건너뜀: " + entry.name + " (spriteID " + entry.spriteId + " 없음)");
                    continue;
                }

                physics.SetOutlines(rect.spriteID, entry.outlines.Select(o => o.points).ToList());
                physics.SetTessellationDetail(rect.spriteID, entry.tessellation);
                lines.Add("[" + rect.name + "] 되돌림: " + (entry.outlines.Count == 0 ? "자동(알파 외곽선)" : "사용자 모양 " + entry.outlines.Count + "개"));
                restored++;
            }

            if (restored > 0) {
                provider.Apply();
                importer.SaveAndReimport();
            }

            lines.Insert(0, "Revert: " + restored + "개 되돌림(백업 " + backup.savedAt + "). 백업 파일은 남겨 둠.");
            return lines;
        }

        private static bool TryOpen(out TextureImporter importer, out ISpriteEditorDataProvider provider,
            out ISpritePhysicsOutlineDataProvider physics, out SpriteRect[] rects, List<string> lines) {
            provider = null;
            physics = null;
            rects = null;
            importer = AssetImporter.GetAtPath(TexturePath) as TextureImporter;
            if (importer == null) {
                lines.Add("중단: TextureImporter 없음(" + TexturePath + ")");
                return false;
            }

            var factory = new SpriteDataProviderFactories();
            factory.Init();
            provider = factory.GetSpriteEditorDataProviderFromObject(importer);
            if (provider == null) {
                lines.Add("중단: 스프라이트 데이터 제공자를 못 얻음");
                return false;
            }

            provider.InitSpriteEditorDataProvider();
            physics = provider.GetDataProvider<ISpritePhysicsOutlineDataProvider>();
            rects = provider.GetSpriteRects();
            if (physics == null || rects == null) {
                lines.Add("중단: 물리 모양 제공자 없음");
                return false;
            }

            return true;
        }

        // 원본 PNG를 직접 읽는다(가져오기 설정의 최대 크기·읽기 불가와 무관). Texture2D 좌표는 왼쪽 아래 원점 = SpriteRect와 같음.
        private static Texture2D LoadPixels(List<string> lines) {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
            if (!texture.LoadImage(File.ReadAllBytes(TexturePath))) {
                UnityEngine.Object.DestroyImmediate(texture);
                lines.Add("중단: PNG를 읽지 못함");
                return null;
            }

            return texture;
        }

        // 스프라이트 사각형 안에서 알파가 있는 범위(사각형 왼쪽 아래 기준, 픽셀 경계).
        private static bool TryVisible(Texture2D pixels, Rect rect, out RectInt visible) {
            int x0 = int.MaxValue, y0 = int.MaxValue, x1 = int.MinValue, y1 = int.MinValue;
            for (var y = 0; y < (int)rect.height; y++)
            for (var x = 0; x < (int)rect.width; x++) {
                if (pixels.GetPixel((int)rect.x + x, (int)rect.y + y).a <= AlphaThreshold)
                    continue;
                x0 = Math.Min(x0, x);
                y0 = Math.Min(y0, y);
                x1 = Math.Max(x1, x + 1);
                y1 = Math.Max(y1, y + 1);
            }

            visible = x1 > x0 ? new RectInt(x0, y0, x1 - x0, y1 - y0) : default;
            return x1 > x0;
        }

        // 보이는 범위의 Ratio배 사각형. 끝 방향 가장자리는 보이는 끝에 맞추고, 직각 방향은 가운데.
        private static RectInt Shrink(RectInt visible, Tip tip) {
            var w = Mathf.Max(1, Mathf.RoundToInt(visible.width * Ratio));
            var h = Mathf.Max(1, Mathf.RoundToInt(visible.height * Ratio));
            var cx = Mathf.RoundToInt(visible.x + (visible.width - w) * 0.5f);
            var cy = Mathf.RoundToInt(visible.y + (visible.height - h) * 0.5f);
            switch (tip) {
                case Tip.Up: return new RectInt(cx, visible.yMax - h, w, h);
                case Tip.Down: return new RectInt(cx, visible.y, w, h);
                case Tip.Left: return new RectInt(visible.x, cy, w, h);
                default: return new RectInt(visible.xMax - w, cy, w, h);
            }
        }

        // 물리 모양 좌표는 스프라이트 사각형 가운데 기준 픽셀(스프라이트 에디터와 같은 규칙).
        private static Vector2[] ToOutline(RectInt box, Rect rect) {
            var ox = rect.width * 0.5f;
            var oy = rect.height * 0.5f;
            return new[] {
                new Vector2(box.xMin - ox, box.yMin - oy),
                new Vector2(box.xMax - ox, box.yMin - oy),
                new Vector2(box.xMax - ox, box.yMax - oy),
                new Vector2(box.xMin - ox, box.yMax - oy)
            };
        }

        private static string Describe(List<Vector2[]> current, RectInt visible) {
            if (current.Count == 0)
                return "자동(알파 외곽선, 약 " + visible.width + "x" + visible.height + "px)";

            var all = current.SelectMany(o => o).ToArray();
            if (all.Length == 0)
                return "빈 사용자 모양";
            var w = all.Max(p => p.x) - all.Min(p => p.x);
            var h = all.Max(p => p.y) - all.Min(p => p.y);
            return "사용자 모양 " + current.Count + "개(외곽 " + w.ToString("0.#") + "x" + h.ToString("0.#") + "px)";
        }

        private static string Px(RectInt r) => r.width + "x" + r.height + "px @(" + r.x + "," + r.y + ")";

        private static IEnumerable<string> ScenesUsingSpikes() {
            var guids = Targets.Select(t => StageFixScenes.GuidOf(TileFolder + t.tile + ".asset")).Where(g => !string.IsNullOrEmpty(g)).ToArray();
            var scenes = new SortedSet<string>();
            foreach (var guid in guids)
                foreach (var path in StageFixScenes.ScenesContaining(guid))
                    scenes.Add(path);
            if (File.Exists(ArtTestScene)) {
                var text = File.ReadAllText(ArtTestScene);
                if (guids.Any(text.Contains))
                    scenes.Add(ArtTestScene);
            }

            return scenes;
        }
    }
}
