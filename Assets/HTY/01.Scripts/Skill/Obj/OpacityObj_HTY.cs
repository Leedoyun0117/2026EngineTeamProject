using UnityEngine;

public class OpacityObj_HTY : MonoBehaviour
{
    private Collider2D _coll;
    private SpriteRenderer _sp;
    private bool _isOpacity = false;

    private Color _colorOp;
    private Color _colorOrigin;

    private void Awake()
    {
        _sp = GetComponent<SpriteRenderer>();
        _coll = GetComponent<Collider2D>();
    }

    private void Start()
    {
        _isOpacity = false;
        _colorOp = _sp.color;
        _colorOp.a = 0.5f;
        _colorOrigin = _sp.color;
    }

    public void ChangeOpacity()
    {
        _isOpacity = !_isOpacity;
        ChangeState();
    }

    public void ChangeState()
    {
        _coll.isTrigger = _isOpacity ? true : false;
        _sp.color = _isOpacity ? _colorOp : _colorOrigin;
    }
}
