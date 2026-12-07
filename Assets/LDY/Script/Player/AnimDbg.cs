using System.Diagnostics;

namespace LDY.Script {
    // 에디터·개발 빌드 전용. 릴리스에선 호출째(인자 계산까지) 제거
    public static class AnimDbg {
        // 콘솔 시끄러우면 끄기
        public static bool Enabled = true;

        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        public static void Log(string message, UnityEngine.Object context = null) {
            if (Enabled)
                UnityEngine.Debug.Log("[AnimDbg] " + message, context);
        }
    }
}
