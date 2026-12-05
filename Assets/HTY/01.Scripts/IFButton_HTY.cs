using HES.Script.Object;
using System.Collections.Generic;
using UnityEngine;

public class IFButton_HTY : ButtonParent
{
    [SerializeField] private List<GameObject> door;
    [SerializeField] private List<GameObject> otherDoor;
    [SerializeField] private List<GameObject> checkList;

    protected override void OnTriggerEnter2D(Collider2D other)
    {
        base.OnTriggerEnter2D(other);
        OpenDoor();
    }

    private void OpenDoor()
    {
        foreach(var i in checkList)
            if(i.TryGetComponent(out Block obj))
                if (obj._isPressed)
                    foreach(var j in obj.GetIsReal()? door : otherDoor)
                    {
                        j.SetActive(false);
                    }
    }
}
