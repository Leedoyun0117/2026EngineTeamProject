using HTY._01.Scripts.Skill;
using JJB.Script.Player.Interface;
using UnityEngine;

namespace JJB.Script.Player
{
    public class JJBPlayerAbsorb : MonoBehaviour
    {
        [Header("Absorb")][SerializeField] private Transform absorbPoint;
        [SerializeField] private LayerMask absorbLayer;
        [SerializeField] private float absorbSize = 0.5f;

        private JJBPlayerGimmick _playerGimmick;

        private void Awake()
        {
            _playerGimmick = GetComponent<JJBPlayerGimmick>();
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
            if (absorbPoint == null)
                return;

            var hits = Physics2D.OverlapCircleAll(
                absorbPoint.position,
                absorbSize,
                absorbLayer
            );

            foreach (var hit in hits)
            {
                if (!hit.gameObject.activeInHierarchy)
                    continue;

                var components = hit.GetComponentsInParent<MonoBehaviour>();

                var isAbsorb = false;

                foreach (var component in components)
                    if (component is IAbsorbable)
                    {
                        isAbsorb = true;
                        break;
                    }

                if (!isAbsorb)
                    continue;

                var provider = hit.GetComponentInParent<GimmickSkillProvider>();

                if (provider == null || provider.SkillData == null || !provider.gameObject.activeInHierarchy)
                    continue;

                var manager = SkillManager_HTY.Instance;

                if (manager == null)
                    return;

                if (!manager.ChangeSkillState(provider.SkillData))
                    return;

                if (!_playerGimmick.TryAbsorb(provider.SkillData))
                    return;

                provider.gameObject.SetActive(false);
                Destroy(provider.gameObject);
                return;
            }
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
