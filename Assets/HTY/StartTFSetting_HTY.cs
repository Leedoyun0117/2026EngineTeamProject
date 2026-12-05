using HES.Script.Object;
using System.Collections.Generic;
using UnityEngine;

public class StartTFSetting_HTY : MonoBehaviour
{
    public List<Block> _list;

    private void Start()
    {
       foreach(var i in _list)
        {
            i.isReal = false;
        }

       _list[Random.Range(0, _list.Count)].isReal = true;
    }
}
