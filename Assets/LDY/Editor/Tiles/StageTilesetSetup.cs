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
        // SerializedObject 경로는 m_ 접두사가 붙는다 (.meta YAML 에는 접두사 없이 보인다).
        static readonly string[] SettingRoots = { "m_TextureImporterSettings", "m_AsepriteImporterSettings", "m_PlatformSettings" };
        const string FileImportModePath = "m_AsepriteImporterSettings.m_FileImportMode";
        const string MosaicPaddingPath = "m_AsepriteImporterSettings.m_MosaicPadding";
        const int SpriteSheetMode = 0;   // FileImportModes.SpriteSheet

        [MenuItem("LDY/Tiles/Setup Stage Tilesets (2,3)")]
        public static void Run() => RunWorlds(2, 3);

        // 2스테이지 시트(.meta)를 건드리지 않고 3스테이지만 처리한다.
        [MenuItem("LDY/Tiles/Setup Stage Tileset (3 only)")]
        public static void RunStage3() => RunWorlds(3);

        static void RunWorlds(params int[] worlds) {
            var report = new StringBuilder("[StageTilesetSetup]\n");
            bool ok = true;
            foreach (int world in worlds) {
                bool one = SetupWorld(world, report);
                report.AppendLine(one ? $"→ Stage{world} 성공" : $"→ Stage{world} 실패 (위 메시지에서 중단)");
                ok &= one;
            }
            AssetDatabase.SaveAssets();
            if (ok) Debug.Log(report.ToString()); else Debug.LogError(report + "→ 일부 실패");
        }

        static bool SetupWorld(int world, StringBuilder report) {
            string name = "tileset_stage" + world;
            string dest = SheetFolder + "/" + name + ".aseprite";
            report.AppendLine($"\n== Stage{world} ({dest})");

            if (!PlaceFile(name, dest, report)) return false;

            var reference = AssetImporter.GetAtPath(ReferencePath);
            if (reference == null) { report.AppendLine("중단: 기준 임포터를 찾을 수 없음: " + ReferencePath); return false; }
            var importer = AssetImporter.GetAtPath(dest);
            if (importer == null) {
                // 파일은 있는데 아직 임포트되지 않은 경우 (복사 생략 경로 등)
                AssetDatabase.ImportAsset(dest, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
                importer = AssetImporter.GetAtPath(dest);
            }
            if (importer == null) { report.AppendLine("중단: 임포터를 찾을 수 없음(임포트 실패?): " + dest); return false; }
            if (importer.GetType() != reference.GetType()) {
                report.AppendLine($"중단: 임포터 종류가 기준과 다름: {importer.GetType().Name} (기준 {reference.GetType().Name})");
                return false;
            }

            if (!AlignSettings(reference, importer, report)) return false;
            importer = AssetImporter.GetAtPath(dest);   // 재임포트 후 다시 얻는다
            int mode = new SerializedObject(importer).FindProperty(FileImportModePath)?.intValue ?? -1;
            if (mode != SpriteSheetMode) {
                report.AppendLine($"중단: Import Mode가 Sprite Sheet(0)가 아님: {mode} → 슬라이스를 저장해도 재임포트 때 사라짐");
                return false;
            }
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

        static bool AlignSettings(AssetImporter reference, AssetImporter target, StringBuilder report) {
            var src = new SerializedObject(reference);
            var dst = new SerializedObject(target);
            int changed = 0;
            foreach (string rootName in SettingRoots) {
                var s = src.FindProperty(rootName);
                if (s == null) { report.AppendLine("중단: 기준에 속성 없음: " + rootName); return false; }
                if (dst.FindProperty(rootName) == null) { report.AppendLine("중단: 대상에 속성 없음: " + rootName); return false; }
                changed += CopyTree(s, dst);
            }
            if (changed == 0) { report.AppendLine("임포트 설정: 이미 기준과 같음"); return true; }
            dst.ApplyModifiedPropertiesWithoutUndo();
            target.SaveAndReimport();
            report.AppendLine($"임포트 설정 {changed}개 값을 기준과 맞춤");
            return true;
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

            // Sprite Sheet 모드: 캔버스가 (패딩, 패딩) 위치에 놓이고 텍스처는 정사각 POT(예: 256x256)로 커질 수 있다.
            // 그래서 패딩은 텍스처 크기가 아니라 Mosaic Padding 설정값으로 정한다 (기준 stage1: 4).
            provider.GetDataProvider<ITextureDataProvider>().GetTextureActualWidthAndHeight(out int texW, out int texH);
            var padProp = new SerializedObject(importer).FindProperty(MosaicPaddingPath);
            if (padProp == null) { report.AppendLine("중단: Mosaic Padding 속성을 찾을 수 없음: " + MosaicPaddingPath); return false; }
            int pad = (int)padProp.longValue;
            var canvas = new SerializedObject(importer).FindProperty("m_CanvasSize");
            if (canvas != null && canvas.vector2IntValue != new Vector2Int(CanvasW, CanvasH)) {
                report.AppendLine($"중단: 그림 캔버스가 {CanvasW}x{CanvasH}가 아님: {canvas.vector2IntValue.x}x{canvas.vector2IntValue.y}");
                return false;
            }
            if (texW < pad + CanvasW || texH < pad + CanvasH) {
                report.AppendLine($"중단: 텍스처가 캔버스보다 작음: {texW}x{texH} (필요 ≥ {pad + CanvasW}x{pad + CanvasH}, 패딩 {pad})");
                return false;
            }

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
