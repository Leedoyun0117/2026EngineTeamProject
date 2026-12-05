using System.Collections;
using System.Collections.Generic;
using LDY.StageFix;
using LDY.StageFix.Core;
using UnityEngine;

public class ReScaleObject_HTY : MonoBehaviour
{
    public enum ScaleState
    {
        Small,
        Normal,
        Large
    }

    [field: SerializeField] public float _smallScale { get; private set; } = 0.5f;
    [field: SerializeField] public float _largeScale { get; private set; } = 1.5f;
    [field: SerializeField] public List<GameObject> _notStuck { get; private set; } = new();

    // 능력으로 크기를 바꾼 물체들. 능력을 해제하면 전부 원래 크기로 돌려놓는다.
    private static readonly ScaleChangeLedger<ReScaleObject_HTY> Ledger = new();

    private Vector3 _originScale;
    private Coroutine _restoring;
    private Rigidbody2D _rb;
    private Collider2D _col;
    public ScaleState CurrentState { get; private set; } = ScaleState.Normal;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        foreach (var item in Ledger.Snapshot())
            Ledger.Clear(item);
    }

    private void Awake()
    {
        _originScale = transform.localScale;
        _rb = GetComponent<Rigidbody2D>();
        _col = GetComponent<Collider2D>();
    }

    private void OnDestroy()
    {
        Ledger.Clear(this);
    }

    public void ChangeScale()
    {
        switch (CurrentState)
        {
            case ScaleState.Small:
                SetScale(ScaleState.Normal);
                break;

            case ScaleState.Normal:
                SetScale(ScaleState.Large);
                break;

            case ScaleState.Large:
                SetScale(ScaleState.Small);
                break;
        }
    }

    private void SetScale(ScaleState state)
    {
        CancelRestore();
        CurrentState = state;
        float multi = 1;

        switch (state)
        {
            case ScaleState.Small:
                multi = _smallScale;
                break;
            case ScaleState.Normal:
                multi = 1f;
                break;
            case ScaleState.Large:
                multi = _largeScale;
                break;
        }


        transform.localScale = _originScale * multi;

        if (state == ScaleState.Normal)
            Ledger.Clear(this);
        else
            Ledger.Mark(this);
    }

    // 확대·축소 능력을 해제할 때(Q 또는 다른 UI 흡수) 호출: 크기를 바꾼 모든 물체를 원래 크기로 되돌린다.
    public static void RestoreAll()
    {
        var changed = Ledger.Snapshot();
        FixDbg.Log("scale restore all count=" + changed.Count);
        foreach (var item in changed)
        {
            if (item != null)
                item.RestoreToOrigin();
        }
    }

    // 원래 크기로 0.15초 동안 부드럽게. 돌아오며 벽·바닥에 끼면 끼이지 않는 위치로 밀어내고, 공간이 없으면 못 돌아가고 경고를 남긴다.
    public bool RestoreToOrigin()
    {
        CancelRestore();
        Vector3 from = transform.localScale;
        if (CurrentState == ScaleState.Normal && (from - _originScale).sqrMagnitude < 0.000001f)
        {
            Ledger.Clear(this);
            return true;
        }

        Vector2 offset = Vector2.zero;
        float currentX = Mathf.Abs(from.x) > 0.0001f ? from.x : 1f;
        float ratio = _originScale.x / currentX;
        if (_col != null && ScaleRestore.NeedsOverlapCheck(from.x, _originScale.x))
        {
            if (!TryFindFreeOffset(ratio, out offset))
            {
                FixDbg.Warn("scale restore blocked (no room) obj=" + name + " pos=" + transform.position.ToString("0.00"));
                Debug.LogWarning("[FixDbg] 원래 크기로 돌아갈 공간이 없어 현재 크기를 유지: " + name);
                return false;
            }
        }

        FixDbg.Log("scale restore obj=" + name + " from=" + from.x.ToString("0.00") + " to=" + _originScale.x.ToString("0.00")
            + " push=" + offset.ToString("0.00"));
        _restoring = StartCoroutine(RestoreRoutine(from, offset));
        return true;
    }

    private IEnumerator RestoreRoutine(Vector3 from, Vector2 offset)
    {
        Vector3 startPos = transform.position;
        float elapsed = 0f;
        while (elapsed < ScaleRestore.DefaultDuration)
        {
            elapsed += Time.deltaTime;
            float p = ScaleRestore.Progress(elapsed, ScaleRestore.DefaultDuration);
            transform.localScale = Vector3.Lerp(from, _originScale, p);
            if (offset != Vector2.zero)
                MoveTo(startPos + (Vector3)(offset * p));
            yield return null;
        }

        transform.localScale = _originScale;
        if (offset != Vector2.zero)
            MoveTo(startPos + (Vector3)offset);

        CurrentState = ScaleState.Normal;
        Ledger.Clear(this);
        _restoring = null;
    }

    private void MoveTo(Vector3 position)
    {
        if (_rb != null)
            _rb.position = position;
        transform.position = position;
    }

    private void CancelRestore()
    {
        if (_restoring == null)
            return;
        StopCoroutine(_restoring);
        _restoring = null;
    }

    private bool TryFindFreeOffset(float ratio, out Vector2 offset)
    {
        Bounds bounds = _col.bounds;
        Vector2 size = bounds.size * ratio * 0.98f;
        Vector2 center = bounds.center;
        float angle = transform.eulerAngles.z;
        float maxPush = Mathf.Max(bounds.size.x, bounds.size.y) * Mathf.Max(0f, ratio - 1f) * 0.5f + 0.15f;

        bool Blocked(float dx, float dy)
        {
            Collider2D[] hits = Physics2D.OverlapBoxAll(center + new Vector2(dx, dy), size, angle);
            foreach (Collider2D hit in hits)
            {
                if (hit == null || hit == _col || hit.isTrigger || hit.transform.IsChildOf(transform))
                    continue;

                bool fixedBody = hit.attachedRigidbody == null || hit.attachedRigidbody.bodyType != RigidbodyType2D.Dynamic;
                if (fixedBody || _notStuck.Contains(hit.gameObject))
                    return true;
            }

            return false;
        }

        bool found = PushOutSearch.TryFind(maxPush, 0.05f, Blocked, out float x, out float y);
        offset = new Vector2(x, y);
        return found;
    }
}
