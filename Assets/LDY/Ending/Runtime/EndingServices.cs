using System.Collections.Generic;
using LDY.Flow;
using LDY.PlayerLocate;
using LDY.StageSelect;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LDY.Ending {
    // 건너뛰기 입력: Space / Enter / 마우스 왼쪽. 길게 누르는 판정은 Core(SkipHold)가 한다.
    internal static class EndingSkipInput {
        public static bool Pressed() {
            var keyboard = Keyboard.current;
            if (keyboard != null &&
                (keyboard.spaceKey.isPressed || keyboard.enterKey.isPressed || keyboard.numpadEnterKey.isPressed))
                return true;
            var mouse = Mouse.current;
            return mouse != null && mouse.leftButton.isPressed;
        }
    }

    // 엔딩 동안 게임을 멈추고 입력을 막는다. 끝나면 받아 둔 값으로 되돌린다(두 번 불러도 한 번만).
    // - 플레이어 입력: ClearTransitionSignals(클리어 연출 신호)를 켜 두면 ClearTransitionInputLock이 PlayerInputLock으로 잠근다.
    // - 일시정지·재시작: 클리어 시 SceneFlow가 세션을 끝내고(InStage=false) 이번 시도를 클리어로 확정해 이미 막혀 있다.
    // - 시간: timeScale 0(장면 정지). 로더가 다음 씬을 열 때 1로 되돌린다. 연출은 unscaled 시간으로 흐른다.
    // - OS 포인터: 매 프레임 숨긴다(포인터 정책이 Update에서 켜도 LateUpdate에서 다시 끈다). 끝나면 원래 값으로 되돌리고 정책이 이어받는다.
    // - 선택 화면 키 입력(Preview를 선택 화면에서 틀 때): StageSelectInput을 잠시 꺼서 건너뛰기 Enter가 스테이지 실행으로 새지 않게 한다.
    internal sealed class EndingGameLock {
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
            // 로더가 이미 1로 되돌렸으면 건드리지 않는다.
            if (Time.timeScale == 0f) Time.timeScale = _savedTimeScale;
            UnityEngine.Cursor.visible = _savedPointer;
            foreach (var behaviour in _disabled)
                if (behaviour != null) behaviour.enabled = true;
            _disabled.Clear();
        }
    }

    // 엔딩 시청 여부. PlayerPrefs 한 키에만 쓴다(진행 기록 파일과 무관).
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

    // 진행 기록은 읽기만 한다.
    internal static class EndingRecords {
        // 카탈로그의 (숨기지 않은) 스테이지 중 클리어한 수. 흐름 서비스가 없으면 0.
        public static int ClearedCount(SceneFlow flow) {
            if (flow == null || flow.Progress == null || flow.Catalog == null) return 0;
            var model = flow.Progress.Model;
            var count = 0;
            foreach (var entry in flow.Catalog.Entries)
                if (entry != null && !entry.IsHidden && !string.IsNullOrEmpty(entry.id) && model.IsCleared(entry.id))
                    count++;
            return count;
        }
    }

    // 엔딩에 쓸 그림을 고른다. 설정에 지정한 것이 먼저, 없으면 지금 씬에서 찾는다.
    internal static class EndingSprites {
        public static UiSkin Skin(SceneFlow flow) {
            if (flow != null && flow.Skin != null) return flow.Skin;
            var settings = Resources.Load<FlowSettings>(FlowSettings.ResourcePath);
            return settings != null ? settings.skin : null;
        }

        // 설정 → 씬의 목표(StageGoal) 그림 → UiSkin exe 아이콘
        public static Sprite FileIcon(EndingSettings settings, UiSkin skin) {
            if (settings.fileIcon != null) return settings.fileIcon;
            var goal = Object.FindAnyObjectByType<StageGoal>(FindObjectsInactive.Include);
            var renderer = goal != null ? goal.GetComponentInChildren<SpriteRenderer>(true) : null;
            if (renderer != null && renderer.sprite != null) return renderer.sprite;
            return skin != null ? skin.exe : null;
        }

        // 설정 → 지금 플레이어의 그림 → 대체 그림(모두 없으면 null: 흰 네모로 그린다)
        public static Sprite Character(EndingSettings settings) {
            if (settings.characterSprite != null) return settings.characterSprite;
            var player = PrimaryPlayerLocator.Find();
            var renderer = player != null ? player.GetComponentInChildren<SpriteRenderer>() : null;
            return renderer != null && renderer.sprite != null ? renderer.sprite : settings.fallbackCharacter;
        }
    }
}
