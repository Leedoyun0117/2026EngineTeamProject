using LDY.Audio;
using LDY.Audio.Core;
using LDY.Death;
using LDY.PlayerLocate;
using UnityEngine;

namespace LDY.Spider {
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class MouseTrap : MonoBehaviour {
        private const string PlayerTag = PrimaryPlayerLocator.Tag;

        // DragSkill_HTY가 폭 1 상자를 가정해서 조절 값 아님(바꾸지 말 것)
        public const float DragSolidWidth = 1f;

        // 이 시간 유지 → FadeSeconds 동안 흐려짐 → 삭제. 흐려지기 시작할 때 콜라이더 전부 끔
        public const float VanishDelaySeconds = 1.0f;
        public const float VanishFadeSeconds = 0.4f;

        [SerializeField] private TrapSettings settings;
        [SerializeField] private MouseTrapView view;

        private readonly TrapState _state = new TrapState();
        private Rigidbody2D _body;
        private Collider2D _trigger;
        private bool _vanishing;

        public bool IsArmed => _state.Phase == TrapPhase.Armed;

        private void Awake() {
            var body = GetComponent<Rigidbody2D>();
            _body = body;
            body.mass = settings.RestMass;
            body.gravityScale = settings.GravityScale;
            body.freezeRotation = true;
            foreach (var candidate in GetComponents<Collider2D>()) {
                if (!candidate.isTrigger)
                    continue;

                _trigger = candidate;
                break;
            }

            FitColliders();
        }

        // 프리팹·씬 값 무관하게 실행 시 콜라이더 폭 결정(에셋 저장 없이 씬 곰덫·버튼 생성 곰덫 모두 적용)
        // solid: 태영 BoxPosCheck가 대상 폭을 localScale.x(=1)로 가정해서 폭 1이어야 맞닿은 채 잡힘
        // 트리거(공격 범위): 가운데만. 높이·y는 프리팹 값 유지(벌집 판정이 트리거 윗면을 씀)
        private void FitColliders() {
            BoxCollider2D solid = null;
            foreach (var box in GetComponents<BoxCollider2D>()) {
                if (box.isTrigger || box == _trigger)
                    continue;
                solid = box;
                break;
            }

            if (solid != null) {
                solid.size = new Vector2(DragSolidWidth, solid.size.y);
                solid.offset = new Vector2(0f, solid.offset.y);
            }

            if (_trigger is BoxCollider2D hazard) {
                hazard.size = new Vector2(settings.HazardWidth, hazard.size.y);
                hazard.offset = new Vector2(0f, hazard.offset.y);
            }

            SpiderDbg.Log($"곰덫 '{name}' 콜라이더: solid 폭 {(solid != null ? solid.size.x.ToString("0.###") : "없음")}, " +
                          $"공격 범위(트리거) 폭 {(_trigger is BoxCollider2D h ? h.size.x.ToString("0.###") : "없음")}");
        }

        // 트리거 콜백은 Rigidbody2D 단위라 상대가 넓은 solid(폭 1)에만 닿아도 호출됨
        // 공격 범위는 좁은 트리거뿐이어야 해서 트리거와 실제로 겹친 상대만 처리
        private bool InHazard(Collider2D other) {
            if (_trigger == null || other == null)
                return true;
            var d = _trigger.Distance(other);
            return d.isValid && d.distance <= 0f;
        }

        private void OnTriggerEnter2D(Collider2D other) {
            if (!InHazard(other)) {
                SpiderDbg.Log($"곰덫 solid에만 닿음(공격 범위 밖, 무시): '{other.name}'");
                return;
            }

            if (other.CompareTag(PlayerTag)) {
                Resolve(_state.PlayerTouched(), other, null, null);
                return;
            }

            // 바늘 콜라이더 → 다리(ISeverable) → 거미 루트(ITrapVictim) 계층이라 다리를 먼저 찾아야 함
            var severable = other.GetComponentInParent<ISeverable>();
            if (severable != null) {
                Resolve(_state.NeedleTouched(), null, severable, null);
                return;
            }

            TryCrushVictim(other);
        }

        // 벌집처럼 '아래 끝이 윗면까지 내려와야' 부서지는 대상은 첫 접촉 때 거절될 수 있어서 Stay에서도 재확인
        private void OnTriggerStay2D(Collider2D other) {
            if (other.CompareTag(PlayerTag) || other.GetComponentInParent<ISeverable>() != null || !InHazard(other))
                return;

            TryCrushVictim(other);
        }

        // 이미 죽었거나 도망 중인 거미면 미작동, 곰덫 유지
        private void TryCrushVictim(Collider2D other) {
            var victim = other.GetComponentInParent<ITrapVictim>();
            if (victim != null && victim.CanBeCrushed && victim.AcceptsTrap(_trigger))
                Resolve(_state.BodyTouched(), null, null, victim);
        }

        // 곰덫 소리는 여기서만. 작동 후엔 TrapState가 이후 접촉을 None으로 막아 중복 재생 없음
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

            if (!_vanishing) {
                _vanishing = true;
                StartCoroutine(Vanish());
            }
        }

        // TrapSpawnButton 재생성 규칙은 그대로(작동한 곰덫은 원래도 자리 막기에 안 셈)
        // 잡고 있는 중이면(DragSkill_HTY가 잡는 동안 Kinematic) 숨긴 채 놓을 때까지 대기 후 삭제
        // 바로 지우면 DragSkill_HTY 잡은 대상 참조가 파괴된 오브젝트가 돼서 놓을 때 _canDrag 복구를 건너뜀
        private System.Collections.IEnumerator Vanish() {
            yield return new WaitForSeconds(VanishDelaySeconds);

            // 밟힘·드래그·트리거 전부 차단. 콜라이더 꺼지면 바닥 뚫고 떨어지지 않게 중력·속도 정지
            foreach (var c in GetComponentsInChildren<Collider2D>(true))
                c.enabled = false;
            if (_body != null) {
                _body.gravityScale = 0f;
                _body.linearVelocity = Vector2.zero;
            }

            var renderers = GetComponentsInChildren<SpriteRenderer>(true);
            var colors = new Color[renderers.Length];
            for (var i = 0; i < renderers.Length; i++)
                colors[i] = renderers[i].color;

            for (var t = 0f; t < VanishFadeSeconds; t += Time.deltaTime) {
                SetAlpha(renderers, colors, 1f - t / VanishFadeSeconds);
                yield return null;
            }

            SetAlpha(renderers, colors, 0f);
            while (_body != null && _body.bodyType == RigidbodyType2D.Kinematic)
                yield return null;

            SpiderDbg.Log($"곰덫 '{name}' 작동 후 사라짐");
            Destroy(gameObject);
        }

        private static void SetAlpha(SpriteRenderer[] renderers, Color[] colors, float alpha) {
            for (var i = 0; i < renderers.Length; i++) {
                if (renderers[i] == null)
                    continue;
                var c = colors[i];
                c.a *= alpha;
                renderers[i].color = c;
            }
        }
    }
}
