using UnityEngine;

/**
 *	Rapidly sets a light on/off.
 *	
 *	(c) 2015, Jean Moreno
**/

[RequireComponent(typeof(Light))]
public class WFX_LightFlicker : MonoBehaviour
{
	public float time = 0.05f;
	
	private float timer;
	private Light _light;

	void Awake ()
	{
		_light = GetComponent<Light>();
		timer = time;
	}
	
	void OnEnable ()
	{
		if (_light == null) _light = GetComponent<Light>();
		timer = time;
	}

	void Update ()
	{
		if (_light == null) return;
		timer -= Time.deltaTime;
		if (timer <= 0f)
		{
			_light.enabled = !_light.enabled;
			timer = time;
		}
	}
}
