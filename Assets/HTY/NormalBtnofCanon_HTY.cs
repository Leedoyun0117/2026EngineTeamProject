using HES.Script.Object;
using System.Collections.Generic;
using UnityEngine;

public class NormalBtnofCanon_HTY : ButtonParent
{
    [SerializeField] private List<GameObject> door;

    protected override void OnTriggerEnter2D(Collider2D other)
    {
        base.OnTriggerEnter2D(other);
        OpenDoor();
    }

    private void OpenDoor()
    {
        foreach (var i in door)
        {
            if(i.TryGetComponent(out StopBlack_HTY obj))
                if (obj._isStop) continue;
            
            i.SetActive(false);
        }
    }
}
