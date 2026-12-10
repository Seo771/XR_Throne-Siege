using Unity.XR.CoreUtils;
using UnityEngine;

namespace ThroneSiege.Player
{
    [DefaultExecutionOrder(-30)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(XROrigin))]
    public sealed class XRPlayerTrackingTarget : MonoBehaviour
    {
        private Transform head;
        private Transform groundTarget;

        public Transform Target => groundTarget != null ? groundTarget : transform;

        private void Awake()
        {
            Camera xrCamera = GetComponent<XROrigin>().Camera;
            if (xrCamera == null) return;

            head = xrCamera.transform;
            groundTarget = new GameObject("XR Player Ground Target").transform;
            groundTarget.SetParent(transform, false);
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
