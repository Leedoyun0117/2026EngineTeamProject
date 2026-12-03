using System.Collections;
using System.Collections.Generic;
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

    private Vector3 _originScale;
    public ScaleState CurrentState { get; private set; } = ScaleState.Normal;

    private void Awake()
    {
        _originScale = transform.localScale;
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
    }
}