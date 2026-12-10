using System.Collections.Generic;
using ThroneSiege.AI;
using ThroneSiege.Combat;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

namespace ThroneSiege.Player
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(XRGrabInteractable))]
    public sealed class XRScytheStrike : MonoBehaviour
    {
        [SerializeField] private BoxCollider blade;
        [SerializeField] private AudioSource swingAudio;
        [SerializeField, Min(0.1f)] private float minimumSwingSpeed = 1.5f;
        [SerializeField, Min(0f)] private float swingResetTime = 0.08f;

        private const float MinimumSoundTravel = 0.22f;
        private const float SwingSoundInterval = 0.45f;

        private readonly HashSet<ActorHealth> hitTargets = new HashSet<ActorHealth>();
        private readonly Collider[] overlaps = new Collider[32];
        private XRGrabInteractable grab;
        private IXRSelectInteractor holder;
        private PlayerStats player;
        private Transform handAttach;
        private Transform trackedHand;
        private Transform head;
        private Vector3 bladeTipInHand;
        private Vector3 previousMotionTip;
        private Vector3 bladeCenterInGrip;
        private Quaternion bladeRotationInGrip;
        private Vector3 bladeHalfExtents;
        private Pose previousBladePose;
        private bool hasPreviousPose;
        private bool swinging;
        private Vector3 swingStartTip;
        private bool swingSoundHandled;
        private float nextSwingSoundTime;
        private float slowTime;

        private void Awake()
        {
            grab = GetComponent<XRGrabInteractable>();
        }

        private void LateUpdate()
        {
            if (grab.firstInteractorSelecting != holder)
                UpdateHolder(grab.firstInteractorSelecting);

            if (player == null || player.Health == null || !player.IsBattleActive ||
                player.Health.IsDead || handAttach == null || trackedHand == null || blade == null || !blade.enabled)
            {
                ResetSwing();
                return;
            }

            Transform origin = player.transform;
            Vector3 worldCenter = handAttach.position + handAttach.rotation * bladeCenterInGrip;
            Quaternion worldRotation = handAttach.rotation * bladeRotationInGrip;
            var current = new Pose(origin.InverseTransformPoint(worldCenter),
                Quaternion.Inverse(origin.rotation) * worldRotation);

            // 손의 움직임만 측정해 시야 이동과 레이 부착점 거리 조절을 제외한다.
            Vector3 referencePosition = head != null ? head.position : origin.position;
            Vector3 motionTip = origin.InverseTransformDirection(
                trackedHand.position - referencePosition + trackedHand.rotation * bladeTipInHand);
            float elapsed = Time.deltaTime;
            if (hasPreviousPose && elapsed > 0f)
            {
                float speed = Vector3.Distance(previousMotionTip, motionTip) / elapsed;
                slowTime = speed < minimumSwingSpeed * 0.5f ? slowTime + elapsed : 0f;
                if (slowTime > 0f && slowTime >= swingResetTime)
                {
                    swinging = false;
                    hitTargets.Clear();
                }

                if (speed >= minimumSwingSpeed)
                {
                    if (!swinging)
                    {
                        swinging = true;
                        swingStartTip = previousMotionTip;
                        swingSoundHandled = false;
                    }

                    TryPlaySwingAudio(motionTip);
                    CheckBladeSweep(origin, current);
                }
            }

            previousMotionTip = motionTip;
            previousBladePose = current;
            hasPreviousPose = true;
        }

        private void TryPlaySwingAudio(Vector3 motionTip)
        {
            if (swingSoundHandled || (motionTip - swingStartTip).sqrMagnitude < MinimumSoundTravel * MinimumSoundTravel)
                return;

            swingSoundHandled = true;
            if (Time.time < nextSwingSoundTime || swingAudio == null || swingAudio.clip == null) return;

            swingAudio.PlayOneShot(swingAudio.clip);
            nextSwingSoundTime = Time.time + SwingSoundInterval;
        }

        private void UpdateHolder(IXRSelectInteractor nextHolder)
        {
            ResetSwing();
            holder = nextHolder;
            player = nextHolder != null ? nextHolder.transform.GetComponentInParent<PlayerStats>() : null;
            handAttach = player != null ? nextHolder.GetAttachTransform(grab) : null;
            trackedHand = nextHolder is XRBaseControllerInteractor interactor && interactor.xrController != null
                ? interactor.xrController.transform
                : null;
            head = player != null && player.TryGetComponent(out XROrigin origin) && origin.Camera != null
                ? origin.Camera.transform
                : null;
            if (handAttach == null || trackedHand == null || blade == null) return;

            Transform weaponAttach = grab.GetAttachTransform(nextHolder);
            Quaternion inverseGrip = Quaternion.Inverse(weaponAttach.rotation);
            bladeCenterInGrip = inverseGrip * (blade.transform.TransformPoint(blade.center) - weaponAttach.position);
            bladeRotationInGrip = inverseGrip * blade.transform.rotation;
            bladeHalfExtents = Vector3.Scale(blade.size * 0.5f, blade.transform.lossyScale);
            Vector3 tipInGrip = bladeCenterInGrip + bladeRotationInGrip * (Vector3.left * bladeHalfExtents.x);
            bladeTipInHand = Quaternion.Inverse(trackedHand.rotation) * (handAttach.rotation * tipInGrip);
        }

        private void CheckBladeSweep(Transform origin, Pose current)
        {
            // 두 자세를 현재 XR 리그 좌표계에서 검사해 스틱 이동이나 텔레포트 거리를 제외한다.
            float centerTravel = Vector3.Distance(previousBladePose.position, current.position);
            float turnTravel = Quaternion.Angle(previousBladePose.rotation, current.rotation) *
                Mathf.Deg2Rad * bladeHalfExtents.magnitude;
            int samples = Mathf.Clamp(Mathf.CeilToInt((centerTravel + turnTravel) / 0.04f), 1, 16);

            for (int i = 0; i <= samples && player.IsBattleActive; i++)
            {
                float fraction = (float)i / samples;
                Vector3 center = origin.TransformPoint(
                    Vector3.Lerp(previousBladePose.position, current.position, fraction));
                Quaternion rotation = origin.rotation *
                    Quaternion.Slerp(previousBladePose.rotation, current.rotation, fraction);

                int count = Physics.OverlapBoxNonAlloc(center, bladeHalfExtents, overlaps, rotation,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                if (count == overlaps.Length)
                {
                    var all = Physics.OverlapBox(center, bladeHalfExtents, rotation,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                    ApplyHits(all, all.Length);
                }
                else
                {
                    ApplyHits(overlaps, count);
                }
            }
        }

        private void ApplyHits(Collider[] colliders, int count)
        {
            for (int i = 0; i < count && player.IsBattleActive; i++)
            {
                var enemy = colliders[i].GetComponentInParent<CrusaderTankAI>();
                if (enemy == null) continue;

                var health = enemy.GetComponent<ActorHealth>();
                if (health != null && !health.IsDead && hitTargets.Add(health))
                    enemy.TakeInterruptingHit(player.AttackDamage);
            }
        }

        private void OnDisable()
        {
            holder = null;
            handAttach = null;
            trackedHand = null;
            head = null;
            player = null;
            ResetSwing();
        }

        private void ResetSwing()
        {
            hitTargets.Clear();
            hasPreviousPose = false;
            swinging = false;
            slowTime = 0f;
        }
    }
}

