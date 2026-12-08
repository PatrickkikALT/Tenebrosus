using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class LoadingScreen : MonoBehaviour
{
    [SerializeField] private CanvasGroup group;
    [SerializeField] private TMP_Text label;
    [SerializeField] private RectTransform fill;
    [SerializeField] private float fadeOutDuration = 1f;

    private string _task = "";
    private int _taskCount = 1;
    private int _taskIndex;
    private float _taskProgress;
    private LoadingStep _step;

    private void Update()
    {
        float progress = _step != null ? _step.Progress : _taskProgress;
        fill.anchorMax = new Vector2(progress, 1f);
        label.text = $"{_task}  <alpha=#80>{_taskIndex + 1}/{_taskCount}";
    }

    public void Load(string scene)
    {
        DontDestroyOnLoad(gameObject);
        group.alpha = 1f;
        StartCoroutine(LoadRoutine(scene));
    }

    private IEnumerator LoadRoutine(string scene)
    {
        _task = "Loading scene";
        AsyncOperation operation = SceneManager.LoadSceneAsync(scene);
        operation.allowSceneActivation = false;
        while (operation.progress < 0.9f)
        {
            _taskProgress = operation.progress / 0.9f;
            yield return null;
        }

        _taskProgress = 1f;
        operation.allowSceneActivation = true;
        yield return operation;

        Time.timeScale = 0f;
        LoadingStep[] steps = FindObjectsByType<LoadingStep>().OrderBy(step => step.Order)
            .ToArray();
        _taskCount = steps.Length + 1;
        foreach (LoadingStep step in steps)
        {
            _taskIndex++;
            _task = step.Label;
            _step = step;
            yield return StartCoroutine(step.Load());
        }

        Time.timeScale = 1f;
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / fadeOutDuration)
        {
            group.alpha = 1f - t;
            yield return null;
        }

        Destroy(gameObject);
    }
}
