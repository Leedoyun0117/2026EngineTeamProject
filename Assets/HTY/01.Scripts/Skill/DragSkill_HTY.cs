using HTY._01.Scripts.Skill;
using JJB.Script.Player;
using LDY.Script;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// 상자 이동은 물리 스텝(FixedUpdate)에서 HeldBoxDrive가 한다. 이동 코드(JJBPlayer.FixedUpdate → Drive, 기본 순서 0)가
// 플레이어 속도를 정한 뒤에 돌도록 실행 순서를 늦춘다(LDY DragAssist 10000보다는 먼저).
[DefaultExecutionOrder(9000)]
public class DragSkill_HTY : MonoBehaviour, ISkill_HTY
{
    private bool _canDrag;
    public float _detectRange { get; private set; } = 0.7f;
    private DragObj _dragObj;

    public SkillSo_HTY _skillSO { get; set; }
    public SkillState _skillState { get; set; }
    private JJBPlayerJump _groundCheck;
    private JJBPlayerMovement _movement;
    private Rigidbody2D _playerRb;
    private Collider2D _playerCollider;
    private Collider2D _boxCollider;

    private float _lockedScaleX;
    private float _grabOffsetX;

    private readonly HeldBoxDrive _drive = new HeldBoxDrive();
    private static readonly List<Collider2D> _attachedBuffer = new List<Collider2D>();
    private readonly Collider2D[] _overlapBuffer = new Collider2D[8];
    private ContactFilter2D _wallFilter;

    // 지금 잡고 있는 상자(없으면 null). HUD 등이 읽는다.
    public GameObject HeldObject => _dragObj != null ? _dragObj.gameObject : null;

    public void Init()
    {
        _groundCheck = GetComponentInParent<JJBPlayerJump>();
        _movement = GetComponentInParent<JJBPlayerMovement>();
        _playerRb = GetComponentInParent<Rigidbody2D>();
        _playerCollider = _playerRb.GetComponent<Collider2D>();

        if (_playerRb.TryGetComponent(out FixedJoint2D joint))
            joint.enabled = false;

        _skillState = SkillState.Drag;
        _skillSO = SkillManager_HTY.Instance._stateToSoDict[_skillState];

        _wallFilter = new ContactFilter2D();
        _wallFilter.useTriggers = false;
        _wallFilter.SetLayerMask(Physics2D.GetLayerCollisionMask(_playerRb.gameObject.layer));
    }

    public bool CanUse() => _canDrag && (_groundCheck == null || _groundCheck.IsGrounded);

    public bool BoxPosCheck(Collider2D boxColl)
    {
        Bounds pBounds = _playerCollider.bounds;
        Bounds bBounds = boxColl.bounds;

        float overlapY = Mathf.Min(pBounds.max.y, bBounds.max.y) - Mathf.Max(pBounds.min.y, bBounds.min.y);
        if (overlapY < 0.15f) return false;

        float minDistX = pBounds.extents.x + bBounds.extents.x - 0.05f;
        return Mathf.Abs(pBounds.center.x - bBounds.center.x) >= minDistX;
    }

