using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using LDY.Audio;
using LDY.Audio.Core;
using UnityEditor;
using UnityEngine;

namespace LDY.AudioEditor {
    // 메뉴 LDY/Audio/Swap SFX2 (Dry Run / Apply / Revert)
    // SoundBank 에셋의 클립 참조만 새 클립으로 바꾼다. 기존 오디오 파일·.meta는 건드리지 않는다.
    // 매칭: 키가 지금 가리키는 클립의 파일 이름(확장자 제외)과 같은 이름의 새 파일. 같은 이름이 둘 이상이면 애매 → 건드리지 않음.
    // 볼륨·피치·간격·동시 수는 그대로 둔다(대포 볼륨 40%·0.5초 간격은 SfxTuning 코드에 있어 영향 없음).
    public static class Sfx2Swap {
        private const string SourceFolder = "Assets/Main/07.Sounds/SFX 2 음원 - 수정본";
        private const string AudioFolder = "Assets/LDY/Audio";
        private const string DestFolder = AudioFolder + "/SFX2";
        private const string BackupPath = AudioFolder + "/SfxSwapBackup.json";
        private const string BankPath = "Assets/LDY/Resources/LDY/SoundBank.asset";
        private const float LongClipSeconds = 2f;
        private const float LoudnessFlagDb = 6f;
        private const string Tag = "[SFX2 Swap]";

        // 키에 대응하지 않는 새 파일에 대한 후보 메모(자동 적용하지 않음).
        private static readonly Dictionary<string, string> UnmatchedHints = new Dictionary<string, string> {
            { Norm("이동 사운드"), "후보: Footstep(12, 지금 비어 있음 · 걸음마다 짧게 울리는 키라 긴 루프 파일이면 부적합) / 별도 루프 재생 필요" },
            { Norm("벌 소리"), "후보: 없음. 벌 떼(BeeSwarm)용 SfxKey가 없다 → 키 추가·재생 코드가 필요" }
        };

        private enum MatchKind { Certain, Already, Ambiguous, NoNewFile, EmptyKey }

        private sealed class Match {
            public SfxEntry Entry;
            public MatchKind Kind;
            public string OldPath;
            public string NewSourcePath;
            public List<string> Candidates = new List<string>();
        }

        [Serializable]
        private sealed class BackupEntry {
            public int key;
            public string keyName;
            public List<string> clipGuids = new List<string>();
            public List<string> clipPaths = new List<string>();
        }

        [Serializable]
        private sealed class BackupFile {
            public string bankPath;
            public List<BackupEntry> entries = new List<BackupEntry>();
        }

        [MenuItem("LDY/Audio/Swap SFX2 (Dry Run)")]
        public static void DryRun() {
            if (!TryLoad(out var bank, out var sources))
                return;

            var matches = BuildMatches(bank, sources);
            var log = new StringBuilder();
            AppendTable(log, matches, sources);
            AppendVolume(log, matches);
            AppendImportPlan(log, sources);
            Debug.Log($"{Tag} Dry Run (아무것도 바꾸지 않음)\n{log}");
        }

