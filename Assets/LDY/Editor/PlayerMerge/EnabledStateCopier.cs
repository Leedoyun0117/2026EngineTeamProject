using UnityEngine;

namespace LDY.Script {
    // 컴포넌트의 켜짐/꺼짐(m_Enabled)을 옮긴다. SerializedValueCopier는 NextVisible만 돌아 이 값을 옮기지 못한다.
    // 그래서 AddComponent로 새로 붙은 컴포넌트는 원본이 꺼져 있어도 켜진 채로 남았다(Player Light, FixedJoint2D).
    internal static class EnabledStateCopier {
        // 바꿨으면 true. 켜짐/꺼짐이 없는 컴포넌트(Transform, Rigidbody2D 등)는 건너뛴다.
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
