using ThroneSiege.Combat;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Filtering;

namespace ThroneSiege.Player
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(MeshFilter))]
    public sealed class XRSwordSocketSetup : MonoBehaviour, IXRHoverFilter, IXRSelectFilter
    {
        [SerializeField] private XRSocketInteractor socketPrefab;
        [SerializeField] private XRGrabInteractable grabExample;
        [SerializeField, Min(0.05f)] private float snapDistance = 0.3f;
        [SerializeField] private BattleManager battle;
        [SerializeField, Min(0.1f)] private float minimumThrowSpeed = 2f;
        [SerializeField, Min(0f)] private float throwDamage = 20f;

        private XRGrabInteractable sword;
        private XRSocketInteractor socket;
        private Transform grip;

        public bool canProcess => isActiveAndEnabled;

        private void Awake()
        {
            if (socketPrefab == null || grabExample == null) return;
            if (!TryGetSwordBounds(out Bounds bounds)) return;

            grip = CreateGrip(bounds);

            foreach (var originalCollider in GetComponentsInChildren<MeshCollider>(true))
                originalCollider.enabled = false;
            var collider = gameObject.AddComponent<BoxCollider>();
            collider.center = bounds.center;
            collider.size = bounds.size;

            var body = gameObject.AddComponent<Rigidbody>();
            body.mass = 1.2f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

            sword = gameObject.AddComponent<XRGrabInteractable>();
            sword.attachTransform = grip;
            sword.useDynamicAttach = grabExample.useDynamicAttach;
            sword.attachEaseInTime = grabExample.attachEaseInTime;
            sword.movementType = grabExample.movementType;
            sword.throwOnDetach = grabExample.throwOnDetach;
            sword.throwVelocityScale = grabExample.throwVelocityScale;
            sword.throwAngularVelocityScale = grabExample.throwAngularVelocityScale;

            if (battle != null)
                gameObject.AddComponent<XRSwordThrowDamage>().Configure(battle, minimumThrowSpeed, throwDamage);

            socket = Instantiate(socketPrefab, grip.position, grip.rotation, transform.parent);
            socket.name = $"{name} Socket";
            foreach (var renderer in socket.GetComponentsInChildren<Renderer>(true))
                renderer.enabled = false;

            // 원래 배치 자세가 꽂힌 자세다. 예제의 Hover 미리보기는 계속 사용한다.
            var capture = socket.GetComponent<BoxCollider>();
            if (capture != null)
                capture.size = Vector3.one * (snapDistance * 2f);
            socket.hoverFilters.Add(this);
            socket.selectFilters.Add(this);
            socket.startingSelectedInteractable = sword;
        }

        private bool TryGetSwordBounds(out Bounds bounds)
        {
            bounds = default;
            bool foundMesh = false;
            foreach (var filter in GetComponentsInChildren<MeshFilter>())
            {
                if (filter.sharedMesh == null) continue;

                Bounds meshBounds = filter.sharedMesh.bounds;
                Matrix4x4 toSword = transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                for (int corner = 0; corner < 8; corner++)
                {
                    Vector3 vertex = new Vector3(
                        (corner & 1) == 0 ? meshBounds.min.x : meshBounds.max.x,
                        (corner & 2) == 0 ? meshBounds.min.y : meshBounds.max.y,
                        (corner & 4) == 0 ? meshBounds.min.z : meshBounds.max.z);
                    Vector3 point = toSword.MultiplyPoint3x4(vertex);
                    if (foundMesh)
                        bounds.Encapsulate(point);
                    else
                    {
                        bounds = new Bounds(point, Vector3.zero);
                        foundMesh = true;
                    }
                }
            }
            return foundMesh;
        }

        private Transform CreateGrip(Bounds bounds)
        {
            Vector3 size = bounds.size;
            int axis = size.x >= size.y ? 0 : 1;
            if (size.z > size[axis]) axis = 2;

            // 이 모델의 피벗은 코등이 부근이며 짧은 쪽이 손잡이다.
            float start = bounds.min[axis];
            float end = bounds.max[axis];
            bool gripAtStart = Mathf.Abs(start) < Mathf.Abs(end);
            Vector3 position = bounds.center;
            position[axis] = Mathf.Lerp(Mathf.Clamp(0f, start, end), gripAtStart ? start : end, 0.55f);
            Vector3 forward = Vector3.zero;
            forward[axis] = gripAtStart ? 1f : -1f;

            var attach = new GameObject("Sword Grip").transform;
            attach.SetParent(transform, false);
            attach.localPosition = position;
            attach.localRotation = Quaternion.LookRotation(forward, axis == 1 ? Vector3.forward : Vector3.up);
            return attach;
        }

        public bool Process(IXRHoverInteractor interactor, IXRHoverInteractable interactable)
        {
            return ReferenceEquals(interactable, sword) && IsNearSocket();
        }

        public bool Process(IXRSelectInteractor interactor, IXRSelectInteractable interactable)
        {
            return ReferenceEquals(interactable, sword) && (socket.IsSelecting(interactable) || IsNearSocket());
        }

        private bool IsNearSocket()
        {
            return (grip.position - socket.attachTransform.position).sqrMagnitude <= snapDistance * snapDistance;
        }

        private void OnEnable()
        {
            if (socket != null) socket.enabled = true;
        }

        private void OnDisable()
        {
            if (socket != null) socket.enabled = false;
        }

        private void OnDestroy()
        {
            if (socket != null) Destroy(socket.gameObject);
        }
    }
}
