using LDY.Audio;
using LDY.Audio.Core;
using System.Collections.Generic;
using UnityEngine;

public class TriggerBoxBtn_HTY : MonoBehaviour
{
    [SerializeField] private List<GameObject> receiver;
    private static int count = 0;
    public int wantInt = 3;
    public string wantTag = "PushBlock";

    public bool reverse = true;

    private void Start()
    {
        count = 0;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag(wantTag))
        {
            SfxPlayer.Play(SfxKey.ButtonPress);
            count++;
        }

        ChangeActive();
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag(wantTag))
        {
            SfxPlayer.Play(SfxKey.ButtonPress);
            count--;
        }

        ChangeActive();
    }

    public void ChangeActive()
    {
        foreach (var item in receiver)
        {
            if (reverse)
            {
                item.SetActive(count !=wantInt);
            }
            else
            {
                if(count ==wantInt) item.SetActive(false);
            }
        }
    }
}
