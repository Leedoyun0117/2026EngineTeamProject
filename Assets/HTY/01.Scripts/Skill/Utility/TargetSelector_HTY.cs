using System.Collections.Generic;
using System.Linq;
using LDY.StageFix;
using LDY.StageFix.Core;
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

    private CanIf _currentIf;

    private void DetectTargets(CanIf want)
    {
        if(_currentIf != want)
        {
            _targets.Clear();
        }
        _currentIf =want;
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
                if (!_currentTarget.TryGetComponent(out OpacityObj_HTY _))//투명화 블록은 재질을 바꾸지 않는다(점선 테두리로 표시)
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
        DedupeByGroup();
        if( _targets.Count == 0)
        {
            Debug.Log($"사용가능한 오브젝트 없음");
            return;
        }

        // 처음 누르면 가장 가까운 대상, 다시 누르면 다음 대상(예전에는 처음에도 두 번째 대상이 골라졌다).
        if (_currentTarget == null)
            SelectAt(0);
        else
            SelectNextTarget();

        FixDbg.Log("aim " + want + " candidates=" + _targets.Count + " selected=" + (_currentTarget != null ? _currentTarget.name : "none")
            + " group=" + GroupSizeOf(_currentTarget));

    }

    // 이어진 투명화 블록처럼 묶음으로 동작하는 대상은 묶음에서 하나만 후보로 남긴다(칸마다 R을 눌러야 하는 일을 막는다).
    private void DedupeByGroup()
    {
        var keys = new List<int>(_targets.Count);
        int preferred = -1;
        for (int i = 0; i < _targets.Count; i++)
        {
            keys.Add(_targets[i].TryGetComponent(out OpacityObj_HTY block) ? block.GroupId : -1);
            if (_targets[i] == _currentTarget) preferred = i;
        }

        List<int> kept = GroupDedupe.Pick(keys, preferred);
        if (kept.Count == _targets.Count) return;

        var reduced = new List<Transform>(kept.Count);
        foreach (int index in kept) reduced.Add(_targets[index]);
        FixDbg.Log("aim grouped " + _targets.Count + " -> " + reduced.Count);
        _targets.Clear();
        _targets.AddRange(reduced);
    }

    private static int GroupSizeOf(Transform t) =>
        t != null && t.TryGetComponent(out OpacityObj_HTY block) ? block.GroupSize : 1;

    private void SelectAt(int index)
    {
        _currentIndex = index;
        _currentTarget = _targets[index];
        Highlight(_currentTarget);
    }

    // 하얀 외곽선 재질 입히기. 투명화 블록은 제외한다(점선 테두리는 OpacityObj_HTY.SetCue가 그린다).
    private void Highlight(Transform target)
    {
        if (target.TryGetComponent(out OpacityObj_HTY _))
            return;
        if (target.TryGetComponent(out SpriteRenderer sr))
            sr.material = _outLineMat;
    }

    public void ExitTarget()
    {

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

        Highlight(_currentTarget);
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.red;

        Gizmos.DrawWireSphere(transform.position,_detectRange);
    }
}