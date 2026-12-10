using System.Collections.Generic;
using ThroneSiege.AI;
using ThroneSiege.Combat;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

namespace ThroneSiege.Player
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(XRGrabInteractable))]
    public sealed class XRScytheStrike : MonoBehaviour
    {
        [SerializeField] private BoxCollider blade;
        [SerializeField, Min(0.1f)] private float minimumSwingSpeed = 1.5f;
        [SerializeField, Min(0f)] private float swingResetTime = 0.08f;

        private readonly HashSet<ActorHealth> hitTargets = new HashSet<ActorHealth>();
        private readonly Collider[] overlaps = new Collider[32];
        private XRGrabInteractable grab;
        private IXRSelectInteractor holder;
        private PlayerStats player;
        private Transform handAttach;
        private Vector3 bladeCenterInGrip;
        private Quaternion bladeRotationInGrip;
        private Vector3 bladeHalfExtents;
        private Pose previousBladePose;
        private bool hasPreviousPose;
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
                player.Health.IsDead || handAttach == null || blade == null || !blade.enabled)
            {
                ResetSwing();
                return;
            }

            Transform origin = player.transform;
            Vector3 worldCenter = handAttach.position + handAttach.rotation * bladeCenterInGrip;
            Quaternion worldRotation = handAttach.rotation * bladeRotationInGrip;
            var current = new Pose(origin.InverseTransformPoint(worldCenter),
                Quaternion.Inverse(origin.rotation) * worldRotation);

            float elapsed = Time.deltaTime;
            if (hasPreviousPose && elapsed > 0f)
            {
                Vector3 tip = Vector3.left * bladeHalfExtents.x;
                Vector3 previousTip = previousBladePose.position + previousBladePose.rotation * tip;
                Vector3 currentTip = current.position + current.rotation * tip;
                float speed = Vector3.Distance(previousTip, currentTip) / elapsed;

                slowTime = speed < minimumSwingSpeed * 0.5f ? slowTime + elapsed : 0f;
                if (slowTime > 0f && slowTime >= swingResetTime)
                    hitTargets.Clear();

                if (speed >= minimumSwingSpeed)
                    CheckBladeSweep(origin, current);
            }

            previousBladePose = current;
            hasPreviousPose = true;
        }

        private void UpdateHolder(IXRSelectInteractor nextHolder)
        {
            ResetSwing();
            holder = nextHolder;
            player = nextHolder != null ? nextHolder.transform.GetComponentInParent<PlayerStats>() : null;
            handAttach = player != null ? nextHolder.GetAttachTransform(grab) : null;
            if (handAttach == null || blade == null) return;

            Transform weaponAttach = grab.GetAttachTransform(nextHolder);
            Quaternion inverseGrip = Quaternion.Inverse(weaponAttach.rotation);
            bladeCenterInGrip = inverseGrip * (blade.transform.TransformPoint(blade.center) - weaponAttach.position);
            bladeRotationInGrip = inverseGrip * blade.transform.rotation;
            bladeHalfExtents = Vector3.Scale(blade.size * 0.5f, blade.transform.lossyScale);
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
                EnemyStats enemy = colliders[i].GetComponentInParent<EnemyStats>();
                if (enemy != null && enemy.Health != null && !enemy.Health.IsDead && hitTargets.Add(enemy.Health))
                    enemy.Health.TakeDamage(player.AttackDamage);
            }
        }

        private void OnDisable()
        {
            holder = null;
            handAttach = null;
            player = null;
            ResetSwing();
        }

        private void ResetSwing()
        {
            hitTargets.Clear();
            hasPreviousPose = false;
            slowTime = 0f;
        }
    }
}

