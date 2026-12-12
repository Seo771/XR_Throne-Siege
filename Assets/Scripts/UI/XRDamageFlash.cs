using ThroneSiege.Combat;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.UI;

namespace ThroneSiege.UI
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Canvas), typeof(CanvasGroup))]
    public sealed class XRDamageFlash : MonoBehaviour
    {
        [SerializeField] private ActorHealth health;
        [SerializeField] private Image flashImage;
        [SerializeField, Min(0.01f)] private float fadeInDuration = 0.12f;
        [SerializeField, Min(0.01f)] private float holdAfterHit = 0.4f;
        [SerializeField, Min(0.01f)] private float fadeOutDuration = 0.35f;

        private Camera headCamera;
        private CanvasGroup fadeGroup;
        private bool fadingIn;
        private float fadeOutStartsAt;

        private void Awake()
        {
            fadeGroup = GetComponent<CanvasGroup>();
            Hide();
            if (health == null || !health.TryGetComponent(out XROrigin origin)) return;

            headCamera = origin.Camera;
            if (headCamera == null) return;

            transform.SetParent(headCamera.transform, false);
            GetComponent<Canvas>().worldCamera = headCamera;
        }

        private void OnEnable()
        {
            if (headCamera == null || health == null || flashImage == null) return;

            health.Damaged += Show;
            health.Died += Hide;
        }

        private void OnDisable()
        {
            if (health != null)
            {
                health.Damaged -= Show;
                health.Died -= Hide;
            }

            Hide();
        }

        private void Update()
        {
            if (flashImage == null || !flashImage.enabled) return;

            if (fadingIn)
            {
                fadeGroup.alpha = Mathf.MoveTowards(fadeGroup.alpha, 1f, Time.unscaledDeltaTime / fadeInDuration);
                fadingIn = fadeGroup.alpha < 1f;
                return;
            }

            if (Time.unscaledTime < fadeOutStartsAt) return;

            fadeGroup.alpha = Mathf.MoveTowards(fadeGroup.alpha, 0f, Time.unscaledDeltaTime / fadeOutDuration);
            if (fadeGroup.alpha <= 0f) Hide();
        }

        private void Show()
        {
            fadeOutStartsAt = Time.unscaledTime + holdAfterHit;
            if (flashImage.enabled) return;

            fadingIn = true;
            flashImage.enabled = true;
        }

        private void Hide()
        {
            fadingIn = false;
            if (fadeGroup != null) fadeGroup.alpha = 0f;
            if (flashImage != null) flashImage.enabled = false;
        }
    }
}
