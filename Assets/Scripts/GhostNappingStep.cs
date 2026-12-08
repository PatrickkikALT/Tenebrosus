using System.Collections;
using UnityEngine;

public class GhostNappingStep : LoadingStep
{
    public override string Label => "Waiting for the ghost to wake up from their nap...";

    public override IEnumerator Load()
    {
        for (int i = 0; i < 250; i++)
        {
            Progress = (i + 1f) / 250;
            yield return new WaitForEndOfFrame();
        }
    }
}