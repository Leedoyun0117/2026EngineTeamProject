using System;
using System.Collections.Generic;
using System.Text;

namespace LDY.Hud.Core {
    // F키 상호작용 안내의 문구 표. 대상 컴포넌트의 타입 이름(상속 사슬)으로 찾는다. 새 대상은 여기 한 줄만 더한다.
    // 표에 없으면 일반 문구("상호작용")를 쓴다. 팀원 타입 이름은 코드에서 확인된 것만 넣는다.
    public readonly struct InteractVerb {
        public InteractVerb(string typeName, string idle, string holding) {
            TypeName = typeName;
            Idle = idle;
            Holding = holding;
        }

        public string TypeName { get; }
        public string Idle { get; }     // 범위 안에 있을 때(아직 안 잡음)
        public string Holding { get; }  // 이미 잡고 있을 때(null이면 일반 "놓기")
    }

    public static class InteractVerbTable {
        public const string Fallback = "상호작용";
        public const string HoldingFallback = "놓기";

        // IInteract 구현은 지금 RopeInteractable 하나뿐이다(레버·버튼·상자는 아직 코드에 없음).
        // 생기면 예: new InteractVerb("LeverInteractable", "레버 당기기", null), new InteractVerb("BoxInteractable", "상자 밀기", "놓기")
        public static readonly IReadOnlyList<InteractVerb> Entries = new[] {
            new InteractVerb("RopeInteractable", "로프 잡기", "놓기"),
            new InteractVerb("HorizontalLockSwitch", "스위치 누르기", "놓기")
        };

        // typeNames는 가장 구체적인 타입부터 기반 타입 순서.
        public static string Resolve(IReadOnlyList<string> typeNames, bool holding, IReadOnlyList<InteractVerb> table = null) {
            table = table ?? Entries;
            if (typeNames != null) {
                foreach (var typeName in typeNames) {
                    foreach (var entry in table) {
                        if (entry.TypeName != typeName)
                            continue;
                        return holding ? entry.Holding ?? HoldingFallback : entry.Idle ?? Fallback;
                    }
                }
            }

            return holding ? HoldingFallback : Fallback;
        }
    }

    public readonly struct InteractSnapshot {
        public InteractSnapshot(bool inStage, bool inputLocked, bool menuOpen, bool busy, bool frozen, bool hasTarget,
            bool holding) {
            InStage = inStage;
            InputLocked = inputLocked;
            MenuOpen = menuOpen;
            Busy = busy;
            Frozen = frozen;
            HasTarget = hasTarget;
            Holding = holding;
        }

        public bool InStage { get; }
        public bool InputLocked { get; }  // 컷씬·사망 잠금
        public bool MenuOpen { get; }     // ESC 메뉴
        public bool Busy { get; }         // 씬 전환·스테이지 종료 연출
        public bool Frozen { get; }       // TimeFreeze(Alt 등)
        public bool HasTarget { get; }    // 상호작용 범위 안에 대상이 있다
        public bool Holding { get; }      // 줄을 잡고 있다
    }

    public static class InteractPromptRules {
        // 잡고 있으면 대상이 범위를 벗어나도 "놓기"는 보인다. 잠금·메뉴·연출·정지 중에는 항상 숨긴다.
        public static bool ShouldShow(InteractSnapshot s) {
            if (!s.InStage || s.InputLocked || s.MenuOpen || s.Busy || s.Frozen)
                return false;
            return s.Holding || s.HasTarget;
        }
    }

    // 능력 흡수 말풍선과 F 말풍선이 같은 자리에 겹치면 흡수가 제자리, F가 그 위로 올라간다. 좌표 단위는 캔버스 픽셀(말풍선 아래 가운데 기준).
    public static class PromptStacker {
        public static float ResolveY(float promptX, float promptY, float promptWidth, float promptHeight, bool absorbVisible,
            float absorbX, float absorbY, float absorbWidth, float absorbHeight, float gap) {
            if (!absorbVisible)
                return promptY;

            var horizontal = Math.Abs(promptX - absorbX) < (promptWidth + absorbWidth) * 0.5f;
            var vertical = promptY < absorbY + absorbHeight + gap && promptY + promptHeight + gap > absorbY;
            return horizontal && vertical ? absorbY + absorbHeight + gap : promptY;
        }
    }

    // 숫자만 고정폭(TMP mspace)으로 감싼다. 구두점(: .)은 원래 폭을 써서 "00:11.2"가 벌어져 보이지 않으면서, 숫자가 바뀌어도 전체 폭은 일정하다.
    public static class MonoDigits {
        public static string Wrap(string text, string cell) {
            if (string.IsNullOrEmpty(text))
                return text ?? string.Empty;

            var open = "<mspace=" + cell + ">";
            const string close = "</mspace>";
            var sb = new StringBuilder(text.Length + 24);
            var inRun = false;
            foreach (var c in text) {
                var digit = c >= '0' && c <= '9';
                if (digit && !inRun) {
                    sb.Append(open);
                    inRun = true;
                }
                else if (!digit && inRun) {
                    sb.Append(close);
                    inRun = false;
                }

                sb.Append(c);
            }

            if (inRun)
                sb.Append(close);
            return sb.ToString();
        }
    }
}
