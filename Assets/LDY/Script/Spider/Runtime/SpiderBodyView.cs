using UnityEngine;

namespace LDY.Spider {
    public sealed class SpiderBodyView : MonoBehaviour {
        [SerializeField] private SpriteRenderer bodyRenderer;
        [SerializeField] private Sprite idleSprite;
        [SerializeField] private Sprite glitchSprite;
        [SerializeField] private Sprite hurtSpriteA;
        [SerializeField] private Sprite hurtSpriteB;
        // 죽음 그림(그림 필요). 비어 있으면 기존 스프라이트를 그대로 두고 컨트롤러가 흐리게 만든다.
        [SerializeField] private Sprite deathSprite;

        private SpiderSettings _settings;
        private GlitchClock _idleGlitch;
        private GlitchClock _fleeGlitch;
        private Vector3 _basePosition;
        private float _time;
        private BoxCollider2D _hitbox;
        private Vector2 _hitboxOffset;

        public void Initialize(SpiderSettings settings) {
            _settings = settings;
            _idleGlitch = new GlitchClock(settings.GlitchInterval, settings.GlitchDuration);
            _fleeGlitch = new GlitchClock(settings.FleeGlitchInterval, settings.FleeGlitchDuration);
            _basePosition = transform.localPosition;
        }

        // 곰덫이 몸에 닿는 것을 받는 트리거. 프리팹에는 몸 콜라이더가 없어서 코드로 만든다.
        // Ignore Raycast 레이어라 조명 Linecast 같은 레이캐스트에는 걸리지 않고, 물리 충돌 행렬은 전부 켜져 있어 곰덫과는 닿는다.
        public Collider2D CreateHitbox() {
            var sprite = idleSprite != null ? idleSprite : bodyRenderer.sprite;
            var hitbox = new GameObject("BodyHit") { layer = 2 };
            hitbox.transform.SetParent(transform, false);
            var box = hitbox.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = sprite.bounds.size;
            box.offset = sprite.bounds.center;
            _hitbox = box;
            _hitboxOffset = box.offset;
            return box;
        }

        // 몸 그림을 facing 쪽(-1/1)으로 돌린다. 곰덫용 몸 히트박스도 같이 좌우로 옮긴다. 다리(IK)는 월드 좌표라 건드리지 않는다.
        public void Face(int facing) {
            var flip = BodyFacing.FlipX(facing, BodyFacing.ArtFacesRight);
            bodyRenderer.flipX = flip;
            if (_hitbox != null)
                _hitbox.offset = new Vector2(flip ? -_hitboxOffset.x : _hitboxOffset.x, _hitboxOffset.y);
        }

        // 죽음 그림이 있으면 바꾸고 true. 없으면 false(호출한 쪽이 흐리게 만든다).
        public bool ShowDeath() {
            if (deathSprite == null)
                return false;

            bodyRenderer.sprite = deathSprite;
            return true;
        }

        public void Tick(float deltaTime, Vector2 offset, float leanDegrees, SpiderState state, float stateElapsed) {
            _time += deltaTime;
            _idleGlitch.Tick(deltaTime);
            _fleeGlitch.Tick(deltaTime);
            var bob = BodyBob.Offset(_time, _settings.BobAmplitude, _settings.BobPeriod);
            transform.localPosition = _basePosition + new Vector3(offset.x, bob + offset.y, 0f);
            transform.localRotation = Quaternion.Euler(0f, 0f, leanDegrees);
            bodyRenderer.sprite = SpriteFor(BodyFaceRule.Pick(state, stateElapsed, _idleGlitch.IsGlitching,
                _fleeGlitch.IsGlitching, _settings.HurtFrameTime));
        }

        private Sprite SpriteFor(BodyFace face) {
            switch (face) {
                case BodyFace.Glitch: return glitchSprite;
                case BodyFace.HurtA: return hurtSpriteA != null ? hurtSpriteA : idleSprite;
                case BodyFace.HurtB: return hurtSpriteB != null ? hurtSpriteB : idleSprite;
                default: return idleSprite;
            }
        }
    }
}
