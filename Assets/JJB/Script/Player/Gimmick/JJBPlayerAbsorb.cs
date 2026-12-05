using HTY._01.Scripts.Skill;
using JJB.Script.Player.Interface;
using UnityEngine;

namespace JJB.Script.Player
{
    public class JJBPlayerAbsorb : MonoBehaviour
    {
        [Header("Absorb")]
        [SerializeField] private Transform absorbPoint;
        [SerializeField] private LayerMask absorbLayer;
        [SerializeField] private float absorbSize = 0.5f;
        [SerializeField] private int maxHits = 16;
        
        private JJBPlayerGimmick _playerGimmick;
        private Collider2D[] _hitBuffer;
        private ContactFilter2D _contactFilter;

        private void Awake()
        {
            _playerGimmick = GetComponent<JJBPlayerGimmick>();
            _hitBuffer = new Collider2D[Mathf.Max(1, maxHits)];
            _contactFilter = new ContactFilter2D();
            _contactFilter.SetLayerMask(absorbLayer);
            _contactFilter.useLayerMask = true;
            _contactFilter.useTriggers = true;
        }

        public void Trigger()
        {
            if (_playerGimmick == null)
                return;

            if (SkillManager_HTY.Instance != null && SkillManager_HTY.Instance.CurrentSkill != null)
                return;

            if (_playerGimmick.HasGimmick)
            {
                EjectGimmick();
                return;
            }

            TryAbsorbGimmick();
        }

        private void TryAbsorbGimmick()
        {
            var provider = FindClosestProvider();
            if (provider == null)
                return;

            var manager = SkillManager_HTY.Instance;
            if (manager == null)
                return;

            if (!manager.ChangeSkillState(provider.SkillData))
                return;

            if (!_playerGimmick.TryAbsorb(provider.SkillData))
                return;

            provider.gameObject.SetActive(false);
            Destroy(provider.gameObject);
        }
        
        private GimmickSkillProvider FindClosestProvider()
        {
            if (absorbPoint == null)
                return null;

            Vector2 origin = absorbPoint.position;
            int hitCount = Physics2D.OverlapCircle(origin, absorbSize, _contactFilter, _hitBuffer);

            GimmickSkillProvider closestProvider = null;
            float minSqrDistance = float.MaxValue;

            for (int i = 0; i < hitCount; i++)
            {
                Collider2D hit = _hitBuffer[i];
                if (!hit.gameObject.activeInHierarchy)
                    continue;

                if (hit.GetComponentInParent<IAbsorbable>() == null)
                    continue;

                var provider = hit.GetComponentInParent<GimmickSkillProvider>();
                if (provider == null || provider.SkillData == null || !provider.gameObject.activeInHierarchy)
                    continue;

                float sqrDistance = ((Vector2)hit.bounds.center - origin).sqrMagnitude;
                if (sqrDistance < minSqrDistance)
                {
                    minSqrDistance = sqrDistance;
                    closestProvider = provider;
                }
            }

            return closestProvider;
        }

        private void EjectGimmick()
        {
            var manager = SkillManager_HTY.Instance;

            if (manager == null)
                return;

            manager.SkillDrop();

            _playerGimmick.ReleaseGimmick();
        }


        private void OnDrawGizmos()
        {
            if (absorbPoint == null)
                return;

            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(absorbPoint.position, absorbSize);
        }
    }
}
