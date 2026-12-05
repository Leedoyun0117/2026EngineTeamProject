using System.Diagnostics;

namespace LDY.StageFix {
    // [FixDbg] 로그. 에디터와 개발 빌드에서만 남고 릴리즈 빌드에서는 호출째 사라진다.
    public static class FixDbg {
        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        public static void Log(string message) => UnityEngine.Debug.Log("[FixDbg] " + message);

        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        public static void Warn(string message) => UnityEngine.Debug.LogWarning("[FixDbg] " + message);
    }
}
