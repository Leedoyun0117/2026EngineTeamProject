using UnityEngine;

namespace LDY.Hud.Adapters {
    // 연결 실패한 포트는 null로 두고 사유 1회 로그
    public static class HudPortFactory {
        public static HudPorts Create(GameObject player, Object context) {
            var ability = new HtySkillAbilitySource();
            var absorb = JjbAbsorbTargetSource.TryCreate(player, out var absorbReason);
            if (absorb == null)
                Warn("absorb", absorbReason, context);

            var control = MovementControlTargetSource.TryCreate(player, out var controlReason);
            if (control == null)
                Warn("control", controlReason, context);

            var stopped = HtyStoppedObjectsSource.TryCreate();
            if (stopped == null)
                Warn("stopped", HtyStoppedObjectsSource.MissingReason, context);

            var acquire = new AbilityAcquireSource(ability, absorb);
            return new HudPorts(ability, absorb, control, new PlayerInputLockSource(player), stopped, acquire);
        }

        private static void Warn(string port, string reason, Object context) =>
            HudWarnings.Once("port:" + port + ":" + reason, $"{port} 포트 연결 안 됨 - {reason}. 이 HUD 요소는 꺼진다", context);
    }
}
