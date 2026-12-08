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

    // 스테이지 중 Backspace 길게 누르면 재시작(SceneFlow 재시작 경로 그대로)
    // 스테이지 세션 있음 + 로더 안 바쁨 + 일시정지 메뉴 닫힘일 때만. 런타임 1회 생성 + 씬 유지
    // 진행 표시는 씬 전환용 Win95 로딩 창(LoadingWindow) 재사용(스치면 취소, 놓으면 사라짐)
    // 가득 차면 창은 둔 채 그 위로 TV 꺼짐(SceneFlow.TryRestartNow),
    // 완전히 꺼진 화면에서 창 닫고 씬 재로드 후 TV 켜짐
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
            // 창이 떠 있었으면 가득 찬 막대 그대로 로더에 넘김(TV 꺼진 뒤 로더가 닫음). 아니면 TV만 꺼짐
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
                    // 로더가 바쁘면 그 창은 로더 소유(사망 재시작 등). 닫지 않음
                    if (!flow.IsBusy) window.Hide();
                    break;
            }
        }

        private static void HideWindow(SceneFlow flow) {
            if (flow.Loading != null) flow.Loading.Hide();
        }

        // 시작/취소는 무음, 발동 순간만 재시작 소리
        private static void PlaySound(QuickRestartSound sound) {
            if (sound == QuickRestartSound.Fire) SfxPlayer.Play(SfxKey.Restart);
        }
    }
}
