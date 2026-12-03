using LDY.Audio;
using LDY.Audio.Core;
using LDY.Flow;
using LDY.Pause.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LDY.Script {
    public enum QuickRestartSound {
        Start,
        Cancel,
        Fire
    }

    // 스테이지 안에서 Backspace를 길게 누르면 현재 스테이지를 다시 시작한다(SceneFlow 재시작 경로 그대로).
    // 스테이지 세션이 있고, 로더가 바쁘지 않고, 일시정지 메뉴가 닫혀 있을 때만 읽는다. 런타임에 한 번 만들어 씬을 넘어 남는다.
    // 누르는 동안의 진행 표시는 씬 전환에 쓰는 Win95 로딩 창(LoadingWindow)을 그대로 쓴다(스치면 취소되고 놓으면 사라진다).
    // 누른 시간에 비례해 막대가 차고, 가득 차면 창은 그대로 둔 채 그 위로 브라운관 TV가 꺼지고(SceneFlow.TryRestartNow),
    // 완전히 꺼진 화면에서 창을 닫고 씬을 다시 연 뒤 TV가 켜진다.
    public sealed class QuickRestart : MonoBehaviour {
        private readonly HoldTracker _hold = new HoldTracker(0.5f);
        private readonly HoldWindowPlan _plan = new HoldWindowPlan();
        private bool _announced;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create() {
            if (FindFirstObjectByType<QuickRestart>() != null) return;
            var go = new GameObject("[LDY QuickRestart]");
            DontDestroyOnLoad(go);
            go.AddComponent<QuickRestart>();
        }

        private void Update() {
            var flow = SceneFlow.Instance;
            var keyboard = Keyboard.current;
            if (flow == null || keyboard == null) {
                _hold.Reset();
                _plan.Release();
                _announced = false;
                return;
            }

            _hold.Seconds = flow.QuickRestartHoldSeconds;
            var menu = PauseMenu.Instance;
            var allowed = flow.InStage && !flow.IsBusy && (menu == null || (!menu.IsOpen && !menu.HoldsRestart));
            var fired = _hold.Tick(keyboard.backspaceKey.isPressed, allowed, Time.unscaledDeltaTime);

            if (fired) {
                Fire(flow);
                return;
            }

            var holding = _hold.Holding;
            if (holding && !_announced) PlaySound(QuickRestartSound.Start);
            if (!holding && _announced) PlaySound(QuickRestartSound.Cancel);
            _announced = holding;
            ApplyWindow(flow, holding);
        }

        private void Fire(SceneFlow flow) {
            PlaySound(QuickRestartSound.Fire);
            _announced = false;
            var wasOpen = _plan.IsOpen;
            _plan.Release();
            // 창이 떠 있었으면 가득 찬 막대 그대로 로더가 맡는다(TV가 꺼진 뒤 로더가 닫는다). 안 떠 있었으면 TV만 꺼진다.
            if (flow.TryRestartNow(wasOpen ? 1f : 0f)) return;
            if (wasOpen && !flow.IsBusy) HideWindow(flow);
        }

        private void ApplyWindow(SceneFlow flow, bool holding) {
            var window = flow.Loading;
            if (window == null) return;

            switch (_plan.Next(holding, _hold.HeldSeconds, flow.QuickRestartShowDelaySeconds)) {
                case HoldWindowAction.Open:
                    window.Show(flow.RestartCaption, _hold.Progress);
                    break;
                case HoldWindowAction.Update:
                    window.SetProgress(_hold.Progress);
                    break;
                case HoldWindowAction.Close:
                    // 로더가 바쁘면 그 창은 로더 것이다(사망 재시작 등). 닫지 않는다.
                    if (!flow.IsBusy) window.Hide();
                    break;
            }
        }

        private static void HideWindow(SceneFlow flow) {
            if (flow.Loading != null) flow.Loading.Hide();
        }

        // 효과음 훅. 누르기 시작/취소는 조용히 두고, 재시작이 발동하는 순간만 재시작 소리.
        private static void PlaySound(QuickRestartSound sound) {
            if (sound == QuickRestartSound.Fire) SfxPlayer.Play(SfxKey.Restart);
        }
    }
}
