using UnityEngine;

namespace ThroneSiege.UI
{
    [DisallowMultipleComponent]
    public sealed class TimedHideUI : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float displayDuration = 3f;
        private float elapsed;
        private bool waitingForFirstUpdate;

        private void OnEnable()
        {
            elapsed = 0f;
            waitingForFirstUpdate = true;
        }

        private void Update()
        {
            // 첫 화면이 표시된 다음부터 시간을 누적한다.
            if (waitingForFirstUpdate)
            {
                waitingForFirstUpdate = false;
                return;
            }

            elapsed += Time.unscaledDeltaTime;
            if (elapsed >= displayDuration) gameObject.SetActive(false);
        }
    }
}
