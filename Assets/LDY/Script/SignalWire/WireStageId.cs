using LDY.Flow;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LDY.SignalWire {
    // 씬이 어느 스테이지인지 알아낸다(제외 규칙이 스테이지 id로 걸리기 때문).
    // 카탈로그의 씬 경로 → StageRoot 순으로 찾고, 못 찾으면 null(모든 스테이지 규칙만 적용된다).
    public static class WireStageId {
        public static string Resolve(Scene scene, FlowSettings settings) {
            var catalog = settings != null ? settings.catalog : null;
            if (catalog != null)
                foreach (var entry in catalog.Entries)
                    if (!entry.UsesSubRoot && !string.IsNullOrEmpty(entry.scenePath) && entry.scenePath == scene.path)
                        return entry.id;

            if (StageRoot.Current != null && StageRoot.Current.gameObject.scene == scene) return StageRoot.Current.StageId;
            return null;
        }

        public static string Resolve(Scene scene) => Resolve(scene, Resources.Load<FlowSettings>(FlowSettings.ResourcePath));
    }
}
