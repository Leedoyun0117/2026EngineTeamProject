using LDY.Flow;
using UnityEngine;

namespace LDY.Ending {
    // SceneFlow의 엔딩 진입 지점(IEndingEntry)에 끼우는 구현: 크레딧을 흘린 뒤 선택 화면으로 돌아간다.
    // 스위치가 꺼졌거나 설정이 없으면 기본 동작(선택 화면 복귀)에 넘긴다. 크레딧 내용이 비었거나 시작하지 못하면 false →
    // SceneFlow가 선택 화면 복귀로 폴백한다.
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

    // 스스로 SceneFlow에 등록한다. 이 폴더를 지우면 등록이 사라지고 SceneFlow는 기본 동작으로 돌아간다.
    internal static class CreditsInstaller {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install() => EndingEntries.Factory = flow => new CreditsEnding(flow);
    }

    // 에디터 Preview 메뉴용 공개 창구. 기록은 건드리지 않는다. 스위치(enabled)와 무관하게 재생한다.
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
