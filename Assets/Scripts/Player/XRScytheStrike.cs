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
        [SerializeField] private BattleManager battle;
        [SerializeField] private AudioSource swingAudio;
        [SerializeField, Min(0.1f)] private float minimumSwingSpeed = 1.5f;
        [SerializeField, Min(0f)] private float swingResetTime = 0.08f;

        private readonly HashSet<ActorHealth> hitTargets = new HashSet<ActorHealth>();
        private HashSet<CrusaderTankAI> bladeContacts = new HashSet<CrusaderTankAI>();
        private HashSet<CrusaderTankAI> sampleContacts = new HashSet<CrusaderTankAI>();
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
        private bool swingInProgress;
        private bool swingCanDamage;
        private float nextSwingTime;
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
                player.Health.IsDead || (battle != null && battle.IsPhaseTransitionPaused) ||
                handAttach == null || trackedHand == null || blade == null || !blade.enabled)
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
            bool checkForHits = false;
            float elapsed = Time.deltaTime;
            if (hasPreviousPose && elapsed > 0f)
            {
                float speed = Vector3.Distance(previousMotionTip, motionTip) / elapsed;
                slowTime = speed < minimumSwingSpeed * 0.5f ? slowTime + elapsed : 0f;
                if (slowTime > 0f && slowTime >= swingResetTime)
                {
                    swingInProgress = false;
                    swingCanDamage = false;
                    hitTargets.Clear();
                }

                if (speed >= minimumSwingSpeed)
                {
                    if (!swingInProgress)
                    {
                        swingInProgress = true;
                        swingCanDamage = Time.time >= nextSwingTime;
                        if (swingCanDamage) nextSwingTime = Time.time + player.AttackCooldown;
                    }
                    checkForHits = swingCanDamage;
                }
            }

            if (checkForHits)
                CheckBladeSweep(origin, current);
            else
            {
                bladeContacts.Clear();
                CollectBladeContacts(worldCenter, worldRotation, bladeContacts);
            }

            previousMotionTip = motionTip;
            previousBladePose = current;
            hasPreviousPose = true;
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

            // 이미 닿아 있거나 리그 이동만으로 겹친 대상은 기존 접촉으로 본다.
            CollectBladeContacts(origin.TransformPoint(previousBladePose.position),
                origin.rotation * previousBladePose.rotation, bladeContacts);

            for (int i = 1; i <= samples && player.IsBattleActive; i++)
            {
                float fraction = (float)i / samples;
                Vector3 center = origin.TransformPoint(
                    Vector3.Lerp(previousBladePose.position, current.position, fraction));
                Quaternion rotation = origin.rotation *
                    Quaternion.Slerp(previousBladePose.rotation, current.rotation, fraction);

                sampleContacts.Clear();
                CollectBladeContacts(center, rotation, sampleContacts);
                foreach (CrusaderTankAI enemy in sampleContacts)
                {
                    if (!player.IsBattleActive) break;
                    if (!bladeContacts.Contains(enemy)) ApplyHit(enemy);
                }

                (bladeContacts, sampleContacts) = (sampleContacts, bladeContacts);
            }
        }

        private void CollectBladeContacts(Vector3 center, Quaternion rotation, HashSet<CrusaderTankAI> contacts)
        {
            Collider[] results = overlaps;
            int count = Physics.OverlapBoxNonAlloc(center, bladeHalfExtents, results, rotation,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            if (count == results.Length)
            {
                results = Physics.OverlapBox(center, bladeHalfExtents, rotation,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                count = results.Length;
            }

            for (int i = 0; i < count; i++)
            {
                var enemy = results[i].GetComponentInParent<CrusaderTankAI>();
                if (enemy != null) contacts.Add(enemy);
            }
        }

        private void ApplyHit(CrusaderTankAI enemy)
        {
            var health = enemy.GetComponent<ActorHealth>();
            if (health == null || health.IsDead || hitTargets.Contains(health)) return;

            float previousHealth = health.CurrentHealth;
            enemy.TakeInterruptingHit(player.AttackDamage);
            if (health.CurrentHealth >= previousHealth) return;

            hitTargets.Add(health);
            if (hitTargets.Count == 1 && swingAudio != null && swingAudio.clip != null)
                swingAudio.PlayOneShot(swingAudio.clip);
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
            bladeContacts.Clear();
            sampleContacts.Clear();
            hasPreviousPose = false;
            swingInProgress = false;
            swingCanDamage = false;
            slowTime = 0f;
        }
    }
}

