using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// [F4] -> "🎯 Silah & Poz" sekmesi için oyun içi NPC Animasyon Tetikleyici,
/// Canlı Silah Oturtma (Hand_R) ve Namlu Çıkış Noktası (FireMuzzle) Kalibrasyon Stüdyosu.
/// </summary>
public static class EnemyWeaponPoseStudio
{
    private const string CalibPrefsPrefix = "OVERQUALIFIED_SwatWeaponCalib_v1_";

    [Serializable]
    public class ArchetypeWeaponCalibration
    {
        public bool hasWeaponOverride;
        public Vector3 weaponLocalPos;
        public Vector3 weaponLocalEuler;
        public float weaponUniformScale = 1f;

        public bool hasMuzzleOverride;
        public bool muzzleParentedToWeapon = true;
        public Vector3 muzzleLocalPos;
        public Vector3 muzzleLocalEuler;
    }

    private static EnemyAI _selectedEnemy;
    private static bool _showMuzzleGizmo = true;
    private static float _scrubNormalizedTime = 0f;
    private static float _playbackSpeed = 1.0f;

    private static GameObject _gizmoRoot;
    private static Transform _gizmoAttachedMuzzle;
    private static Material _gizmoMat;
    private static EnemyAI[] _cachedSceneEnemies;
    private static float _nextEnemyRefreshTime;
    private static readonly Dictionary<EnemyArchetype, ArchetypeWeaponCalibration> s_CalibrationCache = new Dictionary<EnemyArchetype, ArchetypeWeaponCalibration>(4);
    private static readonly HashSet<EnemyArchetype> s_CalibrationChecked = new HashSet<EnemyArchetype>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticCalibrationCache()
    {
        s_CalibrationCache.Clear();
        s_CalibrationChecked.Clear();
        _cachedSceneEnemies = null;
        _nextEnemyRefreshTime = 0f;
    }

    private static readonly (string label, string poseId)[] PoseButtonsRow1 =
    {
        ("🔫 Rifle Aim", "rifle_aim"),
        ("🧍 Neutral Idle", "idle_neutral"),
        ("🚶 Walk + Aim", "walk_aim"),
        ("🏃 Run + Aim", "run_aim")
    };

    private static readonly (string label, string poseId)[] PoseButtonsRow2 =
    {
        ("➡️ Strafe Sağ", "strafe_right_aim"),
        ("⬅️ Strafe Sol", "strafe_left_aim"),
        ("👊 Melee", "melee"),
        ("💢 Hit Tepki", "hit_stand")
    };

    private static readonly (string label, string poseId)[] PoseButtonsRow3 =
    {
        ("💥 Omuz Düşüş", "shoulder_fall"),
        ("🦶 Ayak Çelme", "leg_trip"),
        ("🥜 Kasık", "groin"),
        ("⬆️ Yerden Kalk", "getup_up")
    };

    public static void CleanupGizmos()
    {
        if (_gizmoRoot != null)
        {
            UnityEngine.Object.Destroy(_gizmoRoot);
            _gizmoRoot = null;
        }
        _gizmoAttachedMuzzle = null;

        if (_gizmoMat != null)
        {
            UnityEngine.Object.Destroy(_gizmoMat);
            _gizmoMat = null;
        }
    }

    public static void ApplySavedCalibrationToEnemy(GameObject enemyGo)
    {
        if (enemyGo == null) return;

        EnemyAI ai = enemyGo.GetComponent<EnemyAI>();
        EnemyVisualBridge visual = enemyGo.GetComponent<EnemyVisualBridge>();
        if (ai == null || visual == null) return;

        if (!TryLoadCalibration(ai.archetype, out ArchetypeWeaponCalibration cal))
            return;

        if (!visual.TryFindHandAndWeapon(out _, out Transform weaponTr))
            return;

        if (cal.hasWeaponOverride && weaponTr != null)
        {
            weaponTr.localPosition = cal.weaponLocalPos;
            weaponTr.localEulerAngles = cal.weaponLocalEuler;
            weaponTr.localScale = Vector3.one * Mathf.Max(0.0001f, cal.weaponUniformScale);
        }

        if (cal.hasMuzzleOverride && ai.fireMuzzle != null)
        {
            if (cal.muzzleParentedToWeapon && weaponTr != null && ai.fireMuzzle.parent != weaponTr)
            {
                ai.fireMuzzle.SetParent(weaponTr, false);
            }
            ai.fireMuzzle.localPosition = cal.muzzleLocalPos;
            ai.fireMuzzle.localEulerAngles = cal.muzzleLocalEuler;
        }

        SyncSocketFromTransforms(weaponTr, ai.fireMuzzle);
    }

