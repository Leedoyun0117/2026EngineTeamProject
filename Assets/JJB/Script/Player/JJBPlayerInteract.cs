using System;
using JJB.Script.Player.Interface;
using UnityEngine;

namespace JJB.Script.Player
{
    public class JJBPlayerInteract : MonoBehaviour
    {
        [Header("Interact")] [SerializeField] private Transform interactPoint;
        [SerializeField] private LayerMask objectLayer;
        [SerializeField] private float interactSize = 0.5f;
        [SerializeField] private int maxHits = 16;
        
        private Collider2D[] _hitBuffer;
        private ContactFilter2D _contactFilter;
        
        private void Awake()
        {
            _hitBuffer = new Collider2D[Mathf.Max(1, maxHits)];
            _contactFilter = new ContactFilter2D();
            _contactFilter.SetLayerMask(objectLayer);
            _contactFilter.useLayerMask = true;
            _contactFilter.useTriggers = true;
        }

        public void Trigger()
        {
            var target = FindTarget();

            if (target == null)
                return;

            try
            {
                target.Interact(this);
            }
            catch (Exception e)
            {
                Debug.LogError($"Interact failed on {target}: {e.Message}");
            }
        }

        private IInteract FindTarget()
        {
            if (interactPoint == null)
                return null;

            Vector2 origin = interactPoint.position;
            int hitCount = Physics2D.OverlapCircle(origin, interactSize, _contactFilter, _hitBuffer);

            IInteract closestTarget = null;
            float minSqrDistance = float.MaxValue;

            for (int i = 0; i < hitCount; i++)
            {
                Collider2D hit = _hitBuffer[i];
                var target = hit.GetComponentInParent<IInteract>();
                if (target == null)
                    continue;

                float sqrDistance = ((Vector2)hit.bounds.center - origin).sqrMagnitude;
                if (sqrDistance < minSqrDistance)
                {
                    minSqrDistance = sqrDistance;
                    closestTarget = target;
                }
            }

            return closestTarget;
        }

        private void OnDrawGizmos()
        {
            if (interactPoint == null)
                return;

            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(interactPoint.position, interactSize);
        }
    }
}