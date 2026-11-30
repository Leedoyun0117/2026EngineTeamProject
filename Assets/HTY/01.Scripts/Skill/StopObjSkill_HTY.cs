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
        if (_stopObj == null)
            return true;

        return _stopObj == currentTarget.gameObject;
    }

    public void UseSkill()
    {
        if (!CanUse()) return;
        
        GameObject target = _targetSelector._currentTarget.gameObject;
        
        if (_isStop)
        {
            ReSetObject();
            return;
        }

        StopObject(target);
    }

    private void StopObject(GameObject target)
    {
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
            return;
        }



        _stopObj = target;
        target.transform.DOPause();
        ICanMove canMove = target.GetComponent<ICanMove>();
        if (canMove != null)
        {
            canMove.IsStop = true;
        }

        _isStop = true;

        if (_stopObj.TryGetComponent<MovingBlockMotor>(out var mbm))
        {
            mbm.StopMoving();
        }
        if (_stopObj.TryGetComponent(out RotateBlock rB))
        {
            rB.StopObj();
            Debug.Log("멈춤");
        }
        if (_stopObj.transform.parent.parent.gameObject.TryGetComponent(out Guillotine gT))
        {
            gT.transform.DOPause();
        }
    }

    private void ReSetObject()
    {
        if(_otherRb != null)
        {
            _otherRb.bodyType = _saveType;
            _otherRb.linearVelocity = _saveDir;
            _otherRb.angularVelocity = _saveAng;
        }

        if (_stopObj != null)
        {
            _stopObj.transform.DOPlay();
            ICanMove canMove = _stopObj.GetComponent<ICanMove>();
            if (canMove != null)
            {
                canMove.IsStop = false;
            }
            if (_stopObj.TryGetComponent<MovingBlockMotor>(out var mbm))
            {
                mbm.StartMoving();
            }
            if(_stopObj.TryGetComponent(out RotateBlock rB))
            {
                Debug.Log("멈춤X");
                rB.StartObj();
            }
            if(_stopObj.transform.parent.parent.gameObject.TryGetComponent(out Guillotine gT))
            {
                gT.transform.DOPlay();
            }
        }

        _isStop = false;
        _stopObj = null;
        _otherRb = null;
    }

    private bool IsVisible(GameObject target)
    {
        if (target == null) return false;

        Vector3 screenPos = _mainCam.WorldToViewportPoint(target.transform.position);

        return screenPos.z > 0 && screenPos.x >= 0 && screenPos.x <= 1 && screenPos.y >= 0 && screenPos.y <= 1;
    }

    public void Enter()
    {
        _isStop = false;
        _stopObj = null;
        _saveType = RigidbodyType2D.Dynamic;
        _saveDir = Vector2.zero;
        _saveAng = 0;
    }

    public void Exit()
    {
        _saveType = RigidbodyType2D.Dynamic;
        _saveDir = Vector2.zero;
        _saveAng = 0;
    }

    public void UpdateState()
    {
        if (_isStop && _stopObj != null)
        {
            if (!IsVisible(_stopObj))
            {
                ReSetObject();
            }
        }

        if (Keyboard.current.fKey.wasPressedThisFrame)
        {
            UseSkill();
        }

        if (Keyboard.current.rKey.wasPressedThisFrame)
        {
            _targetSelector.TargetDetectAndSelect(CanIf.CanStop);
        }
    }
}