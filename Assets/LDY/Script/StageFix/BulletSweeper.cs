using LDY.StageFix.Core;
using UnityEngine;

namespace LDY.StageFix {
    // 포탄이 반드시 사라지게 한다. 유리·바닥·벽 같은 고체에 닿으면 사라지고, 화면 안에 들어왔다가 밖으로 나가도 사라진다.
    // (대포가 화면 위쪽 밖에 있어서 포탄이 화면 밖에서 태어나므로, 한 번 화면 안에 들어온 뒤의 이탈만 센다. 너무 오래 산 포탄도 정리.)
    // 포탄 프리팹(Bullet_CD)에 붙인다. 포탄 본체(HES Bullet)는 고치지 않는다.
    public sealed class BulletSweeper : MonoBehaviour {
        private const float GlassProbeRadius = 0.16f;

        [SerializeField, Min(0f)] private float maxAge = BulletLifeRule.DefaultMaxAge;
        [SerializeField, Min(0f)] private float viewMargin = 0.1f;

        private Camera _camera;
        private float _age;
        private bool _everVisible;

        private void Update() {
            _age += Time.deltaTime;
            if (_camera == null)
                _camera = Camera.main;

            var visible = true;
            if (_camera != null) {
                var view = _camera.WorldToViewportPoint(transform.position);
                visible = view.z > 0f && view.x >= -viewMargin && view.x <= 1f + viewMargin
                    && view.y >= -viewMargin && view.y <= 1f + viewMargin;
            }

            if (visible)
                _everVisible = true;

            if (BulletLifeRule.ShouldDespawn(_everVisible, visible, _age, maxAge))
                Despawn(_everVisible && !visible ? "left-screen" : "max-age");
        }

        // 포탄 본체(HES Bullet)는 바닥 감지(OverlapCircle, 반지름 0.13)가 먼저 걸리면 유리를 깨기 전에 자신만 지울 수 있다.
        // 그 틈에 유리가 안 깨지고 포탄만 사라지는 일이 없게, 가까운 유리는 여기서도 확실히 깬다.
        private void FixedUpdate() {
            var hits = Physics2D.OverlapCircleAll(transform.position, GlassProbeRadius);
            foreach (var hit in hits)
                if (hit != null && hit.CompareTag(GlassChainWatcher.GlassTag))
                    Destroy(hit.gameObject);
        }

        private void OnTriggerEnter2D(Collider2D other) {
            if (other == null)
                return;

            var isPlayer = other.CompareTag("Player") || other.GetComponentInParent<JJB.Script.Player.JJBPlayerMovement>() != null;
            var isBullet = other.GetComponentInParent<BulletSweeper>() != null;
            if (BulletLifeRule.DestroysOnHit(other.isTrigger, isPlayer, isBullet))
                Despawn("hit " + other.name);
        }

        private void Despawn(string reason) {
            FixDbg.Log("bullet despawn (" + reason + ") at " + transform.position.ToString("0.0"));
            Destroy(gameObject);
        }
    }
}
