using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(FPSWeaponSocket))]
public class FPSWeaponSocketEditor : Editor
{
    public override void OnInspectorGUI()
    {
        FPSWeaponSocket socket = (FPSWeaponSocket)target;

        DrawDefaultInspector();

        EditorGUILayout.Space(8f);

        if (socket.suspendedByDualAnimation)
        {
            EditorGUILayout.HelpBox(
                "Bağımsız Çift El (.blend) animasyonu şu an aktif! Silah serbest animasyon rig'inde oynuyor.\n" +
                "İnce ayar için yukarıdaki 'Dual Position Offset', 'Dual Rotation Offset' ve 'Dual Scale Multiplier' alanlarını kullanın (metre / derece cinsindendir).",
                MessageType.Info);
        }
        else
        {
            EditorGUILayout.HelpBox(
                "Normal El Kemiği modu aktif ('" + socket.targetBoneName + "').\n" +
                "Yukarıdaki Position / Rotation / Scale Offset alanlarından ayar yapabilir veya Scene ekranında W/E/R gizmosu ile silahı kaydırıp aşağıdaki kaydet butonuna basabilirsiniz.",
                MessageType.None);
        }

        EditorGUILayout.Space(4f);

        GUI.enabled = !socket.suspendedByDualAnimation;
        if (GUILayout.Button("Scene Gizmo -> Socket Offset'e Kaydet"))
        {
            Undo.RecordObject(socket, "Capture FPSWeaponSocket Offsets");
            socket.CaptureOffsetsFromCurrentTransform();
            EditorUtility.SetDirty(socket);
        }

        if (GUILayout.Button("Socket Offset -> Transform'a Uygula"))
        {
            Undo.RecordObject(socket, "Apply FPSWeaponSocket Offsets");
            Undo.RecordObject(socket.transform, "Apply FPSWeaponSocket Transform");
            socket.ApplyOffsets();
            EditorUtility.SetDirty(socket);
        }
        GUI.enabled = true;

        if (GUILayout.Button("Dual Ince Ayari Sifirla (0,0,0)"))
        {
            Undo.RecordObject(socket, "Reset Dual Offsets");
            socket.ResetDualOffsets();
            EditorUtility.SetDirty(socket);
        }
    }
}
