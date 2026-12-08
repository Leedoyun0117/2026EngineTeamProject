using LDY.Flow;
using UnityEngine;

namespace LDY.Ending {
    // SceneFlow 엔딩 진입점(IEndingEntry) 구현: 크레딧 후 선택 화면 복귀
    // 스위치 꺼짐·설정 없음이면 기본 동작으로 넘김. 내용이 비었거나 시작 실패면 false →
    // SceneFlow가 선택 화면 복귀로 폴백
    internal sealed class CreditsEnding : IEndingEntry {
        private readonly SceneFlow _flow;
        private readonly ReturnToSelectEnding _fallback;

        public CreditsEnding(SceneFlow flow) {
            _flow = flow;
            _fallback = new ReturnToSelectEnding(flow);
        }

        public bool Enter(string clearedStageId, float delaySeconds) {
            var settings = EndingSettings.Load();
            if (settings == null) {
                Debug.LogWarning("[Credits] Resources/" + EndingSettings.ResourcePath +
                                 " 이 없어 크레딧 없이 선택 화면으로 간다. LDY/Ending/Create Ending Assets 실행 필요");
                return _fallback.Enter(clearedStageId, delaySeconds);
            }

            if (!settings.enabled) return _fallback.Enter(clearedStageId, delaySeconds);
            return CreditsRoll.Begin(_flow, settings, delaySeconds, false) != null;
        }
    }

    // 자가 등록 방식 - 이 폴더를 지우면 등록이 빠지고 SceneFlow는 기본 동작으로 돌아감
    internal static class CreditsInstaller {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install() => EndingEntries.Factory = flow => new CreditsEnding(flow);
    }

    // 에디터 Preview 메뉴용. 기록 안 건드림, enabled와 무관하게 재생
    public static class CreditsPreview {
        public static bool IsPlaying => CreditsRoll.Current != null;

        public static bool Play() {
            if (!Application.isPlaying) return false;
            if (CreditsRoll.Current != null) {
                Debug.LogWarning("[Credits] 이미 재생 중이다.");
                return false;
            }

            var settings = EndingSettings.Load();
            if (settings == null) {
                Debug.LogWarning("[Credits] Resources/" + EndingSettings.ResourcePath +
                                 " 이 없다. LDY/Ending/Create Ending Assets 를 먼저 실행한다.");
                return false;
            }

            return CreditsRoll.Begin(SceneFlow.Instance, settings, 0f, true) != null;
        }
    }
}
