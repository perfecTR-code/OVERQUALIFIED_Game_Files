using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Unity 6 URP Camera Stacking kullanarak FPS viewmodel (kollar, eldivenler, silahlar, namlu alevi, tekme botu)
/// katmanını ayrı bir Overlay Camera ile "Clear Depth = true" olarak çizer.
/// Böylece duvar dibine girerken, kayarken veya Wall-Run yaparken silah ve eldivenler asla duvarın içine gömülmez.
/// </summary>
[DefaultExecutionOrder(200)]
[DisallowMultipleComponent]
public class FPSWeaponOverlayCamera : MonoBehaviour
{
    public const string ViewmodelLayerName = "WeaponViewmodel";
    public const int FallbackViewmodelLayer = 6;
    private const string OverlayCameraObjectName = "FPS_WeaponOverlayCamera";

    public static FPSWeaponOverlayCamera Instance { get; private set; }

    [Header("=== URP OVERLAY WEAPON CAMERA ===")]
    [Tooltip("Açıkken FPS silah ve elleri duvarların üstünde ayrı depth katmanında çizer (duvara girme sıfır)")]
    public bool enableOverlayCamera = true;

    [Tooltip("Ana kameranın FOV değerini birebir takip et (açıkken silah boyutu & nişan görüntüsü bozulmaz)")]
    public bool matchBaseCameraFov = true;

    [Tooltip("matchBaseCameraFov kapalıysa kullanılacak sabit silah kamerası FOV açısı")]
    [Range(35f, 95f)]
    public float fixedViewmodelFov = 60f;

    [Tooltip("Silah kamerasının yakın kırpma düzlemi (eldiven/namluyu kesmemek için küçük tutulur)")]
    [Range(0.005f, 0.1f)]
    public float overlayNearClip = 0.01f;

    [Tooltip("Silah kamerasının uzak kırpma düzlemi")]
    [Range(5f, 50f)]
    public float overlayFarClip = 20f;

    public bool IsOverlayActive => _overlayActive && enableOverlayCamera && _overlayCamera != null && _viewmodelLayer >= 0;
    public int ViewmodelLayer => _viewmodelLayer;
    public Camera OverlayCamera => _overlayCamera;

    private Camera _baseCamera;
    private UniversalAdditionalCameraData _baseCameraData;
    private int _originalBaseCullingMask;
    private bool _hasSavedBaseCullingMask = false;

    private Camera _overlayCamera;
    private UniversalAdditionalCameraData _overlayCameraData;
    private int _viewmodelLayer = -1;
    private bool _overlayActive = false;

    private float _startupResyncTimer = 0.25f;
    private bool _didStartupResync = false;
    private bool _lastMotionVectorsNeeded;
    private bool _hasSetMotionVectorsMode;

    private readonly List<Transform> _rootScanBuffer = new List<Transform>(16);

    public static int ResolveViewmodelLayer()
    {
        int named = LayerMask.NameToLayer(ViewmodelLayerName);
        if (named >= 0 && named <= 31)
        {
            return named;
        }
        return FallbackViewmodelLayer;
    }

    public static void AssignViewmodelLayer(GameObject go)
    {
        if (go == null) return;
        if (Instance == null || !Instance.IsOverlayActive) return;
        Instance.SetLayerRecursiveSafe(go.transform, Instance._viewmodelLayer);
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        if (enableOverlayCamera)
        {
            SetupOverlayCamera();
        }
    }

