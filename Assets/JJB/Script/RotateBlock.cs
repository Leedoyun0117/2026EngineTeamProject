using System;
using UnityEngine;

namespace JJB.Script
{
    public class RotateBlock : MonoBehaviour
    {
        [SerializeField] private float rotateSpeed = 2f;

        private void Update()
        {
            transform.Rotate(0, 0, rotateSpeed);
        }

        public void StopObj()
        {
            rotateSpeed = 0;
        }

        public void StartObj()
        {
            rotateSpeed = 2;
        }
    }
}