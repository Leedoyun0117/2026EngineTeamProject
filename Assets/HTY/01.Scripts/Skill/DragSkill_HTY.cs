using HTY._01.Scripts.Skill;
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

    private float _saveMass;

    public void Init()
    {
        _joint = GetComponentInParent<FixedJoint2D>();
        _joint.enabled = false;
        _skillState = SkillState.Drag;
        _skillSO = SkillManager_HTY.Instance._stateToSoDict[_skillState];
    }

    public bool CanUse() => _canDrag;

    public void UseSkill()
    {
        if (!CanUse()) return;

        Collider2D[] _rbColl = Physics2D.OverlapCircleAll(transform.position, _detectRange);

        foreach (Collider2D coll in _rbColl)
        {
            if (coll.TryGetComponent(out DragObj Obj))
            {
                _joint.connectedBody = Obj._rb;
                _joint.enabled = true;
                _dragObj = Obj.gameObject;
                _canDrag = false;
                _saveMass = Obj._rb.mass;
                Obj._rb.mass = 25;
                break;
            }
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