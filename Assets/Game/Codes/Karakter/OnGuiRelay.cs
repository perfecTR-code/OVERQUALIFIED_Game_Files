using System;
using UnityEngine;

/// <summary>
/// Zero-overhead IMGUI relay. Hosts that remove their own OnGUI() and delegate here
/// incur zero native-to-managed IMGUI dispatches and zero GUILayout overhead while hidden.
/// </summary>
public sealed class OnGuiRelay : MonoBehaviour
{
    public Action onGuiCallback;

    public static OnGuiRelay Create(GameObject host, Action callback, bool useLayout = true)
    {
        if (host == null) return null;
        OnGuiRelay relay = host.AddComponent<OnGuiRelay>();
        relay.hideFlags = HideFlags.DontSave | HideFlags.HideInInspector;
        relay.useGUILayout = useLayout;
        relay.onGuiCallback = callback;
        relay.enabled = false;
        return relay;
    }

    public void SetActive(bool active)
    {
        if (enabled != active)
        {
            enabled = active;
        }
    }

    public void SetUseLayout(bool useLayout)
    {
        if (useGUILayout != useLayout)
        {
            useGUILayout = useLayout;
        }
    }

    private void OnGUI()
    {
        onGuiCallback?.Invoke();
    }
}
