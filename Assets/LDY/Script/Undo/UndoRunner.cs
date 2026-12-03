using HTY._01.Scripts.Skill;
using LDY.Audio;
using LDY.Audio.Core;
using LDY.Flow;
using LDY.Hud;
using LDY.Hud.Core;
using LDY.Undo.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace LDY.Script {
    // Z 입력 → 마지막 능력 사용 되돌리기. 런타임에 한 번 만들어 씬을 넘어 남는다(씬·프리팹 수정 없음).
    // 실행 순서를 늦춰(능력 스크립트 뒤) 같은 프레임의 능력 입력이 먼저 기록되게 하고, Z는 한 프레임 미뤄서 처리한다.
    [DefaultExecutionOrder(1000)]
    public sealed class UndoRunner : MonoBehaviour {
        private readonly UndoPressQueue _queue = new UndoPressQueue();
        private SkillManager_HTY _watched;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() {
            UndoService.Ledger.Clear();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create() {
            if (FindFirstObjectByType<UndoRunner>() != null) return;
            var go = new GameObject("[LDY UndoRunner]");
            DontDestroyOnLoad(go);
            go.AddComponent<UndoRunner>();
        }

        private void OnEnable() {
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDisable() {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Unwatch();
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode) {
            if (mode != LoadSceneMode.Single) return;
            UndoService.Ledger.Clear();
            _queue.Reset();
        }

        private void Update() {
            Watch();

            var keyboard = Keyboard.current;
            if (keyboard == null) return;

            var ability = keyboard.cKey.isPressed || keyboard.rKey.wasPressedThisFrame || keyboard.qKey.wasPressedThisFrame ||
                          keyboard.eKey.wasPressedThisFrame || keyboard.fKey.wasPressedThisFrame || keyboard.tabKey.wasPressedThisFrame;
            if (!_queue.Step(keyboard.zKey.wasPressedThisFrame, ability)) return;

            Fire();
        }

        private void Fire() {
            if (!UndoInputGate.Allows(ReadContext())) return;

            var result = UndoService.Ledger.TryUndo();
            if (result.Succeeded) {
                SfxPlayer.Play(UndoSounds.Done);
                return;
            }

            SfxPlayer.Play(UndoSounds.Denied);
            var toasts = FindFirstObjectByType<HudToasts>();
            if (toasts != null) toasts.Push(ToastKind.Warning, UndoMessages.For(result.Denial));
        }

        private static UndoContext ReadContext() {
            var manager = SkillManager_HTY.Instance;
            var gate = manager != null ? manager.GetComponent<PlayerAbilityGate>() : null;
            var flow = SceneFlow.Instance;
            var menu = PauseMenu.Instance;
            var death = FindFirstObjectByType<PlayerDeath>();

            return new UndoContext(
                manager != null,
                gate == null || gate.CanUseAbilities,
                flow == null || flow.InStage, // 흐름 서비스가 없는 씬(테스트 씬)에서는 막지 않는다
                flow != null && flow.IsBusy,
                menu != null && (menu.IsOpen || menu.HoldsRestart),
                death != null && death.IsDying,
                TimeFreeze.IsFrozen || Time.timeScale <= 0f);
        }

        // 능력 매니저는 씬마다 새로 생기므로 바뀌면 다시 구독한다.
        private void Watch() {
            var manager = SkillManager_HTY.Instance;
            if (manager == _watched) return;

            Unwatch();
            _watched = manager;
            if (_watched != null) _watched.SkillChanged += OnSkillChanged;
        }

        private void Unwatch() {
            if (_watched != null) _watched.SkillChanged -= OnSkillChanged;
            _watched = null;
        }

        private static void OnSkillChanged(SkillSo_HTY previous, SkillSo_HTY next) {
            UndoService.Ledger.OnSkillChanged(next != null);
        }
    }

    // 효과음 자리. 새 소리 파일이 생기면 여기 두 줄만 바꾼다(SoundBank 재빌드 필요한 새 SfxKey는 만들지 않았다).
    internal static class UndoSounds {
        public const SfxKey Done = SfxKey.AbilityTab;
        public const SfxKey Denied = SfxKey.MenuMove;
    }
}
