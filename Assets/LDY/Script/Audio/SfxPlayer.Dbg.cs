using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using LDY.Audio.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using Debug = UnityEngine.Debug;

namespace LDY.Audio {
    // 효과음 진단 로그 [SfxDbg]. 에디터·개발 빌드에서만 컴파일되고, 릴리스 빌드에서는 호출째 사라진다.
    // 씬마다 첫 재생 때 출력 환경(리스너·믹서·음소거)을 한 번 찍고, 이후 재생/차단을 한 줄씩 찍는다.
    public sealed partial class SfxPlayer {
        private const float BlockedLogSeconds = 0.5f;

        private readonly Dictionary<SfxKey, float> _blockedLoggedAt = new Dictionary<SfxKey, float>();
        private int _dumpedScene = -1;
        private static float _noPlayerLoggedAt = -100f;

        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        private static void DbgNoPlayer(SfxKey key) {
            if (Time.unscaledTime - _noPlayerLoggedAt < BlockedLogSeconds)
                return;
            _noPlayerLoggedAt = Time.unscaledTime;
            Debug.LogWarning($"[SfxDbg] {key} → 차단(SfxPlayer 없음: Resources/{SoundBank.ResourcePath} 로드 실패)");
        }

        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        private void DbgBlocked(SfxKey key, string reason) {
            // 같은 키의 차단은 잦을 수 있어 0.5초에 한 번만.
            if (_blockedLoggedAt.TryGetValue(key, out var at) && Time.unscaledTime - at < BlockedLogSeconds)
                return;
            _blockedLoggedAt[key] = Time.unscaledTime;
            Debug.Log($"[SfxDbg] {key} → 차단({reason}) group={GroupName()}");
        }

        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        private void DbgPlayed(SfxKey key, AudioClip clip, float volume, AudioSource source) {
            Debug.Log($"[SfxDbg] {key} → 재생 clip={clip.name} vol={volume:0.00} group={GroupName(source)} " +
                      $"len={clip.length:0.00}s load={clip.loadState} src.mute={source.mute}");
        }

        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        private void DbgEnvironment() {
            var scene = SceneManager.GetActiveScene();
            if (scene.handle == _dumpedScene)
                return;
            _dumpedScene = scene.handle;

            var warn = new List<string>();
            var log = new StringBuilder($"[SfxDbg] 환경 씬={scene.name}\n");

            var listeners = FindObjectsByType<AudioListener>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var active = 0;
            var names = new List<string>();
            foreach (var l in listeners) {
                if (l.isActiveAndEnabled)
                    active++;
                names.Add($"{l.name}{(l.isActiveAndEnabled ? "" : "(꺼짐)")}");
            }

            log.AppendLine($"  AudioListener 활성 {active}개 [{string.Join(", ", names)}]");
            if (active != 1)
                warn.Add($"활성 AudioListener {active}개(1개여야 함)");

            log.AppendLine($"  AudioListener.volume={AudioListener.volume:0.00} pause={AudioListener.pause} timeScale={Time.timeScale:0.##}");
            if (AudioListener.volume <= 0.001f)
                warn.Add("AudioListener.volume 0(설정 창 Master 음량)");
            if (AudioListener.pause)
                warn.Add("AudioListener.pause=true(효과음 소스는 무시하도록 돼 있음)");

            var group = _bank != null ? _bank.mixerGroup : null;
            if (group == null) {
                log.AppendLine("  믹서 그룹 없음(SoundBank.mixerGroup 비어 있음) → 믹서 없이 직접 출력");
            }
            else {
                var mixer = group.audioMixer;
                log.Append($"  믹서 {mixer.name}/{group.name}");
                foreach (var p in new[] { "MasterVolume", "SFXVolume", "BGMVolume" })
                    if (mixer.GetFloat(p, out var db)) {
                        log.Append($" {p}={db:0.0}dB");
                        if (p != "BGMVolume" && db <= -79f)
                            warn.Add($"{p} {db:0}dB(무음)");
                    }
                    else {
                        log.Append($" {p}=(없음)");
                    }

                log.AppendLine();
            }

            var cfg = AudioSettings.GetConfiguration();
            log.AppendLine($"  출력 {AudioSettings.outputSampleRate}Hz, 실제 보이스 {cfg.numRealVoices}, 스피커 {cfg.speakerMode}");
            if (AudioSettings.outputSampleRate <= 0)
                warn.Add("오디오 출력 장치 없음/오디오 꺼짐");

#if UNITY_EDITOR
            var muted = UnityEditor.EditorUtility.audioMasterMute;
            log.AppendLine($"  에디터 음소거(Game 뷰 Mute Audio)={muted}");
            if (muted)
                warn.Add("Game 뷰 'Mute Audio'가 켜져 있음");
#endif

            var playing = 0;
            var playingNames = new List<string>();
            foreach (var s in FindObjectsByType<AudioSource>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (s.isPlaying) {
                    playing++;
                    if (playingNames.Count < 6)
                        playingNames.Add($"{s.name}({(s.clip != null ? s.clip.name : "oneshot")}, vol {s.volume:0.00}, {GroupName(s)})");
                }

            log.AppendLine($"  재생 중인 AudioSource {playing}개 [{string.Join(", ", playingNames)}]");
            log.Append(warn.Count == 0 ? "  ⇒ 이상 없음" : "  ⇒ ⚠ " + string.Join(" / ", warn));

            if (warn.Count == 0)
                Debug.Log(log.ToString());
            else
                Debug.LogWarning(log.ToString());
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        // 씬에 배치된 효과음 호출부(타입 이름 → 키·트리거). 팀원 코드는 읽기만 하고 이름으로 센다.
        // 런타임에 붙는 LDY 훅(PlayerJumpSfx·PlayerDeath·SkillChanged 구독)은 스스로 SfxHookLog를 남긴다.
        private static readonly string[,] HookTable = {
            { "LButton", "ButtonPress, 트리거 진입/이탈" }, { "RButton", "ButtonPress, 트리거 진입/이탈" },
            { "NormalButton", "ButtonPress" }, { "LongPressButton", "ButtonPress, 트리거 진입/이탈" },
            { "Block", "ButtonPress" }, { "ButtonBox", "ButtonPress" }, { "LongSemaphore", "ButtonPress" },
            { "AlwaysButton", "ButtonPress" }, { "NormalBtnofCanon_HTY", "ButtonPress(호출부 없음 → LDY PressSpriteDriver가 대신 냄)" },
            { "BtnCompoReverse_HTY", "ButtonPress" }, { "TriggerBoxBtn_HTY", "ButtonPress" },
            { "BoxOnlyButton", "ButtonPress/MenuClick" }, { "HorizontalLockSwitch", "ButtonPress" }, { "TrapSpawnButton", "ButtonPress" },
            { "Switch", "LeverSwitch" }, { "SwitchElevator", "LeverSwitch" }, { "BulletSwitch", "LeverSwitch" },
            { "Cannon", "CannonFire" }, { "CannonFor", "CannonFire" }, { "KillHitbox", "CrusherHit" },
            { "LRDoor", "ConditionDone" }, { "Receiver", "ConditionDone" }, { "MouseTrap", "BearTrap" },
            { "GlassChainWatcher", "GlassBreak" }, { "AltModeController", "AltEnter/AltReturn" },
            { "SceneFlow", "StageRun/FileClear" }, { "PauseMenu", "MenuMove/MenuClick/Restart" }, { "QuickRestart", "Restart" },
            { "UndoRunner", "되돌리기 소리" }, { "StopCueController", "AbilityPause/AbilityPauseRelease" },
            { "AcquireSfx", "AbilityAbsorb(HUD 획득 연출)" }, { "StageSelectScreen", "MenuClick" },
            { "ReScaleObjSkill_HTY", "AbilityZoom, SkillUseSignal(크기 변경 성공)" },
            { "OpacityObj_HTY", "AbilityAlpha, SkillUseSignal(투명도 적용 성공)" },
            { "PlayerDeath", "Death" }, { "PlayerJumpSfx", "Jump" }, { "PlayerMoveLoop", "MoveLoop" }, { "HiveBuzz", "BeeSwarm" }
        };

        private const string NoHookKeys = "AbilityCut, AbilityDrag, AbilityCopy, AbilityTab, AbilityLight " +
                                          "(HTY 스킬에 SkillUseSignal 한 줄 필요), Footstep·PathBlockBreak(클립 없음)";

        private static bool _hookScanInstalled;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetHookScan() {
            if (_hookScanInstalled)
                SceneManager.sceneLoaded -= ScanHooks;
            _hookScanInstalled = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void InstallHookScan() {
            if (_hookScanInstalled)
                return;
            _hookScanInstalled = true;
            SceneManager.sceneLoaded += ScanHooks;
            Debug.Log("[SfxDbg] hook 없음(호출부 없음): " + NoHookKeys);
        }

        private static void ScanHooks(Scene scene, LoadSceneMode mode) {
            var counts = new Dictionary<string, int>();
            foreach (var b in FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (b != null) {
                    var n = b.GetType().Name;
                    counts[n] = counts.TryGetValue(n, out var c) ? c + 1 : 1;
                }

            var log = new StringBuilder($"[SfxDbg] hook 스캔 씬={scene.name}\n");
            var found = 0;
            for (var i = 0; i < HookTable.GetLength(0); i++)
                if (counts.TryGetValue(HookTable[i, 0], out var c)) {
                    found++;
                    log.AppendLine($"  hook 연결: {HookTable[i, 0]} ×{c} → {HookTable[i, 1]}");
                }

            log.Append(found == 0 ? "  (이 씬에 배치된 호출부 없음)" : $"  계 {found}종");
            Debug.Log(log.ToString());
        }
#endif

        private string GroupName() => _bank != null && _bank.mixerGroup != null ? _bank.mixerGroup.name : "없음";

        private static string GroupName(AudioSource source) =>
            source.outputAudioMixerGroup != null ? source.outputAudioMixerGroup.name : "없음";
    }
}
