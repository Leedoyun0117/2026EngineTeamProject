using UnityEngine;

namespace LDY.Script {
    // m_Enabled 복사 전용. SerializedValueCopier는 NextVisible만 돌아서 이 값을 못 옮김
    // 그 탓에 AddComponent로 붙은 컴포넌트가 원본이 꺼져 있어도 켜진 채 남던 문제 있었음(Player Light, FixedJoint2D)
    internal static class EnabledStateCopier {
        // 켜짐/꺼짐 없는 컴포넌트(Transform, Rigidbody2D 등)는 스킵. 변경 시 true
        public static bool Copy(Component source, Component target, string label, MergeLog log, bool apply = true) {
            if (!TryGet(source, out var wanted) || !TryGet(target, out var current) || wanted == current)
                return false;

            if (apply)
                Set(target, wanted);
            log.Changed.Add($"{label}.enabled: {current} -> {wanted}");
            return true;
        }

        private static bool TryGet(Component component, out bool enabled) {
            switch (component) {
                case Behaviour behaviour:
                    enabled = behaviour.enabled;
                    return true;
                case Renderer renderer:
                    enabled = renderer.enabled;
                    return true;
                case Collider collider:
                    enabled = collider.enabled;
                    return true;
                default:
                    enabled = false;
                    return false;
            }
        }

        private static void Set(Component component, bool enabled) {
            switch (component) {
                case Behaviour behaviour:
                    behaviour.enabled = enabled;
                    break;
                case Renderer renderer:
                    renderer.enabled = enabled;
                    break;
                case Collider collider:
                    collider.enabled = enabled;
                    break;
            }
        }
    }
}
