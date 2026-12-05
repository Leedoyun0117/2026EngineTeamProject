using System.Collections.Generic;
using System.IO;
using System.Text;
using LDY.Bgm;
using LDY.Flow;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace LDY.BgmEditor {
    // 메뉴 LDY/Audio/Setup BGM: 월드 → 곡, 화면(타이틀·메뉴) → 곡 매핑 에셋(BgmLibrary)을 만들고 배경음 임포트 설정을 맞춘다.
    // Dry Run은 바꿀 내용만 콘솔에 적는다. Apply는 에셋 생성/갱신(있으면 같은 에셋 → GUID 유지)과 임포트 설정만 한다. 씬은 건드리지 않는다.
    public static class BgmSetup {
        private const string LibraryPath = "Assets/LDY/Resources/" + BgmLibrary.ResourcePath + ".asset";
        private const string GroupName = "BGM";
        private const float DefaultVolume = 0.5f;
        private const float DefaultCrossfade = 0.5f;

        // 월드 → 곡 파일 이름(확장자 제외). 프로젝트 전체에서 이 이름의 AudioClip을 찾는다. "(2)" 같은 복사본은 이름이 달라 고르지 않는다.
        private static readonly (int world, string file)[] Rules = {
            (1, "01 Music Player - Coastal Flow"),
            (2, "02 File Explorer - Sunset Spin"),
            (3, "03 Recycle Bin - Long Summer Nights")
        };

        // 화면(타이틀·메뉴) → 곡 파일 이름. 찾는 규칙은 월드 곡과 같다(이름 정확히 일치, 복사본 제외).
        private static readonly (BgmScreen screen, string file)[] ScreenRules = {
            (BgmScreen.Title, "Cafe Start Screen"),
            (BgmScreen.Menu, "Directory Open")
        };

        // 화면 곡 항목을 새로 만들 때의 음량. 이미 있는 항목은 음량·추가 씬 이름을 유지한다.
        private const float DefaultScreenVolume = 0.38f;

        [MenuItem("LDY/Audio/Setup BGM (Dry Run)")]
        public static void DryRun() => Run(false);

        [MenuItem("LDY/Audio/Setup BGM (Apply)")]
        public static void Apply() => Run(true);

        private static void Run(bool apply) {
            var log = new StringBuilder();
            log.AppendLine(apply ? "[BGM Setup] 적용" : "[BGM Setup] 미리보기(바꾸지 않음)");

            var clips = new List<(int world, string path, AudioClip clip)>();
            foreach (var rule in Rules) {
                var path = FindClip(rule.file, log);
                if (path == null) {
                    log.AppendLine($"  월드 {rule.world}: '{rule.file}' 없음 → 무음");
                    continue;
                }

                clips.Add((rule.world, path, AssetDatabase.LoadAssetAtPath<AudioClip>(path)));
                log.AppendLine($"  월드 {rule.world}: {path}");
            }

            var screenClips = new List<(BgmScreen screen, string path, AudioClip clip)>();
            foreach (var rule in ScreenRules) {
                var path = FindClip(rule.file, log);
                if (path == null) {
                    log.AppendLine($"  화면 {rule.screen}: '{rule.file}' 없음 → 무음");
                    continue;
                }

                screenClips.Add((rule.screen, path, AssetDatabase.LoadAssetAtPath<AudioClip>(path)));
                log.AppendLine($"  화면 {rule.screen}: {path}");
            }

            foreach (var item in clips)
                ImportSettings(item.path, apply, log);
            foreach (var item in screenClips)
                ImportSettings(item.path, apply, log);

            var group = FindGroup(log);
            var library = AssetDatabase.LoadAssetAtPath<BgmLibrary>(LibraryPath);
            var created = library == null;
            log.AppendLine($"  매핑 에셋: {LibraryPath} ({(created ? "새로 만듦" : "있음 → 곡·믹서만 갱신, 볼륨·페이드 값은 유지")})");
            log.AppendLine("  화면 판별: FlowSettings.titleScenePath → Title, selectScenePath → Menu (안 맞으면 화면 항목의 추가 씬 이름)");
            foreach (var item in screenClips) {
                var existing = library != null ? library.TrackFor(item.screen) : null;
                log.AppendLine(existing != null
                    ? $"  화면 {item.screen} 항목 있음 → 곡만 갱신, 음량 {existing.volume:0.###} 유지"
                    : $"  화면 {item.screen} 항목 새로 만듦 → 음량 {DefaultScreenVolume:0.###}");
            }

            if (apply) {
                if (created) {
                    EnsureFolder(Path.GetDirectoryName(LibraryPath)?.Replace('\\', '/'));
                    library = ScriptableObject.CreateInstance<BgmLibrary>();
                    library.volume = DefaultVolume;
                    library.crossfadeSeconds = DefaultCrossfade;
                    AssetDatabase.CreateAsset(library, LibraryPath);
                }

                library.mixerGroup = group;
                library.tracks = new List<BgmTrack>();
                foreach (var item in clips)
                    library.tracks.Add(new BgmTrack { world = item.world, clip = item.clip });

                // 규칙에 있는 화면은 곡만 바꾸고(없으면 기본 음량으로 추가), 규칙 밖 항목은 손대지 않는다.
                if (library.screens == null) library.screens = new List<BgmScreenTrack>();
                foreach (var item in screenClips) {
                    var track = library.TrackFor(item.screen);
                    if (track == null) {
                        track = new BgmScreenTrack { screen = item.screen, volume = DefaultScreenVolume };
                        library.screens.Add(track);
                    }

                    track.clip = item.clip;
                }

                EditorUtility.SetDirty(library);
                AssetDatabase.SaveAssets();
                Selection.activeObject = library;
            }

            Debug.Log(log.ToString());
        }

        private static string FindClip(string fileName, StringBuilder log) {
            string found = null;
            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets" })) {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileNameWithoutExtension(path) != fileName) continue;
                if (found == null) found = path;
                else log.AppendLine($"  경고: 같은 이름 파일이 더 있다(처음 것만 씀): {path}");
            }

            return found;
        }

        // Load Type = Streaming, Compression = Vorbis. 이미 맞으면 다시 임포트하지 않는다.
        private static void ImportSettings(string path, bool apply, StringBuilder log) {
            if (!(AssetImporter.GetAtPath(path) is AudioImporter importer)) return;
            var settings = importer.defaultSampleSettings;
            var ok = settings.loadType == AudioClipLoadType.Streaming &&
                     settings.compressionFormat == AudioCompressionFormat.Vorbis;
            log.AppendLine(ok
                ? $"    임포트 설정 이미 맞음: {Path.GetFileName(path)}"
                : $"    임포트 설정 {settings.loadType}/{settings.compressionFormat} → Streaming/Vorbis: {Path.GetFileName(path)}");
            if (!ok && apply) {
                settings.loadType = AudioClipLoadType.Streaming;
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                importer.defaultSampleSettings = settings;
                importer.SaveAndReimport();
            }
        }

        // 일시정지 설정 창이 쓰는 믹서(FlowSettings.audioMixer)의 BGM 그룹.
        private static AudioMixerGroup FindGroup(StringBuilder log) {
            var flow = Resources.Load<FlowSettings>(FlowSettings.ResourcePath);
            var mixer = flow != null ? flow.audioMixer : null;
            if (mixer == null) {
                log.AppendLine("  믹서 없음(FlowSettings.audioMixer) → 믹서 그룹 없이 재생(설정 창 배경음 볼륨이 적용되지 않음)");
                return null;
            }

            var groups = mixer.FindMatchingGroups(GroupName);
            foreach (var group in groups)
                if (group.name == GroupName) {
                    log.AppendLine($"  믹서 그룹: {mixer.name}/{group.name}");
                    return group;
                }

            log.AppendLine($"  믹서 {mixer.name}에 '{GroupName}' 그룹 없음 → 믹서 그룹 없이 재생");
            return null;
        }

        private static void EnsureFolder(string path) {
            if (string.IsNullOrEmpty(path)) return;
            var parts = path.Split('/');
            var current = parts[0];
            for (var i = 1; i < parts.Length; i++) {
                var next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }
    }
}
