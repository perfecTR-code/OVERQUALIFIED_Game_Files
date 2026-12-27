using UnityEngine;
using System.Collections.Generic;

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
	static private readonly Vector2[] quadUVs = new Vector2[]{new Vector2(0,0), new Vector2(0,1), new Vector2(1,0), new Vector2(1,1)};
	private static readonly Dictionary<long, Mesh> s_UvMeshCache = new Dictionary<long, Mesh>();

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetStaticCache()
	{
		s_UvMeshCache.Clear();
	}
	
	public float lifetime = 10f;
	public float fadeoutpercent = 80;
	public Vector2 frames;
	public bool randomRotation = false;
	public bool deactivate = false;
	
	private float life;
	private float fadeout;
	private Color color;
	private float orgAlpha;
	private int _colorPropId;
	private Renderer _renderer;
	private MeshFilter _meshFilter;
	private Mesh _sourceMesh;
	private MaterialPropertyBlock _mpb;

	private static int ResolveColorPropertyId(Material mat)
	{
		if (mat == null) return 0;
		if (mat.HasProperty("_TintColor")) return Shader.PropertyToID("_TintColor");
		if (mat.HasProperty("_BaseColor")) return Shader.PropertyToID("_BaseColor");
		if (mat.HasProperty("_Color")) return Shader.PropertyToID("_Color");
		return 0;
	}

	private void EnsureComponents()
	{
		if (_renderer == null) _renderer = GetComponent<Renderer>();
		if (_meshFilter == null)
		{
			_meshFilter = GetComponent<MeshFilter>();
			if (_meshFilter != null && _sourceMesh == null)
			{
				_sourceMesh = _meshFilter.sharedMesh;
			}
		}
		if (_mpb == null) _mpb = new MaterialPropertyBlock();
	}

	public void RefreshSharedMaterial()
	{
		EnsureComponents();
		if (_renderer == null) return;
		Material shared = _renderer.sharedMaterial;
		_colorPropId = ResolveColorPropertyId(shared);
		color = (_colorPropId != 0 && shared != null) ? shared.GetColor(_colorPropId) : Color.white;
		orgAlpha = color.a;
		ApplyColorBlock();
	}

	private void ApplyColorBlock()
	{
		if (_renderer == null || _colorPropId == 0) return;
		_mpb.SetColor(_colorPropId, color);
		_renderer.SetPropertyBlock(_mpb);
	}

	private Mesh GetOrCreateUvMesh(int fx, int fy)
	{
		if (_sourceMesh == null) return null;
		int framesX = Mathf.Max(1, Mathf.RoundToInt(frames.x));
		int framesY = Mathf.Max(1, Mathf.RoundToInt(frames.y));
		long key = ((long)_sourceMesh.GetInstanceID() << 32)
			^ ((long)(fx & 0xFF) << 24)
			^ ((long)(fy & 0xFF) << 16)
			^ ((long)(framesX & 0xFF) << 8)
			^ (long)(framesY & 0xFF);

		if (s_UvMeshCache.TryGetValue(key, out Mesh cached) && cached != null)
		{
			return cached;
		}

		Mesh clone = Instantiate(_sourceMesh);
		clone.name = _sourceMesh.name + "_UV_" + fx + "_" + fy;
		clone.hideFlags = HideFlags.DontSave;

		Vector2[] meshUvs = new Vector2[4];
		float invX = 1.0f / framesX;
		float invY = 1.0f / framesY;
		for (int i = 0; i < 4; i++)
		{
			meshUvs[i].x = (quadUVs[i].x + fx) * invX;
			meshUvs[i].y = (quadUVs[i].y + fy) * invY;
		}
		clone.uv = meshUvs;
		s_UvMeshCache[key] = clone;
		return clone;
	}
	
	void Awake()
	{
		RefreshSharedMaterial();
	}
	
	void OnEnable()
	{
		EnsureComponents();
		if (_colorPropId == 0)
		{
			RefreshSharedMaterial();
		}

		//Random UVs via shared cached mesh (zero leak, zero per-hit mesh clone)
		int framesX = Mathf.Max(1, Mathf.RoundToInt(frames.x));
		int framesY = Mathf.Max(1, Mathf.RoundToInt(frames.y));
		int totalFrames = Mathf.Max(1, framesX * framesY);
		int random = Random.Range(0, totalFrames);
		int fx = random % framesX;
		int fy = random / framesY;

		if (_meshFilter != null && _sourceMesh != null)
		{
			Mesh uvMesh = GetOrCreateUvMesh(fx, fy);
			if (uvMesh != null)
			{
				_meshFilter.sharedMesh = uvMesh;
			}
		}
		
		//Random rotate
		if (randomRotation)
			transform.Rotate(0f, 0f, Random.Range(0f, 360f), Space.Self);
		
		//Start lifetime timer without coroutine allocation
		life = lifetime;
		fadeout = life * (fadeoutpercent / 100f);
		color.a = orgAlpha;
		ApplyColorBlock();
		enabled = life > 0f;
	}
	
	void Update()
	{
		life -= Time.deltaTime;
		if (life <= 0f)
		{
			color.a = 0f;
			ApplyColorBlock();
			enabled = false;
			return;
		}

		if (life <= fadeout && fadeout > 0.0001f)
		{
			color.a = Mathf.Lerp(0f, orgAlpha, life / fadeout);
			ApplyColorBlock();
		}
	}
}