        [MenuItem("LDY/Audio/Swap SFX2 (Apply)")]
        public static void Apply() {
            if (!TryLoad(out var bank, out var sources))
                return;

            var matches = BuildMatches(bank, sources);
            var certain = matches.Where(m => m.Kind == MatchKind.Certain).ToList();

            // 1) 새 음원 복사(원본 폴더는 유지). 같은 이름이 이미 있으면 그대로 쓴다.
            EnsureFolder(DestFolder);
            var copied = new List<string>();
            foreach (var src in sources.Values.SelectMany(v => v)) {
                var dst = DestFolder + "/" + Path.GetFileName(src);
                if (AssetDatabase.LoadAssetAtPath<AudioClip>(dst) != null)
                    continue;
                if (!AssetDatabase.CopyAsset(src, dst)) {
                    Debug.LogError($"{Tag} 복사 실패: {src} → {dst}. 중단(아무 키도 바꾸지 않음)");
                    return;
                }

                copied.Add(dst);
            }

            AssetDatabase.Refresh();
            foreach (var src in sources.Values.SelectMany(v => v))
                ApplyImportSettings(DestFolder + "/" + Path.GetFileName(src));

            // 2) 백업: 이미 있는 키는 덮어쓰지 않는다(처음 Apply 전 매핑을 보존).
            var backup = ReadBackup() ?? new BackupFile { bankPath = BankPath };
            var known = new HashSet<int>(backup.entries.Select(e => e.key));
            foreach (var m in certain) {
                var k = (int)m.Entry.key;
                if (known.Contains(k))
                    continue;

                var be = new BackupEntry { key = k, keyName = m.Entry.key.ToString() };
                foreach (var clip in m.Entry.clips) {
                    var p = clip != null ? AssetDatabase.GetAssetPath(clip) : "";
                    be.clipGuids.Add(string.IsNullOrEmpty(p) ? "" : AssetDatabase.AssetPathToGUID(p));
                    be.clipPaths.Add(p);
                }

                backup.entries.Add(be);
            }

            backup.entries.Sort((a, b) => a.key.CompareTo(b.key));
            File.WriteAllText(BackupPath, JsonUtility.ToJson(backup, true), new UTF8Encoding(false));
            AssetDatabase.ImportAsset(BackupPath);

            // 3) 확실한 매칭만 교체.
            Undo.RecordObject(bank, "Swap SFX2");
            var log = new StringBuilder();
            var changed = 0;
            foreach (var m in certain) {
                var dst = DestFolder + "/" + Path.GetFileName(m.NewSourcePath);
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(dst);
                if (clip == null) {
                    Debug.LogWarning($"{Tag} {m.Entry.key}: 복사본을 못 읽었다 {dst} (건너뜀)");
                    continue;
                }

                m.Entry.clips = new[] { clip };
                changed++;
                log.AppendLine($"  {m.Entry.key} ({(int)m.Entry.key}): {Path.GetFileName(m.OldPath)} → {dst}  (볼륨 {m.Entry.volume:0.##} 유지)");
            }

            bank.InvalidateCache();
            EditorUtility.SetDirty(bank);
            AssetDatabase.SaveAssets();

            var skipped = matches.Where(m => m.Kind == MatchKind.Ambiguous).Select(m => m.Entry.key.ToString()).ToList();
            Debug.Log($"{Tag} Apply: 교체 {changed}개, 복사 {copied.Count}개, 백업 {BackupPath}\n{log}" +
                      (skipped.Count > 0 ? $"  애매해서 건너뜀: {string.Join(", ", skipped)}\n" : "") +
                      "  ※ 'LDY/Audio/Build Sound Bank'를 다시 돌리면(확인 창에서 계속 시) Assets/LDY/SFX 기준으로 되돌아간다.");
            Selection.activeObject = bank;
        }

        [MenuItem("LDY/Audio/Swap SFX2 (Revert)")]
        public static void Revert() {
            var bank = AssetDatabase.LoadAssetAtPath<SoundBank>(BankPath);
            if (bank == null) {
                Debug.LogError($"{Tag} SoundBank 없음: {BankPath}");
                return;
            }

            var backup = ReadBackup();
            if (backup == null || backup.entries.Count == 0) {
                Debug.LogError($"{Tag} 백업 없음 또는 비어 있음: {BackupPath}");
                return;
            }

            Undo.RecordObject(bank, "Revert SFX2");
            var log = new StringBuilder();
            var restored = 0;
            foreach (var be in backup.entries) {
                var entry = bank.entries.FirstOrDefault(e => e != null && (int)e.key == be.key);
                if (entry == null) {
                    log.AppendLine($"  {be.keyName}: 뱅크에 키가 없다(건너뜀)");
                    continue;
                }

                var clips = new List<AudioClip>();
                var ok = true;
                for (var i = 0; i < be.clipGuids.Count; i++) {
                    var path = AssetDatabase.GUIDToAssetPath(be.clipGuids[i]);
                    var clip = string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                    if (clip == null) {
                        ok = false;
                        log.AppendLine($"  {be.keyName}: guid {be.clipGuids[i]} ({SafeAt(be.clipPaths, i)}) 클립을 못 찾음 → 이 키는 그대로 둠");
                        break;
                    }

                    clips.Add(clip);
                }

                if (!ok)
                    continue;

                entry.clips = clips.ToArray();
                restored++;
                log.AppendLine($"  {be.keyName}: {string.Join(", ", clips.Select(c => c.name))}");
            }

            EditorUtility.SetDirty(bank);
            AssetDatabase.SaveAssets();
            Debug.Log($"{Tag} Revert: {restored}/{backup.entries.Count}개 복원 (볼륨 등은 손대지 않음, 백업 파일·SFX2 폴더는 남겨 둠)\n{log}");
            Selection.activeObject = bank;
        }

        // ---------- 매칭 ----------

        private static bool TryLoad(out SoundBank bank, out Dictionary<string, List<string>> sources) {
            sources = null;
            bank = AssetDatabase.LoadAssetAtPath<SoundBank>(BankPath);
            if (bank == null) {
                Debug.LogError($"{Tag} SoundBank 없음: {BankPath}");
                return false;
            }

            if (!AssetDatabase.IsValidFolder(SourceFolder)) {
                Debug.LogError($"{Tag} 새 음원 폴더 없음: {SourceFolder}");
                return false;
            }

            sources = new Dictionary<string, List<string>>();
            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { SourceFolder })) {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetDirectoryName(path)?.Replace('\\', '/') != SourceFolder)
                    continue;

