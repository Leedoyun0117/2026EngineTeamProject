using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class TpObj_HTY : Object_HTY
{
    [SerializeField] private Color tpColor = new Color(0.6f, 0.25f, 0.95f, 0.45f);

    private void Reset()
    {
        _myCan = CanIf.CanTp;
        ApplyColor();
    }

    private void Awake()
    {
        _myCan = CanIf.CanTp;
        ApplyColor();
    }

    private void OnValidate()
    {
        ApplyColor();
    }

    private void ApplyColor()
    {
        if (TryGetComponent(out SpriteRenderer sr))
            sr.color = tpColor;
    }
}
