using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class MenuBook : MonoBehaviour
{
    private const string PlayLink = "play";
    private const string SettingsLink = "settings";
    private const string QuitLink = "quit";
    private const string BackLink = "back";
    private const string SensitivityLink = "sensitivity";
    private const string VolumeLink = "volume";
    private const string PushToTalkLink = "pushtotalk";
    private const string MicrophoneLink = "microphone";
    private const string FullscreenLink = "fullscreen";
    private const string Lower = "-";
    private const string Raise = "+";
    private const string FixedLineHeight = "<line-height=100%>";

    [SerializeField] private MainMenu menu;
    [SerializeField] private Camera viewCamera;

    [Header("Covers")] [SerializeField] private Transform openModel;
    [SerializeField] private Transform leftHinge;
    [SerializeField] private float halfWidth = 0.135f;
    [SerializeField] private float openDelay = 1.2f;
    [SerializeField] private float coverDuration = 0.9f;

    [Header("Page Flip")] [SerializeField] private Transform flipPivot;
    [SerializeField] private float flipDuration = 0.5f;
    [SerializeField] private BookRightPage flipFront;
    [SerializeField] private BookLeftPage flipBack;

    [Header("Pages")] [SerializeField] private BookLeftPage leftPage;
    [SerializeField] private BookRightPage rightPage;
    [SerializeField] private string title = "Tenebrosus";
    [SerializeField] [TextArea] private string flavor;
    [SerializeField] [TextArea(4, 12)] private string credits;
    [SerializeField] private Color entryColor = new(0.16f, 0.08f, 0.03f);
    [SerializeField] private Color hoverColor = new(0.55f, 0.06f, 0.04f);
    [SerializeField] private string arrow = "\u2190";
    [SerializeField] private float arrowWidth = 1f;
    [SerializeField] private float arrowGap = 0.3f;
    [SerializeField] private float arrowHeight = -0.1f;

    [Header("Settings")] [SerializeField] private Vector2 sensitivityRange = new(0.25f, 3f);
    [SerializeField] private float sensitivityStep = 0.25f;
    [SerializeField] private float volumeStep = 0.1f;
    [SerializeField] private int maxMicrophoneChars = 24;

    private bool _chosen;
    private int _direction;
    private float _flip = 1f;
    private string _hovered = "";
    private float _opened;
    private Spread _spread = Spread.Main;
    private Spread _target;

    private void Start()
    {
        flipPivot.gameObject.SetActive(false);
        Render();
        AnimateCover();
    }

    private void Update()
    {
        AnimateCover();
        if (_flip < 1f)
        {
            AnimateFlip();
            return;
        }

        if (_opened < 1f || _chosen) return;
        string hovered = HoveredLink();
        if (hovered != _hovered)
        {
            _hovered = hovered;
            Render();
        }

        if (_hovered.Length > 0 && Mouse.current.leftButton.wasPressedThisFrame) Choose(_hovered);
    }

    private void Choose(string link)
    {
        switch (link)
        {
            case PlayLink:
                _chosen = true;
                menu.Play();
                return;
            case QuitLink:
                _chosen = true;
                menu.Quit();
                return;
            case SettingsLink:
                FlipTo(Spread.Settings);
                return;
            case BackLink:
                FlipTo(Spread.Main);
                return;
            case SensitivityLink + Lower:
                StepSensitivity(-1f);
                break;
            case SensitivityLink + Raise:
                StepSensitivity(1f);
                break;
            case VolumeLink + Lower:
                GameSettings.Volume = Mathf.Clamp01(Mathf.Round((GameSettings.Volume - volumeStep) * 100f) / 100f);
                break;
            case VolumeLink + Raise:
                GameSettings.Volume = Mathf.Clamp01(Mathf.Round((GameSettings.Volume + volumeStep) * 100f) / 100f);
                break;
            case PushToTalkLink:
                GameSettings.PushToTalk = !GameSettings.PushToTalk;
                break;
            case MicrophoneLink:
                CycleMicrophone();
                break;
            case FullscreenLink:
                GameSettings.Fullscreen = !GameSettings.Fullscreen;
                break;
        }

        Render();
    }

    private void StepSensitivity(float direction)
    {
        float next = Mathf.Round((GameSettings.MouseSensitivity + sensitivityStep * direction) / sensitivityStep) *
                     sensitivityStep;
        GameSettings.MouseSensitivity = Mathf.Clamp(next, sensitivityRange.x, sensitivityRange.y);
    }

    private void CycleMicrophone()
    {
        string[] devices = Microphone.devices;
        if (devices.Length == 0) return;
        int current = Mathf.Max(0, Array.IndexOf(devices, GameSettings.MicrophoneDevice));
        GameSettings.MicrophoneDevice = devices[(current + 1) % devices.Length];
    }

    private string MicrophoneName()
    {
        string[] devices = Microphone.devices;
        if (devices.Length == 0) return "None found";
        string saved = GameSettings.MicrophoneDevice;
        string name = Array.IndexOf(devices, saved) >= 0 ? saved : devices[0];
        return name.Length <= maxMicrophoneChars ? name : name.Substring(0, maxMicrophoneChars - 3).TrimEnd() + "...";
    }

    private void FlipTo(Spread target)
    {
        _hovered = "";
        _target = target;
        _direction = target > _spread ? 1 : -1;
        _flip = 0f;
        flipPivot.gameObject.SetActive(true);
        Render();
        AnimateFlip();
    }

    private void AnimateFlip()
    {
        _flip = Mathf.MoveTowards(_flip, 1f, Time.deltaTime / flipDuration);
        float eased = Mathf.SmoothStep(0f, 1f, _flip);
        flipPivot.localRotation = Quaternion.Euler(0f, 0f, 180f * (_direction > 0 ? eased : 1f - eased));
        if (_flip < 1f) return;
        _spread = _target;
        flipPivot.gameObject.SetActive(false);
        Render();
    }

    private void AnimateCover()
    {
        float target = Time.timeSinceLevelLoad >= openDelay ? 1f : 0f;
        _opened = Mathf.MoveTowards(_opened, target, Time.deltaTime / coverDuration);
        float fold = 1f - Mathf.SmoothStep(0f, 1f, _opened);
        leftHinge.localRotation = Quaternion.Euler(0f, 0f, -180f * fold);
        openModel.localPosition = new Vector3(-halfWidth * fold, 0f, 0f);
    }

    private string HoveredLink()
    {
        Vector2 pointer = Mouse.current.position.ReadValue();
        string left = FindLink(leftPage.Verses, pointer);
        return left.Length > 0 ? left : FindLink(rightPage.Verses, pointer);
    }

    private string FindLink(TMP_Text text, Vector2 pointer)
    {
        int link = TMP_TextUtilities.FindIntersectingLink(text, pointer, viewCamera);
        return link < 0 ? "" : text.textInfo.linkInfo[link].GetLinkID();
    }

    private void Render()
    {
        bool flipping = _flip < 1f;
        bool forward = _direction > 0;
        Spread older = _spread;
        Spread newer = flipping ? _target : _spread;
        WriteLeft(leftPage, flipping && forward ? older : newer);
        WriteRight(rightPage, flipping && !forward ? older : newer);
        if (!flipping) return;
        WriteLeft(flipBack, forward ? newer : older);
        WriteRight(flipFront, forward ? older : newer);
    }

    private void WriteLeft(BookLeftPage page, Spread spread)
    {
        if (spread == Spread.Main)
        {
            page.Title.text = title;
            page.Flavor.text = flavor;
            page.Verses.text = FixedLineHeight + Link(PlayLink, "I.  <i>Play</i>") + "\n\n" +
                               Link(SettingsLink, "II.  <i>Settings</i>") + "\n\n" +
                               Link(QuitLink, "III.  <i>Quit</i>");
            return;
        }

        page.Title.text = "Settings";
        page.Flavor.text = "";
        page.Verses.text = FixedLineHeight + Row("Mouse sensitivity", Stepper(SensitivityLink, $"{GameSettings.MouseSensitivity:0.00}x")) +
                           Row("Volume", Stepper(VolumeLink, $"{Mathf.RoundToInt(GameSettings.Volume * 100f)}%"));
    }

    private void WriteRight(BookRightPage page, Spread spread)
    {
        if (spread == Spread.Main)
        {
            page.Verses.text = $"<b>Credits</b>\n\n{credits}";
            page.PageNumber.text = "- i -";
            return;
        }

        page.Verses.text = FixedLineHeight + Row("Push to talk", Link(PushToTalkLink, OnOff(GameSettings.PushToTalk))) +
                           Row("Microphone", Link(MicrophoneLink, MicrophoneName())) +
                           Row("Fullscreen", Link(FullscreenLink, OnOff(GameSettings.Fullscreen))) +
                           Link(BackLink, "<i>Back</i>");
        page.PageNumber.text = "- ii -";
    }

    private string Row(string label, string value)
    {
        return $"<b>{label}</b>\n{value}\n\n";
    }

    private string Stepper(string id, string value)
    {
        return $"{Link(id + Lower, "[ - ]")}   {value}   {Link(id + Raise, "[ + ]")}";
    }

    private static string OnOff(bool value)
    {
        return value ? "On" : "Off";
    }

    private string Link(string id, string text)
    {
        bool hovered = id == _hovered;
        string color = ColorUtility.ToHtmlStringRGB(hovered ? hoverColor : entryColor);
        string link = $"<link=\"{id}\"><color=#{color}>{text}</color></link>";
        return hovered ? link + Arrow(color) : link;
    }

    private string Arrow(string color)
    {
        string offset = (arrowWidth + arrowGap).ToString(CultureInfo.InvariantCulture);
        string width = arrowWidth.ToString(CultureInfo.InvariantCulture);
        string gap = arrowGap.ToString(CultureInfo.InvariantCulture);
        string height = arrowHeight.ToString(CultureInfo.InvariantCulture);
        return $"<space={gap}em><color=#{color}><voffset={height}em><mspace={width}em>{arrow}</mspace></voffset></color><space=-{offset}em>";
    }

    private enum Spread
    {
        Main,
        Settings
    }
}
