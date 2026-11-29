using System.Collections;
using System.Collections.Generic;
using UnityEngine;



namespace CrazePath
{
    public class VelocityRotator : MonoBehaviour
    {
        private new Rigidbody rigidbody;



        void Awake()
        {
            rigidbody = GetComponentInParent<Rigidbody>();
        }

        void LateUpdate()
        {
            if (rigidbody.velocity.magnitude > 0.1f)
                transform.forward = Vector3.Lerp(transform.forward, rigidbody.velocity, Time.deltaTime * 1.5f);
        }
    }
}