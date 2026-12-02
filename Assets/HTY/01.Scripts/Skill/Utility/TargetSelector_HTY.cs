using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class TargetSelector_HTY : MonoBehaviour
{
    [Header("Detection")]
    [SerializeField] private float _detectRange = 5f;

    private readonly List<Transform> _targets = new();

    private int _currentIndex = -1;
    public Transform _currentTarget;

    public Material _originMat;
    public Material _outLineMat;

    public void TargetDetectAndSelect(CanIf want)
    {
        DetectTargets(want);
    }

    private void DetectTargets(CanIf want)
    {
        Debug.Log($"받은 요청{want}");
        _targets.RemoveAll(t => t == null);//파괴된 타겟 정리
        Collider2D[] colliders = Physics2D.OverlapCircleAll(transform.position,_detectRange);

        foreach (Collider2D col in colliders)//탐색
        {
            if (col.TryGetComponent(out Object_HTY obj)) 
            {
                if(obj._myCan == want)
                {
                    Transform target = col.transform;

                    if (target == transform) continue;

                    if (!_targets.Contains(target))//타겟이 리스트미리 있는지 확인
                        _targets.Add(target);
                }
            } 
        }


        List<Collider2D> collList=colliders.ToList();
        List<Transform> _nulltargets = new List<Transform>();

        foreach (var tran in _targets)//탐색
        {
            Collider2D collT = tran.GetComponent<Collider2D>();
            if (!collList.Contains(collT))
            {
                _nulltargets.Add(tran);
            }//타겟이 리스트미리 있는지 확인
        }

        foreach (var tran in _nulltargets)
        {
            if (_currentTarget != null && _currentTarget == tran)
            {
                _currentTarget.GetComponent<SpriteRenderer>().material = _originMat;
                _currentTarget = null;
                _targets.Remove(tran);
            }
        }

        _targets.Sort((a, b) =>//정렬
        {
            float distanceA = (a.position - transform.position).sqrMagnitude;

            float distanceB = (b.position - transform.position).sqrMagnitude;

            return distanceA.CompareTo(distanceB);
        });
        if( _targets.Count == 0)
        {
            Debug.Log($"사용가능한 오브젝트 없음");
            return;
        }

        if(_currentTarget == null)
        {
            _currentTarget = _targets[0];
        }
        Debug.Log(_currentTarget);

        SelectNextTarget();

    }

    public void ExitTarget()
    {
        if (_currentTarget == null) return;

        if (_currentTarget.TryGetComponent(out SpriteRenderer sr))
            sr.material = _originMat;

        _currentTarget = null;
    }

    private void SelectNextTarget()
    {
        if (_targets.Count == 0)
        {
            _currentIndex = -1;
            _currentTarget = null;
            return;
        }
        int targetIndex = _targets.IndexOf(_currentTarget);

        _currentIndex = targetIndex >= 0? (targetIndex + 1) % _targets.Count:0;

        if (_currentTarget != null)
            ExitTarget();

        _currentTarget = _targets[_currentIndex];

        if (_currentTarget.TryGetComponent(out SpriteRenderer sr))
            sr.material = _outLineMat;
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.red;

        Gizmos.DrawWireSphere(transform.position,_detectRange);
    }
}