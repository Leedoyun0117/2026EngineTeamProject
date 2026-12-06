using LDY.Ending;
using UnityEditor;
using UnityEngine;

namespace LDY.EndingEditor {
    // LDY/Ending 메뉴. 순서: Create Ending Assets(처음 한 번, 이후엔 빈 칸 채우기) → Play 중 Play Credits Preview → 필요하면 Reset Ending Seen.
    internal static class EndingMenu {
        private const string Root = "LDY/Ending/";

        [MenuItem(Root + "Create Ending Assets", false, 0)]
        private static void CreateAssets() => EndingAssetBuilder.Run();

        [MenuItem(Root + "Play Credits Preview", false, 20)]
        private static void PlayPreview() {
            if (!CreditsPreview.Play())
                Debug.LogWarning("[Credits] Preview를 시작하지 못했다(위 로그 참고).");
        }

        [MenuItem(Root + "Play Credits Preview", true)]
        private static bool PlayPreviewValidate() => EditorApplication.isPlaying && !CreditsPreview.IsPlaying;

        [MenuItem(Root + "Reset Ending Seen", false, 40)]
        private static void ResetSeen() {
            var was = EndingSeen.Value;
            EndingSeen.Reset();
            Debug.Log($"[Credits] PlayerPrefs '{EndingSeen.Key}' 지움(이전 값: {(was ? "봄" : "안 봄")}).");
        }
    }
}
