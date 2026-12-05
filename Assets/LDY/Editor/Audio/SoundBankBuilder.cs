using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using LDY.Audio;
using LDY.Audio.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace LDY.AudioEditor {
    // 메뉴 LDY/Audio/Build Sound Bank: SFX 폴더의 파일을 이름 규칙으로 키에 연결해 SoundBank 에셋을 만든다(있으면 같은 에셋을 갱신 → GUID 유지).
    public static class SoundBankBuilder {
        private const string SfxFolder = "Assets/LDY/SFX";
        private const string BankFolder = "Assets/LDY/Resources/LDY";
        private const string BankPath = BankFolder + "/SoundBank.asset";
        private const string MixerPath = "Assets/JJB/JJBAudioMixer.mixer";
        private const string GroupName = "SFX";
        private const string Dot = "·";

        private readonly struct Rule {
            public Rule(SfxKey key, string file, float volume = 1f, float pitch = 0f, float interval = 0.05f, int voices = 3) {
                Key = key;
                File = file;
                Volume = volume;
                Pitch = pitch;
                Interval = interval;
                Voices = voices;
            }

            public SfxKey Key { get; }
            public string File { get; }
            public float Volume { get; }
            public float Pitch { get; }
            public float Interval { get; }
            public int Voices { get; }
        }

        // 파일 이름(확장자 제외) → 키. 같은 파일을 여러 키가 써도 된다. 파일이 없는 키(Footstep, PathBlockBreak)는 비워 둔다.
        private static readonly Rule[] Rules = {
            new Rule(SfxKey.Jump, "점프", 0.8f, 0.05f, 0.08f, 2),
            new Rule(SfxKey.Death, "사망", 1f, 0f, 0.3f, 1),
            new Rule(SfxKey.Restart, "재시작", 1f, 0f, 0.2f, 1),
            new Rule(SfxKey.AbilityAbsorb, "능력 흡수" + Dot + "교체", 1f, 0f, 0.15f, 1),
            new Rule(SfxKey.AbilityDiscard, "능력 버리기", 1f, 0f, 0.15f, 1),
            new Rule(SfxKey.FileClear, "파일 획득" + Dot + "클리어", 1f, 0f, 0.5f, 1),
            new Rule(SfxKey.MenuClick, "메뉴 클릭" + Dot + "뒤로", 1f, 0f, 0.05f, 2),
            new Rule(SfxKey.MenuMove, "메뉴 클릭" + Dot + "뒤로", 0.45f, 0.08f, 0.06f, 2),
            new Rule(SfxKey.StageRun, "스테이지 실행", 1f, 0f, 0.3f, 1),
            new Rule(SfxKey.AltEnter, "Alt 진입" + Dot + "복귀", 1f, 0f, 0.1f, 1),
            new Rule(SfxKey.AltReturn, "Alt 진입" + Dot + "복귀", 1f, 0f, 0.1f, 1),
            new Rule(SfxKey.AbilityPause, "일시정지", 1f, 0f, 0.1f, 2),
            new Rule(SfxKey.AbilityPauseRelease, "일시정지", 0.8f, 0.1f, 0.1f, 2),
            new Rule(SfxKey.AbilityCut, "자르기", 1f, 0.05f, 0.1f, 2),
            new Rule(SfxKey.AbilityDrag, "상자 끌기", 0.8f, 0.05f, 0.15f, 1),
            new Rule(SfxKey.AbilityZoom, "확대" + Dot + "축소", 0.8f, 0.05f, 0.08f, 2),
            new Rule(SfxKey.AbilityAlpha, "투명도", 1f, 0.05f, 0.08f, 2),
            new Rule(SfxKey.AbilityCopy, "복사" + Dot + "붙여넣기", 1f, 0f, 0.1f, 2),
            new Rule(SfxKey.AbilityTab, "탭 전환", 1f, 0.05f, 0.08f, 2),
            new Rule(SfxKey.AbilityLight, "밝기", 1f, 0.05f, 0.08f, 2),
            new Rule(SfxKey.ButtonPress, "버튼 누름" + Dot + "해제", 1f, 0.03f, 0.05f, 3),
            new Rule(SfxKey.LeverSwitch, "레버" + Dot + "스위치", 1f, 0.03f, 0.08f, 2),
            new Rule(SfxKey.SignalBlock, "신호 블록", 1f, 0.03f, 0.08f, 3),
            new Rule(SfxKey.ConditionDone, "조건 완료" + Dot + "출구 개방", 1f, 0f, 0.3f, 1),
            new Rule(SfxKey.CrusherHit, "기요틴" + Dot + "피스톤 타격", 1f, 0.05f, 0.1f, 3),
            new Rule(SfxKey.CannonFire, "대포 발사", 1f, 0.03f, 0.1f, 3),
            new Rule(SfxKey.BearTrap, "곰덫 작동", 1f, 0.03f, 0.1f, 2),
            new Rule(SfxKey.GlassBreak, "유리 파괴", 1f, 0.05f, 0.08f, 3),
            new Rule(SfxKey.Footstep, null),
            new Rule(SfxKey.PathBlockBreak, null)
        };

        [MenuItem("LDY/Audio/Build Sound Bank")]
        public static void Build() {
            var report = new StringBuilder();
            var files = LoadClips(report);
            var used = new HashSet<string>();

            var bank = AssetDatabase.LoadAssetAtPath<SoundBank>(BankPath);
            var created = bank == null;
            if (created) {
                EnsureFolder(BankFolder);
                bank = ScriptableObject.CreateInstance<SoundBank>();
                AssetDatabase.CreateAsset(bank, BankPath);
            }

            // 규칙에 없는 키(BeeSwarm·MoveLoop 등 다른 메뉴가 넣은 엔트리)는 지우지 않고 뒤에 그대로 붙인다.
            var ruleKeys = new HashSet<SfxKey>();
            foreach (var rule in Rules)
                ruleKeys.Add(rule.Key);
            var keep = new List<SfxEntry>();
            // 재생 구간(startOffset/maxDuration/fadeOut)은 인스펙터에서 맞춘 값이라 다시 만들어도 키별로 그대로 옮긴다.
            var trims = new Dictionary<SfxKey, SfxEntry>();
            var outside = 0;
            if (!created && bank.entries != null)
                foreach (var e in bank.entries) {
                    if (e == null)
                        continue;
                    if (ruleKeys.Contains(e.key) && !trims.ContainsKey(e.key))
                        trims[e.key] = e;
                    if (!ruleKeys.Contains(e.key))
                        keep.Add(e);
                    else if (e.clips != null && e.clips.Any(c => c != null && !AssetDatabase.GetAssetPath(c).StartsWith(SfxFolder + "/")))
                        outside++;
                }

            // SFX2 교체 등으로 SFX 폴더 밖 클립을 쓰는 키가 있으면 되돌리기 전에 묻는다.
            if (outside > 0 && !EditorUtility.DisplayDialog("Build Sound Bank",
                    $"{SfxFolder} 밖의 클립(SFX2 교체 등)을 쓰는 키가 {outside}개 있다.\n계속하면 이 키들이 {SfxFolder} 기준으로 되돌아간다.\n(다시 적용: LDY/Audio/Swap SFX2 (Apply))",
                    "계속", "취소")) {
                Debug.Log("[SoundBank] 취소: 뱅크를 바꾸지 않았다");
                return;
            }

            bank.mixerGroup = FindGroup(report);
            bank.entries = new List<SfxEntry>();
            foreach (var rule in Rules) {
                var entry = new SfxEntry {
                    key = rule.Key,
                    volume = rule.Volume,
                    pitchVariance = rule.Pitch,
                    minInterval = rule.Interval,
                    maxVoices = rule.Voices
                };

                if (trims.TryGetValue(rule.Key, out var old)) {
                    entry.startOffset = old.startOffset;
                    entry.maxDuration = old.maxDuration;
                    entry.fadeOut = old.fadeOut;
                    if (SfxTrim.IsTrimmed(old.startOffset, old.maxDuration))
                        report.AppendLine($"  재생 구간 유지: {rule.Key} (start {old.startOffset:0.###}s, max {old.maxDuration:0.###}s, fade {old.fadeOut:0.###}s) ※ 클립이 바뀌면 구간이 안 맞을 수 있다");
                }

                if (rule.File == null) {
                    entry.clips = new AudioClip[0];
                    report.AppendLine("  비어 있음(파일 없음): " + rule.Key);
                }
                else if (files.TryGetValue(Norm(rule.File), out var clip)) {
                    entry.clips = new[] { clip };
                    used.Add(Norm(rule.File));
                }
                else {
                    entry.clips = new AudioClip[0];
                    Debug.LogWarning($"[SoundBank] {rule.Key}: '{rule.File}' 파일을 {SfxFolder}에서 찾지 못했다(비워 둠)");
                }

                bank.entries.Add(entry);
            }

            foreach (var e in keep) {
                bank.entries.Add(e);
                report.AppendLine("  규칙 밖 키 유지: " + e.key);
            }

            bank.InvalidateCache();
            foreach (var pair in files)
                if (!used.Contains(pair.Key))
                    Debug.LogWarning($"[SoundBank] 어떤 키에도 연결되지 않은 파일: {pair.Value.name}");

            EditorUtility.SetDirty(bank);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[SoundBank] {(created ? "생성" : "갱신")} {BankPath} (키 {bank.entries.Count}개, 파일 {files.Count}개, 믹서 그룹 {(bank.mixerGroup != null ? bank.mixerGroup.name : "없음")})\n{report}");
            Selection.activeObject = bank;
        }

        private static Dictionary<string, AudioClip> LoadClips(StringBuilder report) {
            var map = new Dictionary<string, AudioClip>();
            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { SfxFolder })) {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clip == null)
                    continue;

                var key = Norm(Path.GetFileNameWithoutExtension(path));
                if (map.ContainsKey(key))
                    Debug.LogWarning($"[SoundBank] 같은 이름 파일이 둘 이상이다. 처음 것만 쓴다: {path}");
                else
                    map[key] = clip;
            }

            if (map.Count == 0)
                Debug.LogWarning($"[SoundBank] {SfxFolder}에 오디오 파일이 없다");
            return map;
        }

        private static AudioMixerGroup FindGroup(StringBuilder report) {
            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
            if (mixer == null) {
                Debug.LogWarning($"[SoundBank] 믹서 없음 {MixerPath}. 효과음 볼륨이 믹서에 연결되지 않는다");
                return null;
            }

            var groups = mixer.FindMatchingGroups(GroupName);
            if (groups == null || groups.Length == 0) {
                Debug.LogWarning($"[SoundBank] 믹서에 '{GroupName}' 그룹이 없다. 마스터 볼륨만 따른다");
                return null;
            }

            return groups[0];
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

        private static string Norm(string name) => name.Normalize(NormalizationForm.FormC).Trim();
    }
}
