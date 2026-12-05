using LDY.Audio;
using LDY.Audio.Core;
using System.Collections.Generic;
using UnityEngine;

public class TriggerBoxBtn_HTY : MonoBehaviour
{
    [SerializeField] private List<GameObject> receiver;
    private static int count = 0;
    public int wantInt = 3;

    private void Start()
    {
        count = 0;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("PushBlock"))
        {
            SfxPlayer.Play(SfxKey.ButtonPress);
            count++;
        }

        ChangeActive();
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("PushBlock"))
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
            item.SetActive(count != wantInt);
        }
    }
}
