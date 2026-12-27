using UnityEngine;
using System.Collections;

[RequireComponent(typeof(ParticleSystem))]
public class CFX_AutoDestructShuriken : MonoBehaviour
{
	private static readonly WaitForSeconds s_WaitHalfSec = new WaitForSeconds(0.5f);

	public bool OnlyDeactivate;
	[HideInInspector] public bool managedByPool;

	private ParticleSystem _ps;

	void Awake()
	{
		_ps = GetComponent<ParticleSystem>();
	}
	
	void OnEnable()
	{
		if (managedByPool) return;
		if (_ps == null) _ps = GetComponent<ParticleSystem>();
		StartCoroutine(CheckIfAlive());
	}
	
	IEnumerator CheckIfAlive ()
	{
		while(true)
		{
			yield return s_WaitHalfSec;
			if (_ps == null || !_ps.IsAlive(true))
			{
				if(OnlyDeactivate)
				{
					#if UNITY_3_5
						this.gameObject.SetActiveRecursively(false);
					#else
						this.gameObject.SetActive(false);
					#endif
				}
				else
					GameObject.Destroy(this.gameObject);
				break;
			}
		}
	}
}
