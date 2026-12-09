using LDY.Audio;
using LDY.Audio.Core;
using UnityEngine;

namespace HES.Script.Object.For2_2 {
    public class CannonFor : MonoBehaviour {
        [SerializeField] private float coolTime;
        [SerializeField] private GameObject bulletPrefab;
        [SerializeField] private Transform firePos;
        private ISwitch switch1;

        private void Awake() {
            switch1 = GetComponentInChildren<ISwitch>();
            switch1.Onpress += StartShoot;
        }

        private void OnDestroy() {
            switch1.Onpress -= StartShoot;
        }

        private void StartShoot() {
            SfxPlayer.Play(SfxKey.CannonFire);
            Instantiate(bulletPrefab, firePos.position, transform.rotation);
        }
    }
}