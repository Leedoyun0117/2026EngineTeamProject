using System;
using System.Collections;
using UnityEngine;

namespace HES.Script.Object.For2_2 {
    public class CannonFor : MonoBehaviour {
        [SerializeField] private float coolTime;
        [SerializeField] private GameObject bulletPrefab;
        [SerializeField] private Transform firePos;
        [SerializeField] private Switch switch1;
        
        private void Awake() {
            switch1.Onpress += StartShoot;
        }

        private void OnDestroy() {
            switch1.Onpress -= StartShoot;
        }

        private void StartShoot() {
            StartCoroutine(Shoot());
        }

        private IEnumerator Shoot() {
            var wait = new WaitForSeconds(coolTime);
            while (true) {
                Instantiate(bulletPrefab, firePos.position, transform.rotation);
                yield return wait;
            }
        }
    }
}