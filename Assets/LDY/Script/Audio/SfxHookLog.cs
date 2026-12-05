using System.Diagnostics;
using Debug = UnityEngine.Debug;

namespace LDY.Audio {
    // 효과음 트리거 연결 진단 [SfxDbg]. 에디터·개발 빌드에서만 남고 릴리스 빌드에서는 호출째 사라진다.
    public static class SfxHookLog {
        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        public static void Connected(string name, string detail) =>
            Debug.Log($"[SfxDbg] hook 연결: {name} ({detail})");

        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        public static void Failed(string name, string reason) =>
            Debug.LogWarning($"[SfxDbg] hook 실패: {name} — {reason}");
    }
}
