using HTY._01.Scripts.Skill;
using JJB.Script.Player;
using UnityEngine;
using UnityEngine.InputSystem;

public class DragSkill_HTY : MonoBehaviour, ISkill_HTY
{
    private float dragSpeedMultiplier = 0.98f;

    private bool _canDrag;
    public float _detectRange { get; private set; } = 0.7f;
    private DragObj _dragObj;

    public SkillSo_HTY _skillSO { get; set; }
    public SkillState _skillState { get; set; }
    private JJBPlayerJump _groundCheck;
    private Rigidbody2D _playerRb;
    private Collider2D _playerCollider;
    private Collider2D _boxCollider;

    private float _saveMass;
    private RigidbodyType2D _saveBodyType;
    private float _lockedScaleX;
    private float _grabOffsetX;
    private float _prevPlayerX;

    private readonly RaycastHit2D[] _hitBuffer = new RaycastHit2D[8];
    private ContactFilter2D _wallFilter;

    public void Init()
    {
        _groundCheck = GetComponentInParent<JJBPlayerJump>();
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

    public bool CanUse() => _canDrag && _groundCheck.IsGrounded;

    public bool BoxPosCheck(GameObject dragBox)
    {
        float offset1 = dragBox.transform.localScale.x / 2;
        float offset2 = Mathf.Abs(_playerRb.transform.localScale.x) / 2;

        return Mathf.Abs(_playerRb.position.x - dragBox.transform.position.x) + 0.1f > offset1 + offset2;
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
        if (!BoxPosCheck(nearColl.gameObject)) return;

        if (nearColl.gameObject.TryGetComponent(out DragObj drag))
        {
            _dragObj = drag;
            _boxCollider = nearColl;

            _saveMass = drag._rb.mass;
            _saveBodyType = drag._rb.bodyType;

            drag._rb.linearVelocity = Vector2.zero;
            drag._rb.angularVelocity = 0f;
            drag._rb.bodyType = RigidbodyType2D.Kinematic;

            if (_playerCollider != null && _boxCollider != null)
                Physics2D.IgnoreCollision(_playerCollider, _boxCollider, true);

            float dirToBox = Mathf.Sign(drag._rb.position.x - _playerRb.position.x);
            float minSafeDist = _playerCollider.bounds.extents.x + _boxCollider.bounds.extents.x + 0.04f;
            float currentDist = Mathf.Abs(drag._rb.position.x - _playerRb.position.x);
            _grabOffsetX = Mathf.Max(currentDist, minSafeDist) * dirToBox;

            _prevPlayerX = _playerRb.transform.position.x;

            Vector3 scale = _playerRb.transform.localScale;
            scale.x = Mathf.Abs(scale.x) * dirToBox;
            _playerRb.transform.localScale = scale;
            _lockedScaleX = scale.x;

            _canDrag = false;
        }
    }

    private void ReleaseDrag(bool canDragAfter)
    {
        if (_dragObj == null) return;

        if (_playerCollider != null && _boxCollider != null)
            Physics2D.IgnoreCollision(_playerCollider, _boxCollider, false);

        _dragObj._rb.bodyType = _saveBodyType;
        _dragObj._rb.mass = _saveMass;
        _dragObj._rb.linearVelocity = Vector2.zero;

        _dragObj = null;
        _boxCollider = null;
        _canDrag = canDragAfter;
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
            if (_dragObj == null)
                UseSkill();
        }
        else
        {
            ReleaseDrag(true);
        }
    }

    private void LateUpdate()
    {
        if (_dragObj == null) return;

        // 1. 캐릭터 방향 고정
        Vector3 scale = _playerRb.transform.localScale;
        scale.x = _lockedScaleX;
        _playerRb.transform.localScale = scale;

        // 2. 이번 프레임 플레이어가 이동한 거리 계산 및 감속 배율(dragSpeedMultiplier) 적용
        float currentPlayerX = _playerRb.transform.position.x;
        float rawDeltaX = currentPlayerX - _prevPlayerX;
        float scaledDeltaX = rawDeltaX * dragSpeedMultiplier;

        if (Mathf.Abs(scaledDeltaX) > 0.0001f)
        {
            float dir = Mathf.Sign(scaledDeltaX);
            float dist = Mathf.Abs(scaledDeltaX);

            // 미는 방향이면 상자 기준, 당기는 방향이면 플레이어 기준으로 벽 충돌 검사
            Collider2D leadCollider = (dir == Mathf.Sign(_grabOffsetX)) ? _boxCollider : _playerCollider;
            int hitCount = leadCollider.Cast(Vector2.right * dir, _wallFilter, _hitBuffer, dist + 0.03f);

            for (int i = 0; i < hitCount; i++)
            {
                var hit = _hitBuffer[i];
                if (hit.collider == _playerCollider || hit.collider == _boxCollider) continue;

                // 바닥(법선이 위를 향함)은 무시하고 수직 벽(법선 X가 큼)만 차단
                if (Mathf.Abs(hit.normal.x) > 0.5f)
                {
                    dist = Mathf.Max(0f, hit.distance - 0.03f);
                    scaledDeltaX = dist * dir;
                    _playerRb.linearVelocity = new Vector2(0f, _playerRb.linearVelocity.y);
                    break;
                }
            }
        }

        // 3. 감속 및 벽 제한이 적용된 최종 X 좌표로 플레이어와 상자를 동시에 이동
        float finalPlayerX = _prevPlayerX + scaledDeltaX;
        float finalBoxX = finalPlayerX + _grabOffsetX;

        Vector3 pPos = _playerRb.transform.position;
        pPos.x = finalPlayerX;
        _playerRb.transform.position = pPos;

        Vector3 bPos = _dragObj.transform.position;
        bPos.x = finalBoxX;
        _dragObj.transform.position = bPos;

        _prevPlayerX = finalPlayerX;
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, _detectRange);
    }
}