    public static void DrawStudioTab(Action<string, float> setStatus)
    {
        if (_cachedSceneEnemies == null || Time.unscaledTime >= _nextEnemyRefreshTime)
        {
            _cachedSceneEnemies = UnityEngine.Object.FindObjectsByType<EnemyAI>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            _nextEnemyRefreshTime = Time.unscaledTime + 0.5f;
        }
        EnemyAI[] allEnemies = _cachedSceneEnemies;

        DrawHeader("1. HEDEF NPC SEÇİMİ (KAFESTEKİ BOT)");
        if (allEnemies.Length == 0)
        {
            GUILayout.Label("<color=#FFAA66>Sahnede aktif bot yok. [F7] ile bir Shooter/Skirmisher indir.</color>");
            CleanupGizmos();
            return;
        }

        if (_selectedEnemy == null || !_selectedEnemy.gameObject.activeInHierarchy || _selectedEnemy.CurrentState == EnemyState.Dead)
        {
            _selectedEnemy = PickBestInitialEnemy(allEnemies);
        }

        GUILayout.BeginHorizontal();
        if (GUILayout.Button("📍 En Yakını Seç", GUILayout.Height(25)))
        {
            EnemyAI nearest = PickNearestEnemy(allEnemies);
            if (nearest != null)
            {
                SelectEnemy(nearest);
                setStatus?.Invoke($"Seçildi: {nearest.gameObject.name}", 1.5f);
            }
        }
        if (GUILayout.Button("👁️ Baktığımı Seç", GUILayout.Height(25)))
        {
            EnemyAI looked = PickAimedEnemy(allEnemies);
            if (looked != null)
            {
                SelectEnemy(looked);
                setStatus?.Invoke($"Bakılan bot seçildi: {looked.gameObject.name}", 1.5f);
            }
            else
            {
                setStatus?.Invoke("Bakış yönünde bot bulunamadı.", 1.5f);
            }
        }
        GUILayout.EndHorizontal();

        GUILayout.Space(4);
        GUILayout.BeginHorizontal();
        int listed = Mathf.Min(allEnemies.Length, 5);
        for (int i = 0; i < listed; i++)
        {
            EnemyAI cand = allEnemies[i];
            if (cand == null) continue;
            bool isSel = cand == _selectedEnemy;
            GUI.backgroundColor = isSel ? new Color(0.24f, 0.78f, 0.48f) : new Color(0.28f, 0.32f, 0.38f);
            string tag = cand.IsPoseStudioFrozen ? "🧊 " : "";
            if (GUILayout.Button($"{tag}{cand.gameObject.name}", GUILayout.Height(24)))
            {
                SelectEnemy(cand);
            }
        }
        GUI.backgroundColor = Color.white;
        GUILayout.EndHorizontal();

        if (_selectedEnemy == null)
        {
            CleanupGizmos();
            return;
        }

        EnemyVisualBridge visual = _selectedEnemy.GetComponent<EnemyVisualBridge>();
        Transform handR = null;
        Transform weaponTr = null;
        if (visual != null)
        {
            visual.TryFindHandAndWeapon(out handR, out weaponTr);
        }

        Transform muzzle = _selectedEnemy.fireMuzzle;
        EnsureMuzzleGizmoAttached(muzzle);

        float dist = Player1.Instance != null
            ? Vector3.Distance(Player1.Instance.transform.position, _selectedEnemy.transform.position)
            : 0f;
        string weaponTxt = weaponTr != null ? weaponTr.name : "Yok (Silahsız)";
        string muzzleParentTxt = muzzle == null ? "Yok" : (muzzle.parent == weaponTr ? "Silaha Bağlı ✓" : $"Kök ({muzzle.parent?.name})");
        GUILayout.Label($"<color=#B8E2FF><b>{_selectedEnemy.gameObject.name}</b> ({_selectedEnemy.archetype}) | Mesafe: {dist:F1}m | Silah: {weaponTxt} | Namlu: {muzzleParentTxt}</color>");

        GUILayout.Space(6);
        DrawHeader("2. SEÇİLİ NPC'Yİ DONDUR & ANİMASYON TETİKLE");

        GUILayout.BeginHorizontal();
        bool isFrozen = _selectedEnemy.IsPoseStudioFrozen;
        GUI.backgroundColor = isFrozen ? new Color(0.24f, 0.78f, 0.92f) : new Color(0.45f, 0.45f, 0.50f);
        if (GUILayout.Button(isFrozen ? "🧊 AI Donduruldu: AÇIK" : "🧊 Seçili NPC'yi Dondur", GUILayout.Height(28)))
        {
            _selectedEnemy.SetPoseStudioFrozen(!isFrozen);
            if (!isFrozen && visual != null)
            {
                visual.PlayStudioPose(_selectedEnemy.archetype == EnemyArchetype.Rusher ? "idle_neutral" : "rifle_aim");
            }
            setStatus?.Invoke(!isFrozen ? $"{_selectedEnemy.gameObject.name} donduruldu." : $"{_selectedEnemy.gameObject.name} serbest bırakıldı.", 1.8f);
        }

        EnemyHealth selHealth = _selectedEnemy.GetComponent<EnemyHealth>();
        bool selImmortal = selHealth != null && selHealth.isImmortal;
        GUI.backgroundColor = selImmortal ? new Color(0.24f, 0.78f, 0.44f) : new Color(0.45f, 0.45f, 0.50f);
        if (selHealth != null && GUILayout.Button(selImmortal ? "🛡️ Seçili Bot Ölümsüz: AÇIK" : "🛡️ Seçili Bot Ölümsüz: KAPALI", GUILayout.Height(28), GUILayout.Width(205)))
        {
            selHealth.SetImmortal(!selImmortal);
            setStatus?.Invoke(!selImmortal ? $"{_selectedEnemy.gameObject.name} ölümsüz yapıldı." : $"{_selectedEnemy.gameObject.name} ölümsüzlüğü kapatıldı.", 1.8f);
        }

        GUI.backgroundColor = _showMuzzleGizmo ? new Color(0.24f, 0.80f, 0.55f) : new Color(0.42f, 0.44f, 0.48f);
        if (GUILayout.Button(_showMuzzleGizmo ? "🔦 Lazer: AÇIK" : "🔦 Lazer: KAPALI", GUILayout.Height(28), GUILayout.Width(120)))
        {
            _showMuzzleGizmo = !_showMuzzleGizmo;
            EnsureMuzzleGizmoAttached(_showMuzzleGizmo ? muzzle : null);
        }
        GUI.backgroundColor = Color.white;
        GUILayout.EndHorizontal();

        DrawPoseRow(PoseButtonsRow1, visual, setStatus);
        DrawPoseRow(PoseButtonsRow2, visual, setStatus);
        DrawPoseRow(PoseButtonsRow3, visual, setStatus);

        if (visual != null)
        {
            GUILayout.Space(4);
            GUILayout.BeginHorizontal();
            bool paused = visual.IsStudioPaused;
            GUI.backgroundColor = paused ? new Color(0.92f, 0.58f, 0.20f) : new Color(0.32f, 0.52f, 0.72f);
            if (GUILayout.Button(paused ? "▶ Devam Et" : "⏸ Kareyi Dondur", GUILayout.Height(24), GUILayout.Width(135)))
            {
                if (!_selectedEnemy.IsPoseStudioFrozen) _selectedEnemy.SetPoseStudioFrozen(true);
                visual.SetStudioPlayback(!paused, _playbackSpeed);
            }
            GUI.backgroundColor = Color.white;

            GUILayout.Label($"Hız: {_playbackSpeed:F2}x", GUILayout.Width(72));
            float nextSpeed = GUILayout.HorizontalSlider(_playbackSpeed, 0.05f, 1.50f, GUILayout.Width(120));
            if (!Mathf.Approximately(nextSpeed, _playbackSpeed))
            {
                _playbackSpeed = nextSpeed;
                visual.SetStudioPlayback(visual.IsStudioPaused, _playbackSpeed);
            }

            GUILayout.Label($"Kare: {_scrubNormalizedTime:F2}", GUILayout.Width(68));
            float nextScrub = GUILayout.HorizontalSlider(_scrubNormalizedTime, 0f, 1f);
            if (!Mathf.Approximately(nextScrub, _scrubNormalizedTime))
            {
                _scrubNormalizedTime = nextScrub;
                if (!_selectedEnemy.IsPoseStudioFrozen) _selectedEnemy.SetPoseStudioFrozen(true);
                visual.SetStudioPlayback(true, _playbackSpeed);
                visual.ScrubStudioNormalizedTime(_scrubNormalizedTime);
            }
            GUILayout.EndHorizontal();
        }

        GUILayout.Space(8);
        DrawHeader("2B. ÜST GÖVDE NİŞAN DURUŞU (RifleAim)");
        EnemyAnimationControlUI.GetAimPostureOffsets(out float spineYaw, out float spinePitch, out float spineRoll);
        bool spineChanged = false;
        spineChanged |= DrawStudioSlider("Nişan Sağa/Sola Çevir (Yaw °)", ref spineYaw, -90f, 90f, 1f, "F1");
        spineChanged |= DrawStudioSlider("Nişan Öne/Arkaya Eğim (Pitch °)", ref spinePitch, -45f, 45f, 1f, "F1");
        spineChanged |= DrawStudioSlider("Nişan Yana Yatıklık (Roll °)", ref spineRoll, -45f, 45f, 1f, "F1");
        GUILayout.BeginHorizontal();
        GUILayout.Label("<color=#AAAAAA>Menzilli ateş animasyonu kaldırıldı; botlar koşarken ve yürürken doğrudan RifleAim duruşunda ateş eder.</color>");
        if (GUILayout.Button("↺ Sıfırla", GUILayout.Width(95), GUILayout.Height(22)))
        {
            spineYaw = 0f;
            spinePitch = 0f;
            spineRoll = 0f;
            spineChanged = true;
        }
        GUILayout.EndHorizontal();
        if (spineChanged)
        {
            EnemyAnimationControlUI.SetAimPostureOffsets(spineYaw, spinePitch, spineRoll);
        }

#if UNITY_EDITOR
        GUILayout.Space(4);
        GUI.backgroundColor = new Color(0.25f, 0.78f, 0.55f);
        if (GUILayout.Button("💾 Nişan Duruşunu SWAT Prefablarına Kaydet", GUILayout.Height(26)))
        {
            int savedPrefabs = SavePostureOffsetsToSwatPrefabs(spineYaw, spinePitch, spineRoll, 0f, 0f, 0f);
            EnemyAnimationControlUI.SaveCurrentSettingsStatic();
            setStatus?.Invoke($"{savedPrefabs} SWAT prefabına nişan açıları işlendi ve ayarlar kaydedildi!", 3.2f);
        }
        GUI.backgroundColor = Color.white;
#endif

        GUILayout.Space(8);
        DrawHeader("3. SİLAHI ELİN İÇİNE OTURT (Hand_R)");
        if (weaponTr == null || handR == null)
        {
            GUILayout.Label("<color=#AAAAAA>Bu botta (ör. Rusher) eline takılı silah modeli yok. Shooter veya Skirmisher seç.</color>");
        }
        else
        {
            float handWorldScale = Mathf.Max(0.0001f, handR.lossyScale.x);
            Vector3 meterPos = weaponTr.localPosition * handWorldScale;
            Vector3 euler = NormalizeEuler(weaponTr.localEulerAngles);
            float normScale = weaponTr.localScale.x * handWorldScale;

            Vector3 newMeterPos = meterPos;
            Vector3 newEuler = euler;
            float newNormScale = normScale;

            bool wChanged = false;
            wChanged |= DrawStudioSlider("Silah Sağ/Sol (Pos X - m)", ref newMeterPos.x, -0.45f, 0.45f, 0.002f, "F3");
            wChanged |= DrawStudioSlider("Silah Yukarı/Aşağı (Pos Y - m)", ref newMeterPos.y, -0.45f, 0.45f, 0.002f, "F3");
            wChanged |= DrawStudioSlider("Silah İleri/Geri (Pos Z - m)", ref newMeterPos.z, -0.45f, 0.45f, 0.002f, "F3");
            wChanged |= DrawStudioSlider("Silah Açı X (Pitch)", ref newEuler.x, -180f, 180f, 1f, "F1");
            wChanged |= DrawStudioSlider("Silah Açı Y (Yaw)", ref newEuler.y, -180f, 180f, 1f, "F1");
            wChanged |= DrawStudioSlider("Silah Açı Z (Roll)", ref newEuler.z, -180f, 180f, 1f, "F1");
            wChanged |= DrawStudioSlider("Silah Boyut (Scale)", ref newNormScale, 0.25f, 2.50f, 0.02f, "F2");

            if (wChanged)
            {
                weaponTr.localPosition = newMeterPos / handWorldScale;
                weaponTr.localEulerAngles = newEuler;
                weaponTr.localScale = Vector3.one * (newNormScale / handWorldScale);
                SyncSocketFromTransforms(weaponTr, muzzle);
            }
        }

        GUILayout.Space(8);
        DrawHeader("4. MERMİ ÇIKIŞ NOKTASI (FireMuzzle) & TEST ATIŞI");
        if (muzzle == null)
        {
            GUILayout.Label("<color=#FF8888>FireMuzzle referansı bulunamadı.</color>");
        }
        else
        {
            GUILayout.BeginHorizontal();
            if (weaponTr != null && muzzle.parent != weaponTr)
            {
                GUI.backgroundColor = new Color(0.95f, 0.65f, 0.18f);
                if (GUILayout.Button("🔗 FireMuzzle'ı Silaha Bağla (Önerilen)", GUILayout.Height(26)))
                {
                    muzzle.SetParent(weaponTr, false);
                    SnapMuzzleToWeaponBoundsTip(weaponTr, muzzle);
                    SyncSocketFromTransforms(weaponTr, muzzle);
                    setStatus?.Invoke("FireMuzzle silaha bağlandı ve namlu ucuna hizalandı!", 2.0f);
                }
            }
            if (weaponTr != null)
            {
                GUI.backgroundColor = new Color(0.28f, 0.68f, 0.88f);
                if (GUILayout.Button("🎯 Namlu Ucunu Otomatik Bul", GUILayout.Height(26)))
                {
                    if (muzzle.parent != weaponTr) muzzle.SetParent(weaponTr, false);
                    SnapMuzzleToWeaponBoundsTip(weaponTr, muzzle);
                    SyncSocketFromTransforms(weaponTr, muzzle);
                    setStatus?.Invoke("Namlu ucu mesh sınırlarından otomatik bulundu.", 1.8f);
                }
            }
            GUI.backgroundColor = new Color(0.24f, 0.85f, 0.65f);
            if (GUILayout.Button("💥 Namludan Test Mermisi Sık", GUILayout.Height(26)))
            {
                _selectedEnemy.FireStudioTestBullet();
                setStatus?.Invoke("Namlu ucundan 0 hasarlı test mermisi ateşlendi.", 1.5f);
            }
            GUI.backgroundColor = Color.white;
            GUILayout.EndHorizontal();

            float muzzleScale = muzzle.parent != null ? Mathf.Max(0.0001f, muzzle.parent.lossyScale.x) : 1f;
            Vector3 mPos = muzzle.localPosition * muzzleScale;
            Vector3 mEuler = NormalizeEuler(muzzle.localEulerAngles);

            bool mChanged = false;
            mChanged |= DrawStudioSlider("Namlu Sağ/Sol (X - m)", ref mPos.x, -1.0f, 1.0f, 0.005f, "F3");
            mChanged |= DrawStudioSlider("Namlu Yükseklik (Y - m)", ref mPos.y, -1.0f, 1.0f, 0.005f, "F3");
            mChanged |= DrawStudioSlider("Namlu İleri/Geri (Z - m)", ref mPos.z, -1.2f, 1.6f, 0.005f, "F3");
            mChanged |= DrawStudioSlider("Namlu Yön Açı X", ref mEuler.x, -180f, 180f, 2f, "F1");
            mChanged |= DrawStudioSlider("Namlu Yön Açı Y", ref mEuler.y, -180f, 180f, 2f, "F1");

            if (mChanged)
            {
                muzzle.localPosition = mPos / muzzleScale;
                muzzle.localEulerAngles = mEuler;
                SyncSocketFromTransforms(weaponTr, muzzle);
            }
        }

        GUILayout.Space(10);
        DrawHeader("5. KAYDET & PREFAB'A YAZ");
        GUILayout.BeginHorizontal();
        GUI.backgroundColor = new Color(0.24f, 0.78f, 0.44f);
        if (GUILayout.Button("💾 Arketipe Kaydet & Yay", GUILayout.Height(28)))
        {
            ArchetypeWeaponCalibration cal = CaptureCalibration(_selectedEnemy, weaponTr, muzzle);
            SaveCalibration(_selectedEnemy.archetype, cal);
            ApplyToAllOfArchetype(_selectedEnemy.archetype);
            setStatus?.Invoke($"{_selectedEnemy.archetype} ayarı kaydedildi ve aynı tüm botlara uygulandı!", 2.4f);
        }

#if UNITY_EDITOR
        GUI.backgroundColor = new Color(0.86f, 0.56f, 0.18f);
        if (GUILayout.Button("📦 Prefab'a Kalıcı Yaz", GUILayout.Height(28)))
        {
            ArchetypeWeaponCalibration cal = CaptureCalibration(_selectedEnemy, weaponTr, muzzle);
            SaveCalibration(_selectedEnemy.archetype, cal);
            ApplyToAllOfArchetype(_selectedEnemy.archetype);
            bool ok = WriteCalibrationToPrefab(_selectedEnemy.archetype, cal);
            setStatus?.Invoke(
                ok ? $"{_selectedEnemy.archetype} prefab'ı doğrudan güncellendi!" : "Prefab güncellenemedi (Console'a bak).",
                2.5f);
        }
#endif

        GUI.backgroundColor = new Color(0.36f, 0.46f, 0.62f);
        if (GUILayout.Button("📋 Kopyala", GUILayout.Height(28), GUILayout.Width(95)))
        {
            ArchetypeWeaponCalibration cal = CaptureCalibration(_selectedEnemy, weaponTr, muzzle);
            GUIUtility.systemCopyBuffer = FormatClipboardSummary(_selectedEnemy.archetype, cal);
            setStatus?.Invoke("Silah ve namlu koordinatları panoya kopyalandı.", 2.0f);
        }
        GUI.backgroundColor = Color.white;
        GUILayout.EndHorizontal();
    }

