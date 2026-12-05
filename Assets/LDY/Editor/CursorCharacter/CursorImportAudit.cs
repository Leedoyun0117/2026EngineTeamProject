using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace LDY.Script {
    // 읽기 전용 검사. 에셋을 쓰거나 다시 임포트하지 않는다.
    // 지금 디스크에 있는 player_anim_cursor.aseprite(.meta) 기준으로 프레임 수와 PlayerAnimSet 참조 상태를 보고한다.
    public static class CursorImportAudit {
        private const int ExpectedFrames = 58;

        [MenuItem("LDY/Cursor Character/Audit Import (read-only)")]
        private static void Run() {
            var report = new List<string>();
            var ok = Audit(report);
            var message = "[CursorAudit] " + (ok ? "이상 없음" : "문제 있음") + "\n- " + string.Join("\n- ", report);
            if (ok)
                Debug.Log(message);
            else
                Debug.LogError(message);
        }

        private static bool Audit(List<string> report) {
            if (!CursorAssetLocator.TryFind(CursorAssetLocator.CursorFile, out var path, report))
                return false;

            var ok = true;
            var guid = AssetDatabase.AssetPathToGUID(path);
            report.Add($"aseprite GUID(현재 .meta): {guid}");

            var sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToArray();
            report.Add($"임포트된 스프라이트 {sprites.Length}개 (기대 {ExpectedFrames})");
            if (sprites.Length != ExpectedFrames) ok = false;

            var set = AssetDatabase.LoadAssetAtPath<PlayerAnimSet>(PlayerAnimSetBuilder.CursorSetPath);
            if (set == null) {
                report.Add($"{PlayerAnimSetBuilder.CursorSetPath} 없음. 2. Build Anim Set 이 필요함");
                return false;
            }

            var spriteSet = new HashSet<Sprite>(sprites);
            foreach (var entry in set.Clips) {
                var frames = entry.clip?.frames ?? new Sprite[0];
                var missing = frames.Count(f => f == null);
                var foreign = frames.Count(f => f != null && !spriteSet.Contains(f));
                var bad = missing + foreign > 0;
                if (bad) ok = false;
                report.Add($"{(bad ? "깨짐" : "정상")} {CursorTagSpecs.Label(entry.id)}: 프레임 {frames.Length}, 끊어진 참조 {missing}, 다른 파일 {foreign}");
            }

            foreach (var spec in CursorTagSpecs.All)
                if (!set.Has(spec.Id))
                    report.Add($"{(spec.Optional ? "참고" : "누락")} {spec.Name} 클립이 세트에 없음{(spec.Optional ? " (대체 클립 사용)" : "")}");
                else if (spec.Id == PlayerAnimId.Pull)
                    report.Add($"pull 클립 프레임 {set.Resolve(PlayerAnimId.Pull)?.frames.Length}개 (기대 6)");

            return ok;
        }
    }
}
