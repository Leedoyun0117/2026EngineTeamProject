using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace LDY.TilesEditor {
    /// <summary>
    /// 2·3스테이지 타일셋 .aseprite 배치 + 임포트 설정 정렬 + 24칸 슬라이스.
    /// 기준: Assets/LDY/Sprites/tileset_stage1.aseprite (PPU 40, Point, Mip OFF, Clamp, Mesh Tight, Extrude 1, 패딩 4/0).
    /// 슬라이스 tileset_stage{N}_0~23: 4열×6행, 칸 40px, N=row*4+col(왼쪽 위 0), 패딩 p면 rect=(p+40*col, p+40*(5-row)).
    /// 수동 실행 전용. 되돌리기: _incoming/tiles/backup 의 원본을 덮어쓰기.
    /// </summary>
    public static class StageTilesetSetup {
        const string ReferencePath = "Assets/LDY/Sprites/tileset_stage1.aseprite";
        const string SheetFolder = "Assets/LDY/Sprites";
        // 새 그림이 있는 곳(차례로 찾는다). 프로젝트 루트 기준.
        static readonly string[] SourceDirs = { "_incoming/tiles/stage_tiles_C", "Assets/LDY/Tiles/stage_tiles_C/stage_tiles_C" };
        const int Cols = 4, Rows = 6, Cell = 40, CanvasW = 160, CanvasH = 240;
        static readonly string[] SettingRoots = { "textureImporterSettings", "asepriteImporterSettings", "platformSettings" };

        [MenuItem("LDY/Tiles/Setup Stage Tilesets (2,3)")]
        public static void Run() {
            var report = new StringBuilder("[StageTilesetSetup]\n");
            bool ok = true;
            foreach (int world in new[] { 2, 3 }) ok &= SetupWorld(world, report);
            AssetDatabase.SaveAssets();
            if (ok) Debug.Log(report.ToString()); else Debug.LogError(report + "→ 일부 실패");
        }

        static bool SetupWorld(int world, StringBuilder report) {
            string name = "tileset_stage" + world;
            string dest = SheetFolder + "/" + name + ".aseprite";
            report.AppendLine($"\n== Stage{world} ({dest})");

            if (!PlaceFile(name, dest, report)) return false;

            var importer = AssetImporter.GetAtPath(dest);
            var reference = AssetImporter.GetAtPath(ReferencePath);
            if (importer == null || reference == null) { report.AppendLine("임포터를 찾을 수 없음"); return false; }

            AlignSettings(reference, importer, report);
            return Slice(importer, name, report);
        }

        // ---- 파일 배치 ----

        static bool PlaceFile(string name, string dest, StringBuilder report) {
            string root = StageGroundRules.ProjectRoot;
            string src = SourceDirs.Select(d => Path.Combine(root, d, name + ".aseprite")).FirstOrDefault(File.Exists);
            string full = Path.Combine(root, dest);
            if (src == null) {
                if (File.Exists(full)) { report.AppendLine("새 그림 원본 없음 → 기존 파일 그대로 사용"); return true; }
                report.AppendLine("새 그림 원본을 찾을 수 없음: " + name + ".aseprite (" + string.Join(", ", SourceDirs) + ")");
                return false;
            }

            if (File.Exists(full)) {
                if (File.ReadAllBytes(src).SequenceEqual(File.ReadAllBytes(full))) { report.AppendLine("그림 동일 → 복사 생략"); return true; }
                string backupDir = Path.Combine(root, StageGroundRules.BackupDir);
                Directory.CreateDirectory(backupDir);
                string backup = Path.Combine(backupDir, name + ".aseprite");
                for (int n = 2; File.Exists(backup); n++) backup = Path.Combine(backupDir, name + "_" + n + ".aseprite");
                File.Copy(full, backup);
                report.AppendLine("기존 파일 백업: " + backup);
            }

            File.Copy(src, full, true);   // 기존 파일이면 .meta(guid)는 그대로 유지된다
            AssetDatabase.ImportAsset(dest, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            report.AppendLine("그림 배치: " + src + " → " + dest);
            return true;
        }

        // ---- 임포트 설정 정렬 (기준 .aseprite → 대상) ----

        static void AlignSettings(AssetImporter reference, AssetImporter target, StringBuilder report) {
            var src = new SerializedObject(reference);
            var dst = new SerializedObject(target);
            int changed = 0;
            foreach (string rootName in SettingRoots) {
                var s = src.FindProperty(rootName);
                if (s == null) { report.AppendLine("기준에 속성 없음: " + rootName); continue; }
                changed += CopyTree(s, dst);
            }
            if (changed == 0) { report.AppendLine("임포트 설정: 이미 기준과 같음"); return; }
            dst.ApplyModifiedPropertiesWithoutUndo();
            target.SaveAndReimport();
            report.AppendLine($"임포트 설정 {changed}개 값을 기준과 맞춤");
        }

        static int CopyTree(SerializedProperty source, SerializedObject dst) {
            int changed = 0;
            var it = source.Copy();
            var end = source.GetEndProperty();
            bool enter = true;
            while (it.Next(enter) && !SerializedProperty.EqualContents(it, end)) {
                enter = true;
                var d = dst.FindProperty(it.propertyPath);
                if (d == null) continue;
                if (it.propertyType == SerializedPropertyType.Generic) continue;
                if (!Same(it, d)) { Assign(it, d); changed++; }
            }
            return changed;
        }

        static bool Same(SerializedProperty a, SerializedProperty b) {
            if (a.propertyType != b.propertyType) return false;
            switch (a.propertyType) {
                case SerializedPropertyType.Integer:
                case SerializedPropertyType.LayerMask:
                case SerializedPropertyType.ArraySize: return a.intValue == b.intValue;
                case SerializedPropertyType.Enum: return a.enumValueIndex == b.enumValueIndex;
                case SerializedPropertyType.Boolean: return a.boolValue == b.boolValue;
                case SerializedPropertyType.Float: return Mathf.Approximately(a.floatValue, b.floatValue);
                case SerializedPropertyType.String: return a.stringValue == b.stringValue;
                case SerializedPropertyType.Vector2: return a.vector2Value == b.vector2Value;
                case SerializedPropertyType.Vector4: return a.vector4Value == b.vector4Value;
                case SerializedPropertyType.Color: return a.colorValue == b.colorValue;
                default: return true;
            }
        }

        static void Assign(SerializedProperty a, SerializedProperty b) {
            switch (a.propertyType) {
                case SerializedPropertyType.Integer:
                case SerializedPropertyType.LayerMask:
                case SerializedPropertyType.ArraySize: b.intValue = a.intValue; break;
                case SerializedPropertyType.Enum: b.enumValueIndex = a.enumValueIndex; break;
                case SerializedPropertyType.Boolean: b.boolValue = a.boolValue; break;
                case SerializedPropertyType.Float: b.floatValue = a.floatValue; break;
                case SerializedPropertyType.String: b.stringValue = a.stringValue; break;
                case SerializedPropertyType.Vector2: b.vector2Value = a.vector2Value; break;
                case SerializedPropertyType.Vector4: b.vector4Value = a.vector4Value; break;
                case SerializedPropertyType.Color: b.colorValue = a.colorValue; break;
            }
        }

        // ---- 슬라이스 ----

        static bool Slice(AssetImporter importer, string name, StringBuilder report) {
            var factory = new SpriteDataProviderFactories();
            factory.Init();
            var provider = factory.GetSpriteEditorDataProviderFromObject(importer);
            if (provider == null) { report.AppendLine("ISpriteEditorDataProvider를 얻지 못함"); return false; }
            provider.InitSpriteEditorDataProvider();

            provider.GetDataProvider<ITextureDataProvider>().GetTextureActualWidthAndHeight(out int texW, out int texH);
            int pad = (texW - CanvasW) / 2;
            if (pad < 0 || texH - CanvasH != pad * 2) { report.AppendLine($"텍스처 크기 이상: {texW}x{texH} (캔버스 {CanvasW}x{CanvasH})"); return false; }

            var existing = provider.GetSpriteRects().Where(r => r.name.StartsWith(name + "_")).ToDictionary(r => r.name, r => r);
            var wanted = new SpriteRect[Cols * Rows];
            bool same = existing.Count == wanted.Length;
            for (int i = 0; i < wanted.Length; i++) {
                int col = i % Cols, row = i / Cols;
                string n = name + "_" + i;
                var rect = new Rect(pad + Cell * col, pad + Cell * (Rows - 1 - row), Cell, Cell);
                existing.TryGetValue(n, out var old);
                wanted[i] = new SpriteRect {
                    name = n, rect = rect, alignment = SpriteAlignment.Center, pivot = new Vector2(0.5f, 0.5f),
                    spriteID = old != null ? old.spriteID : GUID.Generate()
                };
                if (old == null || old.rect != rect) same = false;
            }
            if (same) { report.AppendLine("슬라이스 24칸 이미 맞음 → 건너뜀"); return true; }

            // 기존 비타일 스프라이트(전체 시트 등)는 유지하고 타일 칸만 교체한다.
            var others = provider.GetSpriteRects().Where(r => !r.name.StartsWith(name + "_")).ToArray();
            provider.SetSpriteRects(others.Concat(wanted).ToArray());
            var nameProvider = provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
            nameProvider?.SetNameFileIdPairs(others.Concat(wanted).Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
            provider.Apply();
            importer.SaveAndReimport();

            int made = AssetDatabase.LoadAllAssetRepresentationsAtPath(importer.assetPath).OfType<Sprite>().Count(s => s.name.StartsWith(name + "_"));
            report.AppendLine($"슬라이스 생성: {made}칸 (패딩 {pad}, 텍스처 {texW}x{texH})");
            if (made != wanted.Length) { report.AppendLine("※ 24칸을 만들지 못함"); return false; }
            return true;
        }
    }
}
