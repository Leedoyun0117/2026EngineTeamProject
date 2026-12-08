using System.Collections.Generic;
using JJB.Script.MovingBlock;
using JJB.Script.Player;
using LDY.StageFix;
using LDY.StageFix.Core;
using UnityEngine;

// 투명화 블록.
// - 쓰면 0.3초 동안 스르륵 사라져 완전히 투명해지고 통과할 수 있다. 투명한 동안은 점선 테두리만 은은하게 깜빡이며 위치를 알려 준다.
// - 다시 쓰면 0.3초 동안 나타나 다시 막는다. 플레이어·복제체·상자가 겹쳐 있으면 나타나지 않고(테두리만 짧게 반응) 비켜야 돌아온다.
// - 맞닿은 투명화 블록 칸은 하나의 블록으로 움직인다(한 칸을 쓰면 묶음 전체가 같이 바뀐다). 모든 스테이지에 적용된다.
// - 상태는 블록마다 따로 가진다(OpacityBlockState). 능력을 해제하거나 바꿔도 투명 상태는 유지된다.
public class OpacityObj_HTY : MonoBehaviour
{
    [SerializeField] private float _fadeSeconds = OpacityBlockState.DefaultFade;

    private static readonly List<OpacityObj_HTY> All = new();
    private static int _registryVersion;

    private Collider2D _coll;
    private SpriteRenderer _sp;
    private Material _baseMaterial;
    private Color _colorOrigin;
    private OpacityBlockState _state;

    private List<OpacityObj_HTY> _group;
    private int _groupVersion = -1;
    private int _groupId;

    private OpacityOutline _outline;
    private float _flashUntil;
    private OpacityCue _cue;

    // R로 조준된 묶음(OpacityCue.Aimed)의 점선 색. HUD(AbilityCuePresenter)가 선택 외곽선 색(기본 노랑 #FFD84A)으로 맞춘다.
    public static Color AimedTint = new Color(1f, 0xD8 / 255f, 0x4A / 255f, 1f);
    private int _cueFrame = -10;

