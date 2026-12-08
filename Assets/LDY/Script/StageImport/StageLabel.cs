using UnityEngine;

namespace LDY.StageImport {
    // Scene 뷰 기즈모로만 그려서 Game 뷰엔 안 나옴. EditorOnly 태그 오브젝트라 빌드 제외
    public sealed class StageLabel : MonoBehaviour {
        [SerializeField] private string text;

        public string Text => text;

        public void SetText(string value) => text = value;

#if UNITY_EDITOR
        private static GUIStyle _style;

        private void OnDrawGizmos() {
            if (UnityEditor.SceneView.currentDrawingSceneView == null || string.IsNullOrEmpty(text)) return;
            _style ??= new GUIStyle(UnityEditor.EditorStyles.whiteBoldLabel) { alignment = TextAnchor.LowerCenter };
            UnityEditor.Handles.Label(transform.position, text, _style);
        }
#endif
    }
}
