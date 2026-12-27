using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class AnimCameraClipData
{
    public string clipName;
    public float duration;
    public float[] times;
    public float[] pitchDeg;
    public float[] yawDeg;
    public float[] rollDeg;
    public float[] posX;
    public float[] posY;
    public float[] posZ;
}

[Serializable]
public class AnimCameraDatabaseData
{
    public List<AnimCameraClipData> clips = new List<AnimCameraClipData>();
}

/// <summary>
/// Blender camera kemiginden aktarilan 120 FPS kamera rotasyon egrilerini
/// Assets/Resources/AnimCameraCurves.json uzerinden okuyup Playables klipleriyle birebir senkron degerlendirir.
/// </summary>
public static class AnimatedCameraCurveDatabase
{
    internal sealed class CachedClip
    {
        public float duration;
        public AnimationCurve pitch;
        public AnimationCurve yaw;
        public AnimationCurve roll;
        public bool hasPos;
        public AnimationCurve posX;
        public AnimationCurve posY;
        public AnimationCurve posZ;
    }

    public sealed class CurveHandle
    {
        internal CachedClip clip;
        internal int version;
        public string clipName;
    }

    private static Dictionary<string, CachedClip> _cache;
    private static bool _loaded;
    private static int _version = 1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        _cache = null;
        _loaded = false;
        _version++;
    }

    public static void Reload()
    {
        _cache = null;
        _loaded = false;
        _version++;
    }

    public static void Prewarm()
    {
        EnsureLoaded();
    }

    private static void EnsureLoaded()
    {
        if (_loaded) return;
        _loaded = true;
        _cache = new Dictionary<string, CachedClip>(StringComparer.OrdinalIgnoreCase);

        TextAsset jsonAsset = Resources.Load<TextAsset>("AnimCameraCurves");
        if (jsonAsset == null || string.IsNullOrEmpty(jsonAsset.text))
        {
            return;
        }

        AnimCameraDatabaseData db = null;
        try
        {
            db = JsonUtility.FromJson<AnimCameraDatabaseData>(jsonAsset.text);
        }
        catch (Exception ex)
        {
            Debug.LogWarning("[AnimatedCameraCurveDatabase] JSON parse hatasi: " + ex.Message);
            Resources.UnloadAsset(jsonAsset);
            return;
        }
        Resources.UnloadAsset(jsonAsset);

        if (db == null || db.clips == null) return;

        for (int i = 0; i < db.clips.Count; i++)
        {
            AnimCameraClipData c = db.clips[i];
            if (c == null || string.IsNullOrEmpty(c.clipName) || c.times == null || c.times.Length == 0)
                continue;

            int len = c.times.Length;
            if (c.pitchDeg == null || c.pitchDeg.Length != len
                || c.yawDeg == null || c.yawDeg.Length != len
                || c.rollDeg == null || c.rollDeg.Length != len)
            {
                continue;
            }

            Keyframe[] kPitch = new Keyframe[len];
            Keyframe[] kYaw = new Keyframe[len];
            Keyframe[] kRoll = new Keyframe[len];

            for (int k = 0; k < len; k++)
            {
                float t = c.times[k];
                kPitch[k] = new Keyframe(t, c.pitchDeg[k]);
                kYaw[k] = new Keyframe(t, c.yawDeg[k]);
                kRoll[k] = new Keyframe(t, c.rollDeg[k]);
            }

            AnimationCurve cPitch = new AnimationCurve(kPitch);
            AnimationCurve cYaw = new AnimationCurve(kYaw);
            AnimationCurve cRoll = new AnimationCurve(kRoll);

            for (int k = 0; k < len; k++)
            {
                cPitch.SmoothTangents(k, 0f);
                cYaw.SmoothTangents(k, 0f);
                cRoll.SmoothTangents(k, 0f);
            }

            bool hasPos = c.posZ != null && c.posZ.Length == len;
            AnimationCurve cPosX = null;
            AnimationCurve cPosY = null;
            AnimationCurve cPosZ = null;
            if (hasPos)
            {
                Keyframe[] kPx = new Keyframe[len];
                Keyframe[] kPy = new Keyframe[len];
                Keyframe[] kPz = new Keyframe[len];
                bool hasX = c.posX != null && c.posX.Length == len;
                bool hasY = c.posY != null && c.posY.Length == len;
                for (int k = 0; k < len; k++)
                {
                    float t = c.times[k];
                    kPx[k] = new Keyframe(t, hasX ? c.posX[k] : 0f);
                    kPy[k] = new Keyframe(t, hasY ? c.posY[k] : 0f);
                    kPz[k] = new Keyframe(t, c.posZ[k]);
                }
                cPosX = new AnimationCurve(kPx);
                cPosY = new AnimationCurve(kPy);
                cPosZ = new AnimationCurve(kPz);
                for (int k = 0; k < len; k++)
                {
                    cPosX.SmoothTangents(k, 0f);
                    cPosY.SmoothTangents(k, 0f);
                    cPosZ.SmoothTangents(k, 0f);
                }
            }

            float dur = c.duration > 0.0001f ? c.duration : c.times[len - 1];
            _cache[c.clipName] = new CachedClip
            {
                duration = dur,
                pitch = cPitch,
                yaw = cYaw,
                roll = cRoll,
                hasPos = hasPos,
                posX = cPosX,
                posY = cPosY,
                posZ = cPosZ
            };
        }
    }

    public static int LoadedClipCount
    {
        get
        {
            EnsureLoaded();
            return _cache != null ? _cache.Count : 0;
        }
    }

    public static bool HasClip(string clipName)
    {
        if (string.IsNullOrEmpty(clipName)) return false;
        EnsureLoaded();
        return _cache != null && _cache.ContainsKey(clipName);
    }

    public static bool TryEvaluate(string clipName, float timeSec, out Vector3 eulerDeg)
    {
        return TryEvaluate(clipName, timeSec, out eulerDeg, out _);
    }

    public static bool TryGetHandle(string clipName, out CurveHandle handle)
    {
        handle = null;
        if (string.IsNullOrEmpty(clipName)) return false;

        EnsureLoaded();
        if (_cache == null || !_cache.TryGetValue(clipName, out CachedClip clip) || clip == null)
        {
            return false;
        }

        handle = new CurveHandle
        {
            clip = clip,
            version = _version,
            clipName = clipName
        };
        return true;
    }

    public static bool TryEvaluate(CurveHandle handle, float timeSec, out Vector3 eulerDeg, out Vector3 posMeters)
    {
        eulerDeg = Vector3.zero;
        posMeters = Vector3.zero;
        if (handle == null) return false;

        if (handle.version != _version || handle.clip == null)
        {
            EnsureLoaded();
            if (_cache == null || !_cache.TryGetValue(handle.clipName, out CachedClip refreshed) || refreshed == null)
            {
                return false;
            }
            handle.clip = refreshed;
            handle.version = _version;
        }

        CachedClip clip = handle.clip;
        float dur = clip.duration;
        float t = dur > 0.0001f ? Mathf.Clamp(timeSec, 0f, dur) : 0f;
        eulerDeg = new Vector3(
            clip.pitch.Evaluate(t),
            clip.yaw.Evaluate(t),
            clip.roll.Evaluate(t));
        if (clip.hasPos)
        {
            posMeters = new Vector3(
                clip.posX.Evaluate(t),
                clip.posY.Evaluate(t),
                clip.posZ.Evaluate(t));
        }
        return true;
    }

    public static bool TryEvaluate(string clipName, float timeSec, out Vector3 eulerDeg, out Vector3 posMeters)
    {
        eulerDeg = Vector3.zero;
        posMeters = Vector3.zero;
        if (string.IsNullOrEmpty(clipName)) return false;

        EnsureLoaded();
        if (_cache == null || !_cache.TryGetValue(clipName, out CachedClip clip) || clip == null)
        {
            return false;
        }

        float dur = clip.duration;
        float t = dur > 0.0001f ? Mathf.Clamp(timeSec, 0f, dur) : 0f;
        eulerDeg = new Vector3(
            clip.pitch.Evaluate(t),
            clip.yaw.Evaluate(t),
            clip.roll.Evaluate(t));
        if (clip.hasPos)
        {
            posMeters = new Vector3(
                clip.posX.Evaluate(t),
                clip.posY.Evaluate(t),
                clip.posZ.Evaluate(t));
        }
        return true;
    }
}
