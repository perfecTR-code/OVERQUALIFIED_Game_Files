using System;
using UnityEngine;

/// <summary>
/// Call of Duty: Modern Warfare tarzı yalnızca FPS silahlara/ellere uygulanan
/// Motion Blur ayarları ve PlayerPrefs kalıcılığı.
/// </summary>
public static class WeaponMotionBlurSettings
{
    private const string PrefsKey = "OVERQUALIFIED_WeaponMotionBlurV1";

    [Serializable]
    private class SaveData
    {
        public int version = 1;
        public bool enabled = true;
        public float intensity = 1.0f;
    }

    private static bool _loaded = false;
    private static bool _enabled = true;
    private static float _intensity = 1.0f;
    private static bool _startupCaptured = false;
    private static bool _startupEnabled = true;
    private static float _startupIntensity = 1.0f;

    public static bool Enabled
    {
        get
        {
            LoadIfNeeded();
            return _enabled;
        }
        set
        {
            LoadIfNeeded();
            _enabled = value;
        }
    }

    public static float Intensity
    {
        get
        {
            LoadIfNeeded();
            return _intensity;
        }
        set
        {
            LoadIfNeeded();
            _intensity = Mathf.Clamp(value, 0f, 2.0f);
        }
    }

    public static float MaxBlurRadius => 0.055f;
    public static int SampleCount => 12;

    public static void LoadIfNeeded()
    {
        if (_loaded) return;
        _loaded = true;

        if (!PlayerPrefs.HasKey(PrefsKey))
        {
            if (!_startupCaptured)
            {
                _startupCaptured = true;
                _startupEnabled = _enabled;
                _startupIntensity = _intensity;
            }
            return;
        }

        string json = PlayerPrefs.GetString(PrefsKey, "");
        if (string.IsNullOrEmpty(json))
        {
            if (!_startupCaptured)
            {
                _startupCaptured = true;
                _startupEnabled = _enabled;
                _startupIntensity = _intensity;
            }
            return;
        }

        try
        {
            SaveData data = JsonUtility.FromJson<SaveData>(json);
            if (data != null && data.version >= 1)
            {
                _enabled = data.enabled;
                _intensity = Mathf.Clamp(data.intensity, 0f, 2.0f);
            }
        }
        catch
        {
            _enabled = true;
            _intensity = 1.0f;
        }

        if (!_startupCaptured)
        {
            _startupCaptured = true;
            _startupEnabled = _enabled;
            _startupIntensity = _intensity;
        }
    }

    public static void Save()
    {
        LoadIfNeeded();
        _startupCaptured = true;
        _startupEnabled = _enabled;
        _startupIntensity = _intensity;
        SaveData data = new SaveData
        {
            version = 1,
            enabled = _enabled,
            intensity = Mathf.Clamp(_intensity, 0f, 2.0f)
        };
        PlayerPrefs.SetString(PrefsKey, JsonUtility.ToJson(data));
        PlayerPrefs.Save();
    }

    public static void ReloadFromSaved()
    {
        if (!PlayerPrefs.HasKey(PrefsKey))
        {
            if (_startupCaptured)
            {
                _loaded = true;
                _enabled = _startupEnabled;
                _intensity = _startupIntensity;
            }
            return;
        }
        _loaded = false;
        LoadIfNeeded();
    }

    public static void ResetToDefaults()
    {
        _loaded = true;
        _enabled = true;
        _intensity = 1.0f;
        Save();
    }
}
