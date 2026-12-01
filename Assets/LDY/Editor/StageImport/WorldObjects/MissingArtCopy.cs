using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using LDY.StageImport.Core;
using UnityEditor;
using UnityEngine;

namespace LDY.StageImportEditor {
    // 받아 둔 그림(missing_objects/{스테이지 폴더}/{파일})을 표의 경로로 넣는다.
    //   대상이 없으면: AssetDatabase.CopyAsset (새 GUID)
    //   대상이 있고 내용이 다르면: 그림 파일 내용만 덮어쓰고 ImportAsset (meta·GUID·임포트 설정·테두리 유지) — 확인 창에 따로 표시
    //   같으면: 건너뜀
    // 받아 둔 원본은 지우지 않는다.
    internal static class MissingArtCopy {
        public const string SourceFolder = "Assets/LDY/Sprites/missing_objects";

        private enum Mode { Copy, Overwrite }

        [MenuItem("LDY/Objects/Copy Missing World Object Art", priority = 49)]
        private static void Run() {
            var items = Plan(out var same);
            var report = new StringBuilder($"[WorldObject] Copy Missing World Object Art ({SourceFolder})\n");
            foreach (var s in same) report.AppendLine($"  같음 → 건너뜀: {s}");
            if (items.Count == 0) {
                report.AppendLine("복사·갱신할 것 없음");
                Debug.Log(report.ToString());
                return;
            }

            var copies = items.Where(i => i.mode == Mode.Copy).ToList();
            var overwrites = items.Where(i => i.mode == Mode.Overwrite).ToList();
            if (!EditorUtility.DisplayDialog("월드 오브젝트 그림 복사",
                    (copies.Count > 0 ? "새로 복사:\n" + string.Join("\n", copies.Select(p => "  " + p.to)) + "\n\n" : "") +
                    (overwrites.Count > 0 ? "이미 있는 그림을 받아 둔 새 그림으로 덮어씀(GUID·임포트 설정 유지):\n" + string.Join("\n", overwrites.Select(p => "  " + p.to)) : ""),
                    "적용", "취소")) return;

            bool ok = true;
            var root = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            foreach (var (from, to, mode) in items) {
                if (mode == Mode.Copy) {
                    bool copied = AssetDatabase.CopyAsset(from, to);
                    ok &= copied;
                    report.AppendLine(copied ? $"  복사 {from} → {to} (GUID {AssetDatabase.AssetPathToGUID(to)})" : $"  ✗ 복사 실패: {from} → {to}");
                    continue;
                }

                string guid = AssetDatabase.AssetPathToGUID(to);
                File.Copy(Path.Combine(root, from), Path.Combine(root, to), overwrite: true);
                AssetDatabase.ImportAsset(to, ImportAssetOptions.ForceUpdate);
                string after = AssetDatabase.AssetPathToGUID(to);
                ok &= guid == after;
                report.AppendLine($"  덮어씀 {from} → {to} (GUID {guid}{(guid == after ? " 유지" : $" ✗ → {after}")})");
            }

            AssetDatabase.Refresh();
            report.AppendLine(ok ? "결과: 성공 → 다음은 'Create World Object Variants'(PPU·피벗·테두리 다시 확인)" : "결과: 일부 실패");
            if (ok) Debug.Log(report.ToString()); else Debug.LogError(report.ToString());
        }

        // 표의 그림 경로 ← 받아 둔 폴더의 같은 스테이지 폴더·파일 이름.
        private static List<(string from, string to, Mode mode)> Plan(out List<string> same) {
            var list = new List<(string, string, Mode)>();
            same = new List<string>();
            var root = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            foreach (var to in WorldObjectMap.All.SelectMany(c => c.ArtPaths).Distinct()) {
                var stage = Path.GetFileName(Path.GetDirectoryName(to));
                var from = $"{SourceFolder}/{stage}/{Path.GetFileName(to)}";
                if (AssetImporter.GetAtPath(from) == null) continue;
                if (!WorldObjectAssets.ArtExists(to)) list.Add((from, to, Mode.Copy));
                else if (!File.ReadAllBytes(Path.Combine(root, from)).SequenceEqual(File.ReadAllBytes(Path.Combine(root, to)))) list.Add((from, to, Mode.Overwrite));
                else same.Add(to);
            }

            return list;
        }
    }
}
