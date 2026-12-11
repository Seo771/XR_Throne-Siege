using ThroneSiege.Combat;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

namespace ThroneSiege.Player
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerStats), typeof(XRPlayerTrackingTarget))]
    public sealed class XRPhaseTwoTransition : MonoBehaviour
    {
        private const float CircleGroundOffset = 0.035f;

        [SerializeField] private BattleManager battle;
        [SerializeField] private TeleportationArea arenaTeleportArea;
        [SerializeField] private AudioClip roar;
        [SerializeField] private GameObject magicCirclePrefab;
        [SerializeField, Min(0.05f)] private float duration = 3f;
        [SerializeField, Min(0f)] private float pushRadius = 5f;
        [SerializeField, Min(0f)] private float pushDistance = 6f;
        [SerializeField, Min(0.05f)] private float pushDuration = 0.3f;

        private PlayerStats player;
        private XRPlayerTrackingTarget tracking;
        private LocomotionSystem locomotion;
        private XROrigin suspendedOrigin;
        private bool reenableArenaTeleport;
        private GameObject roarObject;
        private GameObject magicCircle;
        private float elapsed;
        private bool transitioning;
        private bool wasInvulnerable;

        private void Awake()
        {
            player = GetComponent<PlayerStats>();
            tracking = GetComponent<XRPlayerTrackingTarget>();
            locomotion = GetComponentInChildren<LocomotionSystem>();
        }

        private void OnEnable()
        {
            player.PhaseTwoEntered += BeginTransition;
            player.BattleEnded += EndTransition;
            player.BattleReset += EndTransition;
        }

        private void OnDisable()
        {
            player.PhaseTwoEntered -= BeginTransition;
            player.BattleEnded -= EndTransition;
            player.BattleReset -= EndTransition;
            EndTransition();
        }

        private void BeginTransition()
        {
            if (battle == null || battle.State != BattleManager.BattleState.Fighting || transitioning)
                return;

            transitioning = true;
            elapsed = 0f;
            wasInvulnerable = player.Health.IsInvulnerable;
            player.Health.SetInvulnerable(true);
            battle.SetPhaseTransitionPaused(true);
            SuspendLocomotion();

            Transform groundTarget = tracking.Target;
            Vector3 center = groundTarget.position;
            battle.PushNearbyEnemies(transform, center, pushRadius, pushDistance, pushDuration);
            if (magicCirclePrefab != null)
            {
                magicCircle = Instantiate(magicCirclePrefab, center + Vector3.up * CircleGroundOffset,
                    Quaternion.identity, groundTarget);
            }

            if (roar == null) return;

            roarObject = new GameObject("Phase Two Roar");
            roarObject.transform.SetParent(transform, false);
            var source = roarObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.PlayOneShot(roar, 0.7f);
        }

        private void Update()
        {
            if (!transitioning) return;
            elapsed += Time.deltaTime;
            if (elapsed >= duration) EndTransition();
        }

        private void SuspendLocomotion()
        {
            reenableArenaTeleport = arenaTeleportArea != null && arenaTeleportArea.enabled;
            if (reenableArenaTeleport) arenaTeleportArea.enabled = false;

            if (locomotion == null) return;
            // 기존 XRI Provider의 이동 대상만 분리하고 카메라·컨트롤러의 추적은 유지한다.
            suspendedOrigin = locomotion.xrOrigin;
            locomotion.xrOrigin = null;
        }

        private void ResumeLocomotion()
        {
            if (locomotion != null && locomotion.xrOrigin == null && suspendedOrigin != null)
                locomotion.xrOrigin = suspendedOrigin;
            suspendedOrigin = null;

            if (reenableArenaTeleport && arenaTeleportArea != null)
                arenaTeleportArea.enabled = true;
            reenableArenaTeleport = false;
        }

        private void EndTransition()
        {
            if (!transitioning) return;
            transitioning = false;
            ResumeLocomotion();
            player.Health.SetInvulnerable(player.IsBattleActive && wasInvulnerable);
            if (battle != null) battle.SetPhaseTransitionPaused(false);
            if (magicCircle != null)
            {
                magicCircle.SetActive(false);
                Destroy(magicCircle);
                magicCircle = null;
            }
            if (roarObject != null) Destroy(roarObject);
            roarObject = null;
        }
    }
}