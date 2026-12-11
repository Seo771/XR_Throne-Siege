using ThroneSiege.Combat;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ThroneSiege.Player
{
    [DefaultExecutionOrder(-10)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerStats))]
    public sealed class PlayerSkullSkill : MonoBehaviour
    {
        [SerializeField] private SkullProjectile projectilePrefab;
        [SerializeField, Min(0f)] private float damage = 40f;
        [SerializeField, Min(0f)] private float cooldown = 5f;
        [SerializeField] private Vector3 spawnOffset = new Vector3(0f, 1.2f, 0.7f);
        [SerializeField, Range(0f, 60f)] private float phaseTwoSpreadAngle = 15f;
        public float CooldownRemaining => Mathf.Max(0f, nextUseTime - Time.time);
        public bool UsedThisFrame => lastUseFrame == Time.frameCount;
        private PlayerStats stats;
        private PlayerCombat combat;
        private Animator animator;
        private BattleManager battle;
        private XROrigin xrOrigin;
        private InputAction xrFireAction;
        private float nextUseTime;
        private int lastUseFrame = -1;

        private void Awake()
        {
            stats = GetComponent<PlayerStats>();
            combat = GetComponent<PlayerCombat>();
            animator = GetComponent<Animator>();
            if (TryGetComponent(out xrOrigin))
            {
                xrFireAction = new InputAction("XR Skull Fire", InputActionType.Button,
                    "<XRController>{LeftHand}/{PrimaryButton}");
                xrFireAction.AddBinding("<Keyboard>/x");
            }
            foreach (var candidate in FindObjectsOfType<BattleManager>())
                if (candidate.gameObject.scene == gameObject.scene)
                {
                    battle = candidate;
                    break;
                }
        }

        private void OnEnable()
        {
            stats.BattleReset += ResetCooldown;
            xrFireAction?.Enable();
        }

        private void OnDisable()
        {
            xrFireAction?.Disable();
            stats.BattleReset -= ResetCooldown;
        }

        private void OnDestroy() => xrFireAction?.Dispose();

        private void ResetCooldown()
        {
            nextUseTime = 0f;
            lastUseFrame = -1;
        }

        private void Update()
        {
            bool pressed = xrFireAction != null
                ? xrFireAction.WasPressedThisFrame()
                : Keyboard.current?.qKey.wasPressedThisFrame == true;
            if (pressed) TryUse();
        }

        public bool TryUse()
        {
            if (!isActiveAndEnabled || projectilePrefab == null || !stats.IsBattleActive || stats.Health.IsDead ||
                Time.time < nextUseTime || (battle != null &&
                    (battle.State != BattleManager.BattleState.Fighting || battle.IsPhaseTransitionPaused)))
                return false;

            Vector3 origin;
            Vector3 offset;
            Vector3 forward;
            Vector3 up = Vector3.up;
            if (xrOrigin != null)
            {
                Camera aimCamera = xrOrigin.Camera;
                if (aimCamera == null || !aimCamera.isActiveAndEnabled) return false;

                Transform aim = aimCamera.transform;
                origin = aim.position;
                forward = aim.forward;
                up = aim.up;
                offset = forward * spawnOffset.z;
            }
            else
            {
                if (combat == null || combat.IsAttacking || combat.IsTransforming || combat.IsPhaseTwoPending ||
                    animator == null || !animator.isActiveAndEnabled || animator.runtimeAnimatorController == null ||
                    animator.IsInTransition(0) || !animator.GetCurrentAnimatorStateInfo(0).IsName("Grounded") ||
                    !animator.GetBool("OnGround")) return false;

                origin = transform.position + Vector3.up * spawnOffset.y;
                offset = transform.TransformDirection(new Vector3(spawnOffset.x, 0f, spawnOffset.z));
                forward = transform.forward;
            }

            foreach (var hit in Physics.RaycastAll(origin, offset.normalized, offset.magnitude,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (!SkullProjectile.IsOwnerCollider(hit.collider, transform)) return false;
            nextUseTime = Time.time + cooldown;
            lastUseFrame = Time.frameCount;
            int count = stats.IsPhaseTwo ? 3 : 1;
            var projectiles = new SkullProjectile[count];
            for (int i = 0; i < count; i++)
            {
                float angle = count == 1 ? 0f : (i - 1) * phaseTwoSpreadAngle;
                Vector3 direction = Quaternion.AngleAxis(angle, Vector3.up) * forward;
                var projectile = Instantiate(projectilePrefab, origin + offset, Quaternion.LookRotation(direction, up));
                projectile.Launch(stats, battle, direction, damage, 1f / count);
                for (int j = 0; j < i; j++)
                    foreach (var current in projectile.GetComponentsInChildren<Collider>())
                        foreach (var previous in projectiles[j].GetComponentsInChildren<Collider>())
                            Physics.IgnoreCollision(current, previous);
                projectiles[i] = projectile;
            }
            return true;
        }
    }
}
