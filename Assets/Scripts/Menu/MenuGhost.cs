using System.Collections;
using UnityEngine;

public class MenuGhost : MonoBehaviour
{
    [SerializeField] private Renderer[] renderers;
    [SerializeField] private Light glow;
    [SerializeField] private Vector2 hiddenDuration = new(2.5f, 6f);
    [SerializeField] private Vector2 shownDuration = new(0.3f, 1.4f);
    [SerializeField] private Vector2Int flickers = new(1, 4);
    [SerializeField] private float flickerTime = 0.07f;
    [SerializeField] private float wander = 0.5f;

    private Vector3 _home;

    private void Start()
    {
        _home = transform.position;
        Show(false);
        StartCoroutine(Haunt());
    }

    private IEnumerator Haunt()
    {
        while (true)
        {
            yield return new WaitForSeconds(Random.Range(hiddenDuration.x, hiddenDuration.y));
            Vector2 offset = Random.insideUnitCircle * wander;
            transform.position = _home + new Vector3(offset.x, 0f, offset.y);
            int count = Random.Range(flickers.x, flickers.y + 1);
            for (int i = 0; i < count; i++)
                yield return Flicker();
            Show(true);
            yield return new WaitForSeconds(Random.Range(shownDuration.x, shownDuration.y));
            yield return Flicker();
        }
    }

    private IEnumerator Flicker()
    {
        Show(true);
        yield return new WaitForSeconds(flickerTime * Random.Range(0.5f, 1.5f));
        Show(false);
        yield return new WaitForSeconds(flickerTime * Random.Range(0.5f, 1.5f));
    }

    private void Show(bool visible)
    {
        foreach (Renderer ghostRenderer in renderers)
            ghostRenderer.enabled = visible;
        glow.enabled = visible;
    }
}
