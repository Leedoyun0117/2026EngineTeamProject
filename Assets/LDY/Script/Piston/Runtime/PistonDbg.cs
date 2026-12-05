using System.Diagnostics;

namespace LDY.Piston {
    // 에디터와 개발 빌드에서만 남는 피스톤 진단 로그. 릴리스 빌드에서는 호출과 인자 계산이 통째로 빠진다.
    public static class PistonDbg {
        private const string Tag = "[PistonDbg] ";

        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        public static void Log(string message) => UnityEngine.Debug.Log(Tag + message);

        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        public static void Warn(string message) => UnityEngine.Debug.LogWarning(Tag + message);
    }
}
