using UnityEngine;
using System.Collections;
using System.Collections.Generic;


public class DoorController : MonoBehaviour
{
    public GameObject door;
    public float openRot, closeRot, speed;
    public bool opening;

    void Update()
    {
        if (door == null) return;
        Vector3 currentRot = door.transform.localEulerAngles;
        if (opening)
        {
            float diff = Mathf.DeltaAngle(currentRot.y, openRot);
            if (Mathf.Abs(diff) <= 0.1f) return;
            float nextY = Mathf.LerpAngle(currentRot.y, openRot, speed * Time.deltaTime);
            if (Mathf.Abs(Mathf.DeltaAngle(nextY, openRot)) <= 0.1f) nextY = openRot;
            door.transform.localEulerAngles = new Vector3(currentRot.x, nextY, currentRot.z);
        }
        else
        {
            float diff = Mathf.DeltaAngle(currentRot.y, closeRot);
            if (Mathf.Abs(diff) <= 0.1f) return;
            float nextY = Mathf.LerpAngle(currentRot.y, closeRot, speed * Time.deltaTime);
            if (Mathf.Abs(Mathf.DeltaAngle(nextY, closeRot)) <= 0.1f) nextY = closeRot;
            door.transform.localEulerAngles = new Vector3(currentRot.x, nextY, currentRot.z);
        }
    }
}