using System;
using UnityEngine;

namespace JJB.Script
{
    public class RotateBlock : MonoBehaviour
    {
        [SerializeField] private float rotateSpeed = 2f;

        private float _initialRotateSpeed;

        private void Awake()
        {
            _initialRotateSpeed = rotateSpeed;
        }

        private void Update()
        {
            transform.Rotate(0, 0, rotateSpeed);
        }

        public void StopObj()
        {
            rotateSpeed = 0f;
        }

        public void StartObj()
        {
            rotateSpeed = _initialRotateSpeed;
        }
    }
}