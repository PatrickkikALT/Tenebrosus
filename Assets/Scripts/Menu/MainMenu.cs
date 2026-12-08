using System.Collections;
using UnityEngine;

public class MainMenu : MonoBehaviour
{
    [SerializeField] private string gameScene = "Prototype";
    [SerializeField] private CanvasGroup fade;
    [SerializeField] private LoadingScreen loadingScreen;
    [SerializeField] private float fadeInDuration = 2.5f;
    [SerializeField] private float fadeOutDuration = 1.2f;

    private void Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        StartCoroutine(Fade(1f, 0f, fadeInDuration));
    }

    public void Play()
    {
        StartCoroutine(LoadGame());
    }

    public void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private IEnumerator LoadGame()
    {
        yield return Fade(fade.alpha, 1f, fadeOutDuration);
        loadingScreen.Load(gameScene);
    }

    private IEnumerator Fade(float from, float to, float duration)
    {
        for (float t = 0f; t < 1f; t += Time.deltaTime / duration)
        {
            fade.alpha = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }

        fade.alpha = to;
    }
}
