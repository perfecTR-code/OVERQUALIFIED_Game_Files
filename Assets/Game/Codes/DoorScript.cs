using System.Collections;
using UnityEngine;

public class DoorScript : MonoBehaviour
{
    public float OpenAngle = 90f;
    public float OpenSpeed = 2f;
    public bool IsOpen = false;
    private Quaternion ClosedRotation;
    private Quaternion OpenRotation;
    public Coroutine CurrentCoroutine;
    private Player1 _cachedPlayer;

    void Start()
    {
        ClosedRotation = transform.rotation;
        OpenRotation = Quaternion.Euler(transform.eulerAngles + new Vector3(0, OpenAngle, 0));
        _cachedPlayer = Player1.Instance;
        if (_cachedPlayer == null)
        {
            GameObject playerObject = GameObject.FindWithTag("Player");
            if (playerObject != null) _cachedPlayer = playerObject.GetComponent<Player1>();
        }
    }

    void Update()
    {
        if (!Input.GetKeyDown(KeyCode.E)) return;

        if (_cachedPlayer == null)
        {
            _cachedPlayer = Player1.Instance;
        }
        if (_cachedPlayer != null && _cachedPlayer.RedKey)
        {
            if (CurrentCoroutine != null) StopCoroutine(CurrentCoroutine);
            CurrentCoroutine = StartCoroutine(ToggleDoor());
        }
    }

    private IEnumerator ToggleDoor()
    {
        Quaternion targetRotation = IsOpen ? ClosedRotation : OpenRotation;
        IsOpen = !IsOpen;

        while (Quaternion.Angle(transform.rotation, targetRotation) > 0.01f)
        {
            transform.rotation = Quaternion.Lerp(transform.rotation, targetRotation, Time.deltaTime * OpenSpeed);
            yield return null;
        }

        transform.rotation = targetRotation;
    }
}