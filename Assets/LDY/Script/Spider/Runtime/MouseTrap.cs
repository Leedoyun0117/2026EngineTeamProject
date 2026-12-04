using LDY.Audio;
using LDY.Audio.Core;
using LDY.Death;
using LDY.PlayerLocate;
using UnityEngine;

namespace LDY.Spider {
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class MouseTrap : MonoBehaviour {
        private const string PlayerTag = PrimaryPlayerLocator.Tag;

        [SerializeField] private TrapSettings settings;
        [SerializeField] private MouseTrapView view;

        private readonly TrapState _state = new TrapState();

        public bool IsArmed => _state.Phase == TrapPhase.Armed;

        private void Awake() {
            var body = GetComponent<Rigidbody2D>();
            body.mass = settings.RestMass;
            body.gravityScale = settings.GravityScale;
            body.freezeRotation = true;
        }

        private void OnTriggerEnter2D(Collider2D other) {
            if (other.CompareTag(PlayerTag)) {
                Resolve(_state.PlayerTouched(), other, null, null);
                return;
            }

            // 바늘 콜라이더는 다리(ISeverable) 아래에 있고 다리도 거미 루트(ITrapVictim) 아래라서, 다리를 먼저 찾아야 한다.
            var severable = other.GetComponentInParent<ISeverable>();
            if (severable != null) {
                Resolve(_state.NeedleTouched(), null, severable, null);
                return;
            }

            // 이미 죽었거나 도망 중인 거미에 닿으면 곰덫은 작동하지 않고 그대로 남는다.
            var victim = other.GetComponentInParent<ITrapVictim>();
            if (victim != null && victim.CanBeCrushed)
                Resolve(_state.BodyTouched(), null, null, victim);
        }

        // 곰덫 소리는 여기서만 낸다. 한 번 작동하면 TrapState가 이후 접촉을 None으로 막아 중복 재생이 없다.
        private void Resolve(TrapOutcome outcome, Collider2D player, ISeverable target, ITrapVictim victim) {
            if (outcome == TrapOutcome.None)
                return;

            view.PlaySnap();
            SfxPlayer.Play(SfxKey.BearTrap);
            switch (outcome) {
                case TrapOutcome.KillPlayer:
                    PlayerKill.Request(player, DeathCause.Trap, transform.position.x);
                    break;
                case TrapOutcome.SeverLeg:
                    target.Sever();
                    break;
                case TrapOutcome.KillSpider:
                    victim.Crush();
                    break;
            }
        }
    }
}
