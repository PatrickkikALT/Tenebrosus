using System.Collections;
using UnityEngine;

public abstract class LoadingStep : MonoBehaviour
{
    public abstract string Label { get; }
    public virtual int Order => 0;
    public float Progress { get; protected set; }

    public abstract IEnumerator Load();
}
