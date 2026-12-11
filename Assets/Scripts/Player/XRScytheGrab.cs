using System.Collections.Generic;
using ThroneSiege.Combat;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Filtering;

namespace ThroneSiege.Player
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(XRGrabInteractable))]
    public sealed class XRScytheGrab : MonoBehaviour, IXRSelectFilter
    {
        private const float InitialRayGrabDistance = 0.30f;
        private const float MinimumRayGrabDistance = 0.12f;
        private const float MaximumRayGrabDistance = 0.50f;
        private const float RayGrabTranslateSpeed = 0.22f;

        [SerializeField] private Transform rightController;
        [SerializeField] private BattleManager battleToStart;

        private readonly List<Collider> heldTriggerColliders = new List<Collider>();
        private XRGrabInteractable grab;
        private XRBaseControllerInteractor holder;
        private XRBaseControllerInteractor.InputTriggerType originalTrigger;
        private bool originalRayAnchorControl;
        private float originalRayTranslateSpeed;
        private bool restoreTrigger;

        public bool canProcess => isActiveAndEnabled;

        public bool IsHeldBy(Transform player)
        {
            return player != null && holder != null && grab.isSelected && holder.transform.IsChildOf(player);
        }

        private void Awake()
        {
            grab = GetComponent<XRGrabInteractable>();
        }

        private void OnEnable()
        {
            grab.selectFilters.Add(this);
            grab.selectEntered.AddListener(OnGrabbed);
            grab.selectExited.AddListener(OnReleased);
        }

        private void OnDisable()
        {
            grab.selectFilters.Remove(this);
            grab.selectEntered.RemoveListener(OnGrabbed);
            grab.selectExited.RemoveListener(OnReleased);
            RestoreGripInput();
        }

        public bool Process(IXRSelectInteractor interactor, IXRSelectInteractable interactable)
        {
            return !restoreTrigger && rightController != null &&
                (interactor is XRDirectInteractor || interactor is XRRayInteractor) &&
                interactor.transform.IsChildOf(rightController);
        }

        private void OnGrabbed(SelectEnterEventArgs args)
        {
            if (!(args.interactorObject is XRBaseControllerInteractor controller)) return;
            holder = controller;
            originalTrigger = controller.selectActionTrigger;
            controller.selectActionTrigger = XRBaseControllerInteractor.InputTriggerType.Toggle;

            foreach (Collider collider in grab.colliders)
            {
                if (collider == null || collider.isTrigger) continue;
                collider.isTrigger = true;
                heldTriggerColliders.Add(collider);
            }

            Transform handAttach = controller.GetAttachTransform(grab);
            if (controller is XRRayInteractor ray)
            {
                // 기본 레이의 거리 조절을 사용하되 낫은 손 앞에 가까이 둔다.
                originalRayAnchorControl = ray.allowAnchorControl;
                originalRayTranslateSpeed = ray.translateSpeed;
                ray.allowAnchorControl = true;
                ray.translateSpeed = RayGrabTranslateSpeed;
                ray.GetLineOriginAndDirection(out Vector3 origin, out Vector3 direction);
                handAttach.SetPositionAndRotation(origin + direction * InitialRayGrabDistance, rightController.rotation);
            }
            Transform scytheAttach = grab.GetAttachTransform(controller);
            Quaternion rotationDelta = handAttach.rotation * Quaternion.Inverse(scytheAttach.rotation);
            Vector3 position = handAttach.position + rotationDelta * (transform.position - scytheAttach.position);
            Quaternion rotation = rotationDelta * transform.rotation;

            // 첫 물리 업데이트 전에도 손잡이가 손의 부착점과 일치하도록 한다.
            transform.SetPositionAndRotation(position, rotation);
            var body = GetComponent<Rigidbody>();
            body.position = position;
            body.rotation = rotation;
            battleToStart?.StartBattle();
        }

        private void OnReleased(SelectExitEventArgs args)
        {
            if (ReferenceEquals(args.interactorObject, holder)) restoreTrigger = true;
        }

        private void LateUpdate()
        {
            // 놓기 입력을 처리한 프레임에는 다시 집지 않게 Toggle 상태를 유지한다.
            if (restoreTrigger)
            {
                RestoreGripInput();
                return;
            }

            if (holder is XRRayInteractor ray && ray != null)
            {
                Transform handAttach = ray.GetAttachTransform(grab);
                ray.GetLineOriginAndDirection(out Vector3 origin, out Vector3 direction);
                float distance = Vector3.Dot(handAttach.position - origin, direction);
                float clampedDistance = Mathf.Clamp(distance, MinimumRayGrabDistance, MaximumRayGrabDistance);
                if (!Mathf.Approximately(distance, clampedDistance))
                    handAttach.position += direction * (clampedDistance - distance);
            }
        }

        private void RestoreGripInput()
        {
            if (holder != null) holder.selectActionTrigger = originalTrigger;
            if (holder is XRRayInteractor ray && ray != null)
            {
                ray.allowAnchorControl = originalRayAnchorControl;
                ray.translateSpeed = originalRayTranslateSpeed;
            }
            foreach (Collider collider in heldTriggerColliders)
                if (collider != null) collider.isTrigger = false;
            heldTriggerColliders.Clear();
            holder = null;
            restoreTrigger = false;
        }
    }
}

