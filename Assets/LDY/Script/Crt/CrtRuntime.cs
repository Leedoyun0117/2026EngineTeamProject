using LDY.Flow;
using LDY.Flow.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace LDY.Crt {
    // 런타임 자가 생성 드라이버, 씬·프리팹 수정 없음
    // F4 on/off, 현재 챕터 판별(CurrentStageId 월드 번호), 색감 블렌딩
    public sealed class CrtRuntime : MonoBehaviour {
        public const Key ToggleKey = Key.F4;

        private static CrtRuntime _instance;
        private CrtGrade _grade = CrtGrade.Neutral;

        public static CrtGrade Grade => _instance != null ? _instance._grade : CrtGrade.Neutral;
        public static int Chapter { get; private set; }

        // 렌더러 피처가 매 프레임 조회. 꺼짐/제외 씬이면 패스 자체를 안 만듦
        public static bool ShouldRender(CrtSettings settings) =>
            settings != null && settings.Enabled && !settings.IsExcluded(SceneManager.GetActiveScene().name);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() {
            _instance = null;
            Chapter = 0;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install() {
            if (_instance != null) return;
            var go = new GameObject("[LDY Crt]") { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<CrtRuntime>();
        }

        private void Update() {
            var settings = CrtSettings.Shared;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            // 개발용 토글 - 릴리스 빌드에선 F4 비활성
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard[ToggleKey].wasPressedThisFrame) {
                CrtSettings.RuntimeOff = settings.Enabled;
                Debug.Log("[Crt] " + (settings.Enabled ? "켬" : "끔"));
            }
#endif

            Chapter = CurrentChapter();
            var target = settings.GradeEnabled ? settings.GradeForChapter(Chapter) : CrtGrade.Neutral;
            var blend = settings.GradeBlendSeconds;
            var t = blend <= 0f ? 1f : 1f - Mathf.Exp(-4f * Time.unscaledDeltaTime / blend);
            _grade = CrtGrade.Lerp(_grade, target, t);
        }

        // 스테이지 밖(선택 화면 등)이면 0
        private static int CurrentChapter() {
            var flow = SceneFlow.Instance;
            var id = flow != null ? flow.CurrentStageId : null;
            return StageNaming.TryParse(id, out var world, out _) ? world : 0;
        }
    }
}
