using UnityEngine;
using System.Collections;
using System.Collections.Generic;


public class CollectableObject : MonoBehaviour
{
    public GameObject Player;
    public GameObject Object;

    public void OnCollisionEnter(Collision a)
    {
        if (!a.gameObject.CompareTag("Player")) return;

        Player1 playerScript = a.gameObject.GetComponent<Player1>() ?? Player1.Instance;
        if (playerScript != null)
        {
            playerScript.RedKey = true;
        }
        if (Object != null) Destroy(Object);
    }
}
