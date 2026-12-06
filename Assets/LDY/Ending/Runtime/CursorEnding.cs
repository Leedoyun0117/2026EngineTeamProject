using LDY.Flow;
using UnityEngine;

namespace LDY.Ending {
    // SceneFlow의 엔딩 진입 지점(IEndingEntry)에 끼우는 구현. 스위치가 꺼졌거나 설정이 없으면 기본 동작(선택 화면 복귀)에 넘긴다.
    // false를 돌려주거나 예외를 던지면 SceneFlow가 선택 화면 복귀로 폴백한다.
    internal sealed class CursorEnding : IEndingEntry {
        private readonly SceneFlow _flow;
        private readonly ReturnToSelectEnding _fallback;

        public CursorEnding(SceneFlow flow) {
            _flow = flow;
            _fallback = new ReturnToSelectEnding(flow);
        }

        public bool Enter(string clearedStageId, float delaySeconds) {
            var settings = EndingSettings.Load();
            if (settings == null) {
                Debug.LogWarning("[Ending] Resources/" + EndingSettings.ResourcePath +
                                 " 이 없어 엔딩 없이 선택 화면으로 간다. LDY/Ending/Create Ending Assets 실행 필요");
                return _fallback.Enter(clearedStageId, delaySeconds);
            }

            if (!settings.enabled) return _fallback.Enter(clearedStageId, delaySeconds);
            return EndingDirector.Begin(_flow, settings, delaySeconds, false) != null;
        }
    }

    // 스스로 SceneFlow에 등록한다. 이 폴더를 지우면 등록이 사라지고 SceneFlow는 기본 동작으로 돌아간다.
    internal static class EndingInstaller {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install() => EndingEntries.Factory = flow => new CursorEnding(flow);
    }

    // 에디터 Preview 메뉴용 공개 창구. 기록은 건드리지 않는다. 스위치(enabled)와 무관하게 재생한다.
    public static class EndingPreview {
        public static bool IsPlaying => EndingDirector.Current != null;

        public static bool Play() {
            if (!Application.isPlaying) return false;
            if (EndingDirector.Current != null) {
                Debug.LogWarning("[Ending] 이미 재생 중이다.");
                return false;
            }

            var settings = EndingSettings.Load();
            if (settings == null) {
                Debug.LogWarning("[Ending] Resources/" + EndingSettings.ResourcePath +
                                 " 이 없다. LDY/Ending/Create Ending Assets 를 먼저 실행한다.");
                return false;
            }

            return EndingDirector.Begin(SceneFlow.Instance, settings, 0f, true) != null;
        }
    }
}
