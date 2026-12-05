using System.Collections;
using LDY.Audio;
using LDY.Audio.Core;
using UnityEngine;

namespace HES.Script.Object {
    public class Cannon : MonoBehaviour {
        [SerializeField] private float coolTime;
        [SerializeField] private GameObject bulletPrefab;
        [SerializeField] private Transform firePos;

        private void Awake() {
            StartCoroutine(Shoot());
        }

        private IEnumerator Shoot() {
            var wait = new WaitForSeconds(coolTime);
            while (true) {
                SfxPlayer.Play(SfxKey.CannonFire);
                Instantiate(bulletPrefab, firePos.position, transform.rotation);
                yield return wait;
            }
        }
    }
}