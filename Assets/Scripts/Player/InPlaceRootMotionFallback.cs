using UnityEngine;
using UnityStandardAssets.Characters.ThirdPerson;

namespace ThroneSiege.Player
{
    // 제자리 애니메이션에서도 Standard Assets 3인칭 컨트롤러가 이동하도록 보완한다.
    // ThirdPersonCharacter는 원래 Animator.deltaPosition으로 수평 속도를 계산한다.
    // 클립에 루트 이동이 없으면 이 컴포넌트가 수평 이동 속도를 제공한다.
    [DefaultExecutionOrder(1000)]
    [RequireComponent(typeof(Animator), typeof(Rigidbody), typeof(CapsuleCollider))]
    public sealed class InPlaceRootMotionFallback : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float moveSpeed = 3.5f;
        [Tooltip("공중에서 유지할 점프 클립의 최대 진행 비율")]
        [SerializeField, Range(0.5f, 0.95f)] private float fallPoseTime = 0.7f;
        [Tooltip("걷기 모션을 유지할 발밑 높이 차이")]
        [SerializeField, Min(0f)] private float groundMotionTolerance = 0.18f;
        [Tooltip("접지가 끊겨도 걷기 모션을 유지할 시간")]
        [SerializeField, Min(0f)] private float groundMotionGrace = 0.12f;
        [Tooltip("이 값 이하의 루트 이동은 Standard Assets의 Forward 값으로 보완")]
        [SerializeField, Min(0f)] private float rootMotionThreshold = 0.0001f;

        private Animator animator;
        private Rigidbody body;
        private CapsuleCollider capsule;
        private ThirdPersonUserControl input;
        private PlayerCombat combat;
        private ThirdPersonCharacter character;
        private float takeoffSpeed;
        private bool walkingGrounded;
        private float groundMotionElapsed;
        public bool MovementLocked => combat != null && (combat.IsAttacking || combat.IsTransforming);

        private void FixedUpdate()
        {
            // ThirdPersonUserControl과 ThirdPersonCharacter 처리 후,
            // AnimatePhysics가 전이를 평가하기 전에 지면 상태를 반영한다.
            // LateUpdate에서 처리하면 다음 물리 갱신 때 이동 컴포넌트가 OnGround를 덮어쓴다.
            UpdateWalkingGrounded();
            UpdateGroundParameters();
        }

        private void Awake()
        {
            animator = GetComponent<Animator>();
            body = GetComponent<Rigidbody>();
            capsule = GetComponent<CapsuleCollider>();
            combat = GetComponent<PlayerCombat>();
            character = GetComponent<ThirdPersonCharacter>();

            input = GetComponent<ThirdPersonUserControl>();
        }

        private void LateUpdate()
        {
            // 이동 컨트롤러와 같은 접지 결과를 사용한다.
            if (animator.updateMode != AnimatorUpdateMode.AnimatePhysics)
                UpdateGroundParameters();
            float speed = Mathf.Abs(animator.GetFloat("Forward"));
            animator.SetFloat("MoveSpeed", MovementLocked ? 0f : speed, 0.1f, Time.deltaTime);
        }

        private void UpdateGroundParameters()
        {
            bool grounded = walkingGrounded;
            animator.SetBool("OnGround", grounded);
            animator.SetFloat("Jump", grounded ? 0f : body.velocity.y);
            if (grounded)
            {
                takeoffSpeed = 0f;
                animator.ResetTrigger("JumpRequested");
                animator.SetFloat("AirborneTime", 0f);
                return;
            }

            takeoffSpeed = Mathf.Max(takeoffSpeed, body.velocity.y);
            // 상승·하강 속도로 자세를 맞추고, 착지 동작은 실제 접지 전까지 재생하지 않는다.
            animator.SetFloat("AirborneTime", CalculateAirborneTime(body.velocity.y, takeoffSpeed, fallPoseTime));
        }

        private void UpdateWalkingGrounded()
        {
            // 모션에만 유예를 적용하고 실제 이동·점프의 접지 판정은 유지한다.
            if (character != null && character.IsGrounded)
            {
                walkingGrounded = true;
                groundMotionElapsed = 0f;
                return;
            }

            groundMotionElapsed += Time.fixedDeltaTime;
            walkingGrounded = ShouldKeepWalking(walkingGrounded, character != null && character.IsJumping,
                groundMotionElapsed, groundMotionGrace) && HasNearbyGround();
        }

        internal static bool ShouldKeepWalking(bool wasWalking, bool jumped, float elapsed, float grace)
        {
            return wasWalking && !jumped && elapsed <= grace;
        }

        private bool HasNearbyGround()
        {
            Bounds bounds = capsule.bounds;
            float radius = Mathf.Min(bounds.extents.x, bounds.extents.z);
            float probeRadius = Mathf.Max(0.001f, radius - 0.01f);
            Vector3 origin = new Vector3(bounds.center.x, bounds.min.y + radius + 0.1f, bounds.center.z);
            foreach (RaycastHit hit in Physics.SphereCastAll(origin, probeRadius, Vector3.down,
                0.1f + groundMotionTolerance + (radius - probeRadius),
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (hit.rigidbody == body || hit.transform.IsChildOf(transform) ||
                    hit.distance <= 0f || hit.normal.y < 0.5f) continue;
                return true;
            }
            return false;
        }

        internal static float CalculateAirborneTime(float verticalSpeed, float launchSpeed, float fallPose)
        {
            // 점프 없이 발판에서 떨어졌다면 바로 낙하 자세를 사용한다.
            if (launchSpeed <= 0.1f) return fallPose;
            return Mathf.Clamp(0.5f - verticalSpeed / (2f * launchSpeed), 0f, fallPose);
        }

        private void OnAnimatorMove()
        {
            if (animator == null || body == null || capsule == null) return;
            if (MovementLocked)
            {
                body.velocity = new Vector3(0f, body.velocity.y, 0f);
                return;
            }
            // 유효한 루트 이동이 있는 클립은 ThirdPersonCharacter가 처리한다.
            if (animator.deltaPosition.sqrMagnitude > rootMotionThreshold * rootMotionThreshold)
            {
                return;
            }

            if (character == null || !character.IsGrounded)
            {
                return;
            }

            float forward = input != null && input.enabled ? animator.GetFloat("Forward") : 0f;
            Vector3 desiredMove = transform.forward * forward;
            // 수평으로 지형을 밀지 않고 접지한 경사면을 따라 이동한다.
            desiredMove = Vector3.ProjectOnPlane(desiredMove, character.GroundNormal).normalized * Mathf.Abs(forward);

            Vector3 velocity = body.velocity;
            velocity.x = desiredMove.x * moveSpeed;
            velocity.y = desiredMove.y * moveSpeed;
            velocity.z = desiredMove.z * moveSpeed;
            body.velocity = velocity;
        }
    }
}
