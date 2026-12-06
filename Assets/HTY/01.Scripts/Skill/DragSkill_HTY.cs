using HTY._01.Scripts.Skill;
using JJB.Script.Player;
using UnityEngine;
using UnityEngine.InputSystem;

public class DragSkill_HTY : MonoBehaviour, ISkill_HTY
{
    private float dragSpeedMultiplier = 1;

    [Header("낙하 시 해제 지연 시간")]
    [SerializeField] private float _releaseDelay = 0.5f;
    private float _airborneTimer;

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
    private readonly Collider2D[] _overlapBuffer = new Collider2D[8];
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

    public bool BoxPosCheck(Collider2D boxColl)
    {
        Bounds pBounds = _playerCollider.bounds;
        Bounds bBounds = boxColl.bounds;

        // 1. 발밑이나 머리 위에 있는 블록은 잡지 못하도록 Y축 높이 겹침 검사
        float overlapY = Mathf.Min(pBounds.max.y, bBounds.max.y) - Mathf.Max(pBounds.min.y, bBounds.min.y);
        if (overlapY < 0.15f) return false;

        // 2. X축으로 나란히 옆에 있는지 검사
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
        if (!BoxPosCheck(nearColl)) return;

        if (nearColl.gameObject.TryGetComponent(out DragObj drag))
        {
            float dirToBox = Mathf.Sign(drag._rb.position.x - _playerRb.position.x);
            float minSafeDist = _playerCollider.bounds.extents.x + nearColl.bounds.extents.x + 0.04f;
            float currentDist = Mathf.Abs(drag._rb.position.x - _playerRb.position.x);
            float targetOffsetX = Mathf.Max(currentDist, minSafeDist) * dirToBox;

            // 잡는 순간 블록 위치가 벽/바닥 속으로 파고드는지 사전 검사
            Vector2 targetBoxCenter = new Vector2(_playerRb.transform.position.x + targetOffsetX, nearColl.bounds.center.y);
            if (IsBoxOverlappingWall(nearColl, targetBoxCenter)) return;

            _dragObj = drag;
            _boxCollider = nearColl;
            _airborneTimer = 0f;

            _saveMass = drag._rb.mass;
            _saveBodyType = drag._rb.bodyType;

            drag._rb.linearVelocity = Vector2.zero;
            drag._rb.angularVelocity = 0f;
            drag._rb.bodyType = RigidbodyType2D.Kinematic;

            if (_playerCollider != null && _boxCollider != null)
                Physics2D.IgnoreCollision(_playerCollider, _boxCollider, true);

            _grabOffsetX = targetOffsetX;
            _prevPlayerX = _playerRb.transform.position.x;

            Vector3 scale = _playerRb.transform.localScale;
            scale.x = Mathf.Abs(scale.x) * dirToBox;
            _playerRb.transform.localScale = scale;
            _lockedScaleX = scale.x;

            _canDrag = false;
        }
    }

    // 블록이 바닥이나 벽 타일 내부와 겹치는지 확인
    private bool IsBoxOverlappingWall(Collider2D boxColl, Vector2 targetCenter)
    {
        Vector2 checkSize = (Vector2)boxColl.bounds.size - new Vector2(0.06f, 0.06f);
        if (checkSize.x <= 0.01f || checkSize.y <= 0.01f) return false;

        int count = Physics2D.OverlapBox(targetCenter, checkSize, 0f, _wallFilter, _overlapBuffer);
        for (int i = 0; i < count; i++)
        {
            if (_overlapBuffer[i] != _playerCollider && _overlapBuffer[i] != boxColl)
                return true;
        }
        return false;
    }

    private void ReleaseDrag(bool canDragAfter)
    {
        if (_dragObj == null) return;

        if (_playerCollider != null && _boxCollider != null)
            Physics2D.IgnoreCollision(_playerCollider, _boxCollider, false);

        _dragObj._rb.bodyType = _saveBodyType;
        _dragObj._rb.mass = _saveMass;
        _dragObj._rb.linearVelocity = Vector2.zero;
        _dragObj._rb.WakeUp();

        _dragObj = null;
        _boxCollider = null;
        _airborneTimer = 0f;
        _canDrag = canDragAfter;
    }

    public void Enter()
    {
        _dragObj = null;
        _airborneTimer = 0f;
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
            {
                UseSkill();
            }
            else
            {
                if (!_groundCheck.IsGrounded)
                {
                    _airborneTimer += Time.deltaTime;
                    if (_airborneTimer >= _releaseDelay)
                    {
                        ReleaseDrag(true);
                    }
                }
                else
                {
                    _airborneTimer = 0f;
                }
            }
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

        // 2. 이번 프레임 플레이어가 이동한 거리 계산 및 감속 배율 적용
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

                if (Mathf.Abs(hit.normal.x) > 0.5f)
                {
                    dist = Mathf.Max(0f, hit.distance - 0.03f);
                    scaledDeltaX = dist * dir;
                    _playerRb.linearVelocity = new Vector2(0f, _playerRb.linearVelocity.y);
                    break;
                }
            }
        }

        // 3. 이동 후 블록이 지형(바닥/벽) 속으로 파고들게 되면 즉시 잡기 해제
        float finalPlayerX = _prevPlayerX + scaledDeltaX;
        float finalBoxX = finalPlayerX + _grabOffsetX;
        Vector2 nextBoxCenter = new Vector2(finalBoxX, _boxCollider.bounds.center.y);

        if (IsBoxOverlappingWall(_boxCollider, nextBoxCenter))
        {
            ReleaseDrag(true);
            return;
        }

        // 4. 최종 X 좌표 갱신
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
