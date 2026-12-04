using System;
using HES.Script.Object;
using LDY.Audio;
using LDY.Audio.Core;
using UnityEngine;

namespace JJB.Script
{
    public class AlwaysButton : ButtonParent
    {
        [SerializeField] private float coolTime = 2f;
        
        [SerializeField] private GameObject block;
        [SerializeField] private bool reverse;
        
        protected override void OnTriggerEnter2D(Collider2D other) 
        {
            base.OnTriggerEnter2D(other);
            if (block == null) return;
            SfxPlayer.Play(SfxKey.ButtonPress);
            if (Time.time > coolTime)
            {
                block.SetActive(reverse);
            }
        }

        protected override void OnTriggerExit2D(Collider2D other) 
        {
            base.OnTriggerExit2D(other);
            if (block == null) return;
            SfxPlayer.Play(SfxKey.ButtonPress);
        }
    }
}