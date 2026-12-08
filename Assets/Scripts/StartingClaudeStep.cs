using System.Collections;
using UnityEngine;

public class StartingClaudeStep : LoadingStep
{
    public override string Label => "Starting Claude...";
    
    public override IEnumerator Load()
    {
        for (int i = 0; i < 250; i++)
        {
            Progress = (i + 1f) / 250;
            yield return new WaitForEndOfFrame();
        }
    }
}