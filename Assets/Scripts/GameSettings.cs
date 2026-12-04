using UnityEngine;

public static class GameSettings
{
    private const string SensitivityKey = "Settings.MouseSensitivity";
    private const string VolumeKey = "Settings.Volume";
    private const string PushToTalkKey = "Settings.PushToTalk";
    private const string MicrophoneKey = "Settings.Microphone";

    public static float MouseSensitivity
    {
        get => PlayerPrefs.GetFloat(SensitivityKey, 1f);
        set => PlayerPrefs.SetFloat(SensitivityKey, value);
    }

    public static float Volume
    {
        get => PlayerPrefs.GetFloat(VolumeKey, 1f);
        set
        {
            PlayerPrefs.SetFloat(VolumeKey, value);
            AudioListener.volume = value;
        }
    }

    public static bool PushToTalk
    {
        get => PlayerPrefs.GetInt(PushToTalkKey, 0) == 1;
        set => PlayerPrefs.SetInt(PushToTalkKey, value ? 1 : 0);
    }

    public static string MicrophoneDevice
    {
        get => PlayerPrefs.GetString(MicrophoneKey, "");
        set => PlayerPrefs.SetString(MicrophoneKey, value);
    }

    public static bool Fullscreen
    {
        get => Screen.fullScreen;
        set => Screen.fullScreen = value;
    }

    [RuntimeInitializeOnLoadMethod]
    private static void Apply()
    {
        AudioListener.volume = Volume;
    }
}
