using UnityEngine;
#if UNITY_EDITOR && ENABLE_VR
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.Utilities;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
#endif

namespace ThroneSiege.Player
{
#if UNITY_EDITOR && ENABLE_VR
    [DefaultExecutionOrder(XRInteractionUpdateOrder.k_LocomotionProviders - 1)]
#endif
    [DisallowMultipleComponent]
    public sealed class XRSimulatorKeyboardLocomotion : MonoBehaviour
    {
#if UNITY_EDITOR && ENABLE_VR
        private ActionBasedContinuousMoveProvider moveProvider;
        private XRDeviceSimulator simulator;
        private MeshRenderer vignetteRenderer;
        private bool originalVignetteRenderingOff;
        private InputActionProperty originalLeftMove;
        private InputActionProperty originalRightMove;
        private const string SkullFireKey = "<Keyboard>/x";
        private const string AxisConstraintKey = "<Keyboard>/f8";
        private InputAction keyboardMove;
        private InputAction xConstraintAction;
        private int xConstraintBindingIndex = -1;
        private float originalBodyTranslateMultiplier;
        private bool keyboardMoveApplied;
        private bool clearingSimulatedStick;

        private void Awake()
        {
            moveProvider = GetComponentInChildren<ActionBasedContinuousMoveProvider>();
            var vignette = GetComponentInChildren<TunnelingVignetteController>(true);
            if (vignette != null && vignette.TryGetComponent(out vignetteRenderer))
                originalVignetteRenderingOff = vignetteRenderer.forceRenderingOff;
        }

        private void OnEnable()
        {
            InputState.onChange += ClearStalePrimaryAxis;
        }

        private void Start()
        {
            Update();
        }

        private void Update()
        {
            if (moveProvider == null) return;

            var activeSimulator = XRDeviceSimulator.instance;
            if (activeSimulator != simulator)
            {
                RestoreSimulator();
                if (activeSimulator != null) ConfigureSimulator(activeSimulator);
            }

            if (keyboardMove == null) return;
            if (simulator == null || !simulator.isActiveAndEnabled)
            {
                ApplyMoveActions(originalLeftMove, originalRightMove, false);
                return;
            }

            if (simulator.manipulatingFPS)
            {
                ApplyMoveActions(new InputActionProperty(keyboardMove), default, true);

                // 원본 이동 액션이 잠긴 동안 키보드 이동도 멈춘다.
                bool canMove = moveProvider.isActiveAndEnabled && originalLeftMove.action.enabled;
                if (canMove != keyboardMove.enabled)
                {
                    if (canMove) keyboardMove.Enable();
                    else keyboardMove.Disable();
                }
                return;
            }

            // 현재 조작 입력이 해당 스틱을 갱신할 때만 그 손의 이동 액션을 연결한다.
            GetActivePrimaryAxes(simulator, out bool useLeftStick, out bool useRightStick);
            ApplyMoveActions(useLeftStick ? originalLeftMove : default,
                useRightStick ? originalRightMove : default, false);
        }

        private void ConfigureSimulator(XRDeviceSimulator activeSimulator)
        {
            originalLeftMove = moveProvider.leftHandMoveAction;
            originalRightMove = moveProvider.rightHandMoveAction;
            if (originalLeftMove.action == null) return;

            keyboardMove = new InputAction("Simulator Keyboard Move", InputActionType.Value,
                expectedControlType: "Vector2");
            keyboardMove.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");

            simulator = activeSimulator;
            originalBodyTranslateMultiplier = simulator.keyboardBodyTranslateMultiplier;
            simulator.keyboardBodyTranslateMultiplier = 0f;

            // X는 해골 발사에 사용하므로 기본 X축 제한 키를 이 씬에서만 옮긴다.
            xConstraintAction = simulator.xConstraintAction?.action;
            if (xConstraintAction == null) return;

            for (int i = 0; i < xConstraintAction.bindings.Count; i++)
            {
                var binding = xConstraintAction.bindings[i];
                if (binding.path != SkullFireKey || binding.hasOverrides) continue;

                xConstraintAction.ApplyBindingOverride(i, AxisConstraintKey);
                xConstraintBindingIndex = i;
                break;
            }
        }

