using Unity.XR.CoreUtils;
using UnityEngine;

namespace ThroneSiege.Player
{
    [DefaultExecutionOrder(-30)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(XROrigin))]
    public sealed class XRPlayerTrackingTarget : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float attackTriggerRadius;

        private Transform head;
        private Transform groundTarget;

        public Transform Target => groundTarget != null ? groundTarget : transform;
        public XRPlayerAttackTrigger AttackTrigger { get; private set; }

        private void Awake()
        {
            Camera xrCamera = GetComponent<XROrigin>().Camera;
            if (xrCamera == null) return;

            head = xrCamera.transform;
            groundTarget = new GameObject("XR Player Ground Target").transform;
            groundTarget.SetParent(transform, false);
            if (attackTriggerRadius > 0f)
            {
                groundTarget.gameObject.layer = LayerMask.NameToLayer("Ignore Raycast");
                var trigger = groundTarget.gameObject.AddComponent<SphereCollider>();
                trigger.isTrigger = true;
                trigger.radius = attackTriggerRadius;
                trigger.center = new Vector3(0f, 0.9f, 0f);
                AttackTrigger = groundTarget.gameObject.AddComponent<XRPlayerAttackTrigger>();
            }
            Update();
        }

        private void Update()
        {
            if (head == null || groundTarget == null) return;

            Vector3 position = head.position;
            position.y = transform.position.y;
            groundTarget.position = position;
        }

        private void OnDestroy()
        {
            if (groundTarget != null) Destroy(groundTarget.gameObject);
        }
    }
}
