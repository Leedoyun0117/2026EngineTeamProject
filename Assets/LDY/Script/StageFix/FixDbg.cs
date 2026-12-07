using System.Diagnostics;

namespace LDY.StageFix {
    // 에디터·개발 빌드 전용. 릴리스에선 호출째 제거
    public static class FixDbg {
        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        public static void Log(string message) => UnityEngine.Debug.Log("[FixDbg] " + message);

        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        public static void Warn(string message) => UnityEngine.Debug.LogWarning("[FixDbg] " + message);
    }
}