    private void OnDestroy()
    {
        TeardownOverlayCamera();
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void SetupOverlayCamera()
    {
        if (!enableOverlayCamera)
        {
            TeardownOverlayCamera();
            return;
        }

        _baseCamera = ResolveBaseCamera();
        _viewmodelLayer = ResolveViewmodelLayer();
        if (_baseCamera == null || _viewmodelLayer < 0 || _viewmodelLayer > 31)
        {
            Debug.LogWarning("[FPSWeaponOverlayCamera] Ana kamera veya WeaponViewmodel katmanı bulunamadı; overlay kamera devre dışı bırakıldı.");
            return;
        }

        _baseCameraData = _baseCamera.GetUniversalAdditionalCameraData();
        if (_baseCameraData == null)
        {
            Debug.LogWarning("[FPSWeaponOverlayCamera] Ana kamerada UniversalAdditionalCameraData alınamadı.");
            return;
        }

        if (!_hasSavedBaseCullingMask)
        {
            _originalBaseCullingMask = _baseCamera.cullingMask;
            _hasSavedBaseCullingMask = true;
        }

        _baseCameraData.renderType = CameraRenderType.Base;

        Transform existingChild = _baseCamera.transform.Find(OverlayCameraObjectName);
        GameObject overlayGo = existingChild != null ? existingChild.gameObject : new GameObject(OverlayCameraObjectName);
        overlayGo.tag = "Untagged";
        overlayGo.transform.SetParent(_baseCamera.transform, false);
        overlayGo.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        overlayGo.transform.localScale = Vector3.one;

        // Çakışan AudioListener veya ekstra MainCamera tag'i asla olmamalı
        AudioListener strayListener = overlayGo.GetComponent<AudioListener>();
        if (strayListener != null)
        {
            Destroy(strayListener);
        }

        _overlayCamera = overlayGo.GetComponent<Camera>();
        if (_overlayCamera == null)
        {
            _overlayCamera = overlayGo.AddComponent<Camera>();
        }

        _overlayCamera.cullingMask = 1 << _viewmodelLayer;
        _overlayCamera.nearClipPlane = overlayNearClip;
        _overlayCamera.farClipPlane = overlayFarClip;
        _overlayCamera.fieldOfView = matchBaseCameraFov ? _baseCamera.fieldOfView : fixedViewmodelFov;
        _overlayCamera.allowHDR = _baseCamera.allowHDR;
        _overlayCamera.allowMSAA = _baseCamera.allowMSAA;
        _overlayCamera.depth = _baseCamera.depth + 1f;
        _overlayCamera.enabled = _baseCamera.enabled;
        _hasSetMotionVectorsMode = false;
        SyncOverlayMotionVectorsMode();

        _overlayCameraData = _overlayCamera.GetUniversalAdditionalCameraData();
        if (_overlayCameraData == null)
        {
            Debug.LogWarning("[FPSWeaponOverlayCamera] Overlay kameraya UniversalAdditionalCameraData eklenemedi; geri dönülüyor.");
            Destroy(overlayGo);
            _overlayCamera = null;
            return;
        }

        _overlayCameraData.renderType = CameraRenderType.Overlay;
        _overlayCameraData.renderShadows = _baseCameraData.renderShadows;
        _overlayCameraData.renderPostProcessing = _baseCameraData.renderPostProcessing;
        _overlayCameraData.antialiasing = _baseCameraData.antialiasing;
        _overlayCameraData.volumeLayerMask = _baseCameraData.volumeLayerMask;

        if (!_baseCameraData.cameraStack.Contains(_overlayCamera))
        {
            _baseCameraData.cameraStack.Add(_overlayCamera);
        }

        // Stack eklendikten SONRA base kameranın cullingMask'inden viewmodel katmanını çıkar (çift çizim önlenir)
        _baseCamera.cullingMask &= ~(1 << _viewmodelLayer);
        _overlayActive = true;

        AssignPlayerViewmodelsToLayer();
    }

    public void AssignPlayerViewmodelsToLayer()
    {
        if (!_overlayActive || _viewmodelLayer < 0 || _viewmodelLayer > 31) return;

        Player1 player = GetComponent<Player1>();
        if (player == null) player = Player1.Instance;

        if (player != null)
        {
            if (player.Player_Arms_Animator != null)
            {
                SetLayerRecursiveSafe(player.Player_Arms_Animator.transform, _viewmodelLayer);
            }

            AssignIfNotNull(player.Pistol);
            AssignIfNotNull(player.Shotgun);
            AssignIfNotNull(player.Rifle);
            AssignIfNotNull(player.Dual_Pistol);
            AssignIfNotNull(player.Dual_Shotgun);
            AssignIfNotNull(player.Dual_Rifle);

            if (player.KickController != null)
            {
                Transform kickLeg = FindDirectViewmodelRoot(_baseCamera != null ? _baseCamera.transform : null, "PrototypeKickLeg_Visual");
                if (kickLeg != null) SetLayerRecursiveSafe(kickLeg, _viewmodelLayer);
            }
        }

        if (_baseCamera != null)
        {
            _rootScanBuffer.Clear();
            int count = _baseCamera.transform.childCount;
            for (int i = 0; i < count; i++)
            {
                Transform child = _baseCamera.transform.GetChild(i);
                if (child == null) continue;
                if (_overlayCamera != null && child == _overlayCamera.transform) continue;

                if (LooksLikeViewmodelRoot(child))
                {
                    _rootScanBuffer.Add(child);
                }
            }

            for (int i = 0; i < _rootScanBuffer.Count; i++)
            {
                SetLayerRecursiveSafe(_rootScanBuffer[i], _viewmodelLayer);
            }
        }
    }

    private void SyncOverlayMotionVectorsMode()
    {
        if (_overlayCamera == null) return;
        bool needMotionVectors = WeaponMotionBlurSettings.Enabled && WeaponMotionBlurSettings.Intensity > 0.001f;
        if (_hasSetMotionVectorsMode && needMotionVectors == _lastMotionVectorsNeeded) return;
        _hasSetMotionVectorsMode = true;
        _lastMotionVectorsNeeded = needMotionVectors;

        if (needMotionVectors)
        {
            _overlayCamera.depthTextureMode |= DepthTextureMode.Depth | DepthTextureMode.MotionVectors;
        }
        else
        {
            _overlayCamera.depthTextureMode = (_overlayCamera.depthTextureMode & ~DepthTextureMode.MotionVectors) | DepthTextureMode.Depth;
        }
    }

    private void LateUpdate()
    {
        if (!enableOverlayCamera)
        {
            if (_overlayActive) TeardownOverlayCamera();
            return;
        }

        if (!_overlayActive || _baseCamera == null || _overlayCamera == null) return;

        if (_overlayCamera.enabled != _baseCamera.enabled)
            _overlayCamera.enabled = _baseCamera.enabled;
        if (Mathf.Abs(_overlayCamera.nearClipPlane - overlayNearClip) > 0.0001f)
            _overlayCamera.nearClipPlane = overlayNearClip;
        if (Mathf.Abs(_overlayCamera.farClipPlane - overlayFarClip) > 0.0001f)
            _overlayCamera.farClipPlane = overlayFarClip;
        float desiredFov = matchBaseCameraFov ? _baseCamera.fieldOfView : fixedViewmodelFov;
        if (Mathf.Abs(_overlayCamera.fieldOfView - desiredFov) > 0.0001f)
            _overlayCamera.fieldOfView = desiredFov;

        SyncOverlayMotionVectorsMode();

        if (!_didStartupResync)
        {
            _startupResyncTimer -= Time.unscaledDeltaTime;
            if (_startupResyncTimer <= 0f)
            {
                _didStartupResync = true;
                AssignPlayerViewmodelsToLayer();
            }
        }
    }

    private void AssignIfNotNull(GameObject go)
    {
        if (go != null)
        {
            SetLayerRecursiveSafe(go.transform, _viewmodelLayer);
        }
    }

    private static Transform FindDirectViewmodelRoot(Transform camTr, string childName)
    {
        if (camTr == null) return null;
        return camTr.Find(childName);
    }

    private static bool LooksLikeViewmodelRoot(Transform child)
    {
        string n = child.name;
        if (n == "Weapon_Holder" || n == "WeaponSwayPivot" || n == "Armature" || n == "PrototypeKickLeg_Visual")
        {
            return true;
        }

        if (child.GetComponentInChildren<FPSWeaponSocket>(true) != null) return true;
        if (child.GetComponentInChildren<PistolSlide>(true) != null) return true;
        if (child.GetComponentInChildren<SkinnedMeshRenderer>(true) != null) return true;

        return false;
    }

    private void SetLayerRecursiveSafe(Transform root, int layer)
    {
        if (root == null || layer < 0 || layer > 31) return;
        if (root == transform) return;
        if (_baseCamera != null && root == _baseCamera.transform) return;
        if (_overlayCamera != null && root == _overlayCamera.transform) return;

        // Kamera, ışık, UI veya düşman içeren alt ağaçlara asla dokunma
        if (root.GetComponent<Camera>() != null) return;
        if (root.GetComponent<AudioListener>() != null) return;
        if (root.GetComponent<Canvas>() != null) return;
        if (root.GetComponent<EnemyHealth>() != null) return;
        if (root.GetComponent<Player1>() != null) return;

        if (root.GetComponent<Light>() == null)
        {
            if (root.gameObject.layer != layer)
            {
                root.gameObject.layer = layer;
            }

            Renderer rend = root.GetComponent<Renderer>();
            if (rend != null && !(rend is ParticleSystemRenderer) && rend.motionVectorGenerationMode != MotionVectorGenerationMode.Object)
            {
                rend.motionVectorGenerationMode = MotionVectorGenerationMode.Object;
            }
        }

        int childCount = root.childCount;
        for (int i = 0; i < childCount; i++)
        {
            SetLayerRecursiveSafe(root.GetChild(i), layer);
        }
    }

    private Camera ResolveBaseCamera()
    {
        Camera mainCam = Camera.main;
        if (mainCam != null && mainCam.gameObject.name != OverlayCameraObjectName)
        {
            return mainCam;
        }

        if (CameraShake.Instance != null)
        {
            Camera shakeCam = CameraShake.Instance.GetComponent<Camera>();
            if (shakeCam != null && shakeCam.gameObject.name != OverlayCameraObjectName)
            {
                return shakeCam;
            }
        }

        Camera[] cams = GetComponentsInChildren<Camera>(true);
        for (int i = 0; i < cams.Length; i++)
        {
            if (cams[i] != null && cams[i].gameObject.name != OverlayCameraObjectName)
            {
                return cams[i];
            }
        }
        return null;
    }

    private void TeardownOverlayCamera()
    {
        _overlayActive = false;

        if (_baseCameraData != null && _overlayCamera != null)
        {
            _baseCameraData.cameraStack.Remove(_overlayCamera);
        }

        if (_baseCamera != null)
        {
            if (_hasSavedBaseCullingMask)
            {
                _baseCamera.cullingMask = _originalBaseCullingMask;
            }
            else if (_viewmodelLayer >= 0 && _viewmodelLayer <= 31)
            {
                _baseCamera.cullingMask |= (1 << _viewmodelLayer);
            }
        }

        if (_overlayCamera != null)
        {
            Destroy(_overlayCamera.gameObject);
            _overlayCamera = null;
        }
        _overlayCameraData = null;
    }
}