        private void ClearStalePrimaryAxis(InputDevice device, InputEventPtr eventPtr)
        {
            // 시뮬레이터의 직접 상태 쓰기만 처리하며, 아래 중립값 쓰기에는 재진입하지 않는다.
            if (clearingSimulatedStick || eventPtr.valid || !(device is XRSimulatedController controller) ||
                controller.primary2DAxis.ReadUnprocessedValue().Equals(Vector2.zero))
                return;

            var activeSimulator = XRDeviceSimulator.instance;
            if (activeSimulator == null || !activeSimulator.isActiveAndEnabled) return;

            GetActivePrimaryAxes(activeSimulator, out bool leftActive, out bool rightActive);
            bool isLeft = controller.usages.Contains(CommonUsages.LeftHand);
            bool isRight = controller.usages.Contains(CommonUsages.RightHand);
            if ((!isLeft && !isRight) || (isLeft && leftActive) || (isRight && rightActive)) return;

            // Input System 1.7은 상태 변경 콜백 이후에 액션에 알린다.
            clearingSimulatedStick = true;
            try
            {
                InputState.Change(controller.primary2DAxis, Vector2.zero);
            }
            finally
            {
                clearingSimulatedStick = false;
            }
        }

        private static void GetActivePrimaryAxes(XRDeviceSimulator activeSimulator, out bool left, out bool right)
        {
            bool leftSelected = activeSimulator.manipulatingLeftController;
            bool rightSelected = activeSimulator.manipulatingRightController;
            bool primaryAxisSelected =
                (activeSimulator.axis2DTargets & XRDeviceSimulator.Axis2DTargets.Primary2DAxis) != 0;
            bool selectedHasInput = primaryAxisSelected && HasAxisInput(activeSimulator.axis2DAction);
            bool restingHasInput = primaryAxisSelected && (leftSelected != rightSelected) &&
                HasAxisInput(activeSimulator.restingHandAxis2DAction);

            left = leftSelected ? selectedHasInput : restingHasInput;
            right = rightSelected ? selectedHasInput : restingHasInput;
        }

        private static bool HasAxisInput(InputActionReference reference)
        {
            return (reference?.action?.ReadValue<Vector2>() ?? Vector2.zero) != Vector2.zero;
        }

        private void ApplyMoveActions(InputActionProperty left, InputActionProperty right, bool useKeyboardMove)
        {
            if (moveProvider.leftHandMoveAction != left)
                moveProvider.leftHandMoveAction = left;
            if (moveProvider.rightHandMoveAction != right)
                moveProvider.rightHandMoveAction = right;

            if (keyboardMoveApplied == useKeyboardMove) return;
            keyboardMoveApplied = useKeyboardMove;
            if (vignetteRenderer != null)
                vignetteRenderer.forceRenderingOff = useKeyboardMove || originalVignetteRenderingOff;
        }

        private void RestoreSimulator()
        {
            if (keyboardMove != null && moveProvider != null)
                ApplyMoveActions(originalLeftMove, originalRightMove, false);
            keyboardMove?.Dispose();
            keyboardMove = null;
            if (xConstraintBindingIndex >= 0 &&
                xConstraintAction.bindings[xConstraintBindingIndex].overridePath == AxisConstraintKey)
                xConstraintAction.RemoveBindingOverride(xConstraintBindingIndex);
            xConstraintBindingIndex = -1;
            xConstraintAction = null;

            if (simulator != null) simulator.keyboardBodyTranslateMultiplier = originalBodyTranslateMultiplier;
            simulator = null;
        }

        private void OnDisable()
        {
            InputState.onChange -= ClearStalePrimaryAxis;
            RestoreSimulator();
        }
#endif
    }
}

