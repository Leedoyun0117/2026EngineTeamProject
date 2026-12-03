using LDY.Flow;
using LDY.Flow.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace LDY.Crt {
    // 런타임에 스스로 생기는 드라이버. 씬·프리팹을 건드리지 않는다.
    // 하는 일: F4 on/off, 지금 챕터 판별(SceneFlow.CurrentStageId의 월드 번호), 색감을 부드럽게 섞어 두기.
    public sealed class CrtRuntime : MonoBehaviour {
        public const Key ToggleKey = Key.F4;

        private static CrtRuntime _instance;
        private CrtGrade _grade = CrtGrade.Neutral;

        public static CrtGrade Grade => _instance != null ? _instance._grade : CrtGrade.Neutral;
        public static int Chapter { get; private set; }

        // 렌더러 피처가 매 프레임 묻는다. 꺼짐/제외 씬이면 패스를 아예 만들지 않는다.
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
            // 개발용 토글. 릴리스 빌드에서는 F4로 CRT를 끄고 켤 수 없다.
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

        // 스테이지 밖(선택 화면 등)이면 0.
        private static int CurrentChapter() {
            var flow = SceneFlow.Instance;
            var id = flow != null ? flow.CurrentStageId : null;
            return StageNaming.TryParse(id, out var world, out _) ? world : 0;
        }
    }
}
