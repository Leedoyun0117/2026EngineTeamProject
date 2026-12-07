using System.Collections.Generic;
using LDY.Flow;
using LDY.StageSelect;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LDY.Ending {
    // Space / Enter / 마우스 왼쪽. 길게 누름 판정은 SkipHold 담당
    internal static class CreditsSkipInput {
        public static bool Pressed() {
            var keyboard = Keyboard.current;
            if (keyboard != null &&
                (keyboard.spaceKey.isPressed || keyboard.enterKey.isPressed || keyboard.numpadEnterKey.isPressed))
                return true;
            var mouse = Mouse.current;
            return mouse != null && mouse.leftButton.isPressed;
        }
    }

    // 크레딧 동안 게임 정지 + 입력 차단, 끝나면 저장값으로 원복(중복 호출해도 1회만)
    // - 플레이어 입력: ClearTransitionSignals 켜 두면 ClearTransitionInputLock이 PlayerInputLock으로 잠금
    // - 일시정지·재시작: 클리어 시 SceneFlow가 세션 종료(InStage=false) + 클리어 확정해서 이미 막혀 있음
    // - 시간: timeScale 0. 로더가 다음 씬 열 때 1로 복구. 연출은 unscaled로 진행
    // - OS 포인터: 정책이 Update에서 켜도 LateUpdate에서 다시 숨김. 끝나면 원래 값으로 돌리고 정책에 넘김
    // - 선택 화면 키 입력(선택 화면에서 Preview 시): StageSelectInput을 잠시 꺼서 스킵용 Enter가 스테이지 실행으로 새지 않게
    internal sealed class CreditsGameLock {
        private readonly List<Behaviour> _disabled = new List<Behaviour>();
        private bool _held;
        private bool _ownsSignal;
        private float _savedTimeScale = 1f;
        private bool _savedPointer = true;

        public void Acquire() {
            if (_held) return;
            _held = true;
            _savedTimeScale = Time.timeScale;
            _savedPointer = UnityEngine.Cursor.visible;
            if (!ClearTransitionSignals.Active) {
                ClearTransitionSignals.Set(true);
                _ownsSignal = true;
            }

            Time.timeScale = 0f;
            foreach (var input in Object.FindObjectsByType<StageSelectInput>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
                if (!input.enabled) continue;
                input.enabled = false;
                _disabled.Add(input);
            }
        }

        public void HoldPointerHidden() {
            if (_held && UnityEngine.Cursor.visible) UnityEngine.Cursor.visible = false;
        }

        public void Release() {
            if (!_held) return;
            _held = false;
            if (_ownsSignal) ClearTransitionSignals.Set(false);
            _ownsSignal = false;
            // 로더가 이미 1로 돌렸으면 그대로 둠
            if (Time.timeScale == 0f) Time.timeScale = _savedTimeScale;
            UnityEngine.Cursor.visible = _savedPointer;
            foreach (var behaviour in _disabled)
                if (behaviour != null) behaviour.enabled = true;
            _disabled.Clear();
        }
    }

    // PlayerPrefs 키 하나만 사용(진행 기록 파일과 별개)
    public static class EndingSeen {
        public const string Key = "LDY_EndingSeen";

        public static bool Value => PlayerPrefs.GetInt(Key, 0) == 1;

        public static void Mark() {
            PlayerPrefs.SetInt(Key, 1);
            PlayerPrefs.Save();
        }

        public static void Reset() {
            PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.Save();
        }
    }

    // 흐름 서비스 없을 때(Preview)는 FlowSettings에서 직접 읽음
    internal static class CreditsSkin {
        public static UiSkin Find(SceneFlow flow) {
            if (flow != null && flow.Skin != null) return flow.Skin;
            var settings = Resources.Load<FlowSettings>(FlowSettings.ResourcePath);
            return settings != null ? settings.skin : null;
        }
    }
}
