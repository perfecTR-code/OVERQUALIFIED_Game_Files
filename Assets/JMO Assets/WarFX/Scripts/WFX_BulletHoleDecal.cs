using UnityEngine;
using System.Collections;

/**
 *	Handles the bullet hole decals:
 *	- Sets a random frame
 *	- Fades the material according to the defined lifetime
 *	- Optionally rotates the decal
 *	
 *	(c) 2015, Jean Moreno
**/

[RequireComponent(typeof(MeshFilter))]
public class WFX_BulletHoleDecal : MonoBehaviour
{
	static private Vector2[] quadUVs = new Vector2[]{new Vector2(0,0), new Vector2(0,1), new Vector2(1,0), new Vector2(1,1)};
	
	public float lifetime = 10f;
	public float fadeoutpercent = 80;
	public Vector2 frames;
	public bool randomRotation = false;
	public bool deactivate = false;
	
	private float life;
	private float fadeout;
	private Color color;
	private float orgAlpha;
	private string _colorPropName;
	private Material _cachedMat;

	private static string ResolveColorProperty(Material mat)
	{
		if (mat == null) return null;
		if (mat.HasProperty("_TintColor")) return "_TintColor";
		if (mat.HasProperty("_BaseColor")) return "_BaseColor";
		if (mat.HasProperty("_Color")) return "_Color";
		return null;
	}

	private Material GetDecalMaterial()
	{
		if (_cachedMat == null)
		{
			Renderer r = this.GetComponent<Renderer>();
			if (r != null) _cachedMat = r.material;
		}
		if (string.IsNullOrEmpty(_colorPropName) && _cachedMat != null)
		{
			_colorPropName = ResolveColorProperty(_cachedMat);
		}
		return _cachedMat;
	}
	
	void Awake()
	{
		Material mat = GetDecalMaterial();
		color = (!string.IsNullOrEmpty(_colorPropName) && mat != null)
			? mat.GetColor(_colorPropName)
			: Color.white;
		orgAlpha = color.a;
	}
	
	void OnEnable()
	{
		//Random UVs
		int random = Random.Range(0, (int)(frames.x*frames.y));
		int fx = (int)(random%frames.x);
		int fy = (int)(random/frames.y);
		//Set new UVs
		Vector2[] meshUvs = new Vector2[4];
		for(int i = 0; i < 4; i++)
		{
			meshUvs[i].x = (quadUVs[i].x + fx) * (1.0f/frames.x);
			meshUvs[i].y = (quadUVs[i].y + fy) * (1.0f/frames.y);
		}
		this.GetComponent<MeshFilter>().mesh.uv = meshUvs;
		
		//Random rotate
		if(randomRotation)
			this.transform.Rotate(0f,0f,Random.Range(0f,360f), Space.Self);
		
		//Start lifetime coroutine
		life = lifetime;
		fadeout = life * (fadeoutpercent/100f);
		color.a = orgAlpha;
		Material mat = GetDecalMaterial();
		if (mat != null && !string.IsNullOrEmpty(_colorPropName))
		{
			mat.SetColor(_colorPropName, color);
		}
		StopAllCoroutines();
		StartCoroutine("holeUpdate");
	}
	
	IEnumerator holeUpdate()
	{
		while(life > 0f)
		{
			life -= Time.deltaTime;
			if(life <= fadeout)
			{
				color.a = Mathf.Lerp(0f, orgAlpha, life/fadeout);
				Material mat = GetDecalMaterial();
				if (mat != null && !string.IsNullOrEmpty(_colorPropName))
				{
					mat.SetColor(_colorPropName, color);
				}
			}
			
			yield return null;
		}
	}
}
