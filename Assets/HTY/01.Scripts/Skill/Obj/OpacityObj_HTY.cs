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
        _colorOp.a = 0.8f;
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
    /*private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.TryGetComponent(out OpacityPlayer_HTY sr)) 
        {
            if (sr._isOpacity) 
                _coll.isTrigger = true;
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.TryGetComponent(out OpacityPlayer_HTY sr))
        {
            if (!sr._isOpacity)
                _coll.isTrigger = false;
        }
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        if (collision.gameObject.TryGetComponent(out OpacityPlayer_HTY sr)) 
        {
            if (sr._isOpacity) 
                _coll.isTrigger = true;
        }
    }

    private void OnTriggerStay2D(Collider2D collision)
    {
        if (collision.TryGetComponent(out OpacityPlayer_HTY sr)) 
        {
            if (!sr._isOpacity) 
                _coll.isTrigger = false;
        }
    }*/
}
