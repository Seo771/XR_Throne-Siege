using UnityEngine;
using UnityEngine.SceneManagement;

public class IntroSceneLoader : MonoBehaviour
{
    [SerializeField, Tooltip("Scene name or scene path from Build Settings")]
    private string nextSceneName = "XRI_Examples_Main_NoSetup_NoClimb";

    private bool isLoading;

    public void LoadNextScene()
    {
        if (isLoading)
            return;

        string scene = nextSceneName?.Trim();
        if (string.IsNullOrEmpty(scene) || !Application.CanStreamedLevelBeLoaded(scene))
        {
            Debug.LogError($"Check Next Scene Name and Scenes In Build: '{scene}'", this);
            return;
        }

        isLoading = SceneManager.LoadSceneAsync(scene, LoadSceneMode.Single) != null;
    }
}
