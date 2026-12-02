using System;
using UnityEngine;

namespace JJB.Script
{
    public class Gear : MonoBehaviour
    {
        [SerializeField] private float rotateSpeed;

        private void Update()
        {
            transform.Rotate(0, 0, rotateSpeed);
        }
    }
}