    public bool IsGhost => _state != null && !_state.BlocksMovement;
    public OpacityPhase Phase => _state.Phase;
    public int GroupId => GetGroup().Count > 0 ? _groupId : -1;
    public int GroupSize => GetGroup().Count;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        All.Clear();
        _registryVersion++;
    }

    private void Awake()
    {
        _sp = GetComponent<SpriteRenderer>();
        _coll = GetComponent<Collider2D>();
        _baseMaterial = _sp != null ? _sp.sharedMaterial : null;
        _colorOrigin = _sp != null ? _sp.color : Color.white;
        _state = new OpacityBlockState(_fadeSeconds);
    }

    private void Start()
    {
        // 씬이 로드되면 맞닿은(4방향) 블록끼리 묶음을 계산하고, 묶음마다 한 번 로그를 남긴다.
        List<OpacityObj_HTY> members = GetGroup();
        if (members.Count > 0 && members[0] == this)
            FixDbg.Log("opacity group " + _groupId + " cells=" + members.Count + " at " + transform.position.ToString("0.0")
                + " target=" + gameObject.name + " layer=" + gameObject.layer + " collider=" + (_coll != null ? _coll.GetType().Name : "none"));
    }

    private void OnEnable()
    {
        if (!All.Contains(this))
            All.Add(this);
        _registryVersion++;
    }

    private void OnDisable()
    {
        All.Remove(this);
        _registryVersion++;
    }

    // 조준 표시(HUD가 매 프레임 부른다). 하얀 하이라이트 대신 점선 테두리로 알린다: 범위 안은 옅게, 조준된 묶음은 진하게 깜빡인다.
    // 맞닿은 칸 전체가 같은 단계를 갖는다. 몇 프레임 동안 다시 불리지 않으면 표시가 사라진다.
    public void SetCue(OpacityCue cue)
    {
        foreach (OpacityObj_HTY member in GetGroup())
            member.ApplyCue(cue);
    }

    private void ApplyCue(OpacityCue cue)
    {
        int frame = Time.frameCount;
        _cue = _cueFrame == frame ? OpacityCueRules.Max(_cue, cue) : cue;
        _cueFrame = frame;
        if (cue != OpacityCue.None)
            EnsureOutline();
    }

    private OpacityCue ActiveCue => Time.frameCount - _cueFrame <= 2 ? _cue : OpacityCue.None;

    // 능력(C)이 부르는 진입점. 맞닿은 칸 전체가 같이 바뀐다.
    public void ChangeOpacity()
    {
        List<OpacityObj_HTY> members = GetGroup();
        bool hide = _state.BlocksMovement;

        if (!hide && AppearBlocked(members, out string blocker))
        {
            foreach (OpacityObj_HTY member in members)
                member.Flash();
            FixDbg.Log("opacity reject (overlap) group=" + _groupId + " cells=" + members.Count + " by=" + blocker);
            return;
        }

        foreach (OpacityObj_HTY member in members)
            member.SetHidden(hide);
        LDY.Audio.SkillUseSignal.Raise(LDY.Audio.Core.SfxKey.AbilityAlpha); // 실제 적용 성공(겹침 거부면 위에서 return)

        FixDbg.Log("opacity " + (hide ? "hide" : "show") + " group=" + _groupId + " cells=" + members.Count + " fade=" + _fadeSeconds);
    }

    // 예전 호출 호환: 현재 상태를 그림·콜라이더에 다시 반영한다.
    public void ChangeState()
    {
        ApplyVisual();
        ApplyPhysics();
    }

    private void SetHidden(bool hide)
    {
        if (hide == !_state.BlocksMovement)
            return;

        _state.Toggle(false);
        ApplyPhysics();
        if (hide)
            EnsureOutline();
    }

    private void Flash()
    {
        _flashUntil = Time.time + 0.35f;
        EnsureOutline();
    }

    private void Update()
    {
        if (_state == null)
            return;

        if (_state.Tick(Time.deltaTime))
            ApplyPhysics();

        ApplyVisual();
        UpdateOutline();
    }

    private void ApplyPhysics()
    {
        if (_coll != null)
            _coll.isTrigger = !_state.BlocksMovement;
    }

    private void ApplyVisual()
    {
        if (_sp == null)
            return;

        Color c = _colorOrigin;
        c.a = _colorOrigin.a * _state.Alpha;
        _sp.color = c;
    }

    private void UpdateOutline()
    {
        bool flashing = Time.time < _flashUntil;
        OpacityCue cue = ActiveCue;
        if (!_state.ShowsOutline && !flashing && cue == OpacityCue.None)
        {
            if (_outline != null)
                _outline.SetVisible(false, 0f, Color.white);
            return;
        }

        EnsureOutline();
        // 투명 상태의 은은한 깜빡임(없으면 0). 조준 단계가 더 진하면 그쪽을 따른다.
        float pulse = 0f;
        if (_state.ShowsOutline)
        {
            pulse = 0.38f + 0.2f * Mathf.Sin(Time.time * 5f);
            if (_state.Phase == OpacityPhase.FadingOut)
                pulse *= 1f - _state.Alpha * 0.5f;
        }

        pulse = Mathf.Max(pulse, OpacityCueRules.Alpha(cue, Time.unscaledTime));

        Color tint = cue == OpacityCue.Aimed ? AimedTint : new Color(0.75f, 0.92f, 1f);
        if (flashing)
        {
            float blink = Mathf.Abs(Mathf.Sin((_flashUntil - Time.time) * 22f));
            pulse = Mathf.Lerp(pulse, 1f, blink);
            tint = Color.Lerp(tint, new Color(1f, 0.45f, 0.4f), blink);
        }

        _outline.SetVisible(true, pulse, tint);
    }

    private void EnsureOutline()
    {
        if (_outline != null)
            return;

        List<OpacityObj_HTY> members = GetGroup();
        RectF mine = BoundsOf(this);
        bool left = false, right = false, bottom = false, top = false;
        foreach (OpacityObj_HTY other in members)
        {
            if (other == this)
                continue;

            RectF o = BoundsOf(other);
            float overlapY = Mathf.Min(mine.MaxY, o.MaxY) - Mathf.Max(mine.MinY, o.MinY);
            float overlapX = Mathf.Min(mine.MaxX, o.MaxX) - Mathf.Max(mine.MinX, o.MinX);
            if (overlapY > 0.05f && Mathf.Abs(o.MaxX - mine.MinX) < 0.05f) left = true;
            if (overlapY > 0.05f && Mathf.Abs(o.MinX - mine.MaxX) < 0.05f) right = true;
            if (overlapX > 0.05f && Mathf.Abs(o.MaxY - mine.MinY) < 0.05f) bottom = true;
            if (overlapX > 0.05f && Mathf.Abs(o.MinY - mine.MaxY) < 0.05f) top = true;
        }

        _outline = OpacityOutline.Create(transform, _coll != null ? _coll.bounds.size : Vector3.one, _baseMaterial,
            _sp != null ? _sp.sortingLayerID : 0, _sp != null ? _sp.sortingOrder + 1 : 1, !left, !right, !bottom, !top);
    }

    // ---- 묶음 ----

    private List<OpacityObj_HTY> GetGroup()
    {
        if (_groupVersion != _registryVersion || _group == null)
            RebuildGroups();
        return _group ?? new List<OpacityObj_HTY> { this };
    }

    private static void RebuildGroups()
    {
        var rects = new List<RectF>(All.Count);
        foreach (OpacityObj_HTY block in All)
            rects.Add(BoundsOf(block));

        int[] ids = OpacityGrouping.Group(rects, 0.05f);
        var byId = new Dictionary<int, List<OpacityObj_HTY>>();
        for (int i = 0; i < All.Count; i++)
        {
            if (!byId.TryGetValue(ids[i], out List<OpacityObj_HTY> list))
            {
                list = new List<OpacityObj_HTY>();
                byId[ids[i]] = list;
            }

            list.Add(All[i]);
        }

        for (int i = 0; i < All.Count; i++)
        {
            All[i]._group = byId[ids[i]];
            All[i]._groupId = ids[i];
            All[i]._groupVersion = _registryVersion;
        }
    }

    private static RectF BoundsOf(OpacityObj_HTY block)
    {
        Bounds b = block._coll != null ? block._coll.bounds : new Bounds(block.transform.position, Vector3.one);
        return new RectF(b.center.x, b.center.y, b.size.x, b.size.y);
    }

    // 나타날 자리에 플레이어·복제체·상자가 겹쳐 있는가(묶음 전체 기준).
    private static bool AppearBlocked(List<OpacityObj_HTY> members, out string blocker)
    {
        blocker = null;
        foreach (OpacityObj_HTY member in members)
        {
            if (member._coll == null)
                continue;

            Bounds b = member._coll.bounds;
            RectF mine = new RectF(b.center.x, b.center.y, b.size.x, b.size.y);
            Collider2D[] hits = Physics2D.OverlapBoxAll(b.center, b.size, 0f);
            foreach (Collider2D hit in hits)
            {
                if (hit == null || hit.isTrigger || hit.GetComponentInParent<OpacityObj_HTY>() != null)
                    continue;

                bool mover = hit.CompareTag("Player")
                    || hit.GetComponentInParent<JJBPlayerMovement>() != null
                    || hit.GetComponentInParent<PushableBlock>() != null;
                if (!mover)
                    continue;

                Bounds hb = hit.bounds;
                var other = new RectF(hb.center.x, hb.center.y, hb.size.x, hb.size.y);
                if (!OpacityOverlap.Intersects(mine, other, OpacityOverlap.RestShrink))
                    continue;

                blocker = hit.name;
                return true;
            }
        }

        return false;
    }
}
