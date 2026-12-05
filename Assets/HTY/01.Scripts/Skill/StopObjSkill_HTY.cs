using DG.Tweening;
using HES.Script.Object;
using HTY._01.Scripts.Skill;
using JJB.Script;
using JJB.Script.MovingBlock;
using UnityEngine;
using UnityEngine.InputSystem;

public class StopObjSkill_HTY : MonoBehaviour, ISkill_HTY
{
    private TargetSelector_HTY _targetSelector;
    private Camera _mainCam;

    private bool _isStop = false;
    private GameObject _stopObj;

    public SkillSo_HTY _skillSO { get; set; }
    public SkillState _skillState { get; set; }

    [Header("리지드 설정")]
    private Rigidbody2D _otherRb;
    private RigidbodyType2D _saveType;
    private Vector2 _saveDir;
    private float _saveAng;

    public void Init()
    {
        _mainCam = Camera.main;
        _targetSelector = GetComponentInParent<TargetSelector_HTY>();
        _skillState = SkillState.TimeStop;
        _skillSO = SkillManager_HTY.Instance._stateToSoDict[_skillState];
    }

    public bool CanUse()
    {
        if (_targetSelector == null)
            return false;
        Transform currentTarget = _targetSelector._currentTarget;

        if (currentTarget == null)
            return false;

        return true;
    }

    public void UseSkill()
    {
        if (_targetSelector == null) return;

        // 기획서: 고정한 물체에 다시 사용하면 풀린다. 멈춘 직후엔 선택이 비어 있으므로(StopObject가 ExitTarget을 부름)
        // 선택이 없거나 멈춘 대상과 같으면 R 없이 바로 푼다. 다른 대상이 선택돼 있으면 아래에서 새 대상을 고정한다.
        Transform selected = _targetSelector._currentTarget;
        if (_isStop && (selected == null || selected.gameObject == _stopObj))
        {
            ReSetObject(_stopObj);
            return;
        }

        if (!CanUse()) return;

        GameObject target = selected.gameObject;

        StopObject(target);
    }

    private void StopObject(GameObject target)
    {
        // 고정은 한 번에 하나. 새 대상을 고정하면 이전 대상은 바로 푼다.
        if (_isStop)
        {
            ReSetObject(_stopObj);
        }

        Rigidbody2D rb = target.GetComponent<Rigidbody2D>();

        if (rb != null)
        {
            _otherRb = rb;
            _saveDir = rb.linearVelocity;
            _saveAng = rb.angularVelocity;
            _saveType = rb.bodyType;
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
            rb.bodyType = RigidbodyType2D.Kinematic;
        }

        _stopObj = target;

        // 신호로 사라지는 벽(StopBlack_HTY)도 다른 대상과 똑같이 고정한다. 고정된 동안은 버튼 신호가 와도 사라지지 않는다.
        if (target.TryGetComponent(out StopBlack_HTY stopBlack))
            stopBlack.Hold();
        target.transform.DOPause();

        ICanMove canMove = target.GetComponent<ICanMove>();
        if (canMove != null)
        {
            canMove.IsStop = true;
        }

        _isStop = true;

        if (target.TryGetComponent(out MovingBlockMotor mbm))
        {
            mbm.StopMoving();
        }
        else if (target.TryGetComponent(out RotateBlock rB))
        {
            rB.StopObj();
            Debug.Log("멈춤");
        }
        else if (target.transform.parent != null && target.transform.parent.parent != null)
        {
            if (target.transform.parent.parent.gameObject.TryGetComponent(out Guillotine gT))
            {
                gT.transform.DOPause();
            }
        }

        _targetSelector.ExitTarget();
    }

    // 해제 경로(같은 대상 재사용, 화면 이탈, 능력 해제, 새 대상 고정)는 전부 여기로 온다.
    private void ReSetObject(GameObject target)
    {
        // 고정한 대상이 파괴됐으면 되돌릴 것이 없으니 상태만 정리한다.
        if (target == null)
        {
            ClearStop();
            return;
        }

        // 비활성이어도 컴포넌트에는 접근할 수 있으므로 그대로 복원한다(다시 켜졌을 때 멈춰 있지 않게).
        Rigidbody2D targetRb = target.GetComponent<Rigidbody2D>();
        if (targetRb != null)
        {
            targetRb.bodyType = _saveType;
            targetRb.linearVelocity = _saveDir;
            targetRb.angularVelocity = _saveAng;
        }

        target.transform.DOPlay();

        ICanMove canMove = target.GetComponent<ICanMove>();
        if (canMove != null)
        {
            canMove.IsStop = false;
        }

        if (target.TryGetComponent<MovingBlockMotor>(out var mbm))
        {
            mbm.StartMoving();
        }
        if (target.TryGetComponent(out RotateBlock rB))
        {
            Debug.Log("멈춤X");
            rB.StartObj();
        }

        if (target.transform.parent != null && target.transform.parent.parent != null)
        {
            if (target.transform.parent.parent.gameObject.TryGetComponent(out Guillotine gT))
            {
                gT.transform.DOPlay();
            }
        }
        // 고정이 풀리면 그때의 신호 상태를 따른다(버튼이 이미 눌렸다면 지금 사라진다).
        if (target.TryGetComponent(out StopBlack_HTY stopB))
            stopB.Release();

        if (_stopObj == target)
        {
            ClearStop();
        }

        _targetSelector.ExitTarget();
    }

    private void ClearStop()
    {
        _isStop = false;
        _stopObj = null;
        if (_otherRb != null)
        {
            _otherRb = null;
            _saveType = RigidbodyType2D.Dynamic;
            _saveDir = Vector2.zero;
            _saveAng = 0;
        }
        
    }

    private bool IsVisible(GameObject target)
    {
        if (target == null) return false;

        Vector3 screenPos = _mainCam.WorldToViewportPoint(target.transform.position);

        return screenPos.z > 0 && screenPos.x >= 0 && screenPos.x <= 1 && screenPos.y >= 0 && screenPos.y <= 1;
    }

    public void Enter()
    {
        if (_isStop)
        {
            ReSetObject(_stopObj);
        }
        ClearStop();
    }

    public void Exit()
    {
        // 능력을 해제하면 고정한 물체도 푼다.
        if (_isStop)
        {
            ReSetObject(_stopObj);
        }
        _targetSelector.ExitTarget();
        ClearStop();
    }

    public void UpdateState()
    {
        if (_isStop)
        {
            // 고정한 벽(StopBlack_HTY)은 크고 멀리 있어도 화면 이탈로 풀지 않는다. 능력을 해제하거나 다시 쓸 때만 푼다.
            bool keepOffScreen = _stopObj != null && _stopObj.GetComponent<StopBlack_HTY>() != null;
            if (_stopObj == null || (!keepOffScreen && !IsVisible(_stopObj)))
            {
                ReSetObject(_stopObj);
            }
        }

        if (Keyboard.current.cKey.wasPressedThisFrame)
        {
            UseSkill();
        }

        if (Keyboard.current.rKey.wasPressedThisFrame)
        {
            _targetSelector.TargetDetectAndSelect(CanIf.CanStop);
        }
    }
}