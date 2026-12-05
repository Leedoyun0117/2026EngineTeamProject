using System.Diagnostics;

namespace LDY.Script {
    // [AnimDbg] 로그. 에디터와 개발 빌드에서만 남고 릴리즈 빌드에서는 호출째(인자 계산까지) 사라진다.
    public static class AnimDbg {
        // 콘솔이 시끄러우면 끈다.
        public static bool Enabled = true;

        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        public static void Log(string message, UnityEngine.Object context = null) {
            if (Enabled)
                UnityEngine.Debug.Log("[AnimDbg] " + message, context);
        }
    }
}
