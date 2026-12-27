using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Slow-Mo sırasında havada görülüp kayma/kaçma ile sıyrılabilen düşman mermisi.
/// Yüksek hızda bile tünelleme yapmamak için SphereCast süpürmesi ve Slow-Mo'da uzayan
/// parlak çekirdek + duman izi (smoke tracer) kullanır.
/// </summary>
public class EnemyProjectile : MonoBehaviour
{
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    private static Material _sharedBoltMaterial;
    private static Material _sharedTracerMat;
    private static Material _sharedSmokeTrailMat;
    private static Texture2D _sharedSmokeTex;
    private static Gradient s_SmokeGrad;
    private static Gradient s_PuffColorGrad;
    private static AnimationCurve s_PuffSizeCurve;
    private static MaterialPropertyBlock s_SharedMpb;
    private static readonly Stack<EnemyProjectile> s_Pool = new Stack<EnemyProjectile>(32);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticPool()
    {
        s_Pool.Clear();
    }

    private Vector3 _direction = Vector3.forward;
    private float _speed = 28f;
    private float _damage = 12f;
    private float _lifetime = 5f;
    private float _hitRadius = 0.14f;
    private Transform _ownerRoot;
    private bool _consumed = false;
    private bool _isFadingOut = false;
    private float _fadeTimer = 0f;
    private bool _needsInitialOverlapCheck = true;

    private MeshRenderer _meshRenderer;
    private TrailRenderer _coreTrail;
    private TrailRenderer _smokeTrail;
    private ParticleSystem _smokePuffs;
    private Color _glowColor = new Color(1f, 0.55f, 0.15f, 1f);
    private Color _lastGlowColor = new Color(-1f, -1f, -1f, -1f);
    private float _lastSlowBlend = -1f;
    private Gradient _coreGrad;
    private GradientColorKey[] _coreColorKeys;
    private GradientAlphaKey[] _coreAlphaKeys;

    private readonly RaycastHit[] _hitBuffer = new RaycastHit[12];
    private readonly Collider[] _overlapBuffer = new Collider[8];

