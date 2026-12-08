using System;
using UnityEngine;

[Serializable]
public class HudMessage
{
    [SerializeField] private string id;
    [SerializeField] [TextArea] private string text;
    [SerializeField] private float duration = 3f;

    public string Id => id;
    public string Text => text;
    public float Duration => duration;

    public string Format(params object[] args)
    {
        return string.Format(text, args);
    }
}