    public void UseSkill()
    {
        if (!CanUse()) return;
        float nearRange = float.MaxValue;

        Collider2D[] _rbColl = Physics2D.OverlapCircleAll(transform.position, _detectRange);
        if (_rbColl.Length == 0) return;

        Collider2D nearColl = null;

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

        if (nearColl == null) return;
        // 곰덫처럼 트리거(공격 범위)와 solid가 같이 붙은 대상은 solid로 판정한다.
        nearColl = SolidOf(nearColl);
        if (!BoxPosCheck(nearColl)) return;

        if (nearColl.gameObject.TryGetComponent(out DragObj drag) && drag._rb != null)
        {
            float dirToBox = Mathf.Sign(drag._rb.position.x - _playerRb.position.x);
            float minSafeDist = _playerCollider.bounds.extents.x + nearColl.bounds.extents.x + DragTuning.GrabGap;
            float currentDist = Mathf.Abs(drag._rb.position.x - _playerRb.position.x);
            float targetOffsetX = Mathf.Max(currentDist, minSafeDist) * dirToBox;

            // 정해진 간격 자리가 벽에 파묻히면(상자 뒤가 바로 벽) 지금 거리를 간격으로 쓴다. 지금 자리도 파묻혀 있을 때만 잡지 않는다.
            Vector2 shift = new Vector2(_playerRb.position.x + targetOffsetX - drag._rb.position.x, 0f);
            Vector2 targetBoxCenter = (Vector2)nearColl.bounds.center + shift;
            if (IsBoxOverlappingWall(nearColl, drag._rb, targetBoxCenter))
            {
                targetOffsetX = currentDist * dirToBox;
                if (IsBoxOverlappingWall(nearColl, drag._rb, nearColl.bounds.center)) return;
            }

            _dragObj = drag;
            _boxCollider = nearColl;
            _grabOffsetX = targetOffsetX;

            // 상자는 Dynamic 그대로 두고 FixedUpdate에서 속도로 옮긴다(충돌 무시·회전 고정·놓을 때 복구 포함).
            _drive.Begin(_playerRb, drag._rb, targetOffsetX, _movement != null ? _movement.Settings.StepTolerance : 0f);

            Vector3 scale = _playerRb.transform.localScale;
            scale.x = Mathf.Abs(scale.x) * dirToBox;
            _playerRb.transform.localScale = scale;
            _lockedScaleX = scale.x;

            _canDrag = false;
        }
    }

    private static Collider2D SolidOf(Collider2D coll)
    {
        if (!coll.isTrigger || coll.attachedRigidbody == null) return coll;

        Collider2D solid = coll;
        _attachedBuffer.Clear();
        coll.attachedRigidbody.GetAttachedColliders(_attachedBuffer);
        foreach (Collider2D c in _attachedBuffer)
        {
            if (c != null && !c.isTrigger && c.enabled)
            {
                solid = c;
                break;
            }
        }
        _attachedBuffer.Clear();
        return solid;
    }

    private bool IsBoxOverlappingWall(Collider2D boxColl, Rigidbody2D boxBody, Vector2 targetCenter)
    {
        Vector2 checkSize = (Vector2)boxColl.bounds.size - new Vector2(0.06f, 0.06f);
        if (checkSize.x <= 0.01f || checkSize.y <= 0.01f) return false;

        int count = Physics2D.OverlapBox(targetCenter, checkSize, 0f, _wallFilter, _overlapBuffer);
        for (int i = 0; i < count; i++)
        {
            Collider2D other = _overlapBuffer[i];
            if (other != _playerCollider && other != boxColl && other.attachedRigidbody != boxBody)
                return true;
        }
        return false;
    }

    private void ReleaseDrag(bool canDragAfter)
    {
        _canDrag = canDragAfter;
        _drive.End();
        _dragObj = null;
        _boxCollider = null;
    }

    public void Enter()
    {
        _dragObj = null;
        _canDrag = true;
    }

    public void Exit()
    {
        ReleaseDrag(false);
    }

    public void UpdateState()
    {
        if (Keyboard.current.cKey.isPressed)
        {
            if (_dragObj == null && _canDrag)
            {
                UseSkill();
            }
        }
        else
        {
            ReleaseDrag(true);
        }
    }

    // 공중(잠깐의 유예 뒤), 상자가 세로로 떨어짐, 상자 사라짐, 걸림이면 놓는다. C를 계속 누르고 있으면 땅에서 다시 잡을 수 있다.
    private void FixedUpdate()
    {
        if (!_drive.Active) return;

        bool grounded = _groundCheck == null || _groundCheck.IsGrounded;
        if (_drive.Step(Time.fixedDeltaTime, grounded) == HeldBoxDrive.Outcome.Release)
            ReleaseDrag(true);
    }

    private void LateUpdate()
    {
        if (_dragObj == null) return;

        // 캐릭터 방향 고정
        Vector3 scale = _playerRb.transform.localScale;
        scale.x = _lockedScaleX;
        _playerRb.transform.localScale = scale;
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, _detectRange);
    }
}