    private static void EnsureSharedTrailCurves()
    {
        if (s_SmokeGrad == null)
        {
            s_SmokeGrad = new Gradient();
            s_SmokeGrad.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(0.90f, 0.92f, 0.95f), 0f),
                    new GradientColorKey(new Color(0.68f, 0.72f, 0.78f), 1f)
                },
                new[]
                {
                    new GradientAlphaKey(0.32f, 0f),
                    new GradientAlphaKey(0.18f, 0.45f),
                    new GradientAlphaKey(0f, 1f)
                });
        }
        if (s_PuffColorGrad == null)
        {
            s_PuffColorGrad = new Gradient();
            s_PuffColorGrad.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(0.92f, 0.94f, 0.97f), 0f),
                    new GradientColorKey(new Color(0.72f, 0.75f, 0.80f), 1f)
                },
                new[]
                {
                    new GradientAlphaKey(0.85f, 0f),
                    new GradientAlphaKey(0.45f, 0.45f),
                    new GradientAlphaKey(0f, 1f)
                });
        }
        if (s_PuffSizeCurve == null)
        {
            s_PuffSizeCurve = new AnimationCurve(
                new Keyframe(0f, 0.55f),
                new Keyframe(1f, 2.2f));
        }
        if (s_SharedMpb == null)
        {
            s_SharedMpb = new MaterialPropertyBlock();
        }
    }

    public static EnemyProjectile Spawn(
        Vector3 position,
        Vector3 direction,
        float speed,
        float damage,
        Color glowColor,
        Transform ownerRoot)
    {
        EnsureSharedTrailCurves();
        Vector3 safeDir = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.forward;

        EnemyProjectile proj = null;
        while (s_Pool.Count > 0)
        {
            EnemyProjectile cand = s_Pool.Pop();
            if (cand != null && cand.gameObject != null)
            {
                proj = cand;
                break;
            }
        }

        if (proj == null)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "_EnemyBolt";
            go.layer = 2; // Oyuncu raycast'lerine engel olmasın
            go.transform.localScale = new Vector3(0.14f, 0.14f, 0.48f);

            Collider col = go.GetComponent<Collider>();
            if (col != null)
            {
                col.enabled = false;
                Destroy(col);
            }

            MeshRenderer rend = go.GetComponent<MeshRenderer>();
            if (rend != null)
            {
                Material mat = GetOrCreateBoltMaterial();
                if (mat != null) rend.sharedMaterial = mat;
                rend.shadowCastingMode = ShadowCastingMode.Off;
            }

            proj = go.AddComponent<EnemyProjectile>();
            proj._meshRenderer = rend;
            proj.SetupSmokeAndTracerTrails();
        }

        proj.transform.SetPositionAndRotation(position, Quaternion.LookRotation(safeDir));
        proj._direction = safeDir;
        proj._speed = Mathf.Max(2f, speed);
        proj._damage = Mathf.Max(1f, damage);
        proj._lifetime = 5f;
        proj._ownerRoot = ownerRoot;
        proj._glowColor = glowColor;
        proj._consumed = false;
        proj._isFadingOut = false;
        proj._fadeTimer = 0f;
        proj._needsInitialOverlapCheck = true;

        if (proj._glowColor != proj._lastGlowColor)
        {
            proj._lastGlowColor = proj._glowColor;
            if (proj._meshRenderer != null)
            {
                s_SharedMpb.Clear();
                s_SharedMpb.SetColor(BaseColorId, glowColor);
                s_SharedMpb.SetColor(ColorId, glowColor);
                s_SharedMpb.SetColor(EmissionColorId, glowColor * 3.2f);
                proj._meshRenderer.SetPropertyBlock(s_SharedMpb);
            }
            if (proj._coreTrail != null && proj._coreGrad != null && proj._coreColorKeys != null)
            {
                proj._coreColorKeys[1].color = glowColor;
                proj._coreGrad.SetKeys(proj._coreColorKeys, proj._coreAlphaKeys);
                proj._coreTrail.colorGradient = proj._coreGrad;
            }
        }

        if (proj._meshRenderer != null) proj._meshRenderer.enabled = true;
        if (proj._coreTrail != null)
        {
            proj._coreTrail.Clear();
            proj._coreTrail.emitting = true;
        }
        if (proj._smokeTrail != null)
        {
            proj._smokeTrail.Clear();
            proj._smokeTrail.emitting = true;
        }
        proj._lastSlowBlend = -1f;
        proj.UpdateSlowMoTrailVisuals();
        proj.gameObject.SetActive(true);
        if (proj._smokePuffs != null)
        {
            proj._smokePuffs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            proj._smokePuffs.Play(false);
        }
        return proj;
    }

    private void SetupSmokeAndTracerTrails()
    {
        EnsureSharedTrailCurves();

        // 1. Katman: İnce parlak sıcak çekirdek izi (_TracerCore)
        GameObject coreGo = new GameObject("_TracerCore");
        coreGo.layer = 2;
        coreGo.transform.SetParent(transform, false);
        coreGo.transform.localPosition = Vector3.zero;

        _coreTrail = coreGo.AddComponent<TrailRenderer>();
        Material tracerMat = GetOrCreateTracerMaterial();
        if (tracerMat != null) _coreTrail.sharedMaterial = tracerMat;
        _coreTrail.shadowCastingMode = ShadowCastingMode.Off;
        _coreTrail.receiveShadows = false;
        _coreTrail.minVertexDistance = 0.04f;
        _coreTrail.numCornerVertices = 2;
        _coreTrail.numCapVertices = 2;
        _coreTrail.time = 0.10f;
        _coreTrail.widthMultiplier = 0.045f;

        _coreColorKeys = new[]
        {
            new GradientColorKey(new Color(1f, 0.96f, 0.85f), 0f),
            new GradientColorKey(_glowColor, 0.35f),
            new GradientColorKey(new Color(1f, 0.42f, 0.10f), 1f)
        };
        _coreAlphaKeys = new[]
        {
            new GradientAlphaKey(0.95f, 0f),
            new GradientAlphaKey(0.65f, 0.4f),
            new GradientAlphaKey(0f, 1f)
        };
        _coreGrad = new Gradient();
        _coreGrad.SetKeys(_coreColorKeys, _coreAlphaKeys);
        _coreTrail.colorGradient = _coreGrad;

        // 2. Katman: Yavaş zamanda uzayıp havada asılı kalan beyaz-gri duman şeridi + partikül halkaları
        GameObject smokeGo = new GameObject("_SmokeTrail");
        smokeGo.layer = 2;
        smokeGo.transform.SetParent(transform, false);
        smokeGo.transform.localPosition = Vector3.zero;

        _smokeTrail = smokeGo.AddComponent<TrailRenderer>();
        Material smokeMat = GetOrCreateSmokeMaterial();
        if (smokeMat != null) _smokeTrail.sharedMaterial = smokeMat;
        _smokeTrail.shadowCastingMode = ShadowCastingMode.Off;
        _smokeTrail.receiveShadows = false;
        _smokeTrail.minVertexDistance = 0.05f;
        _smokeTrail.numCornerVertices = 2;
        _smokeTrail.numCapVertices = 3;
        _smokeTrail.time = 0.26f;
        _smokeTrail.widthMultiplier = 0.14f;
        _smokeTrail.colorGradient = s_SmokeGrad;

        _smokePuffs = smokeGo.AddComponent<ParticleSystem>();
        _smokePuffs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ParticleSystemRenderer psr = smokeGo.GetComponent<ParticleSystemRenderer>();
        if (psr != null)
        {
            if (smokeMat != null) psr.sharedMaterial = smokeMat;
            psr.renderMode = ParticleSystemRenderMode.Billboard;
            psr.shadowCastingMode = ShadowCastingMode.Off;
            psr.receiveShadows = false;
        }

        ParticleSystem.MainModule main = _smokePuffs.main;
        main.playOnAwake = false;
        main.loop = true;
        main.duration = 2.0f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.85f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.25f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.24f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.gravityModifier = -0.04f; // Hafif yukarı süzülme
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 48;
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.86f, 0.89f, 0.94f, 0.26f),
            new Color(0.65f, 0.68f, 0.74f, 0.16f));

        ParticleSystem.EmissionModule emission = _smokePuffs.emission;
        emission.enabled = true;
        emission.rateOverTime = 0f;
        emission.rateOverDistance = 5.5f;

        ParticleSystem.ShapeModule shape = _smokePuffs.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.03f;

        ParticleSystem.SizeOverLifetimeModule sol = _smokePuffs.sizeOverLifetime;
        sol.enabled = true;
        sol.size = new ParticleSystem.MinMaxCurve(1f, s_PuffSizeCurve);

        ParticleSystem.ColorOverLifetimeModule col = _smokePuffs.colorOverLifetime;
        col.enabled = true;
        col.color = new ParticleSystem.MinMaxGradient(s_PuffColorGrad);
    }

    private void UpdateSlowMoTrailVisuals()
    {
        float slowBlend = SlowMotionController.CurrentBlend;
        if (Mathf.Approximately(slowBlend, _lastSlowBlend)) return;
        _lastSlowBlend = slowBlend;

        if (_coreTrail != null)
        {
            _coreTrail.widthMultiplier = Mathf.Lerp(0.045f, 0.095f, slowBlend);
            _coreTrail.time = Mathf.Lerp(0.10f, 0.36f, slowBlend);
        }
        if (_smokeTrail != null)
        {
            _smokeTrail.widthMultiplier = Mathf.Lerp(0.13f, 0.26f, slowBlend);
            _smokeTrail.time = Mathf.Lerp(0.24f, 0.85f, slowBlend);
        }
    }

    private void Update()
    {
        if (Time.timeScale <= 0.0001f)
            return;

        if (_isFadingOut)
        {
            UpdateSlowMoTrailVisuals();
            _fadeTimer -= Time.deltaTime;
            if (_fadeTimer <= 0f)
            {
                _isFadingOut = false;
                if (_coreTrail != null) _coreTrail.Clear();
                if (_smokeTrail != null) _smokeTrail.Clear();
                if (_smokePuffs != null) _smokePuffs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                gameObject.SetActive(false);
                s_Pool.Push(this);
            }
            return;
        }

        if (_consumed)
            return;

        UpdateSlowMoTrailVisuals();

        if (_needsInitialOverlapCheck)
        {
            _needsInitialOverlapCheck = false;
            int overlapHits = Physics.OverlapSphereNonAlloc(
                transform.position,
                _hitRadius * 1.4f,
                _overlapBuffer,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);

            for (int i = 0; i < overlapHits; i++)
            {
                Collider oc = _overlapBuffer[i];
                if (ShouldIgnoreCollider(oc)) continue;
                Player1 hitPlayer = oc.GetComponent<Player1>();
                if (hitPlayer == null) hitPlayer = oc.GetComponentInParent<Player1>();
                if (hitPlayer != null && !hitPlayer.IsDead)
                {
                    hitPlayer.TakeDamage(_damage, _direction);
                    BeginFadeAndReturnToPool();
                    return;
                }
            }
        }

        float dt = Time.deltaTime;
        _lifetime -= dt;
        if (_lifetime <= 0f)
        {
            BeginFadeAndReturnToPool();
            return;
        }

        float stepDist = _speed * dt;
        if (stepDist <= 0.0001f)
            return;

        int hitCount = Physics.SphereCastNonAlloc(
            transform.position,
            _hitRadius,
            _direction,
            _hitBuffer,
            stepDist,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore);

        float closestDist = float.MaxValue;
        Collider closestValid = null;

        for (int i = 0; i < hitCount; i++)
        {
            RaycastHit hit = _hitBuffer[i];
            Collider c = hit.collider;
            if (ShouldIgnoreCollider(c)) continue;

            if (hit.distance < closestDist)
            {
                closestDist = hit.distance;
                closestValid = c;
            }
        }

        if (closestValid != null)
        {
            if (closestDist > 0.001f)
            {
                transform.position += _direction * closestDist;
            }
            Player1 player = closestValid.GetComponent<Player1>();
            if (player == null) player = closestValid.GetComponentInParent<Player1>();
            if (player != null && !player.IsDead)
            {
                player.TakeDamage(_damage, _direction);
            }
            BeginFadeAndReturnToPool();
            return;
        }

        transform.position += _direction * stepDist;
    }

    private void BeginFadeAndReturnToPool()
    {
        _consumed = true;
        _isFadingOut = true;
        _fadeTimer = 1.35f;

        if (_meshRenderer != null) _meshRenderer.enabled = false;
        if (_coreTrail != null) _coreTrail.emitting = false;
        if (_smokeTrail != null) _smokeTrail.emitting = false;
        if (_smokePuffs != null) _smokePuffs.Stop(false, ParticleSystemStopBehavior.StopEmitting);
    }

    private bool ShouldIgnoreCollider(Collider c)
    {
        if (c == null) return true;
        if (_ownerRoot != null && (c.transform == _ownerRoot || c.transform.IsChildOf(_ownerRoot))) return true;
        if (c.CompareTag("Enemy")) return true;
        if (c.GetComponentInParent<EnemyHealth>() != null || c.GetComponentInParent<EnemyAI>() != null) return true;
        return false;
    }

    private static Material GetOrCreateBoltMaterial()
    {
        if (_sharedBoltMaterial != null) return _sharedBoltMaterial;

        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null) shader = Shader.Find("Unlit/Color");
        if (shader == null) shader = Shader.Find("Sprites/Default");
        if (shader == null) return null;

        _sharedBoltMaterial = new Material(shader)
        {
            name = "_SharedEnemyBoltMat",
            hideFlags = HideFlags.DontSave
        };
        return _sharedBoltMaterial;
    }

    private static Material GetOrCreateTracerMaterial()
    {
        if (_sharedTracerMat != null) return _sharedTracerMat;

        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null) shader = Shader.Find("Particles/Standard Unlit");
        if (shader == null) shader = Shader.Find("Sprites/Default");
        if (shader == null) return null;

        _sharedTracerMat = new Material(shader)
        {
            name = "_SharedEnemyTracerMat",
            hideFlags = HideFlags.DontSave
        };
        if (_sharedTracerMat.HasProperty("_Surface")) _sharedTracerMat.SetFloat("_Surface", 1f);
        if (_sharedTracerMat.HasProperty("_Blend")) _sharedTracerMat.SetFloat("_Blend", 2f); // Additive
        if (_sharedTracerMat.HasProperty("_SrcBlend")) _sharedTracerMat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        if (_sharedTracerMat.HasProperty("_DstBlend")) _sharedTracerMat.SetFloat("_DstBlend", (float)BlendMode.One);
        if (_sharedTracerMat.HasProperty("_ZWrite")) _sharedTracerMat.SetFloat("_ZWrite", 0f);
        _sharedTracerMat.renderQueue = 3100;
        return _sharedTracerMat;
    }

    private static Material GetOrCreateSmokeMaterial()
    {
        if (_sharedSmokeTrailMat != null) return _sharedSmokeTrailMat;

        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null) shader = Shader.Find("Particles/Standard Unlit");
        if (shader == null) shader = Shader.Find("Sprites/Default");
        if (shader == null) return null;

        Texture2D tex = GetOrCreateSmokeTexture();
        _sharedSmokeTrailMat = new Material(shader)
        {
            name = "_SharedEnemySmokeMat",
            hideFlags = HideFlags.DontSave
        };
        if (_sharedSmokeTrailMat.HasProperty("_Surface")) _sharedSmokeTrailMat.SetFloat("_Surface", 1f);
        if (_sharedSmokeTrailMat.HasProperty("_Blend")) _sharedSmokeTrailMat.SetFloat("_Blend", 0f); // Alpha
        if (_sharedSmokeTrailMat.HasProperty("_SrcBlend")) _sharedSmokeTrailMat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        if (_sharedSmokeTrailMat.HasProperty("_DstBlend")) _sharedSmokeTrailMat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        if (_sharedSmokeTrailMat.HasProperty("_ZWrite")) _sharedSmokeTrailMat.SetFloat("_ZWrite", 0f);
        if (_sharedSmokeTrailMat.HasProperty("_BaseColor")) _sharedSmokeTrailMat.SetColor("_BaseColor", Color.white);
        if (_sharedSmokeTrailMat.HasProperty("_Color")) _sharedSmokeTrailMat.SetColor("_Color", Color.white);
        if (_sharedSmokeTrailMat.HasProperty("_BaseMap")) _sharedSmokeTrailMat.SetTexture("_BaseMap", tex);
        if (_sharedSmokeTrailMat.HasProperty("_MainTex")) _sharedSmokeTrailMat.SetTexture("_MainTex", tex);
        _sharedSmokeTrailMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        _sharedSmokeTrailMat.renderQueue = 3050;
        return _sharedSmokeTrailMat;
    }

    private static Texture2D GetOrCreateSmokeTexture()
    {
        if (_sharedSmokeTex != null) return _sharedSmokeTex;

        const int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.hideFlags = HideFlags.HideAndDontSave;
        tex.wrapMode = TextureWrapMode.Clamp;

        Color32[] pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            float ny = (y / (float)(size - 1)) * 2f - 1f;
            for (int x = 0; x < size; x++)
            {
                float nx = (x / (float)(size - 1)) * 2f - 1f;
                float r = Mathf.Sqrt(nx * nx + ny * ny);
                float radial = Mathf.Clamp01(1f - r);
                radial = radial * radial * (3f - 2f * radial);
                float n = Mathf.PerlinNoise(nx * 2.2f + 13.7f, ny * 2.2f + 7.1f);
                float alpha = Mathf.Clamp01(radial * (0.55f + 0.55f * n));
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
            }
        }
        tex.SetPixels32(pixels);
        tex.Apply(false, true);
        _sharedSmokeTex = tex;
        return _sharedSmokeTex;
    }
}