                var name = Norm(Path.GetFileNameWithoutExtension(path));
                if (!sources.TryGetValue(name, out var list))
                    sources[name] = list = new List<string>();
                list.Add(path);
            }

            if (sources.Count == 0) {
                Debug.LogError($"{Tag} {SourceFolder}에 오디오 파일이 없다");
                return false;
            }

            return true;
        }

        private static List<Match> BuildMatches(SoundBank bank, Dictionary<string, List<string>> sources) {
            var result = new List<Match>();
            foreach (var entry in bank.entries) {
                if (entry == null || entry.key == SfxKey.None)
                    continue;

                var m = new Match { Entry = entry };
                var clip = entry.clips != null && entry.clips.Length > 0 ? entry.clips[0] : null;
                if (clip == null) {
                    m.Kind = MatchKind.EmptyKey;
                    result.Add(m);
                    continue;
                }

                m.OldPath = AssetDatabase.GetAssetPath(clip);
                var name = Norm(Path.GetFileNameWithoutExtension(m.OldPath));
                if (!sources.TryGetValue(name, out var list)) {
                    m.Kind = MatchKind.NoNewFile;
                }
                else if (list.Count > 1 || entry.clips.Length > 1) {
                    m.Kind = MatchKind.Ambiguous;
                    m.Candidates.AddRange(list);
                }
                else {
                    m.NewSourcePath = list[0];
                    var oldDir = Path.GetDirectoryName(m.OldPath)?.Replace('\\', '/');
                    m.Kind = oldDir == DestFolder ? MatchKind.Already : MatchKind.Certain;
                }

                result.Add(m);
            }

            return result;
        }

        // ---------- 보고 ----------

        private static void AppendTable(StringBuilder log, List<Match> matches, Dictionary<string, List<string>> sources) {
            void Section(string title, MatchKind kind, Func<Match, string> line) {
                var items = matches.Where(m => m.Kind == kind).ToList();
                log.AppendLine($"■ {title} ({items.Count})");
                foreach (var m in items)
                    log.AppendLine("  " + line(m));
            }

            Section("확실히 매칭됨 → Apply 시 교체", MatchKind.Certain,
                m => $"{m.Entry.key} ({(int)m.Entry.key}): {Path.GetFileName(m.OldPath)} → {Path.GetFileName(m.NewSourcePath)}");
            Section("이미 SFX2로 교체됨", MatchKind.Already, m => $"{m.Entry.key}: {m.OldPath}");
            Section("애매함(건드리지 않음)", MatchKind.Ambiguous,
                m => $"{m.Entry.key}: 현재 {Path.GetFileName(m.OldPath)} / 후보 {string.Join(", ", m.Candidates.Select(Path.GetFileName))}");
            Section("키에 대응 새 파일 없음", MatchKind.NoNewFile, m => $"{m.Entry.key}: 현재 {m.OldPath}");
            Section("키가 원래 비어 있음", MatchKind.EmptyKey, m => $"{m.Entry.key} ({(int)m.Entry.key})");

            var used = new HashSet<string>(matches.Where(m => m.NewSourcePath != null).Select(m => m.NewSourcePath));
            var unused = sources.Values.SelectMany(v => v).Where(p => !used.Contains(p) && !matches.Any(m => m.Candidates.Contains(p))).ToList();
            log.AppendLine($"■ 새 파일에 대응 키 없음 ({unused.Count}) → SFX2로 복사만 하고 연결 안 함");
            foreach (var p in unused) {
                UnmatchedHints.TryGetValue(Norm(Path.GetFileNameWithoutExtension(p)), out var hint);
                log.AppendLine($"  {Path.GetFileName(p)}" + (hint != null ? "  · " + hint : ""));
            }

            var keyed = matches.Count(m => m.Kind != MatchKind.EmptyKey);
            var ok = matches.Count(m => m.Kind == MatchKind.Certain || m.Kind == MatchKind.Already);
            log.AppendLine($"매칭률: 클립 있는 키 {keyed}개 중 {ok}개");
        }

        private static void AppendVolume(StringBuilder log, List<Match> matches) {
            log.AppendLine($"■ 볼륨 비교 (dBFS, 차이 {LoudnessFlagDb:0}dB 이상이면 ⚠). 기존 importer normalize=on이면 피크는 둘 다 0dB 근처");
            var seen = new HashSet<string>();
            foreach (var m in matches.Where(x => x.Kind == MatchKind.Certain || x.Kind == MatchKind.Already)) {
                if (!seen.Add(m.OldPath + "|" + m.NewSourcePath))
                    continue;

                var oldClip = AssetDatabase.LoadAssetAtPath<AudioClip>(m.Kind == MatchKind.Already ? FindOriginalPath(m) : m.OldPath);
                var newClip = AssetDatabase.LoadAssetAtPath<AudioClip>(m.NewSourcePath);
                var o = Measure(oldClip);
                var n = Measure(newClip);
                var keys = string.Join("/", matches.Where(x => x.NewSourcePath == m.NewSourcePath).Select(x => x.Entry.key));
                if (o == null || n == null) {
                    log.AppendLine($"  {keys}: 측정 불가 (old {(o == null ? "X" : "ok")}, new {(n == null ? "X" : "ok")})");
                    continue;
                }

                var dPeak = n.Value.peakDb - o.Value.peakDb;
                var dRms = n.Value.rmsDb - o.Value.rmsDb;
                var flag = Mathf.Abs(dPeak) >= LoudnessFlagDb || Mathf.Abs(dRms) >= LoudnessFlagDb ? " ⚠" : "";
                log.AppendLine($"  {keys}: 피크 {o.Value.peakDb:0.0}→{n.Value.peakDb:0.0} ({dPeak:+0.0;-0.0}) · RMS {o.Value.rmsDb:0.0}→{n.Value.rmsDb:0.0} ({dRms:+0.0;-0.0}) · 길이 {o.Value.length:0.00}s→{n.Value.length:0.00}s{flag}");
            }
        }

        private static void AppendImportPlan(StringBuilder log, Dictionary<string, List<string>> sources) {
            log.AppendLine($"■ SFX2 복사본 임포트 설정 계획 (<{LongClipSeconds:0}s DecompressOnLoad, 이상 CompressedInMemory)");
            foreach (var p in sources.Values.SelectMany(v => v)) {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(p);
                var len = clip != null ? clip.length : 0f;
                log.AppendLine($"  {Path.GetFileName(p)}: {len:0.00}s → {(len >= LongClipSeconds ? "CompressedInMemory" : "DecompressOnLoad")}");
            }
        }

        // 이미 교체된 키는 백업에서 원래 클립을 찾아 비교한다.
        private static string FindOriginalPath(Match m) {
            var be = ReadBackup()?.entries.FirstOrDefault(e => e.key == (int)m.Entry.key);
            if (be == null || be.clipGuids.Count == 0)
                return m.OldPath;
            var p = AssetDatabase.GUIDToAssetPath(be.clipGuids[0]);
            return string.IsNullOrEmpty(p) ? m.OldPath : p;
        }

        private struct Level {
            public float peakDb;
            public float rmsDb;
            public float length;
        }

        private static Level? Measure(AudioClip clip) {
            if (clip == null)
                return null;
            try {
                if (clip.loadState != AudioDataLoadState.Loaded)
                    clip.LoadAudioData();
                var samples = new float[clip.samples * clip.channels];
                if (samples.Length == 0 || !clip.GetData(samples, 0))
                    return null;

                double sum = 0;
                float peak = 0f;
                foreach (var s in samples) {
                    var a = Mathf.Abs(s);
                    if (a > peak)
                        peak = a;
                    sum += s * s;
                }

                var rms = (float)Math.Sqrt(sum / samples.Length);
                return new Level { peakDb = ToDb(peak), rmsDb = ToDb(rms), length = clip.length };
            }
            catch (Exception) {
                return null;
            }
        }

        private static float ToDb(float v) => v <= 1e-6f ? -120f : 20f * Mathf.Log10(v);

        // ---------- 파일 ----------

        private static void ApplyImportSettings(string path) {
            var importer = AssetImporter.GetAtPath(path) as AudioImporter;
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (importer == null || clip == null)
                return;

            var want = clip.length >= LongClipSeconds ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            var settings = importer.defaultSampleSettings;
            if (settings.loadType == want)
                return;

            settings.loadType = want;
            importer.defaultSampleSettings = settings;
            importer.SaveAndReimport();
        }

        private static BackupFile ReadBackup() {
            if (!File.Exists(BackupPath))
                return null;
            try {
                return JsonUtility.FromJson<BackupFile>(File.ReadAllText(BackupPath, Encoding.UTF8));
            }
            catch (Exception e) {
                Debug.LogError($"{Tag} 백업 읽기 실패 {BackupPath}: {e.Message}");
                return null;
            }
        }

        private static void EnsureFolder(string path) {
            var parts = path.Split('/');
            var current = parts[0];
            for (var i = 1; i < parts.Length; i++) {
                var next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }

        private static string SafeAt(List<string> list, int i) => i < list.Count ? list[i] : "?";

        private static string Norm(string name) => name.Normalize(NormalizationForm.FormC).Trim();
    }
}
