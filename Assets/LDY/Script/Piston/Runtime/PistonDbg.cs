using System.Diagnostics;

namespace LDY.Piston {
    // 에디터·개발 빌드 전용 진단 로그. 릴리스에선 호출·인자 계산째 제거
    public static class PistonDbg {
        private const string Tag = "[PistonDbg] ";

        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        public static void Log(string message) => UnityEngine.Debug.Log(Tag + message);

        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        public static void Warn(string message) => UnityEngine.Debug.LogWarning(Tag + message);
    }
}
