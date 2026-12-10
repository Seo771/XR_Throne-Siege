using UnityEngine;

namespace ThroneSiege.Player
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(MeshFilter))]
    public sealed class XRScytheGripAlignment : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float length = 1.35f;
        [Tooltip("기존 낫 메시 경계 안에서 손잡이를 잡는 위치")]
        [SerializeField] private Vector3 gripInMeshBounds = new Vector3(0.94f, 0.57f, 0.43f);

        private void Awake()
        {
            Mesh mesh = GetComponent<MeshFilter>().sharedMesh;
            if (mesh == null || mesh.bounds.size.y <= Mathf.Epsilon) return;

            Bounds bounds = mesh.bounds;
            float scale = length / bounds.size.y;
            Vector3 grip = bounds.min + Vector3.Scale(bounds.size, gripInMeshBounds);
            transform.localScale = Vector3.one * scale;
            transform.localPosition = -(transform.localRotation * (grip * scale));
        }
    }
}

