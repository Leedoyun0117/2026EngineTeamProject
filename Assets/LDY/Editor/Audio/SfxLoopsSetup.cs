using System.Linq;
using System.Text;
using LDY.Audio;
using LDY.Audio.Core;
using UnityEditor;
using UnityEngine;

namespace LDY.AudioEditor {
    // Swap SFX2 Apply가 만든 SFX2 복사본에서 벌 소리·이동음을 BeeSwarm·MoveLoop 키로 등록
    // 빈 엔트리만 채움. 클립 있는 엔트리는 사용자가 볼륨 등을 고쳤을 수 있어서 손대지 않음
    // Swap 백업 json엔 안 씀 - Revert가 json에 적힌 키만 되돌리므로 이 두 키는 영향 없음
    public static class SfxLoopsSetup {
        private const string DestFolder = "Assets/LDY/Audio/SFX2";
        private const string BankPath = "Assets/LDY/Resources/LDY/SoundBank.asset";
        private const string Tag = "[SFX2 Loops]";

        private readonly struct LoopRule {
            public LoopRule(SfxKey key, string file, float volume) {
                Key = key;
                File = file;
                Volume = volume;
            }

            public SfxKey Key { get; }
            public string File { get; }
            public float Volume { get; }
        }

        private static readonly LoopRule[] Rules = {
            new LoopRule(SfxKey.BeeSwarm, "벌 소리.mp3", 0.6f),
            new LoopRule(SfxKey.MoveLoop, "이동 사운드.mp3", 0.4f)
        };

        [MenuItem("LDY/Audio/Add SFX2 Loops (Dry Run)")]
        public static void DryRun() => Run(false);

        [MenuItem("LDY/Audio/Add SFX2 Loops (Apply)")]
        public static void Apply() => Run(true);

        private static void Run(bool apply) {
            var bank = AssetDatabase.LoadAssetAtPath<SoundBank>(BankPath);
            if (bank == null) {
                Debug.LogError($"{Tag} SoundBank 없음: {BankPath}");
                return;
            }

            var log = new StringBuilder();
            var changed = 0;
            if (apply)
                Undo.RecordObject(bank, "Add SFX2 Loops");

            foreach (var rule in Rules) {
                var path = DestFolder + "/" + rule.File;
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                var entry = bank.entries.FirstOrDefault(e => e != null && e.key == rule.Key);
                var hasClip = entry != null && entry.clips != null && entry.clips.Any(c => c != null);

                if (hasClip) {
                    log.AppendLine($"  {rule.Key} ({(int)rule.Key}): 이미 클립 있음({entry.clips[0].name}, 볼륨 {entry.volume:0.##}) → 그대로 둠");
                    continue;
                }

                if (clip == null) {
                    log.AppendLine($"  {rule.Key}: {path} 없음 → 먼저 'LDY/Audio/Swap SFX2 (Apply)' 실행 필요");
                    continue;
                }

                var info = $"{clip.length:0.00}s, {clip.loadType}";
                if (entry == null) {
                    log.AppendLine($"  {rule.Key} ({(int)rule.Key}): 엔트리 추가 ← {path} ({info}), 볼륨 {rule.Volume:0.##}, loop");
                    if (apply)
                        bank.entries.Add(new SfxEntry {
                            key = rule.Key, clips = new[] { clip }, volume = rule.Volume,
                            pitchVariance = 0f, minInterval = 0f, maxVoices = 1
                        });
                }
                else {
                    log.AppendLine($"  {rule.Key} ({(int)rule.Key}): 빈 엔트리에 클립 채움 ← {path} ({info}), 볼륨 {entry.volume:0.##} 유지");
                    if (apply)
                        entry.clips = new[] { clip };
                }

                changed++;
            }

            if (apply && changed > 0) {
                bank.InvalidateCache();
                EditorUtility.SetDirty(bank);
                AssetDatabase.SaveAssets();
                Selection.activeObject = bank;
            }

            Debug.Log($"{Tag} {(apply ? "Apply" : "Dry Run (아무것도 바꾸지 않음)")}: 변경 {(apply ? changed : 0)}개{(apply ? "" : $" (예정 {changed}개)")}\n{log}" +
                      "  ※ 볼륨은 SoundBank 인스펙터에서 BeeSwarm/MoveLoop 엔트리의 volume으로 조절");
        }
    }
}
