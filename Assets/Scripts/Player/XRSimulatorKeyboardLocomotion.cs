using UnityEngine;
#if UNITY_EDITOR && ENABLE_VR
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
#endif

namespace ThroneSiege.Player
{
    [DefaultExecutionOrder(-40)]
    [DisallowMultipleComponent]
    public sealed class XRSimulatorKeyboardLocomotion : MonoBehaviour
    {
#if UNITY_EDITOR && ENABLE_VR
        private ActionBasedContinuousMoveProvider moveProvider;
        private XRDeviceSimulator simulator;
        private MeshRenderer vignetteRenderer;
        private bool originalVignetteRenderingOff;
        private InputActionProperty originalMove;
        private InputAction keyboardMove;
        private float originalBodyTranslateMultiplier;
        private bool keyboardMoveApplied;

        private void Awake()
        {
            moveProvider = GetComponentInChildren<ActionBasedContinuousMoveProvider>();
            var vignette = GetComponentInChildren<TunnelingVignetteController>(true);
            if (vignette != null && vignette.TryGetComponent(out vignetteRenderer))
                originalVignetteRenderingOff = vignetteRenderer.forceRenderingOff;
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

            // 손을 직접 조작할 때는 시뮬레이터의 기존 스틱 입력을 사용한다.
            bool useKeyboardMove = keyboardMove != null && simulator != null &&
                simulator.isActiveAndEnabled && simulator.manipulatingFPS && originalMove.action.enabled;
            ApplyKeyboardMove(useKeyboardMove);
        }

        private void ConfigureSimulator(XRDeviceSimulator activeSimulator)
        {
            originalMove = moveProvider.leftHandMoveAction;
            if (originalMove.action == null) return;

            keyboardMove = originalMove.action.Clone();
            keyboardMove.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");

            simulator = activeSimulator;
            originalBodyTranslateMultiplier = simulator.keyboardBodyTranslateMultiplier;
            simulator.keyboardBodyTranslateMultiplier = 0f;
        }

        private void ApplyKeyboardMove(bool enabled)
        {
            if (moveProvider == null || keyboardMoveApplied == enabled) return;

            moveProvider.leftHandMoveAction = enabled ? new InputActionProperty(keyboardMove) : originalMove;
            keyboardMoveApplied = enabled;
            if (vignetteRenderer != null)
                vignetteRenderer.forceRenderingOff = enabled || originalVignetteRenderingOff;
        }

        private void RestoreSimulator()
        {
            ApplyKeyboardMove(false);
            keyboardMove?.Dispose();
            keyboardMove = null;
            if (simulator != null) simulator.keyboardBodyTranslateMultiplier = originalBodyTranslateMultiplier;
            simulator = null;
        }

        private void OnDisable()
        {
            RestoreSimulator();
        }
#endif
    }
}