    private static void DrawPoseRow((string label, string poseId)[] buttons, EnemyVisualBridge visual, Action<string, float> setStatus)
    {
        GUILayout.BeginHorizontal();
        for (int i = 0; i < buttons.Length; i++)
        {
            if (GUILayout.Button(buttons[i].label, GUILayout.Height(25)))
            {
                if (_selectedEnemy != null)
                {
                    _selectedEnemy.SetPoseStudioFrozen(true);
                }
                if (visual != null)
                {
                    visual.PlayStudioPose(buttons[i].poseId);
                    _scrubNormalizedTime = 0f;
                }
                setStatus?.Invoke($"Poz tetiklendi: {buttons[i].label}", 1.4f);
            }
        }
        GUILayout.EndHorizontal();
    }

    private static void SelectEnemy(EnemyAI next)
    {
        if (_selectedEnemy == next) return;
        _selectedEnemy = next;
        EnemyAI ai = _selectedEnemy;
        EnsureMuzzleGizmoAttached(ai != null && _showMuzzleGizmo ? ai.fireMuzzle : null);
    }

    private static EnemyAI PickBestInitialEnemy(EnemyAI[] all)
    {
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] != null && all[i].archetype != EnemyArchetype.Rusher && all[i].CurrentState != EnemyState.Dead)
            {
                return all[i];
            }
        }
        return all.Length > 0 ? all[0] : null;
    }

    private static EnemyAI PickNearestEnemy(EnemyAI[] all)
    {
        Vector3 refPos = Player1.Instance != null ? Player1.Instance.transform.position : Vector3.zero;
        EnemyAI best = null;
        float minSq = float.MaxValue;
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] == null || all[i].CurrentState == EnemyState.Dead) continue;
            float sq = (all[i].transform.position - refPos).sqrMagnitude;
            if (sq < minSq)
            {
                minSq = sq;
                best = all[i];
            }
        }
        return best;
    }

    private static EnemyAI PickAimedEnemy(EnemyAI[] all)
    {
        Camera cam = Camera.main;
        if (cam == null) return PickNearestEnemy(all);

        Ray ray = new Ray(cam.transform.position, cam.transform.forward);
        if (Physics.Raycast(ray, out RaycastHit hit, 60f, ~0, QueryTriggerInteraction.Ignore))
        {
            EnemyAI direct = hit.collider.GetComponentInParent<EnemyAI>();
            if (direct != null && direct.CurrentState != EnemyState.Dead) return direct;
        }

        EnemyAI best = null;
        float bestDot = 0.65f;
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] == null || all[i].CurrentState == EnemyState.Dead) continue;
            Vector3 toEnemy = (all[i].transform.position + Vector3.up * 1.1f - cam.transform.position).normalized;
            float d = Vector3.Dot(cam.transform.forward, toEnemy);
            if (d > bestDot)
            {
                bestDot = d;
                best = all[i];
            }
        }
        return best;
    }

    private static void EnsureMuzzleGizmoAttached(Transform muzzle)
    {
        if (!_showMuzzleGizmo || muzzle == null)
        {
            if (_gizmoRoot != null)
            {
                _gizmoRoot.SetActive(false);
            }
            _gizmoAttachedMuzzle = null;
            return;
        }

        if (_gizmoRoot == null)
        {
            CreateGizmoRoot();
        }

        if (_gizmoAttachedMuzzle != muzzle)
        {
            _gizmoAttachedMuzzle = muzzle;
            _gizmoRoot.transform.SetParent(muzzle, false);
            _gizmoRoot.transform.localPosition = Vector3.zero;
            _gizmoRoot.transform.localRotation = Quaternion.identity;
            _gizmoRoot.transform.localScale = Vector3.one;
        }
        _gizmoRoot.SetActive(true);
    }

    private static void CreateGizmoRoot()
    {
        _gizmoRoot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        _gizmoRoot.name = "_StudioMuzzleGizmo";
        Collider c = _gizmoRoot.GetComponent<Collider>();
        if (c != null) UnityEngine.Object.Destroy(c);

        Shader sh = Shader.Find("Universal Render Pipeline/Unlit");
        if (sh == null) sh = Shader.Find("Sprites/Default");
        _gizmoMat = new Material(sh);
        _gizmoMat.hideFlags = HideFlags.DontSave;
        Color cyan = new Color(0.15f, 1f, 0.85f, 1f);
        if (_gizmoMat.HasProperty("_BaseColor")) _gizmoMat.SetColor("_BaseColor", cyan);
        if (_gizmoMat.HasProperty("_Color")) _gizmoMat.SetColor("_Color", cyan);

        MeshRenderer mr = _gizmoRoot.GetComponent<MeshRenderer>();
        mr.sharedMaterial = _gizmoMat;
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = false;
        _gizmoRoot.transform.localScale = Vector3.one * 0.055f;

        LineRenderer lr = _gizmoRoot.AddComponent<LineRenderer>();
        lr.useWorldSpace = false;
        lr.positionCount = 2;
        lr.SetPosition(0, Vector3.zero);
        lr.SetPosition(1, new Vector3(0f, 0f, 45f)); // Compensates for 0.055 sphere scale (~2.5m laser)
        lr.startWidth = 0.012f;
        lr.endWidth = 0.004f;
        lr.sharedMaterial = _gizmoMat;
        lr.shadowCastingMode = ShadowCastingMode.Off;
        lr.startColor = cyan;
        lr.endColor = new Color(1f, 0.92f, 0.25f, 1f);
    }

    private static void SnapMuzzleToWeaponBoundsTip(Transform weaponTr, Transform muzzle)
    {
        if (weaponTr == null || muzzle == null) return;

        MeshFilter[] filters = weaponTr.GetComponentsInChildren<MeshFilter>(true);
        Bounds combined = default;
        bool hasBounds = false;

        for (int i = 0; i < filters.Length; i++)
        {
            MeshFilter mf = filters[i];
            if (mf == null || mf.sharedMesh == null) continue;
            Matrix4x4 mat = weaponTr.worldToLocalMatrix * mf.transform.localToWorldMatrix;
            Bounds mb = mf.sharedMesh.bounds;
            Vector3 c = mb.center;
            Vector3 e = mb.extents;

            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sy = -1; sy <= 1; sy += 2)
                {
                    for (int sz = -1; sz <= 1; sz += 2)
                    {
                        Vector3 pt = mat.MultiplyPoint3x4(c + new Vector3(e.x * sx, e.y * sy, e.z * sz));
                        if (!hasBounds)
                        {
                            combined = new Bounds(pt, Vector3.zero);
                            hasBounds = true;
                        }
                        else
                        {
                            combined.Encapsulate(pt);
                        }
                    }
                }
            }
        }

        if (!hasBounds)
        {
            muzzle.localPosition = new Vector3(0f, 0.05f, 0.45f);
            muzzle.localRotation = Quaternion.identity;
            return;
        }

        Vector3 size = combined.size;
        Vector3 tip = combined.center;
        Vector3 dir = Vector3.forward;

        if (size.z >= size.x && size.z >= size.y)
        {
            bool pos = Mathf.Abs(combined.max.z) >= Mathf.Abs(combined.min.z);
            tip.z = pos ? combined.max.z : combined.min.z;
            dir = pos ? Vector3.forward : Vector3.back;
        }
        else if (size.x >= size.z && size.x >= size.y)
        {
            bool pos = Mathf.Abs(combined.max.x) >= Mathf.Abs(combined.min.x);
            tip.x = pos ? combined.max.x : combined.min.x;
            dir = pos ? Vector3.right : Vector3.left;
        }
        else
        {
            bool pos = Mathf.Abs(combined.max.y) >= Mathf.Abs(combined.min.y);
            tip.y = pos ? combined.max.y : combined.min.y;
            dir = pos ? Vector3.up : Vector3.down;
        }

        // Slightly raise toward upper barrel centerline
        tip.y = Mathf.Lerp(combined.center.y, combined.max.y, 0.35f);
        muzzle.localPosition = tip;
        muzzle.localRotation = Quaternion.LookRotation(dir, Vector3.up);
    }

    private static ArchetypeWeaponCalibration CaptureCalibration(EnemyAI ai, Transform weaponTr, Transform muzzle)
    {
        var cal = new ArchetypeWeaponCalibration();
        if (weaponTr != null)
        {
            cal.hasWeaponOverride = true;
            cal.weaponLocalPos = weaponTr.localPosition;
            cal.weaponLocalEuler = NormalizeEuler(weaponTr.localEulerAngles);
            cal.weaponUniformScale = weaponTr.localScale.x;
        }
        if (muzzle != null)
        {
            cal.hasMuzzleOverride = true;
            cal.muzzleParentedToWeapon = weaponTr != null && muzzle.parent == weaponTr;
            cal.muzzleLocalPos = muzzle.localPosition;
            cal.muzzleLocalEuler = NormalizeEuler(muzzle.localEulerAngles);
        }
        return cal;
    }

    private static void SaveCalibration(EnemyArchetype arch, ArchetypeWeaponCalibration cal)
    {
        s_CalibrationCache[arch] = cal;
        s_CalibrationChecked.Add(arch);
        PlayerPrefs.SetString(CalibPrefsPrefix + arch, JsonUtility.ToJson(cal));
        PlayerPrefs.Save();
    }

    public static string ExportCalibrationJson(EnemyArchetype arch)
    {
        return PlayerPrefs.GetString(CalibPrefsPrefix + arch, "");
    }

    public static void ImportCalibrationJson(EnemyArchetype arch, string json)
    {
        if (string.IsNullOrEmpty(json)) return;
        s_CalibrationCache.Remove(arch);
        s_CalibrationChecked.Remove(arch);
        PlayerPrefs.SetString(CalibPrefsPrefix + arch, json);
        PlayerPrefs.Save();
        ApplyToAllOfArchetype(arch);
    }

    private static bool TryLoadCalibration(EnemyArchetype arch, out ArchetypeWeaponCalibration cal)
    {
        if (s_CalibrationChecked.Contains(arch))
        {
            return s_CalibrationCache.TryGetValue(arch, out cal) && cal != null;
        }

        s_CalibrationChecked.Add(arch);
        cal = null;
        string raw = PlayerPrefs.GetString(CalibPrefsPrefix + arch, "");
        if (string.IsNullOrEmpty(raw)) return false;
        try
        {
            cal = JsonUtility.FromJson<ArchetypeWeaponCalibration>(raw);
            if (cal != null)
            {
                s_CalibrationCache[arch] = cal;
                return true;
            }
            return false;
        }
        catch
        {
            return false;
        }
    }

    private static void ApplyToAllOfArchetype(EnemyArchetype arch)
    {
        EnemyAI[] all = UnityEngine.Object.FindObjectsByType<EnemyAI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] != null && all[i].archetype == arch)
            {
                ApplySavedCalibrationToEnemy(all[i].gameObject);
            }
        }
    }

