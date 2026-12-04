using HTY._01.Scripts.Skill;
using JJB.Script.Player;
using UnityEngine;
using UnityEngine.InputSystem;

public class DragSkill_HTY : MonoBehaviour, ISkill_HTY
{
    private FixedJoint2D _joint;
    private bool _canDrag;
    public float _detectRange { get; private set; } = 0.7f;
    private GameObject _dragObj;

    public SkillSo_HTY _skillSO { get; set; }
    public SkillState _skillState { get; set; }
    private JJBPlayerJump _groundCheck;

    private float _saveMass;

    public void Init()
    {
        _groundCheck = GetComponentInParent<JJBPlayerJump>();
        _joint = GetComponentInParent<FixedJoint2D>();
        _joint.enabled = false;
        _skillState = SkillState.Drag;
        _skillSO = SkillManager_HTY.Instance._stateToSoDict[_skillState];
    }

    public bool CanUse() => _canDrag && _groundCheck.IsGrounded;

    public bool BoxPosCheck(GameObject dragBox)
    {
        float offset1 = dragBox.transform.localScale.x / 2;
        float offset2 = transform.localScale.x /2;

        return Mathf.Abs(transform.position.x - dragBox.transform.position.x) +0.1f > offset1 + offset2;
    }

    public void UseSkill()
    {
        if (!CanUse()) return;
        float nearRange = float.MaxValue;
        
        Collider2D[] _rbColl = Physics2D.OverlapCircleAll(transform.position, _detectRange);
        Collider2D nearColl = _rbColl[0];


        foreach (Collider2D coll in _rbColl)
        {
            if (coll.TryGetComponent(out DragObj Obj))
            {
                float collRange = Vector2.Distance(transform.position, coll.transform.position);

                if (collRange < nearRange)
                {
                    nearRange = collRange;
                    nearColl = coll;
                }
            }
        }

        if (!BoxPosCheck(nearColl.gameObject))
        {
            Debug.Log("수치 못넘음 즉, 상하 중 하나일것 이상한 위치임");
            return;
        }

        if (nearColl.gameObject.TryGetComponent(out DragObj drag))
        {
            _joint.connectedBody = drag._rb;
            _joint.enabled = true;
            _dragObj = drag.gameObject;
            _canDrag = false;
            _saveMass = drag._rb.mass;
            drag._rb.mass = 25;
        }
        else
        {
            return;
        }


    }

    public void Enter()
    {
        _joint.connectedBody = null;
        _joint.enabled = false;
        _dragObj = null;
        _canDrag = true;
        _saveMass = 25;
    }

    public void Exit()
    {
        if (_dragObj == null) return;

        if (_dragObj.TryGetComponent(out DragObj Obj))
        {
            _joint.connectedBody = null;
            _joint.enabled = false;
            _dragObj = null;
            _canDrag = false;
            Obj._rb.mass = _saveMass;
            Obj._rb.linearVelocity = Vector2.zero;
        }
    }

    public void UpdateState()
    {
        if(Keyboard.current.cKey.isPressed)
            UseSkill();
        else
        {
            if (_dragObj == null) return;

            if (_dragObj.TryGetComponent(out DragObj Obj))
            {
                _joint.connectedBody = null;
                _joint.enabled = false;
                _dragObj = null;
                _canDrag = true;
                Obj._rb.mass = _saveMass;
                Obj._rb.linearVelocity = Vector2.zero;
            }
        }
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, _detectRange);
    }
}