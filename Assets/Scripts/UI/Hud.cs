using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;

public class Hud : MonoBehaviour
{
    [SerializeField] private PlayerInteractor interactor;
    [SerializeField] private Flashlight flashlight;
    [SerializeField] private HeadCamera headCamera;
    [SerializeField] private GameManager gameManager;
    [SerializeField] private HudMessageLibrary messages;
    [SerializeField] private GameObject root;
    [SerializeField] private GameObject promptRoot;
    [SerializeField] private TMP_Text promptText;
    [SerializeField] private GameObject messageRoot;
    [SerializeField] private TMP_Text messageText;
    private readonly StringBuilder _builder = new();

    private readonly List<(string text, float until)> _messages = new();
    private bool _messagesDirty = true;

    private void Update()
    {
        bool visible = gameManager.IsPlaying;
        if (root.activeSelf != visible)
            root.SetActive(visible);
        if (!visible) return;

        string prompt = interactor.Prompt;
        promptRoot.SetActive(prompt.Length > 0);
        promptText.text = prompt;
        
        if (_messages.RemoveAll(message => Time.time > message.until) > 0) _messagesDirty = true;
        if (!_messagesDirty) return;
        _messagesDirty = false;
        messageRoot.SetActive(_messages.Count > 0);
        _builder.Clear();
        for (int i = 0; i < _messages.Count; i++)
        {
            if (i > 0) _builder.Append('\n');
            _builder.Append(_messages[i].text);
        }

        messageText.text = _builder.ToString();
    }

    public void ShowMessage(HudMessageId id, params object[] args)
    {
        ShowMessage(messages.Get(id), args);
    }

    public void ShowMessage(HudMessage message, params object[] args)
    {
        _messages.Add((message.Format(args), Time.time + message.Duration));
        _messagesDirty = true;
    }

    public string Format(HudMessageId id, params object[] args)
    {
        return messages.Get(id).Format(args);
    }
}