#if UNITY_EDITOR
    private static bool WriteCalibrationToPrefab(EnemyArchetype arch, ArchetypeWeaponCalibration cal)
    {
        string prefabName = arch switch
        {
            EnemyArchetype.Rusher => "SWAT_Rusher",
            EnemyArchetype.Shooter => "SWAT_Shooter",
            EnemyArchetype.Skirmisher => "SWAT_Skirmisher",
            _ => null
        };
        if (string.IsNullOrEmpty(prefabName)) return false;

        string path = $"Assets/Resources/Enemies/{prefabName}.prefab";
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        if (root == null) return false;

        try
        {
            EnemyAI ai = root.GetComponent<EnemyAI>();
            EnemyVisualBridge visual = root.GetComponent<EnemyVisualBridge>();
            Transform weaponTr = null;
            if (visual != null)
            {
                visual.TryFindHandAndWeapon(out _, out weaponTr);
            }

            if (cal.hasWeaponOverride && weaponTr != null)
            {
                weaponTr.localPosition = cal.weaponLocalPos;
                weaponTr.localEulerAngles = cal.weaponLocalEuler;
                weaponTr.localScale = Vector3.one * Mathf.Max(0.0001f, cal.weaponUniformScale);
            }

            if (cal.hasMuzzleOverride && ai != null && ai.fireMuzzle != null)
            {
                if (cal.muzzleParentedToWeapon && weaponTr != null && ai.fireMuzzle.parent != weaponTr)
                {
                    ai.fireMuzzle.SetParent(weaponTr, false);
                }
                ai.fireMuzzle.localPosition = cal.muzzleLocalPos;
                ai.fireMuzzle.localEulerAngles = cal.muzzleLocalEuler;
            }

            if (weaponTr != null)
            {
                EnemyWeaponSocket sock = weaponTr.GetComponent<EnemyWeaponSocket>();
                if (sock == null) sock = weaponTr.gameObject.AddComponent<EnemyWeaponSocket>();
                SyncSocketFromTransforms(weaponTr, ai != null ? ai.fireMuzzle : null);
            }

            PrefabUtility.SaveAsPrefabAsset(root, path);
            AssetDatabase.SaveAssets();
            return true;
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static int SavePostureOffsetsToSwatPrefabs(
        float aimYaw, float aimPitch, float aimRoll,
        float fireYaw, float firePitch, float fireRoll)
    {
        string[] paths =
        {
            "Assets/Resources/Enemies/SWAT_Shooter.prefab",
            "Assets/Resources/Enemies/SWAT_Skirmisher.prefab"
        };

        int savedCount = 0;
        for (int i = 0; i < paths.Length; i++)
        {
            string path = paths[i];
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            if (root == null) continue;

            try
            {
                EnemyVisualBridge visual = root.GetComponent<EnemyVisualBridge>();
                if (visual != null)
                {
                    visual.ApplyAimPostureOffsets(aimYaw, aimPitch, aimRoll);
                    visual.ApplyFirePostureOffsets(fireYaw, firePitch, fireRoll);
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    savedCount++;
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        if (savedCount > 0)
        {
            AssetDatabase.SaveAssets();
        }
        return savedCount;
    }
#endif

    private static void SyncSocketFromTransforms(Transform weaponTr, Transform muzzle)
    {
        if (weaponTr == null) return;
        EnemyWeaponSocket sock = weaponTr.GetComponent<EnemyWeaponSocket>();
        if (sock == null) return;

        sock.targetBoneName = "Hand_R";
        sock.positionOffset = weaponTr.localPosition;
        sock.rotationOffset = NormalizeEuler(weaponTr.localEulerAngles);
        if (weaponTr.localScale != Vector3.zero)
        {
            sock.scaleOffset = weaponTr.localScale;
        }

        if (muzzle != null)
        {
            sock.fireMuzzle = muzzle;
            sock.lockMuzzleToWeapon = muzzle.parent == weaponTr;
            if (muzzle.parent == weaponTr)
            {
                sock.muzzlePositionOffset = muzzle.localPosition;
                sock.muzzleRotationOffset = NormalizeEuler(muzzle.localEulerAngles);
            }
        }
        sock.ApplyOffsets();
    }

    private static string FormatClipboardSummary(EnemyArchetype arch, ArchetypeWeaponCalibration cal)
    {
        return $"[{arch}] Weapon Pos={cal.weaponLocalPos:F4} Euler={cal.weaponLocalEuler:F2} Scale={cal.weaponUniformScale:F4} | " +
               $"Muzzle ParentToWeapon={cal.muzzleParentedToWeapon} Pos={cal.muzzleLocalPos:F4} Euler={cal.muzzleLocalEuler:F2}";
    }

    private static Vector3 NormalizeEuler(Vector3 e)
    {
        return new Vector3(
            Mathf.Repeat(e.x + 180f, 360f) - 180f,
            Mathf.Repeat(e.y + 180f, 360f) - 180f,
            Mathf.Repeat(e.z + 180f, 360f) - 180f);
    }

    private static void DrawHeader(string title)
    {
        GUI.color = new Color(0.55f, 0.85f, 1.0f);
        GUILayout.Label($"<b>▸ {title}</b>");
        GUI.color = Color.white;
    }

    private static bool DrawStudioSlider(string label, ref float value, float min, float max, float nudgeStep, string format)
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label(label, GUILayout.Width(240));
        float clamped = Mathf.Clamp(value, min, max);
        float next = GUILayout.HorizontalSlider(clamped, min, max, GUILayout.Width(210));
        if (GUILayout.Button("-", GUILayout.Width(22), GUILayout.Height(18)))
        {
            next = Mathf.Clamp(next - nudgeStep, min, max);
        }
        if (GUILayout.Button("+", GUILayout.Width(22), GUILayout.Height(18)))
        {
            next = Mathf.Clamp(next + nudgeStep, min, max);
        }
        GUILayout.Label(next.ToString(format), GUILayout.Width(62));
        GUILayout.EndHorizontal();

        if (!Mathf.Approximately(next, value))
        {
            value = next;
            return true;
        }
        return false;
    }
}
