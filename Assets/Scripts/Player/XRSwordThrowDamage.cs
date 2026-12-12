using ThroneSiege.AI;
using ThroneSiege.Combat;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

namespace ThroneSiege.Player
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(XRGrabInteractable), typeof(Rigidbody))]
    public sealed class XRSwordThrowDamage : MonoBehaviour
    {
        private XRGrabInteractable sword;
        private Rigidbody body;
        private BattleManager battle;
        private PlayerStats thrower;
        private float minimumSpeedSquared;
        private float damage;
        private float impactSpeedSquared;
        private bool waitingForThrowVelocity;

        internal void Configure(BattleManager manager, float minimumSpeed, float hitDamage)
        {
            battle = manager;
            minimumSpeedSquared = minimumSpeed * minimumSpeed;
            damage = hitDamage;
        }

        private void Awake()
        {
            sword = GetComponent<XRGrabInteractable>();
            body = GetComponent<Rigidbody>();
        }

        private void OnEnable()
        {
            sword.selectEntered.AddListener(OnSelected);
            sword.selectExited.AddListener(OnReleased);
        }

        private void OnDisable()
        {
            sword.selectEntered.RemoveListener(OnSelected);
            sword.selectExited.RemoveListener(OnReleased);
            ClearThrow();
        }

        private void OnSelected(SelectEnterEventArgs args) => ClearThrow();

        private void OnReleased(SelectExitEventArgs args)
        {
            ClearThrow();
            if (args.isCanceled || sword.isSelected || !(args.interactorObject is XRBaseControllerInteractor hand))
                return;

            thrower = hand.GetComponentInParent<PlayerStats>();
            if (!CanDamage())
            {
                ClearThrow();
                return;
            }
            waitingForThrowVelocity = true;
        }

        private void LateUpdate()
        {
            if (!waitingForThrowVelocity) return;

            // XRI는 선택 해제 후 LateUpdate에서 실제로 던지는 속도를 적용한다.
            waitingForThrowVelocity = false;
            if (sword.isSelected || body.isKinematic || body.velocity.sqrMagnitude < minimumSpeedSquared)
                ClearThrow();
        }

        private void FixedUpdate()
        {
            if (thrower != null && !waitingForThrowVelocity)
                impactSpeedSquared = body.velocity.sqrMagnitude;
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (!IsExternalContact(collision.collider)) return;

            bool canHit = !waitingForThrowVelocity && impactSpeedSquared >= minimumSpeedSquared && CanDamage();
            ClearThrow();
            if (!canHit) return;

            var enemy = collision.collider.GetComponentInParent<CrusaderTankAI>();
            if (enemy != null) enemy.TakeInterruptingHit(damage);
        }

        private void OnCollisionStay(Collision collision)
        {
            if (IsExternalContact(collision.collider)) ClearThrow();
        }

        private bool IsExternalContact(Collider other)
        {
            return thrower != null && !other.transform.IsChildOf(thrower.transform);
        }

        private bool CanDamage()
        {
            return thrower != null && thrower.IsBattleActive && battle != null &&
                battle.State == BattleManager.BattleState.Fighting && !battle.IsPhaseTransitionPaused;
        }

        private void ClearThrow()
        {
            thrower = null;
            waitingForThrowVelocity = false;
            impactSpeedSquared = 0f;
        }
    }
}
