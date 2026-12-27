using System;
using UnityEngine;

[Serializable]
public class WeaponStateSwayConfig
{
    [Tooltip("Bu state'te kamera saga/sola cevirildiginde namlunun yatay donus acisi (Yaw - Derece)")]
    [Range(0f, 28f)]
    public float lookRotYaw = 7.5f;

    [Tooltip("Bu state'te namlunun ulasabilecegi maksimum yatay donus acisi (Max Yaw - Derece)")]
    [Range(0f, 35f)]
    public float maxLookRotYaw = 18f;

    [Tooltip("Bu state'te yukari/asagi bakarken namlunun dikey egim acisi (Pitch - Derece)")]
    [Range(0f, 20f)]
    public float lookRotPitch = 3.0f;

    [Tooltip("Bu state'te kamerayi cevirirken bilek yatisi acisi (Roll - Derece)")]
    [Range(0f, 22f)]
    public float lookRotRoll = 4.0f;

    [Tooltip("Bu state'te bodycam serbest namlu donus carpani")]
    [Range(0f, 2.0f)]
    public float bodycamDriftScale = 0.85f;

    [Tooltip("Bu state'te yay tepki / toparlanma hiz carpani")]
    [Range(0.3f, 2.5f)]
    public float responseSpeedScale = 1.0f;

    public WeaponStateSwayConfig Clone()
    {
        return (WeaponStateSwayConfig)MemberwiseClone();
    }

    public void CopyFrom(WeaponStateSwayConfig other)
    {
        if (other == null) return;
        lookRotYaw = other.lookRotYaw;
        maxLookRotYaw = other.maxLookRotYaw;
        lookRotPitch = other.lookRotPitch;
        lookRotRoll = other.lookRotRoll;
        bodycamDriftScale = other.bodycamDriftScale;
        responseSpeedScale = other.responseSpeedScale;
    }

    public bool IsUninitializedZero()
    {
        return lookRotYaw <= 0.001f
               && maxLookRotYaw <= 0.001f
               && lookRotPitch <= 0.001f
               && lookRotRoll <= 0.001f
               && responseSpeedScale <= 0.001f;
    }

    public static WeaponStateSwayConfig CreateDefault(int gunId, WeaponLiveState state)
    {
        float gunScale = gunId == 2 ? 1.28f : (gunId == 3 ? 1.12f : 1.0f);
        float speedOffset = gunId == 2 ? 0.90f : (gunId == 3 ? 0.96f : 1.0f);

        switch (state)
        {
            case WeaponLiveState.Walk:
                return new WeaponStateSwayConfig
                {
                    lookRotYaw = Mathf.Clamp(8.8f * gunScale, 0f, 28f),
                    maxLookRotYaw = Mathf.Clamp(20f * gunScale, 0f, 35f),
                    lookRotPitch = Mathf.Clamp(3.4f * gunScale, 0f, 20f),
                    lookRotRoll = Mathf.Clamp(4.8f * gunScale, 0f, 22f),
                    bodycamDriftScale = 0.95f,
                    responseSpeedScale = 0.95f * speedOffset
                };
            case WeaponLiveState.Run:
                return new WeaponStateSwayConfig
                {
                    lookRotYaw = Mathf.Clamp(11.5f * gunScale, 0f, 28f),
                    maxLookRotYaw = Mathf.Clamp(24f * gunScale, 0f, 35f),
                    lookRotPitch = Mathf.Clamp(4.2f * gunScale, 0f, 20f),
                    lookRotRoll = Mathf.Clamp(6.2f * gunScale, 0f, 22f),
                    bodycamDriftScale = 1.10f,
                    responseSpeedScale = 0.85f * speedOffset
                };
            case WeaponLiveState.Fire:
                return new WeaponStateSwayConfig
                {
                    lookRotYaw = Mathf.Clamp(5.0f * gunScale, 0f, 28f),
                    maxLookRotYaw = Mathf.Clamp(13f * gunScale, 0f, 35f),
                    lookRotPitch = Mathf.Clamp(2.2f * gunScale, 0f, 20f),
                    lookRotRoll = Mathf.Clamp(2.8f * gunScale, 0f, 22f),
                    bodycamDriftScale = 0.45f,
                    responseSpeedScale = 1.20f * speedOffset
                };
            case WeaponLiveState.Reload:
                return new WeaponStateSwayConfig
                {
                    lookRotYaw = Mathf.Clamp(3.2f * gunScale, 0f, 28f),
                    maxLookRotYaw = Mathf.Clamp(9f * gunScale, 0f, 35f),
                    lookRotPitch = Mathf.Clamp(1.6f * gunScale, 0f, 20f),
                    lookRotRoll = Mathf.Clamp(2.0f * gunScale, 0f, 22f),
                    bodycamDriftScale = 0.30f,
                    responseSpeedScale = 1.00f * speedOffset
                };
            case WeaponLiveState.Equip:
                return new WeaponStateSwayConfig
                {
                    lookRotYaw = Mathf.Clamp(4.5f * gunScale, 0f, 28f),
                    maxLookRotYaw = Mathf.Clamp(12f * gunScale, 0f, 35f),
                    lookRotPitch = Mathf.Clamp(2.2f * gunScale, 0f, 20f),
                    lookRotRoll = Mathf.Clamp(2.8f * gunScale, 0f, 22f),
                    bodycamDriftScale = 0.40f,
                    responseSpeedScale = 1.00f * speedOffset
                };
            default:
                return new WeaponStateSwayConfig
                {
                    lookRotYaw = Mathf.Clamp(7.5f * gunScale, 0f, 28f),
                    maxLookRotYaw = Mathf.Clamp(18f * gunScale, 0f, 35f),
                    lookRotPitch = Mathf.Clamp(3.0f * gunScale, 0f, 20f),
                    lookRotRoll = Mathf.Clamp(4.0f * gunScale, 0f, 22f),
                    bodycamDriftScale = 0.85f,
                    responseSpeedScale = 1.00f * speedOffset
                };
        }
    }
}

/// <summary>
/// Tek bir silah tipine ozel prosedurel sallanma (Weapon Sway) profili.
/// Kamera donus eylemsizligi, Bodycam serbest namlu kaymasi, strafe yatisi,
/// ziplama/inme agirligi ve organik nefes salinimi parametrelerini icerir.
/// </summary>
[Serializable]
public class WeaponSwayProfile
{
    public string weaponName = "Weapon";

    [Header("=== GENEL SIDDET ===")]
    [Tooltip("Bu silahin tum sallanma efektlerini carpan ana guc katsayisi")]
    [Range(0f, 2.5f)]
    public float overallIntensity = 1.0f;

    [Header("=== KAMERA DONUS SAVRULMASI (POZISYON - METRE) ===")]
    [Tooltip("Yatay kamera donusunde silahin yana kayma hassasiyeti")]
    [Range(0f, 0.12f)]
    public float lookPosX = 0.028f;

    [Tooltip("Yatay kaymanin ust siniri (Metre)")]
    [Range(0.01f, 0.2f)]
    public float maxLookPosX = 0.07f;

    [Tooltip("Dikey kamera donusunde silahin asagi/yukari kayma hassasiyeti")]
    [Range(0f, 0.12f)]
    public float lookPosY = 0.022f;

    [Tooltip("Dikey kaymanin ust siniri (Metre)")]
    [Range(0.01f, 0.2f)]
    public float maxLookPosY = 0.055f;

    [Tooltip("Hizli saga/sola donuste silahin hafifce geriye (omza) cekilme orani")]
    [Range(0f, 1.0f)]
    public float turnPullbackZ = 0.28f;

    [Header("=== KAMERA DONUS SAVRULMASI (NAMLU ACI & BILEK YATISI - DERECE) ===")]
    [Tooltip("Yatay donuste namlunun geriden gelme / savrulma acisi (Yaw)")]
    [Range(0f, 18f)]
    public float lookRotYaw = 5.5f;

    [Tooltip("Maksimum yatay namlu savrulma acisi (Derece)")]
    [Range(1f, 25f)]
    public float maxLookRotYaw = 13f;

    [Tooltip("Yukari/asagi bakarken namlunun geriden gelme egimi (Pitch)")]
    [Range(0f, 15f)]
    public float lookRotPitch = 4.2f;

    [Tooltip("Maksimum dikey namlu savrulma acisi (Derece)")]
    [Range(1f, 22f)]
    public float maxLookRotPitch = 10f;

    [Tooltip("Saga/sola donuste bilegin ve silahin kendi ekseninde yatisi (Roll tilt)")]
    [Range(0f, 18f)]
    public float lookRotRoll = 5.8f;

    [Tooltip("Maksimum bilek yatisi acisi (Derece)")]
    [Range(1f, 25f)]
    public float maxLookRotRoll = 13f;

    [Header("=== BODYCAM SERBEST NAMLU KAYMASI (FREE-AIM DRIFT) ===")]
    [Tooltip("Kamerayi cevirdiginde silahin bir sure kameradan bagimsiz eksende asili kalip sonradan merkeze donme orani")]
    [Range(0f, 2.0f)]
    public float bodycamDriftAmount = 0.78f;

    [Tooltip("Bodycam serbest kaymasinin cikabilecegi maksimum aci (Derece)")]
    [Range(0f, 15f)]
    public float bodycamMaxAngle = 6.2f;

    [Tooltip("Bodycam kaymasinin kameranin merkezine tekrar odaklanma hizi")]
    [Range(1f, 15f)]
    public float bodycamRecenterSpeed = 4.8f;

    [Header("=== YAY FIZIGI & AGIRLIK (SPRING-DAMPER) ===")]
    [Tooltip("Yay sertligi / tepki hizi (Dusuk = agir silah hissi, Yuksek = seri CoD hissi)")]
    [Range(4f, 30f)]
    public float springFrequency = 13.5f;

    [Tooltip("Yay sonumleme orani (<1 = hafif yaylanma/overshoot, 1 = kritik sonumleme)")]
    [Range(0.35f, 1.4f)]
    public float springDamping = 0.66f;

    [Header("=== HAREKET & YANA YATIS (STRAFE / WALK INERTIA) ===")]
    [Tooltip("A/D ile yan yururken silahin ters yone kaymasi (Metre)")]
    [Range(0f, 0.06f)]
    public float strafePosX = 0.018f;

    [Tooltip("A/D ile yan yururken silahin hafifce yana yatisi (Roll - Derece)")]
    [Range(0f, 10f)]
    public float strafeTiltRoll = 3.6f;

    [Tooltip("Acik = A/D yan yururken silah gidis yonunun tersine (eylemsizlik yonu) yatar; Kapali = gidis yonune yatar")]
    public bool invertStrafeTilt = false;

    [Tooltip("Ates ederken A/D yana yatis ve namlu acisinin korunma carpani (0 = ateste tamamen duzlesir, 1 = degismez)")]
    [Range(0f, 1f)]
    public float strafeTiltFireMultiplier = 0.35f;

    [HideInInspector]
    public bool hasStrafeTiltSettings = true;

    [Tooltip("A/D ile yan yururken namlunun hafifce aci almasi (Yaw - Derece)")]
    [Range(0f, 5f)]
    public float strafeYawOffset = 1.6f;

    [Tooltip("Ileri/geri (W/S) giderken silahin derinlik kaymasi (Metre)")]
    [Range(0f, 0.05f)]
    public float forwardPosZ = 0.014f;

    [Tooltip("Ileri/geri (W/S) giderken namlu egimi (Pitch - Derece)")]
    [Range(0f, 5f)]
    public float forwardPitch = 1.1f;

    [Header("=== ZIPLAMA, NEFES VE YURUYUS SALINIMI ===")]
    [Tooltip("Ziplarken silahin yukari/asagi suzulmesi ve yere inince agirlik cokmesi")]
    [Range(0f, 2.5f)]
    public float jumpSwayAmount = 1.10f;

    [Tooltip("Dururken nefes alma konumsal salinimi (Metre)")]
    [Range(0f, 0.015f)]
    public float breathPosAmount = 0.0035f;

    [Tooltip("Dururken nefes alma acisal salinimi (Derece)")]
    [Range(0f, 3f)]
    public float breathRotAmount = 0.60f;

    [Tooltip("Nefes alma hizi")]
    [Range(0.3f, 3.5f)]
    public float breathSpeed = 1.15f;

    [Tooltip("Yururken animasyona ek prosedurel 8-cizme salinimi")]
    [Range(0f, 2.0f)]
    public float walkBobAmount = 0.48f;

    [Tooltip("Reload veya Equip sirasinda sarjor animasyonunu bozmamak icin sway azaltma carpani")]
    [Range(0f, 1f)]
    public float actionSwayMultiplier = 0.40f;

    [Header("=== NAMLU ROTASYONU & STATE BAZLI KONTROL ===")]
    public bool hasStateConfigs = true;

    [Tooltip("Namlunun etrafinda donecegi kabza/tutma noktasi derinligi (Metre). 0.30-0.42 arasi silahi yana kaydirmadan sadece ucu dondurur")]
    [Range(0f, 0.65f)]
    public float barrelPivotDepth = 0.36f;

    [Tooltip("Acik = WASD hareketlerinde silah yana/ileri kaymaz, sadece namlu rotasyonu uygulanir")]
    public bool lockWasdLateralPosition = true;

    public WeaponStateSwayConfig stateIdle = WeaponStateSwayConfig.CreateDefault(1, WeaponLiveState.Idle);
    public WeaponStateSwayConfig stateWalk = WeaponStateSwayConfig.CreateDefault(1, WeaponLiveState.Walk);
    public WeaponStateSwayConfig stateRun = WeaponStateSwayConfig.CreateDefault(1, WeaponLiveState.Run);
    public WeaponStateSwayConfig stateFire = WeaponStateSwayConfig.CreateDefault(1, WeaponLiveState.Fire);
    public WeaponStateSwayConfig stateReload = WeaponStateSwayConfig.CreateDefault(1, WeaponLiveState.Reload);
    public WeaponStateSwayConfig stateEquip = WeaponStateSwayConfig.CreateDefault(1, WeaponLiveState.Equip);

    public static float GetDefaultBarrelPivotDepth(int gunId)
    {
        if (gunId == 2) return 0.40f;
        if (gunId == 3) return 0.38f;
        return 0.36f;
    }

    public void EnsureStateConfigs(int gunId)
    {
        if (stateIdle == null || stateIdle.IsUninitializedZero()) stateIdle = WeaponStateSwayConfig.CreateDefault(gunId, WeaponLiveState.Idle);
        if (stateWalk == null || stateWalk.IsUninitializedZero()) stateWalk = WeaponStateSwayConfig.CreateDefault(gunId, WeaponLiveState.Walk);
        if (stateRun == null || stateRun.IsUninitializedZero()) stateRun = WeaponStateSwayConfig.CreateDefault(gunId, WeaponLiveState.Run);
        if (stateFire == null || stateFire.IsUninitializedZero()) stateFire = WeaponStateSwayConfig.CreateDefault(gunId, WeaponLiveState.Fire);
        if (stateReload == null || stateReload.IsUninitializedZero()) stateReload = WeaponStateSwayConfig.CreateDefault(gunId, WeaponLiveState.Reload);
        if (stateEquip == null || stateEquip.IsUninitializedZero()) stateEquip = WeaponStateSwayConfig.CreateDefault(gunId, WeaponLiveState.Equip);
    }

    public void UpgradeLegacyIfNeeded(int gunId)
    {
        if (!hasStateConfigs)
        {
            stateIdle = WeaponStateSwayConfig.CreateDefault(gunId, WeaponLiveState.Idle);
            stateWalk = WeaponStateSwayConfig.CreateDefault(gunId, WeaponLiveState.Walk);
            stateRun = WeaponStateSwayConfig.CreateDefault(gunId, WeaponLiveState.Run);
            stateFire = WeaponStateSwayConfig.CreateDefault(gunId, WeaponLiveState.Fire);
            stateReload = WeaponStateSwayConfig.CreateDefault(gunId, WeaponLiveState.Reload);
            stateEquip = WeaponStateSwayConfig.CreateDefault(gunId, WeaponLiveState.Equip);
            barrelPivotDepth = GetDefaultBarrelPivotDepth(gunId);
            lockWasdLateralPosition = true;
            lookPosX = 0f;
            strafePosX = 0f;
            forwardPosZ = 0f;
            strafeYawOffset = 0f;
            hasStateConfigs = true;
        }
        else
        {
            EnsureStateConfigs(gunId);
            barrelPivotDepth = Mathf.Clamp(barrelPivotDepth, 0f, 0.65f);
        }

        if (!hasStrafeTiltSettings)
        {
            invertStrafeTilt = false;
            strafeTiltFireMultiplier = 0.35f;
            hasStrafeTiltSettings = true;
        }
        else
        {
            strafeTiltFireMultiplier = Mathf.Clamp01(strafeTiltFireMultiplier);
        }
    }

    public WeaponStateSwayConfig GetStateConfig(WeaponLiveState state)
    {
        EnsureStateConfigs(1);
        switch (state)
        {
            case WeaponLiveState.Walk: return stateWalk;
            case WeaponLiveState.Run: return stateRun;
            case WeaponLiveState.Fire: return stateFire;
            case WeaponLiveState.Reload: return stateReload;
            case WeaponLiveState.Equip: return stateEquip;
            default: return stateIdle;
        }
    }

    public void ApplyStateConfigToAllStates(WeaponStateSwayConfig source)
    {
        if (source == null) return;
        EnsureStateConfigs(1);
        stateIdle.CopyFrom(source);
        stateWalk.CopyFrom(source);
        stateRun.CopyFrom(source);
        stateFire.CopyFrom(source);
        stateReload.CopyFrom(source);
        stateEquip.CopyFrom(source);
    }

    public WeaponSwayProfile Clone()
    {
        WeaponSwayProfile copy = (WeaponSwayProfile)MemberwiseClone();
        copy.stateIdle = stateIdle != null ? stateIdle.Clone() : WeaponStateSwayConfig.CreateDefault(1, WeaponLiveState.Idle);
        copy.stateWalk = stateWalk != null ? stateWalk.Clone() : WeaponStateSwayConfig.CreateDefault(1, WeaponLiveState.Walk);
        copy.stateRun = stateRun != null ? stateRun.Clone() : WeaponStateSwayConfig.CreateDefault(1, WeaponLiveState.Run);
        copy.stateFire = stateFire != null ? stateFire.Clone() : WeaponStateSwayConfig.CreateDefault(1, WeaponLiveState.Fire);
        copy.stateReload = stateReload != null ? stateReload.Clone() : WeaponStateSwayConfig.CreateDefault(1, WeaponLiveState.Reload);
        copy.stateEquip = stateEquip != null ? stateEquip.Clone() : WeaponStateSwayConfig.CreateDefault(1, WeaponLiveState.Equip);
        return copy;
    }

    public static WeaponSwayProfile CreateIdealPistol()
    {
        WeaponSwayProfile p = new WeaponSwayProfile
        {
            weaponName = "Tabanca (Pistol)",
            overallIntensity = 1.0f,
            lookPosX = 0f,
            maxLookPosX = 0.055f,
            lookPosY = 0.014f,
            maxLookPosY = 0.045f,
            turnPullbackZ = 0.16f,
            lookRotYaw = 7.5f,
            maxLookRotYaw = 18f,
            lookRotPitch = 3.0f,
            maxLookRotPitch = 9f,
            lookRotRoll = 4.0f,
            maxLookRotRoll = 12f,
            bodycamDriftAmount = 0.65f,
            bodycamMaxAngle = 7.5f,
            bodycamRecenterSpeed = 6.0f,
            springFrequency = 16.5f,
            springDamping = 0.74f,
            strafePosX = 0f,
            strafeTiltRoll = 2.0f,
            invertStrafeTilt = false,
            strafeTiltFireMultiplier = 0.35f,
            hasStrafeTiltSettings = true,
            strafeYawOffset = 0f,
            forwardPosZ = 0f,
            forwardPitch = 0.6f,
            jumpSwayAmount = 0.85f,
            breathPosAmount = 0.0024f,
            breathRotAmount = 0.45f,
            breathSpeed = 1.35f,
            walkBobAmount = 0.35f,
            actionSwayMultiplier = 0.40f,
            hasStateConfigs = true,
            barrelPivotDepth = 0.36f,
            lockWasdLateralPosition = true
        };
        p.EnsureStateConfigs(1);
        return p;
    }

    public static WeaponSwayProfile CreateIdealShotgun()
    {
        WeaponSwayProfile p = new WeaponSwayProfile
        {
            weaponName = "Pompali (Shotgun)",
            overallIntensity = 1.10f,
            lookPosX = 0f,
            maxLookPosX = 0.090f,
            lookPosY = 0.022f,
            maxLookPosY = 0.075f,
            turnPullbackZ = 0.25f,
            lookRotYaw = 9.6f,
            maxLookRotYaw = 23f,
            lookRotPitch = 4.5f,
            maxLookRotPitch = 13f,
            lookRotRoll = 6.0f,
            maxLookRotRoll = 16f,
            bodycamDriftAmount = 1.00f,
            bodycamMaxAngle = 10.5f,
            bodycamRecenterSpeed = 3.8f,
            springFrequency = 10.5f,
            springDamping = 0.60f,
            strafePosX = 0f,
            strafeTiltRoll = 3.4f,
            invertStrafeTilt = false,
            strafeTiltFireMultiplier = 0.35f,
            hasStrafeTiltSettings = true,
            strafeYawOffset = 0f,
            forwardPosZ = 0f,
            forwardPitch = 1.2f,
            jumpSwayAmount = 1.35f,
            breathPosAmount = 0.0038f,
            breathRotAmount = 0.80f,
            breathSpeed = 0.95f,
            walkBobAmount = 0.60f,
            actionSwayMultiplier = 0.35f,
            hasStateConfigs = true,
            barrelPivotDepth = 0.40f,
            lockWasdLateralPosition = true
        };
        p.EnsureStateConfigs(2);
        return p;
    }

    public static WeaponSwayProfile CreateIdealRifle()
    {
        WeaponSwayProfile p = new WeaponSwayProfile
        {
            weaponName = "Tufek (AK-74)",
            overallIntensity = 1.0f,
            lookPosX = 0f,
            maxLookPosX = 0.070f,
            lookPosY = 0.018f,
            maxLookPosY = 0.055f,
            turnPullbackZ = 0.20f,
            lookRotYaw = 8.4f,
            maxLookRotYaw = 20f,
            lookRotPitch = 3.6f,
            maxLookRotPitch = 11f,
            lookRotRoll = 5.0f,
            maxLookRotRoll = 14f,
            bodycamDriftAmount = 0.80f,
            bodycamMaxAngle = 8.5f,
            bodycamRecenterSpeed = 4.8f,
            springFrequency = 13.5f,
            springDamping = 0.68f,
            strafePosX = 0f,
            strafeTiltRoll = 2.6f,
            invertStrafeTilt = false,
            strafeTiltFireMultiplier = 0.35f,
            hasStrafeTiltSettings = true,
            strafeYawOffset = 0f,
            forwardPosZ = 0f,
            forwardPitch = 0.9f,
            jumpSwayAmount = 1.05f,
            breathPosAmount = 0.0030f,
            breathRotAmount = 0.55f,
            breathSpeed = 1.15f,
            walkBobAmount = 0.45f,
            actionSwayMultiplier = 0.40f,
            hasStateConfigs = true,
            barrelPivotDepth = 0.38f,
            lockWasdLateralPosition = true
        };
        p.EnsureStateConfigs(3);
        return p;
    }

    public static WeaponSwayProfile CreateIdealForGun(int gunId)
    {
        if (gunId == 2) return CreateIdealShotgun();
        if (gunId == 3) return CreateIdealRifle();
        return CreateIdealPistol();
    }

    private static void ScaleAllStateConfigs(WeaponSwayProfile p, float rotScale, float driftScale, float speedScale)
    {
        if (p == null) return;
        WeaponStateSwayConfig[] arr = { p.stateIdle, p.stateWalk, p.stateRun, p.stateFire, p.stateReload, p.stateEquip };
        for (int i = 0; i < arr.Length; i++)
        {
            WeaponStateSwayConfig s = arr[i];
            if (s == null) continue;
            s.lookRotYaw = Mathf.Clamp(s.lookRotYaw * rotScale, 0f, 28f);
            s.maxLookRotYaw = Mathf.Clamp(s.maxLookRotYaw * rotScale, 0f, 35f);
            s.lookRotPitch = Mathf.Clamp(s.lookRotPitch * rotScale, 0f, 20f);
            s.lookRotRoll = Mathf.Clamp(s.lookRotRoll * rotScale, 0f, 22f);
            s.bodycamDriftScale = Mathf.Clamp(s.bodycamDriftScale * driftScale, 0f, 2.0f);
            s.responseSpeedScale = Mathf.Clamp(s.responseSpeedScale * speedScale, 0.3f, 2.5f);
        }
    }

    public static WeaponSwayProfile CreateHeavyBodycamForGun(int gunId)
    {
        WeaponSwayProfile p = CreateIdealForGun(gunId);
        p.overallIntensity = Mathf.Clamp(p.overallIntensity * 1.20f, 0f, 2.5f);
        p.lookPosY = Mathf.Clamp(p.lookPosY * 1.25f, 0f, 0.12f);
        p.lookRotYaw = Mathf.Clamp(p.lookRotYaw * 1.40f, 0f, 18f);
        p.lookRotPitch = Mathf.Clamp(p.lookRotPitch * 1.35f, 0f, 15f);
        p.lookRotRoll = Mathf.Clamp(p.lookRotRoll * 1.40f, 0f, 18f);
        p.maxLookRotYaw = Mathf.Clamp(p.maxLookRotYaw * 1.35f, 1f, 35f);
        p.maxLookRotPitch = Mathf.Clamp(p.maxLookRotPitch * 1.35f, 1f, 22f);
        p.maxLookRotRoll = Mathf.Clamp(p.maxLookRotRoll * 1.35f, 1f, 25f);
        p.bodycamDriftAmount = Mathf.Clamp(p.bodycamDriftAmount * 1.60f, 0f, 2.0f);
        p.bodycamMaxAngle = Mathf.Clamp(p.bodycamMaxAngle * 1.45f, 0f, 15f);
        p.bodycamRecenterSpeed = Mathf.Clamp(p.bodycamRecenterSpeed * 0.65f, 1f, 15f);
        p.springFrequency = Mathf.Clamp(p.springFrequency * 0.72f, 4f, 30f);
        p.springDamping = Mathf.Clamp(p.springDamping * 0.84f, 0.35f, 1.4f);
        p.walkBobAmount = Mathf.Clamp(p.walkBobAmount * 1.35f, 0f, 2.0f);
        ScaleAllStateConfigs(p, 1.35f, 1.45f, 0.85f);
        return p;
    }

    public static WeaponSwayProfile CreateSnappyCoDForGun(int gunId)
    {
        WeaponSwayProfile p = CreateIdealForGun(gunId);
        p.overallIntensity = Mathf.Clamp(p.overallIntensity * 0.90f, 0f, 2.5f);
        p.lookPosY = Mathf.Clamp(p.lookPosY * 0.80f, 0f, 0.12f);
        p.lookRotYaw = Mathf.Clamp(p.lookRotYaw * 0.78f, 0f, 18f);
        p.lookRotPitch = Mathf.Clamp(p.lookRotPitch * 0.78f, 0f, 15f);
        p.lookRotRoll = Mathf.Clamp(p.lookRotRoll * 0.85f, 0f, 18f);
        p.bodycamDriftAmount = Mathf.Clamp(p.bodycamDriftAmount * 0.40f, 0f, 2.0f);
        p.bodycamRecenterSpeed = Mathf.Clamp(p.bodycamRecenterSpeed * 1.6f, 1f, 15f);
        p.springFrequency = Mathf.Clamp(p.springFrequency * 1.35f, 4f, 30f);
        p.springDamping = Mathf.Clamp(p.springDamping * 1.15f, 0.35f, 1.4f);
        ScaleAllStateConfigs(p, 0.78f, 0.45f, 1.25f);
        return p;
    }
}

/// <summary>
/// Call of Duty + Bodycam Tarzi Prosedurel Silah Sallanma Sistemi (WeaponSwaySystem).
/// Animasyon klipinden tamamen bagimsiz olarak 2. derece yay fizigi, Bodycam serbest namlu kaymasi,
/// bilek yatisi (Roll), strafe eylemsizligi, ziplama/inme agirligi ve organik nefes salinimi uygular.
/// F9 tusuyla acilan oyun ici canli arayuzden ve Inspector'dan her silah ayri ayri ayarlanabilir.
/// </summary>
[Serializable]
public class WeaponStepDipConfig
{
    public bool enableWeaponStepDip = true;
    public bool keepStepDipDuringFire = true;
    public bool keepStepDipDuringReload = true;

    [Range(0f, 1.5f)] public float phaseLagRadians = 0.42f;
    [Range(0f, 0.65f)] public float liftBias = 0.38f;
    [Range(0f, 2f)] public float impactKickScale = 0.85f;

    // Yuruyus (WASD / Sprint)
    [Range(0f, 12f)] public float walkPitchDip = 2.8f;
    [Range(0f, 0.08f)] public float walkPosY = 0.016f;
    [Range(0f, 0.06f)] public float walkPosX = 0.010f;
    [Range(0f, 0.05f)] public float walkPosZ = 0.006f;
    [Range(0f, 10f)] public float walkRoll = 1.6f;

    // Hizli Kosu (Running / Shift)
    [Range(0f, 18f)] public float runPitchDip = 5.4f;
    [Range(0f, 0.12f)] public float runPosY = 0.032f;
    [Range(0f, 0.08f)] public float runPosX = 0.022f;
    [Range(0f, 0.06f)] public float runPosZ = 0.012f;
    [Range(0f, 14f)] public float runRoll = 3.4f;

    public WeaponStepDipConfig Clone()
    {
        return (WeaponStepDipConfig)MemberwiseClone();
    }

    public bool IsUninitializedZero()
    {
        return walkPitchDip <= 0.001f
               && runPitchDip <= 0.001f
               && walkPosY <= 0.0001f
               && runPosY <= 0.0001f
               && phaseLagRadians <= 0.001f
               && liftBias <= 0.001f
               && impactKickScale <= 0.001f;
    }

    public static WeaponStepDipConfig CreateDefault()
    {
        return new WeaponStepDipConfig();
    }
}

[DefaultExecutionOrder(50)]
public class WeaponSwaySystem : MonoBehaviour
{
    private const string PrefsKey = "WeaponSwaySystem_ConfigV1";
    private const string EditorPendingSaveKey = "WeaponSway_PendingEditorSave";
    private const string CharPrefsKey = "CharacterControl_ConfigV1";
    private const string CharEditorPendingSaveKey = "CharacterControl_PendingEditorSave";
    private const string DefaultCamUpgradePrefsKey = "OVERQUALIFIED_CamDefaults75_126_V1";
    private const string CoDMovementUpgradePrefsKey = "OVERQUALIFIED_CoDMovement_V1";
    private const string DishonoredSlideUpgradePrefsKey = "OVERQUALIFIED_DishonoredSlide_V1";
    private const float MaxSubStep = 0.008f;

    public static WeaponSwaySystem Instance { get; private set; }
    public bool IsOwnMenuOpen => _showMenu;
    public bool IsCrosshairTabActive => _showMenu && _selectedCategoryTab == 3;
    public int PreviewCrosshairGunId => _selectedTabGunId;
    public static bool IsMenuOpen => (Instance != null && Instance._showMenu) || ArmatureDepthTweakUI.IsMenuOpen;

    [Header("=== GENEL SWAY KONTROLU ===")]
    [Tooltip("Prosedurel silah sallanmasini ac/kapat")]
    public bool enableSway = true;

    [Tooltip("Silahin kamera onundeki donme ekseni (Kamera lokal uzayinda gogus/onkol merkezi)")]
    public Vector3 pivotLocalOffset = new Vector3(0f, -0.15f, 0.12f);

    [Tooltip("Kapali = Gercekci eylemsizlik (silah donusun gerisinden gelir) | Acik = Ters/kirbac hissi")]
    public bool invertLookSway = false;

    [Tooltip("Opsiyonel kol kok objesi (Bos birakilirsa HandWithGloves otomatik bulunur)")]
    public Transform armsRootOverride;

    [Header("=== SILAH BAZLI PROFILLER ===")]
    public WeaponSwayProfile tabancaProfili = WeaponSwayProfile.CreateIdealPistol();
    public WeaponSwayProfile pompaliProfili = WeaponSwayProfile.CreateIdealShotgun();
    public WeaponSwayProfile tufekProfili = WeaponSwayProfile.CreateIdealRifle();

    [Header("=== IKI ELLI TABANCA PROSEDUREL ATES TITREMESI ===")]
    public bool pistolTremorEnabled = true;
    [Range(0f, 2.5f)] public float pistolFireTremorIntensity = 1.15f;
    [Range(18f, 60f)] public float pistolFireTremorFrequency = 38f;

    [Header("=== CANLI AYAR MENUSU (IN-GAME UI - F9) ===")]
    [Tooltip("Oyun ici kontrol panelini acma/kapatma tusu")]
    public KeyCode menuToggleKey = KeyCode.F9;
    public bool enableInGameMenu = true;
    public bool loadSavedSettingsOnStart = true;

    [Serializable]
    private class SwaySaveData
    {
        public bool enableSway;
        public bool invertLookSway;
        public WeaponSwayProfile pistol;
        public WeaponSwayProfile shotgun;
        public WeaponSwayProfile rifle;
    }

    [Serializable]
    private class CharacterControlSaveData
    {
        public int version = 4;
        public bool infiniteHealth = false;

        // Kamera Bob & Dinamik FOV & Reload Titresimi
        public bool enableHeadBob = true;
        public bool enableDynamicFOV = true;
        public bool hasReloadShakeSettings = false;
        public bool enableReloadCameraShake = true;
        public float reloadShakeIntensity = 1.0f;
        public bool hasAnimCameraShakeSettings = false;
        public bool enableAnimationCameraShake = true;
        public float animCameraShakeIntensity = 1.0f;
        public bool suppressProceduralPistolFireWhenAnimated = true;
        public bool hasAnimCameraDecoupleSettings = false;
        public bool decoupleArmatureFromAnimCamera = true;
        public bool enableAnimCameraFovKick = false;
        public bool hasAnimCamTransitionSettings = false;
        public float animCamLocomotionBlendDuration = 0.16f;
        public float animCamFireBlendInDuration = 0.015f;
        public float animCamActionBlendInDuration = 0.06f;
        public float animCamActionBlendOutDuration = 0.14f;
        public float animCamExitToZeroDuration = 0.14f;
        public bool hasProceduralFireRecoilToggle = false;
        public bool enableProceduralFireRecoil = false;
        public bool hasPersistentFireRecoilSettings = false;
        public bool enablePersistentFireRecoil = true;
        public bool hasWolfensteinFeelSettings = false;
        public bool enableWolfensteinLocomotionFeel = true;
        public float wolfensteinStrafeRoll = 1.15f;
        public float wolfensteinStepImpactWeight = 1.0f;
        public float wolfensteinStopPlantWeight = 1.0f;
        public float wolfensteinHybridAnimCamScale = 0.80f;
        public bool hasWolfensteinStepTremorSettings = false;
        public float wolfensteinStepMicroTremor = 0.22f;
        public bool hasWolfensteinCadenceSettings = false;
        public float wolfensteinStepCadenceMultiplier = 1.0f;
        public float wolfensteinWeaponInertiaWeight = 1.0f;
        public bool hasGlobalStepDipV1 = false;
        public bool useGlobalLocomotionBob = true;
        public CameraHeadBobProfile globalBob;
        public WeaponStepDipConfig weaponStepDip;
        public PersistentRecoilProfile pistolPersistentRecoil;
        public PersistentRecoilProfile shotgunPersistentRecoil;
        public PersistentRecoilProfile riflePersistentRecoil;
        public CameraHeadBobProfile pistolBob;
        public CameraHeadBobProfile shotgunBob;
        public CameraHeadBobProfile rifleBob;

        // Hareket & Ziplama
        public float charspeed = 10f;
        public float sprintMultiplier = 2f;
        public float jumpVelocity = 12f;
        public float crouchSpeedMultiplier = 0.55f;
        public float sprintRecoveryCooldown = 0.35f;
        public bool hasMovementWeightSettings = false;
        public float groundAcceleration = 74f;
        public float groundDeceleration = 320f;
        public float strafeSpeedMultiplier = 0.84f;
        public float airAcceleration = 18f;
        public bool hasCoDMovementSettings = false;
        public float backwardSpeedMultiplier = 0.76f;
        public float sprintAcceleration = 55f;
        public float counterDirectionMultiplier = 2.2f;
        public bool sprintForwardOnly = true;
        public float weaponWeightInfluence = 1.0f;
        public float landingRecoverySlowdown = 0.25f;
        public float landingCameraDipAmount = 1.0f;

        // Kamera & Fare
        public float mouseSensitivity = 126f;
        public bool mouseSmoothing = false;
        public float mouseSmoothSpeed = 24f;
        public bool invertY = false;
        public float baseFOV = 75f;
        public float sprintFOVOffset = 6f;
        public float fovTransitionSpeed = 10f;
        public float slowMoLookCompensation = 0.85f;

        // Kayma (Slide)
        public bool holdToSlide = false;
        public float slideInitialSpeed = 23f;
        public float slideMaxSpeed = 27f;
        public float slideDuration = 0.78f;
        public float slideCooldown = 0.40f;
        public float slideRollAngle = 3.2f;
        public float slideFOVBoost = 6.5f;
        public float slideJumpBoost = 1.12f;
        public float slideJumpUpVel = 12f;
        public bool hasDishonoredSlideSettings = false;
        public float slideEndSpeed = 4.8f;
        public float slideEnterBlendSpeed = 11.5f;
        public float slideExitBlendSpeed = 7.8f;
        public float slideCameraDropY = -0.78f;
        public float slideProgressiveExtraDropY = -0.18f;
        public float slideLeanBackPitch = -2.4f;
        public float slideSwayRollAmplitude = 1.35f;
        public float slideFrictionRumbleWeight = 1.0f;
        public bool cancelSlideOnWallHit = true;

        // Duvar Kosusu (Wall-Run & Extra Air Jump)
        public bool enableWallRun = true;
        public bool wallRunShowHud = true;
        public float wallRunMinSpeed = 16.5f;
        public float wallRunMaxSpeed = 24f;
        public float wallRunMaxDuration = 1.85f;
        public float wallRunGravity = 3.2f;
        public float wallRunCameraRoll = 14f;
        public float wallRunFOVBoost = 7.5f;
        public float wallJumpUpVelocity = 12.5f;
        public float wallJumpSideForce = 11.5f;
        public float airJumpUpVelocity = 11.5f;
        public int extraJumpsAfterWallRun = 1;
        public int baseAirJumps = 0;

        // Zaman Yavaslatma (Slow-Mo)
        public bool slowMoToggleMode = true;
        public bool slowMoInfiniteEnergy = false;
        public bool slowMoShowHud = true;
        public float slowTimeScale = 0.25f;
        public float slowMoDrainPerSec = 26f;
        public float slowMoRegenPerSec = 16f;
        public float slowMoFOVOffset = -4.5f;

        // Tekme (Kick)
        public bool enableKick = true;
        public bool showKickLegVisual = true;
        public float kickCooldown = 0.55f;
        public float kickRange = 2.85f;
        public float kickDamage = 55f;
        public float kickKnockback = 13.5f;
        public float propLaunchForce = 24f;
        public float kickCameraPunch = 1.0f;
        public float kickWeaponDip = 1.0f;
    }

    // Pivot ve bilesen referanslari
    private Transform _armsRoot;
    private Transform _swayPivot;
    private Vector3 _basePivotLocalPos;
    private Vector3 _lastPreDecoupleLocalPos;
    private Quaternion _lastPreDecoupleLocalRot = Quaternion.identity;
    private bool _hasPreDecoupleTransform = false;
    private FPSCamera _fpsCamera;
    private CameraShake _cameraShake;
    private KarakterKontroluDuzeltilmis _moveController;
    private PlayerSlideController _slideController;
    private PlayerKickController _kickController;
    private WeaponWallAvoidance _wallAvoidance;
    private DynamicCrosshairSystem _crosshairSystem;
    private SlowMotionController _slowMoController;
    private Player1 _player;
    private Rigidbody _rb;

    // Fallback look takibi (FPSCamera yoksa)
    private float _prevCamPitch;
    private float _prevBodyYaw;
    private bool _hasPrevLookAngles;

    [Header("=== WOLFENSTEIN SILAH AGIRLIK TEPKISI ===")]
    [Tooltip("Kalkis gecikmesi, durus topuk koyma ve adim mikro-darbelerinin silaha eklenen agirlik carpani (F9 ayarlarini korur)")]
    [Range(0f, 2f)]
    public float wolfensteinWeaponInertiaWeight = 1.0f;

    [Tooltip("Tum silahlar icin ortak kamera adim fazina kilitli armatur one egilme ve yukselme ayarlari")]
    public WeaponStepDipConfig weaponStepDip = WeaponStepDipConfig.CreateDefault();

    // Yay fizigi durum degiskenleri
    private Vector3 _currentPos = Vector3.zero;
    private Vector3 _posVel = Vector3.zero;
    private Vector3 _currentRot = Vector3.zero;
    private Vector3 _rotVel = Vector3.zero;

    private Vector3 _stepDipPos = Vector3.zero;
    private Vector3 _stepDipPosVel = Vector3.zero;
    private Vector3 _stepDipRot = Vector3.zero;
    private Vector3 _stepDipRotVel = Vector3.zero;
    private float _stepDipActionMask = 1f;

    private Vector2 _smoothLookVel = Vector2.zero;
    private Vector2 _bodycamDrift = Vector2.zero;
    private Vector3 _prevWorldHorizVel = Vector3.zero;
    private bool _wasMovingForWeaponPlant = false;
    private bool _wasSlidingForWeapon = false;
    private float _lastWeaponPlantTime = -10f;
    private int _weaponStrideFootSign = 1;
    private CameraShake _subscribedStrideCam;
    private float _prevVelY = 0f;
    private float _walkBobTimer = 0f;
    private float _actionBlend = 1f;
    private float _strafeTiltScale = 1f;
    private float _seed = 0f;

    // State bazli yumusak namlu rotasyonu parametreleri
    private WeaponLiveState _liveWeaponState = WeaponLiveState.Idle;
    private bool _hasInitializedStateBlend = false;
    private float _curStateYaw = 7.5f;
    private float _curStateMaxYaw = 18f;
    private float _curStatePitch = 3.0f;
    private float _curStateRoll = 4.0f;
    private float _curStateBodycamScale = 0.85f;
    private float _curStateResponseScale = 1.0f;

    // Iki elli tabanca Fire prosedurel titreme (Muzzle Shock)
    private Vector3 _tremorPos = Vector3.zero;
    private Vector3 _tremorRot = Vector3.zero;

    private bool _fireTremorActive = false;
    private float _fireTremorElapsed = 0f;
    private float _fireTremorDuration = 0.135f;
    private float _fireRollSign = 1f;
    private float _fireYawSign = 1f;
    private float _fireAmpScale = 1f;

    // UI durum degiskenleri
    private bool _showMenu = false;
    private int _selectedCategoryTab = 0; // 0: Silah Sway, 1: Kamera Bob, 2: Karakter, 3: Crosshair
    private OnGuiRelay _guiRelay;
    private int _selectedTabGunId = 1;
    private int _selectedStateIndex = 0; // 0:Idle, 1:Walk, 2:Run, 3:Fire, 4:Reload, 5:Equip
    private int _lastSyncedPlayerGunId = -1;
    private int _pendingCategoryTab = -1;
    private int _pendingTabGunId = -1;
    private int _pendingStateTab = -1;
    private bool _resetScrollOnLayout = false;
    private Rect _windowRect = new Rect(400, 20, 510, 650);
    private Vector2 _scrollPos = Vector2.zero;
    private float _saveFeedbackTimer = 0f;
    private string _saveFeedbackMessage = "";
    private string _startupSwayJson = "";
    private string _startupCharJson = "";

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;

        _seed = UnityEngine.Random.value * 500f;
        EnsureProfilesInitialized();

        if (loadSavedSettingsOnStart && PlayerPrefs.HasKey(PrefsKey))
        {
            ImportFromJson(PlayerPrefs.GetString(PrefsKey));
        }
        _guiRelay = OnGuiRelay.Create(gameObject, DrawGuiInternal, true);
    }

    void Start()
    {
        CacheReferences();
        if (loadSavedSettingsOnStart && PlayerPrefs.HasKey(CharPrefsKey))
        {
            ImportCharacterAndBobFromJson(PlayerPrefs.GetString(CharPrefsKey));
        }

        if (!PlayerPrefs.HasKey(DefaultCamUpgradePrefsKey))
        {
            if (_fpsCamera != null)
            {
                _fpsCamera.fareHassasiyeti = 126f;
                _fpsCamera.SetFieldOfView(75f);
            }
            if (_cameraShake != null)
            {
                _cameraShake.SetBaseFOV(75f);
            }
            PlayerPrefs.SetInt(DefaultCamUpgradePrefsKey, 1);
            SaveSettings();
        }

        if (loadSavedSettingsOnStart && !PlayerPrefs.HasKey(CoDMovementUpgradePrefsKey) && _moveController != null)
        {
            _moveController.ApplyCoDTacticalPreset();
            PlayerPrefs.SetInt(CoDMovementUpgradePrefsKey, 1);
            SaveSettings();
        }

        if (loadSavedSettingsOnStart && _slideController != null && !PlayerPrefs.HasKey(DishonoredSlideUpgradePrefsKey))
        {
            if (Mathf.Abs(_slideController.slideCameraRollAngle - 7.0f) < 0.05f)
            {
                _slideController.slideCameraRollAngle = 3.2f;
            }
            if (Mathf.Abs(_slideController.slideFOVBoost - 9.0f) < 0.05f)
            {
                _slideController.slideFOVBoost = 6.5f;
            }
            if (Mathf.Abs(_slideController.slideEndSpeed - 9.0f) < 0.05f)
            {
                _slideController.slideEndSpeed = 4.8f;
            }
            PlayerPrefs.SetInt(DishonoredSlideUpgradePrefsKey, 1);
            if (PlayerPrefs.HasKey(CharPrefsKey))
            {
                SaveSettings();
            }
            else
            {
                PlayerPrefs.Save();
            }
        }

        EnsureSwayPivot();
        if (_player != null)
        {
            _selectedTabGunId = Mathf.Clamp(_player.Right_Gun_ID, 1, 3);
            _lastSyncedPlayerGunId = _selectedTabGunId;
        }
        _startupSwayJson = ExportToJson();
        _startupCharJson = ExportCharacterAndBobToJson();
    }

    void OnDisable()
    {
        if (_subscribedStrideCam != null)
        {
            _subscribedStrideCam.OnStrideFootstep -= OnWolfensteinWeaponStrideStep;
            _subscribedStrideCam = null;
        }
    }

    void OnDestroy()
    {
        if (_subscribedStrideCam != null)
        {
            _subscribedStrideCam.OnStrideFootstep -= OnWolfensteinWeaponStrideStep;
            _subscribedStrideCam = null;
        }
        if (Instance == this) Instance = null;
    }

    private void EnsureWeaponStrideSubscription()
    {
        CameraShake cs = _cameraShake != null ? _cameraShake : CameraShake.Instance;
        if (cs == _subscribedStrideCam) return;
        if (_subscribedStrideCam != null)
        {
            _subscribedStrideCam.OnStrideFootstep -= OnWolfensteinWeaponStrideStep;
        }
        _subscribedStrideCam = cs;
        if (_subscribedStrideCam != null)
        {
            _subscribedStrideCam.OnStrideFootstep += OnWolfensteinWeaponStrideStep;
        }
    }

    private void OnWolfensteinWeaponStrideStep(bool isSprinting, float stepStrength)
    {
        if (!enableSway || wolfensteinWeaponInertiaWeight <= 0.001f) return;
        if (_cameraShake != null && !_cameraShake.enableWolfensteinLocomotionFeel) return;
        if (_player != null && _player.IsDead) return;
        if (PlayerSlideController.IsSlidingActive) return;

        int footSign = _cameraShake != null ? _cameraShake.LastStepFootSign : -_weaponStrideFootSign;
        _weaponStrideFootSign = footSign;
        if (weaponStepDip != null && weaponStepDip.enableWeaponStepDip)
        {
            float kickW = weaponStepDip.impactKickScale * stepStrength * _stepDipActionMask * wolfensteinWeaponInertiaWeight;
            if (kickW <= 0.001f) return;
            _stepDipPosVel.y -= (isSprinting ? 0.34f : 0.19f) * kickW;
            _stepDipRotVel.x += (isSprinting ? 38f : 21f) * kickW;
            _stepDipRotVel.z += footSign * (isSprinting ? 16f : 8.5f) * kickW;
            return;
        }

        float w = wolfensteinWeaponInertiaWeight * stepStrength * _actionBlend;
        _posVel.y -= (isSprinting ? 0.28f : 0.16f) * w;
        _rotVel.x += (isSprinting ? 26f : 14f) * w;
        _rotVel.z += footSign * (isSprinting ? 13f : 6.5f) * w;
    }

    private void EnsureProfilesInitialized()
    {
        if (tabancaProfili == null) tabancaProfili = WeaponSwayProfile.CreateIdealPistol();
        if (pompaliProfili == null) pompaliProfili = WeaponSwayProfile.CreateIdealShotgun();
        if (tufekProfili == null) tufekProfili = WeaponSwayProfile.CreateIdealRifle();
        tabancaProfili.UpgradeLegacyIfNeeded(1);
        pompaliProfili.UpgradeLegacyIfNeeded(2);
        tufekProfili.UpgradeLegacyIfNeeded(3);
    }

    private void CacheReferences()
    {
        if (_player == null) _player = GetComponent<Player1>() ?? GetComponentInParent<Player1>() ?? FindFirstObjectByType<Player1>();
        if (_rb == null) _rb = GetComponent<Rigidbody>() ?? GetComponentInParent<Rigidbody>();
        if (_fpsCamera == null) _fpsCamera = GetComponentInChildren<FPSCamera>(true) ?? FindFirstObjectByType<FPSCamera>();
        if (_cameraShake == null) _cameraShake = GetComponentInChildren<CameraShake>(true) ?? (_fpsCamera != null ? _fpsCamera.GetComponent<CameraShake>() : null) ?? FindFirstObjectByType<CameraShake>();
        if (_moveController == null) _moveController = GetComponent<KarakterKontroluDuzeltilmis>() ?? GetComponentInParent<KarakterKontroluDuzeltilmis>() ?? FindFirstObjectByType<KarakterKontroluDuzeltilmis>();
        if (_slideController == null) _slideController = GetComponent<PlayerSlideController>() ?? GetComponentInParent<PlayerSlideController>() ?? FindFirstObjectByType<PlayerSlideController>();
        if (_kickController == null) _kickController = GetComponent<PlayerKickController>() ?? GetComponentInParent<PlayerKickController>() ?? FindFirstObjectByType<PlayerKickController>();
        if (_wallAvoidance == null) _wallAvoidance = GetComponent<WeaponWallAvoidance>() ?? GetComponentInParent<WeaponWallAvoidance>() ?? WeaponWallAvoidance.Instance ?? FindFirstObjectByType<WeaponWallAvoidance>();
        if (_crosshairSystem == null) _crosshairSystem = GetComponent<DynamicCrosshairSystem>() ?? GetComponentInParent<DynamicCrosshairSystem>() ?? DynamicCrosshairSystem.Instance ?? FindFirstObjectByType<DynamicCrosshairSystem>();
        if (_slowMoController == null) _slowMoController = GetComponent<SlowMotionController>() ?? GetComponentInParent<SlowMotionController>() ?? FindFirstObjectByType<SlowMotionController>();
    }

    /// <summary>
    /// HandWithGloves objesi local origin'i karakterin ayaklarinda (y = -2) tuttugu icin
    /// dogrudan kol objesini dondurmek silahi ekrandan firlatir. Bunun yerine Kamera altinda
    /// onkol/gogus hizasinda temiz bir WeaponSwayPivot olusturulur ve kol objesi bunun altina alinir.
    /// </summary>
    private void EnsureSwayPivot()
    {
        if (_swayPivot != null && _armsRoot != null) return;

        if (_armsRoot == null)
        {
            if (armsRootOverride != null) _armsRoot = armsRootOverride;
            else if (WeaponAnimationSystem.Instance != null && WeaponAnimationSystem.Instance.targetAnimator != null)
                _armsRoot = WeaponAnimationSystem.Instance.targetAnimator.transform;
            else if (_player != null && _player.Player_Arms_Animator != null)
                _armsRoot = _player.Player_Arms_Animator.transform;
            else
            {
                Animator anim = GetComponentInChildren<Animator>(true);
                if (anim != null) _armsRoot = anim.transform;
                else
                {
                    GameObject armsGo = GameObject.Find("HandWithGloves");
                    if (armsGo != null) _armsRoot = armsGo.transform;
                }
            }
        }

        if (_armsRoot == null) return;

        Transform parent = _armsRoot.parent;
        if (parent != null && parent.name == "WeaponSwayPivot")
        {
            _swayPivot = parent;
            _basePivotLocalPos = _swayPivot.localPosition;
            return;
        }

        Transform camParent = parent != null ? parent : (_fpsCamera != null ? _fpsCamera.transform : null);
        if (camParent == null) return;

        GameObject pivotGo = new GameObject("WeaponSwayPivot");
        _swayPivot = pivotGo.transform;
        _swayPivot.SetParent(camParent, false);
        _swayPivot.localPosition = pivotLocalOffset;
        _swayPivot.localRotation = Quaternion.identity;
        _swayPivot.localScale = Vector3.one;

        _armsRoot.SetParent(_swayPivot, true);
        _basePivotLocalPos = pivotLocalOffset;
    }

    void Update()
    {
        if (_saveFeedbackTimer > 0f)
        {
            _saveFeedbackTimer = Mathf.Max(0f, _saveFeedbackTimer - Time.unscaledDeltaTime);
        }

        // Oyuncu 1-2-3 tuslariyla silah degistirdiginde menudeki sekmeyi senkronize et
        if (_player != null && _player.Right_Gun_ID != _lastSyncedPlayerGunId)
        {
            _lastSyncedPlayerGunId = _player.Right_Gun_ID;
            _selectedTabGunId = Mathf.Clamp(_lastSyncedPlayerGunId, 1, 3);
        }

        if (Player1.Instance != null && Player1.Instance.IsDead)
        {
            if (_showMenu) SetMenuVisible(false);
            return;
        }

        if (enableInGameMenu && Input.GetKeyDown(menuToggleKey))
        {
            SetMenuVisible(!_showMenu);
        }
    }

    private void SetMenuVisible(bool visible)
    {
        _showMenu = visible;
        if (_guiRelay != null) _guiRelay.SetActive(_showMenu && enableInGameMenu);
        if (_showMenu)
        {
            if (_player != null) _selectedTabGunId = Mathf.Clamp(_player.Right_Gun_ID, 1, 3);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else if (!ArmatureDepthTweakUI.IsMenuOpen && !WeaponVFXManager.IsMenuOpen && !RifleAnimationTweakUI.IsMenuOpen && !EnemyArenaSpawnerUI.IsMenuOpen && !AudioTweakUI.IsMenuOpen
                 && (Player1.Instance == null || !Player1.Instance.IsDead))
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    void LateUpdate()
    {
        if (_swayPivot == null || _armsRoot == null)
        {
            CacheReferences();
            EnsureSwayPivot();
            if (_swayPivot == null) return;
        }

        float scaledDt = Mathf.Clamp(Time.deltaTime, 0.0001f, 0.033f);
        float unscaledDt = Mathf.Clamp(Time.unscaledDeltaTime, 0.0001f, 0.033f);
        float dt = (Time.timeScale > 0.0001f && Time.timeScale < 0.999f)
            ? Mathf.Lerp(scaledDt, unscaledDt, 0.65f)
            : scaledDt;
        float lookDt = (_fpsCamera != null) ? Mathf.Clamp(_fpsCamera.LastLookDeltaTime, 0.0001f, 0.033f) : dt;

        int activeGunId = _player != null ? _player.Right_Gun_ID : 1;
        WeaponSwayProfile profile = GetProfile(activeGunId);

        bool isDead = _player != null && _player.IsDead;
        EvaluatePistolTremor(dt);
        if (!enableSway || profile == null || isDead)
        {
            _prevWorldHorizVel = Vector3.zero;
            _wasMovingForWeaponPlant = false;
            _wasSlidingForWeapon = false;
            StepSpring(ref _currentPos, ref _posVel, Vector3.zero, 16f, 0.9f, dt);
            StepSpring(ref _currentRot, ref _rotVel, Vector3.zero, 16f, 0.9f, dt);
            StepSpring(ref _stepDipPos, ref _stepDipPosVel, Vector3.zero, 16f, 0.9f, dt);
            StepSpring(ref _stepDipRot, ref _stepDipRotVel, Vector3.zero, 16f, 0.9f, dt);
            ApplyPivotTransform(profile);
            return;
        }

        profile.UpgradeLegacyIfNeeded(activeGunId);
        _liveWeaponState = ResolveLiveWeaponState();
        WeaponStateSwayConfig stateCfg = profile.GetStateConfig(_liveWeaponState);
        if (!_hasInitializedStateBlend)
        {
            _curStateYaw = stateCfg.lookRotYaw;
            _curStateMaxYaw = stateCfg.maxLookRotYaw;
            _curStatePitch = stateCfg.lookRotPitch;
            _curStateRoll = stateCfg.lookRotRoll;
            _curStateBodycamScale = stateCfg.bodycamDriftScale;
            _curStateResponseScale = stateCfg.responseSpeedScale;
            _hasInitializedStateBlend = true;
        }
        else
        {
            float stateLerp = 1f - Mathf.Exp(-14f * dt);
            _curStateYaw = Mathf.Lerp(_curStateYaw, stateCfg.lookRotYaw, stateLerp);
            _curStateMaxYaw = Mathf.Lerp(_curStateMaxYaw, stateCfg.maxLookRotYaw, stateLerp);
            _curStatePitch = Mathf.Lerp(_curStatePitch, stateCfg.lookRotPitch, stateLerp);
            _curStateRoll = Mathf.Lerp(_curStateRoll, stateCfg.lookRotRoll, stateLerp);
            _curStateBodycamScale = Mathf.Lerp(_curStateBodycamScale, stateCfg.bodycamDriftScale, stateLerp);
            _curStateResponseScale = Mathf.Lerp(_curStateResponseScale, stateCfg.responseSpeedScale, stateLerp);
        }

        bool isFiringState = _liveWeaponState == WeaponLiveState.Fire;
        float targetStrafeScale = isFiringState ? Mathf.Clamp01(profile.strafeTiltFireMultiplier) : 1f;
        float strafeScaleRate = isFiringState ? 18f : 8f;
        _strafeTiltScale = Mathf.Lerp(_strafeTiltScale, targetStrafeScale, 1f - Mathf.Exp(-strafeScaleRate * dt));

        bool menuBlocking = Cursor.lockState != CursorLockMode.Locked || IsMenuOpen || WeaponVFXManager.IsMenuOpen || RifleAnimationTweakUI.IsMenuOpen || EnemyArenaSpawnerUI.IsMenuOpen || AudioTweakUI.IsMenuOpen;
        Vector2 lookDelta = menuBlocking ? Vector2.zero : ReadLookDelta();

        Vector3 targetPos = Vector3.zero;
        Vector3 targetRot = Vector3.zero;

        EvaluateLookInertia(lookDelta, lookDt, profile, ref targetPos, ref targetRot);
        EvaluateBodycamDrift(lookDelta, dt, profile, ref targetPos, ref targetRot);
        EvaluateMovementTilt(menuBlocking, dt, profile, ref targetPos, ref targetRot);
        EvaluateWolfensteinMovementInertia(menuBlocking, scaledDt, profile, ref targetPos, ref targetRot);
        EvaluateJumpAndLanding(dt, profile, ref targetPos, ref targetRot);
        EvaluateBreathingAndWalkBob(scaledDt, profile, ref targetPos, ref targetRot);

        bool isSlidingNow = PlayerSlideController.IsSlidingActive;
        if (isSlidingNow && !_wasSlidingForWeapon)
        {
            _posVel.y -= 0.24f * _actionBlend;
            _rotVel.x += 18f * _actionBlend;
        }
        else if (!isSlidingNow && _wasSlidingForWeapon && (_slideController == null || !_slideController.IsCarryingAirMomentum))
        {
            _posVel.y -= 0.14f * _actionBlend;
            _rotVel.x += 12f * _actionBlend;
        }
        _wasSlidingForWeapon = isSlidingNow;

        if (_slideController != null && _slideController.SlideBlend > 0.001f)
        {
            float sBlend = _slideController.SlideBlend;
            float speedNorm = _slideController.CurrentSlideSpeedNormalized;
            targetRot.z += PlayerSlideController.CurrentSlideRoll * 0.85f;
            targetRot.x += PlayerSlideController.CurrentSlidePitch * 0.95f;
            targetPos.y -= 0.024f * sBlend;
            targetPos.z -= 0.016f * sBlend * (isSlidingNow ? 1f : 0.4f);
            if (isSlidingNow && _slideController.slideFrictionRumbleWeight > 0.001f)
            {
                float rAmp = _slideController.slideFrictionRumbleWeight * speedNorm * sBlend;
                float rt = Time.time * 24f;
                targetPos.y += (Mathf.PerlinNoise(_seed + 9.1f, rt) * 2f - 1f) * 0.0025f * rAmp;
                targetRot.z += (Mathf.PerlinNoise(_seed + 13.7f, rt) * 2f - 1f) * 0.35f * rAmp;
            }
        }

        if (_kickController != null && _kickController.WeaponDipNormalized > 0.001f)
        {
            float wallAtten = 1f - (_wallAvoidance != null ? _wallAvoidance.ObstructionFactor * 0.85f : 0f);
            float dip = _kickController.WeaponDipNormalized * _kickController.weaponDipStrength * wallAtten;
            targetPos.y -= 0.095f * dip;
            targetPos.z -= 0.065f * dip;
            targetRot.x += 18f * dip;
            targetRot.z -= 11f * dip;
        }

        // Reload / Equip aksiyonlarinda sadece pozisyonel kaymayi koruma amacli yumusak azaltma;
        // rotasyonel namlu donusu dogrudan aktif state profilinden (Fire/Reload/Equip) gelir.
        bool actionActive = WeaponAnimationSystem.Instance != null && WeaponAnimationSystem.Instance.IsActionPlaying();
        float targetActionBlend = actionActive ? profile.actionSwayMultiplier : 1f;
        _actionBlend = Mathf.Lerp(_actionBlend, targetActionBlend, 1f - Mathf.Exp(-14f * dt));

        targetPos *= profile.overallIntensity * _actionBlend;
        targetRot *= profile.overallIntensity;

        float effectiveFreq = Mathf.Clamp(profile.springFrequency * Mathf.Max(0.25f, _curStateResponseScale), 4f, 35f);
        StepSpring(ref _currentPos, ref _posVel, targetPos, effectiveFreq, profile.springDamping, dt);
        StepSpring(ref _currentRot, ref _rotVel, targetRot, effectiveFreq, profile.springDamping, dt);
        EvaluateWolfensteinWeaponStepDip(scaledDt);
        ApplyPivotTransform(profile);
    }

    private void EvaluateWolfensteinWeaponStepDip(float dt)
    {
        if (weaponStepDip == null) weaponStepDip = WeaponStepDipConfig.CreateDefault();

        bool canRun = weaponStepDip.enableWeaponStepDip
                      && enableSway
                      && (_player == null || !_player.IsDead)
                      && _cameraShake != null
                      && _cameraShake.enableWolfensteinLocomotionFeel
                      && !PlayerSlideController.IsSlidingActive;

        if (!canRun)
        {
            _stepDipActionMask = Mathf.Lerp(_stepDipActionMask, 0f, 1f - Mathf.Exp(-14f * dt));
            StepSpring(ref _stepDipPos, ref _stepDipPosVel, Vector3.zero, 16f, 0.9f, dt);
            StepSpring(ref _stepDipRot, ref _stepDipRotVel, Vector3.zero, 16f, 0.9f, dt);
            return;
        }

        bool isFiring = _liveWeaponState == WeaponLiveState.Fire;
        bool isReloading = _liveWeaponState == WeaponLiveState.Reload || (_player != null && _player.IsReloading);
        bool suppress = (!weaponStepDip.keepStepDipDuringFire && isFiring)
                        || (!weaponStepDip.keepStepDipDuringReload && isReloading);
        _stepDipActionMask = Mathf.Lerp(_stepDipActionMask, suppress ? 0f : 1f, 1f - Mathf.Exp(-14f * dt));

        Vector3 targetPos = Vector3.zero;
        Vector3 targetRot = Vector3.zero;

        if (_cameraShake.IsStepBobbingActive && _cameraShake.CurrentStepSpeedFactor > 0.03f && _stepDipActionMask > 0.001f)
        {
            float sb = _cameraShake.CurrentStepSprintBlend;
            float spd = _cameraShake.CurrentStepSpeedFactor * _stepDipActionMask;
            float twoCycle = 4f * Mathf.PI;
            float wPhase = Mathf.Repeat(_cameraShake.CurrentStepPhase - weaponStepDip.phaseLagRadians, twoCycle);
            float halfSin = Mathf.Sin(wPhase * 0.5f);
            float fullCos = Mathf.Cos(wPhase);
            float rawDrop = (1f - fullCos) * 0.5f;
            float shapedDrop = Mathf.Pow(rawDrop, 1.45f);
            float signedWave = shapedDrop - Mathf.Clamp(weaponStepDip.liftBias, 0f, 0.65f);

            float pitchDip = Mathf.Lerp(weaponStepDip.walkPitchDip, weaponStepDip.runPitchDip, sb);
            float posY = Mathf.Lerp(weaponStepDip.walkPosY, weaponStepDip.runPosY, sb);
            float posX = Mathf.Lerp(weaponStepDip.walkPosX, weaponStepDip.runPosX, sb);
            float posZ = Mathf.Lerp(weaponStepDip.walkPosZ, weaponStepDip.runPosZ, sb);
            float roll = Mathf.Lerp(weaponStepDip.walkRoll, weaponStepDip.runRoll, sb);

            targetPos.x = halfSin * posX * spd;
            targetPos.y = -signedWave * posY * spd;
            targetPos.z = signedWave * posZ * spd;

            targetRot.x = signedWave * pitchDip * spd;
            targetRot.y = halfSin * (roll * 0.25f) * spd;
            targetRot.z = -halfSin * roll * spd;
        }

        StepSpring(ref _stepDipPos, ref _stepDipPosVel, targetPos, 22f, 0.78f, dt);
        StepSpring(ref _stepDipRot, ref _stepDipRotVel, targetRot, 22f, 0.78f, dt);
    }

    private WeaponLiveState ResolveLiveWeaponState()
    {
        if (WeaponAnimationSystem.Instance != null)
        {
            return WeaponAnimationSystem.Instance.GetActiveWeaponState();
        }
        if (_player != null && _player.IsReloading)
        {
            return WeaponLiveState.Reload;
        }
        if (_moveController != null && _moveController.IsSprinting)
        {
            return WeaponLiveState.Run;
        }
        if (_rb != null && new Vector2(_rb.linearVelocity.x, _rb.linearVelocity.z).sqrMagnitude > 0.35f)
        {
            return WeaponLiveState.Walk;
        }
        return WeaponLiveState.Idle;
    }

    private Vector2 ReadLookDelta()
    {
        if (_fpsCamera != null)
        {
            return _fpsCamera.LastLookDelta;
        }

        Transform camTr = Camera.main != null ? Camera.main.transform : transform;
        float pitch = camTr.localEulerAngles.x;
        if (pitch > 180f) pitch -= 360f;
        float yaw = (_player != null ? _player.transform.eulerAngles.y : camTr.eulerAngles.y);

        if (!_hasPrevLookAngles)
        {
            _prevCamPitch = pitch;
            _prevBodyYaw = yaw;
            _hasPrevLookAngles = true;
            return Vector2.zero;
        }

        float deltaYaw = Mathf.DeltaAngle(_prevBodyYaw, yaw);
        float deltaPitch = _prevCamPitch - pitch;
        _prevCamPitch = pitch;
        _prevBodyYaw = yaw;
        return new Vector2(deltaYaw, deltaPitch);
    }

    private void EvaluateLookInertia(Vector2 lookDelta, float dt, WeaponSwayProfile p, ref Vector3 targetPos, ref Vector3 targetRot)
    {
        Vector2 rawNormVel = (lookDelta / dt) / 150f;
        float velSmooth = 1f - Mathf.Exp(-28f * dt);
        _smoothLookVel = Vector2.Lerp(_smoothLookVel, rawNormVel, velSmooth);

        float sign = invertLookSway ? -1f : 1f;
        float lookPosX = p.lookPosX > 0.0001f ? SoftClamp(-_smoothLookVel.x * p.lookPosX * sign, p.maxLookPosX) : 0f;
        float lookPosY = p.lookPosY > 0.0001f ? SoftClamp(-_smoothLookVel.y * p.lookPosY * sign, p.maxLookPosY) : 0f;
        float yawNorm = _curStateMaxYaw > 0.1f ? Mathf.Abs(SoftClamp(-_smoothLookVel.x * _curStateYaw * sign, _curStateMaxYaw)) / _curStateMaxYaw : 0f;
        float lookPosZ = -(Mathf.Abs(lookPosX) + yawNorm * 0.02f) * p.turnPullbackZ;

        targetPos.x += lookPosX;
        targetPos.y += lookPosY;
        targetPos.z += lookPosZ;

        targetRot.y += SoftClamp(-_smoothLookVel.x * _curStateYaw * sign, _curStateMaxYaw);
        targetRot.x += SoftClamp(_smoothLookVel.y * _curStatePitch * sign, p.maxLookRotPitch);
        targetRot.z += SoftClamp(_smoothLookVel.x * _curStateRoll * sign, p.maxLookRotRoll);
    }

    private void EvaluateBodycamDrift(Vector2 lookDelta, float dt, WeaponSwayProfile p, ref Vector3 targetPos, ref Vector3 targetRot)
    {
        float effectiveDriftAmount = p.bodycamDriftAmount * _curStateBodycamScale;
        float effectiveMaxAngle = Mathf.Max(p.bodycamMaxAngle, _curStateMaxYaw * 0.65f) * Mathf.Clamp(_curStateBodycamScale, 0f, 1.5f);
        if (effectiveDriftAmount <= 0.001f || effectiveMaxAngle <= 0.001f)
        {
            _bodycamDrift = Vector2.Lerp(_bodycamDrift, Vector2.zero, 1f - Mathf.Exp(-10f * dt));
            return;
        }

        float sign = invertLookSway ? -1f : 1f;
        _bodycamDrift.x = SoftClamp(_bodycamDrift.x - lookDelta.x * 0.12f * effectiveDriftAmount * sign, effectiveMaxAngle);
        _bodycamDrift.y = SoftClamp(_bodycamDrift.y + lookDelta.y * 0.09f * effectiveDriftAmount * sign, effectiveMaxAngle * 0.75f);

        float recenter = 1f - Mathf.Exp(-p.bodycamRecenterSpeed * dt);
        _bodycamDrift = Vector2.Lerp(_bodycamDrift, Vector2.zero, recenter);

        targetRot.y += _bodycamDrift.x;
        targetRot.x += _bodycamDrift.y;
        targetRot.z -= _bodycamDrift.x * 0.45f;

        // Yatay pozisyon kaymasi yalnizca lookPosX aciksa uygulanir; 0 ise saf namlu rotasyonu verilir
        float posXScale = Mathf.Clamp01(p.lookPosX / 0.025f);
        float posYScale = Mathf.Clamp01(p.lookPosY / 0.020f);
        targetPos.x += _bodycamDrift.x * 0.0032f * posXScale;
        targetPos.y -= _bodycamDrift.y * 0.0025f * posYScale;
    }

    private void EvaluateMovementTilt(bool menuBlocking, float dt, WeaponSwayProfile p, ref Vector3 targetPos, ref Vector3 targetRot)
    {
        float h = menuBlocking ? 0f : Input.GetAxisRaw("Horizontal");
        float v = menuBlocking ? 0f : Input.GetAxisRaw("Vertical");

        if (!p.lockWasdLateralPosition)
        {
            targetPos.x += -h * p.strafePosX;
            targetPos.z += -v * p.forwardPosZ;
        }

        float strafeDir = p.invertStrafeTilt ? -1f : 1f;
        targetRot.x += v * p.forwardPitch;
        targetRot.y += h * p.strafeYawOffset * _strafeTiltScale;
        targetRot.z += -h * p.strafeTiltRoll * strafeDir * _strafeTiltScale;
    }

    private void EvaluateWolfensteinMovementInertia(bool menuBlocking, float dt, WeaponSwayProfile p, ref Vector3 targetPos, ref Vector3 targetRot)
    {
        EnsureWeaponStrideSubscription();
        if (dt <= 0.00001f || wolfensteinWeaponInertiaWeight <= 0.001f || _rb == null || menuBlocking)
        {
            _prevWorldHorizVel = Vector3.zero;
            _wasMovingForWeaponPlant = false;
            return;
        }
        if (_cameraShake != null && !_cameraShake.enableWolfensteinLocomotionFeel)
        {
            _prevWorldHorizVel = Vector3.zero;
            _wasMovingForWeaponPlant = false;
            return;
        }

        Vector3 worldHoriz = new Vector3(_rb.linearVelocity.x, 0f, _rb.linearVelocity.z);
        float horizSpeed = worldHoriz.magnitude;
        Vector3 planarRight = _fpsCamera != null ? _fpsCamera.PlanarRight : (_player != null ? _player.transform.right : transform.right);
        Vector3 planarFwd = _fpsCamera != null ? _fpsCamera.PlanarForward : (_player != null ? _player.transform.forward : transform.forward);

        bool grounded = (_slideController != null && _slideController.isActiveAndEnabled)
            ? _slideController.IsGrounded
            : (_moveController != null ? _moveController.IsGrounded : Mathf.Abs(_rb.linearVelocity.y) < 1.2f);
        bool isMoving = horizSpeed > 0.45f;

        if (grounded && !PlayerSlideController.IsSlidingActive)
        {
            // Dunya uzayinda ivme hesabi (hizli fare donusu sahte darbe uretmez; slow-mo uyumlu scaledDt)
            Vector3 worldAccel = (worldHoriz - _prevWorldHorizVel) / Mathf.Max(0.004f, dt);
            Vector2 localAccel = new Vector2(Vector3.Dot(worldAccel, planarRight), Vector3.Dot(worldAccel, planarFwd));
            float w = wolfensteinWeaponInertiaWeight;
            float walkRef = _moveController != null ? Mathf.Max(4f, _moveController.charspeed) : 10f;

            // Kalkis / ivme gecikmesi: silah hafif geriden gelip oturur
            float fwdLag = Mathf.Clamp(localAccel.y / 65f, -1f, 1f);
            float latLag = Mathf.Clamp(localAccel.x / 65f, -1f, 1f);
            if (!p.lockWasdLateralPosition)
            {
                targetPos.z += -fwdLag * 0.017f * w;
                targetPos.x += -latLag * 0.013f * w;
            }
            targetRot.x += -fwdLag * 1.85f * w;
            targetRot.y += -latLag * 2.1f * w;
            targetRot.z += -latLag * 2.6f * w;

            // Ani durus / topuk koyma (boot-plant) oturma darbesi
            float prevSpeed = _prevWorldHorizVel.magnitude;
            bool stoppedHard = prevSpeed > 2.6f
                               && ((_wasMovingForWeaponPlant && !isMoving)
                                   || ((prevSpeed - horizSpeed > 1.0f)
                                       && worldAccel.sqrMagnitude > 35f * 35f
                                       && Vector3.Dot(worldAccel, _prevWorldHorizVel) < -0.5f * prevSpeed * 35f));
            if (stoppedHard && Time.time - _lastWeaponPlantTime > 0.14f)
            {
                _lastWeaponPlantTime = Time.time;
                float str = Mathf.Clamp01(prevSpeed / (walkRef * 1.45f)) * w * _actionBlend;
                Vector3 stopDirWorld = _prevWorldHorizVel / Mathf.Max(0.001f, prevSpeed);
                Vector2 stopDir = new Vector2(Vector3.Dot(stopDirWorld, planarRight), Vector3.Dot(stopDirWorld, planarFwd));
                if (!p.lockWasdLateralPosition)
                {
                    _posVel.z += stopDir.y * 0.26f * str;
                    _posVel.x += stopDir.x * 0.17f * str;
                }
                _posVel.y -= 0.34f * str;
                _rotVel.x += (30f + stopDir.y * 22f) * str;
                _rotVel.z -= stopDir.x * 18f * str;
            }
        }

        _prevWorldHorizVel = worldHoriz;
        _wasMovingForWeaponPlant = isMoving;
    }

    private void EvaluateJumpAndLanding(float dt, WeaponSwayProfile p, ref Vector3 targetPos, ref Vector3 targetRot)
    {
        if (_rb == null || p.jumpSwayAmount <= 0.001f)
            return;

        float velY = _rb.linearVelocity.y;
        targetPos.y += SoftClamp(-velY * 0.0035f * p.jumpSwayAmount, 0.045f);
        targetRot.x += SoftClamp(velY * 0.55f * p.jumpSwayAmount, 6.5f);

        // Yere inis darbesini tespit et ve yay hizina ani agirlik sok
        if (_prevVelY < -2.5f && velY > -0.6f)
        {
            float impact = Mathf.Clamp(-_prevVelY / 10f, 0.25f, 1.5f) * p.jumpSwayAmount * p.overallIntensity * _actionBlend;
            _posVel.y -= impact * 0.45f;
            _rotVel.x += impact * 42f;
            _rotVel.z += (UnityEngine.Random.value > 0.5f ? 1f : -1f) * impact * 22f;
        }

        _prevVelY = velY;
    }

    private void EvaluateBreathingAndWalkBob(float dt, WeaponSwayProfile p, ref Vector3 targetPos, ref Vector3 targetRot)
    {
        float t = Time.time * p.breathSpeed + _seed;
        if (_slideController == null) _slideController = PlayerSlideController.Instance;
        bool isSprinting = _moveController != null
            ? _moveController.IsSprinting
            : ((Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift))
               && (_player == null || _player.IsSprintAllowed)
               && _rb != null
               && new Vector2(_rb.linearVelocity.x, _rb.linearVelocity.z).sqrMagnitude > 4f);
        float breathAtten = isSprinting ? 0.35f : 1f;

        float noiseX = (Mathf.PerlinNoise(_seed + 1.7f, t * 0.65f) - 0.5f) * 2f;
        float noiseY = (Mathf.PerlinNoise(_seed + 5.3f, t * 0.72f) - 0.5f) * 2f;

        float breathSin = Mathf.Sin(t * 1.4f);
        float breathCos = Mathf.Cos(t * 0.85f);

        targetPos.x += (breathCos * 0.55f + noiseX * 0.45f) * p.breathPosAmount * breathAtten;
        targetPos.y += (breathSin * 0.65f + noiseY * 0.35f) * p.breathPosAmount * breathAtten;

        targetRot.x += (breathSin * 0.6f + noiseY * 0.4f) * p.breathRotAmount * breathAtten;
        targetRot.y += (breathCos * 0.5f + noiseX * 0.5f) * p.breathRotAmount * 0.75f * breathAtten;
        targetRot.z += -breathCos * p.breathRotAmount * 0.4f * breathAtten;

        // Yuruyus / depar sirasinda eklenti 8-cizme sallanmasi
        bool usingSyncedStepDip = weaponStepDip != null
                                  && weaponStepDip.enableWeaponStepDip
                                  && _cameraShake != null
                                  && _cameraShake.enableWolfensteinLocomotionFeel;
        if (!usingSyncedStepDip && p.walkBobAmount > 0.001f && _rb != null)
        {
            Vector2 horizVel = new Vector2(_rb.linearVelocity.x, _rb.linearVelocity.z);
            float speedMag = horizVel.magnitude;
            bool grounded = (_slideController != null && _slideController.isActiveAndEnabled)
                ? _slideController.IsGrounded
                : Mathf.Abs(_rb.linearVelocity.y) < 1.2f;

            if (speedMag > 0.6f && grounded && !PlayerSlideController.IsSlidingActive)
            {
                float speedNorm = Mathf.Clamp01(speedMag / 16f);
                float bobRate = isSprinting ? 13.5f : 9.0f;
                _walkBobTimer += dt * bobRate;

                float sinBob = Mathf.Sin(_walkBobTimer);
                float cosBob = Mathf.Cos(_walkBobTimer * 2f);

                if (!p.lockWasdLateralPosition)
                {
                    targetPos.x += sinBob * 0.0085f * p.walkBobAmount * speedNorm;
                }
                targetPos.y += (cosBob - 1f) * 0.0045f * p.walkBobAmount * speedNorm;

                targetRot.z += -sinBob * 1.35f * p.walkBobAmount * speedNorm;
                targetRot.x += cosBob * 0.65f * p.walkBobAmount * speedNorm;
            }
            else
            {
                _walkBobTimer = Mathf.MoveTowards(_walkBobTimer, 0f, dt * 4f);
            }
        }
    }

    private static float SoftClamp(float val, float max)
    {
        if (max <= 0.0001f) return 0f;
        return max * (float)Math.Tanh(val / max);
    }

    private static void StepSpring(ref Vector3 value, ref Vector3 velocity, Vector3 target, float freq, float dampingRatio, float dt)
    {
        float omega = Mathf.Clamp(freq, 2f, 35f);
        float zeta = Mathf.Clamp(dampingRatio, 0.25f, 2.0f);

        int steps = Mathf.Clamp(Mathf.CeilToInt(dt / MaxSubStep), 1, 6);
        float subDt = dt / steps;
        float k = omega * omega;
        float c = 2f * zeta * omega;

        for (int i = 0; i < steps; i++)
        {
            Vector3 accel = (target - value) * k - velocity * c;
            velocity += accel * subDt;
            value += velocity * subDt;
        }
    }

    private void ApplyPivotTransform(WeaponSwayProfile activeProfile)
    {
        if (_swayPivot == null) return;
        bool isDead = _player != null && _player.IsDead;
        bool wallActive = _wallAvoidance != null && !isDead;
        Vector3 wallPos = wallActive ? _wallAvoidance.CurrentPosOffset : Vector3.zero;
        Vector3 wallRot = wallActive ? _wallAvoidance.CurrentRotOffset : Vector3.zero;

        float armatureDepthZ = (!isDead && ArmatureDepthTweakUI.Instance != null)
            ? ArmatureDepthTweakUI.Instance.GetEffectiveDepthOffsetZ(wallActive ? _wallAvoidance.ObstructionFactor : 0f)
            : 0f;

        // Silahi yana kaydirmadan kabza/el merkezinden namlu ucunu dondurmek icin pivot telafisi
        Vector3 totalPos = _currentPos + _stepDipPos;
        Vector3 totalRot = _currentRot + _stepDipRot;
        Quaternion swayRotQ = Quaternion.Euler(totalRot);
        Vector3 pivotComp = Vector3.zero;
        if (activeProfile != null && activeProfile.barrelPivotDepth > 0.0005f)
        {
            Vector3 gripPivot = new Vector3(0f, 0f, activeProfile.barrelPivotDepth);
            pivotComp = gripPivot - (swayRotQ * gripPivot);
        }

        Vector3 localPos = _basePivotLocalPos + totalPos + pivotComp + _tremorPos + wallPos;
        localPos.z += armatureDepthZ;

        if (wallActive && _wallAvoidance.ObstructionFactor > 0.01f)
        {
            localPos.z = Mathf.Max(-0.85f, localPos.z);
        }

        Quaternion finalRot = Quaternion.Euler(wallRot) * Quaternion.Euler(totalRot + _tremorRot);
        _lastPreDecoupleLocalPos = localPos;
        _lastPreDecoupleLocalRot = finalRot;
        _hasPreDecoupleTransform = true;

        CameraShake camShake = _cameraShake != null ? _cameraShake : CameraShake.Instance;
        if (!isDead && camShake != null && camShake.ShouldDecoupleArmatureThisFrame)
        {
            Quaternion invRot = Quaternion.Inverse(camShake.CurrentAnimCameraRot);
            _swayPivot.localPosition = invRot * (localPos - camShake.CurrentAnimCameraPos);
            _swayPivot.localRotation = invRot * finalRot;
        }
        else
        {
            _swayPivot.localPosition = localPos;
            _swayPivot.localRotation = finalRot;
        }
    }

    public void ApplyAnimatedCameraDecoupling(Quaternion animCamRot, Vector3 animCamPos)
    {
        if (_swayPivot == null || !_hasPreDecoupleTransform) return;
        Quaternion invRot = Quaternion.Inverse(animCamRot);
        _swayPivot.localPosition = invRot * (_lastPreDecoupleLocalPos - animCamPos);
        _swayPivot.localRotation = invRot * _lastPreDecoupleLocalRot;
    }

    public void ClearAnimatedCameraDecoupling()
    {
        if (_swayPivot == null || !_hasPreDecoupleTransform) return;
        _swayPivot.localPosition = _lastPreDecoupleLocalPos;
        _swayPivot.localRotation = _lastPreDecoupleLocalRot;
    }

    public void TriggerTwoHandPistolFireTremor()
    {
        if (!pistolTremorEnabled || pistolFireTremorIntensity <= 0.001f) return;

        _fireTremorActive = true;
        _fireTremorElapsed = 0f;
        _fireTremorDuration = 0.135f;
        _fireRollSign = (UnityEngine.Random.value < 0.5f) ? 1f : -1f;
        _fireYawSign = (UnityEngine.Random.value < 0.5f) ? 1f : -1f;
        _fireAmpScale = UnityEngine.Random.Range(0.88f, 1.16f);
    }

    public void ResetPistolTremor()
    {
        _fireTremorActive = false;
        _fireTremorElapsed = 0f;
        _tremorPos = Vector3.zero;
        _tremorRot = Vector3.zero;
    }

    private void EvaluatePistolTremor(float dt)
    {
        bool isDead = _player != null && _player.IsDead;
        bool isPistolTremorWeapon = _player == null
            || (_player.Right_Gun_ID == 1 && !_player.Dual_Weapon_Mode)
            || (_player.Dual_Weapon_Mode && _player.Left_Gun_ID == 1);
        if (!pistolTremorEnabled || isDead || !isPistolTremorWeapon)
        {
            ResetPistolTremor();
            return;
        }

        Vector3 pos = Vector3.zero;
        Vector3 rot = Vector3.zero;

        if (_fireTremorActive)
        {
            _fireTremorElapsed += dt;
            if (_fireTremorElapsed >= _fireTremorDuration)
            {
                _fireTremorActive = false;
                _fireTremorElapsed = 0f;
            }
            else
            {
                float u = _fireTremorElapsed / Mathf.Max(0.001f, _fireTremorDuration);
                float shockEnv = Mathf.Exp(-7.5f * u) * (1f - u * u);
                float settleEnv = Mathf.Exp(-4.6f * u) * (1f - u * u);
                float g = pistolFireTremorIntensity * _fireAmpScale;
                float omega = Mathf.Clamp(pistolFireTremorFrequency, 18f, 60f) * 2f * Mathf.PI;
                float t = _fireTremorElapsed;

                rot.z += Mathf.Sin(t * omega) * 3.4f * _fireRollSign * g * shockEnv;
                rot.y += Mathf.Sin(t * omega * 0.85f + 0.7f) * 1.15f * _fireYawSign * g * shockEnv;
                rot.x += (-Mathf.Exp(-14f * u) * 2.4f + Mathf.Sin(u * Mathf.PI * 2.2f) * 1.35f) * g * settleEnv;

                pos.z -= Mathf.Exp(-11f * u) * 0.016f * g * (1f - u * u);
                pos.y += (Mathf.Sin(t * omega * 0.92f + 0.4f) * 0.0038f - Mathf.Sin(u * Mathf.PI * 1.8f) * 0.0035f) * g * shockEnv;
                pos.x += Mathf.Cos(t * omega * 1.07f) * 0.0042f * _fireRollSign * g * shockEnv;
            }
        }

        _tremorPos = new Vector3(
            SoftClamp(pos.x, 0.04f),
            SoftClamp(pos.y, 0.04f),
            SoftClamp(pos.z, 0.06f));
        _tremorRot = new Vector3(
            SoftClamp(rot.x, 12f),
            SoftClamp(rot.y, 10f),
            SoftClamp(rot.z, 16f));
    }

    public WeaponSwayProfile GetProfile(int gunId)
    {
        if (gunId == 2) return pompaliProfili;
        if (gunId == 3) return tufekProfili;
        return tabancaProfili;
    }

    public void SetProfile(int gunId, WeaponSwayProfile profile)
    {
        if (profile == null) return;
        if (gunId == 2) pompaliProfili = profile;
        else if (gunId == 3) tufekProfili = profile;
        else tabancaProfili = profile;
    }

    // =========================================================================
    // KAYDETME VE YUKLEME (JSON + PLAY MODE -> EDITOR AKTARIMI)
    // =========================================================================

    public string ExportToJson()
    {
        EnsureProfilesInitialized();
        SwaySaveData data = new SwaySaveData
        {
            enableSway = enableSway,
            invertLookSway = invertLookSway,
            pistol = tabancaProfili.Clone(),
            shotgun = pompaliProfili.Clone(),
            rifle = tufekProfili.Clone()
        };
        return JsonUtility.ToJson(data);
    }

    public void ImportFromJson(string json)
    {
        if (string.IsNullOrEmpty(json)) return;
        SwaySaveData data = JsonUtility.FromJson<SwaySaveData>(json);
        if (data == null) return;

        enableSway = data.enableSway;
        invertLookSway = data.invertLookSway;
        if (data.pistol != null)
        {
            tabancaProfili = data.pistol;
            tabancaProfili.UpgradeLegacyIfNeeded(1);
        }
        if (data.shotgun != null)
        {
            pompaliProfili = data.shotgun;
            pompaliProfili.UpgradeLegacyIfNeeded(2);
        }
        if (data.rifle != null)
        {
            tufekProfili = data.rifle;
            tufekProfili.UpgradeLegacyIfNeeded(3);
        }
    }

    public string ExportCharacterAndBobToJson()
    {
        CacheReferences();
        CharacterControlSaveData data = new CharacterControlSaveData();
        data.version = 4;

        if (_cameraShake != null)
        {
            _cameraShake.EnsureBobProfilesInitialized();
            data.enableHeadBob = _cameraShake.enableHeadBob;
            data.enableDynamicFOV = _cameraShake.enableDynamicFOV;
            data.hasReloadShakeSettings = true;
            data.enableReloadCameraShake = _cameraShake.enableReloadCameraShake;
            data.reloadShakeIntensity = _cameraShake.reloadShakeIntensity;
            data.hasAnimCameraShakeSettings = true;
            data.enableAnimationCameraShake = _cameraShake.enableAnimationCameraShake;
            data.animCameraShakeIntensity = _cameraShake.animCameraShakeIntensity;
            data.suppressProceduralPistolFireWhenAnimated = _cameraShake.suppressProceduralPistolFireWhenAnimated;
            data.hasAnimCameraDecoupleSettings = true;
            data.decoupleArmatureFromAnimCamera = _cameraShake.decoupleArmatureFromAnimCamera;
            data.enableAnimCameraFovKick = _cameraShake.enableAnimCameraFovKick;
            data.hasAnimCamTransitionSettings = true;
            data.animCamLocomotionBlendDuration = _cameraShake.animCamLocomotionBlendDuration;
            data.animCamFireBlendInDuration = _cameraShake.animCamFireBlendInDuration;
            data.animCamActionBlendInDuration = _cameraShake.animCamActionBlendInDuration;
            data.animCamActionBlendOutDuration = _cameraShake.animCamActionBlendOutDuration;
            data.animCamExitToZeroDuration = _cameraShake.animCamExitToZeroDuration;
            data.hasProceduralFireRecoilToggle = true;
            data.enableProceduralFireRecoil = _cameraShake.enableProceduralFireRecoil;
            _cameraShake.EnsurePersistentRecoilProfilesInitialized();
            data.hasPersistentFireRecoilSettings = true;
            data.enablePersistentFireRecoil = _cameraShake.enablePersistentFireRecoil;
            data.hasWolfensteinFeelSettings = true;
            data.enableWolfensteinLocomotionFeel = _cameraShake.enableWolfensteinLocomotionFeel;
            data.wolfensteinStrafeRoll = _cameraShake.wolfensteinStrafeRoll;
            data.wolfensteinStepImpactWeight = _cameraShake.wolfensteinStepImpactWeight;
            data.wolfensteinStopPlantWeight = _cameraShake.wolfensteinStopPlantWeight;
            data.wolfensteinHybridAnimCamScale = _cameraShake.wolfensteinHybridAnimCamScale;
            data.hasWolfensteinStepTremorSettings = true;
            data.wolfensteinStepMicroTremor = _cameraShake.wolfensteinStepMicroTremor;
            data.hasWolfensteinCadenceSettings = true;
            data.wolfensteinStepCadenceMultiplier = _cameraShake.wolfensteinStepCadenceMultiplier;
            data.wolfensteinWeaponInertiaWeight = wolfensteinWeaponInertiaWeight;
            data.hasGlobalStepDipV1 = true;
            data.useGlobalLocomotionBob = _cameraShake.useGlobalLocomotionBob;
            data.globalBob = _cameraShake.GetActiveGlobalBobProfile().Clone();
            data.weaponStepDip = (weaponStepDip != null ? weaponStepDip : WeaponStepDipConfig.CreateDefault()).Clone();
            data.pistolPersistentRecoil = _cameraShake.GetPersistentRecoilProfile(1).Clone();
            data.shotgunPersistentRecoil = _cameraShake.GetPersistentRecoilProfile(2).Clone();
            data.riflePersistentRecoil = _cameraShake.GetPersistentRecoilProfile(3).Clone();
            data.pistolBob = _cameraShake.GetBobProfile(1).Clone();
            data.shotgunBob = _cameraShake.GetBobProfile(2).Clone();
            data.rifleBob = _cameraShake.GetBobProfile(3).Clone();
            data.baseFOV = _cameraShake.baseFOV;
            data.sprintFOVOffset = _cameraShake.sprintFOVOffset;
            data.fovTransitionSpeed = _cameraShake.fovTransitionSpeed;
        }

        if (_moveController != null)
        {
            data.charspeed = _moveController.charspeed;
            data.sprintMultiplier = _moveController.sprintMultiplier;
            data.jumpVelocity = _moveController.JumpVelocity;
            data.hasMovementWeightSettings = true;
            data.groundAcceleration = _moveController.groundAcceleration;
            data.groundDeceleration = _moveController.groundDeceleration;
            data.strafeSpeedMultiplier = _moveController.strafeSpeedMultiplier;
            data.airAcceleration = _moveController.airAcceleration;
            data.hasCoDMovementSettings = true;
            data.backwardSpeedMultiplier = _moveController.backwardSpeedMultiplier;
            data.sprintAcceleration = _moveController.sprintAcceleration;
            data.counterDirectionMultiplier = _moveController.counterDirectionMultiplier;
            data.sprintForwardOnly = _moveController.sprintForwardOnly;
            data.weaponWeightInfluence = _moveController.weaponWeightInfluence;
            data.landingRecoverySlowdown = _moveController.landingRecoverySlowdown;
            data.landingCameraDipAmount = _moveController.landingCameraDipAmount;
        }

        if (_player != null)
        {
            data.infiniteHealth = _player.infiniteHealth;
        }

        if (_fpsCamera != null)
        {
            data.mouseSensitivity = _fpsCamera.fareHassasiyeti;
            data.mouseSmoothing = false;
            data.mouseSmoothSpeed = _fpsCamera.yumusatmaHizi;
            data.invertY = _fpsCamera.fareTersY;
            data.slowMoLookCompensation = _fpsCamera.slowMoLookCompensation;
            if (_cameraShake == null)
            {
                data.baseFOV = _fpsCamera.fieldOfView;
            }
        }

        if (_slideController != null)
        {
            data.crouchSpeedMultiplier = _slideController.crouchSpeedMultiplier;
            data.holdToSlide = _slideController.holdToSlide;
            data.slideInitialSpeed = _slideController.slideInitialSpeed;
            data.slideMaxSpeed = _slideController.slideMaxSpeed;
            data.slideDuration = _slideController.slideDuration;
            data.slideCooldown = _slideController.slideCooldown;
            data.slideRollAngle = _slideController.slideCameraRollAngle;
            data.slideFOVBoost = _slideController.slideFOVBoost;
            data.slideJumpBoost = _slideController.slideJumpHorizontalBoost;
            data.slideJumpUpVel = _slideController.slideJumpUpVelocity;
            data.hasDishonoredSlideSettings = true;
            data.slideEndSpeed = _slideController.slideEndSpeed;
            data.slideEnterBlendSpeed = _slideController.enterBlendSpeed;
            data.slideExitBlendSpeed = _slideController.exitBlendSpeed;
            data.slideCameraDropY = _slideController.slideCameraDropY;
            data.slideProgressiveExtraDropY = _slideController.slideProgressiveExtraDropY;
            data.slideLeanBackPitch = _slideController.slideLeanBackPitch;
            data.slideSwayRollAmplitude = _slideController.slideSwayRollAmplitude;
            data.slideFrictionRumbleWeight = _slideController.slideFrictionRumbleWeight;
            data.cancelSlideOnWallHit = _slideController.cancelSlideOnWallHit;
        }

        if (_slowMoController != null)
        {
            data.slowMoToggleMode = _slowMoController.toggleMode;
            data.slowMoInfiniteEnergy = _slowMoController.infiniteEnergy;
            data.slowMoShowHud = _slowMoController.showHudBar;
            data.slowTimeScale = _slowMoController.slowTimeScale;
            data.slowMoDrainPerSec = _slowMoController.drainPerSecond;
            data.slowMoRegenPerSec = _slowMoController.regenPerSecond;
            data.slowMoFOVOffset = _slowMoController.slowMoFOVOffset;
        }

        if (_kickController != null)
        {
            data.enableKick = _kickController.enableKick;
            data.showKickLegVisual = _kickController.showPrototypeLegVisual;
            data.kickCooldown = _kickController.kickCooldown;
            data.kickRange = _kickController.kickRange;
            data.kickDamage = _kickController.enemyDamage;
            data.kickKnockback = _kickController.enemyKnockbackForce;
            data.propLaunchForce = _kickController.propLaunchForce;
            data.kickCameraPunch = _kickController.cameraPunchStrength;
            data.kickWeaponDip = _kickController.weaponDipStrength;
        }

        return JsonUtility.ToJson(data);
    }

    private static CharacterControlSaveData ParseCharacterSaveData(string json)
    {
        if (string.IsNullOrEmpty(json)) return null;
        try
        {
            CharacterControlSaveData data = JsonUtility.FromJson<CharacterControlSaveData>(json);
            return (data != null && data.version > 0) ? data : null;
        }
        catch
        {
            return null;
        }
    }

    private void ApplyCameraBobData(CharacterControlSaveData data)
    {
        if (data == null || _cameraShake == null) return;
        _cameraShake.enableHeadBob = data.enableHeadBob;
        _cameraShake.enableDynamicFOV = data.enableDynamicFOV;
        if (data.hasReloadShakeSettings)
        {
            _cameraShake.enableReloadCameraShake = data.enableReloadCameraShake;
            _cameraShake.reloadShakeIntensity = Mathf.Clamp(data.reloadShakeIntensity, 0f, 2.5f);
        }
        if (data.hasAnimCameraShakeSettings)
        {
            _cameraShake.enableAnimationCameraShake = data.enableAnimationCameraShake;
            _cameraShake.animCameraShakeIntensity = Mathf.Clamp(data.animCameraShakeIntensity, 0f, 2.5f);
            _cameraShake.suppressProceduralPistolFireWhenAnimated = data.suppressProceduralPistolFireWhenAnimated;
        }
        if (data.hasAnimCameraDecoupleSettings)
        {
            _cameraShake.decoupleArmatureFromAnimCamera = data.decoupleArmatureFromAnimCamera;
            _cameraShake.enableAnimCameraFovKick = data.enableAnimCameraFovKick;
        }
        else
        {
            _cameraShake.decoupleArmatureFromAnimCamera = true;
            _cameraShake.enableAnimCameraFovKick = false;
        }
        if (data.hasAnimCamTransitionSettings)
        {
            _cameraShake.animCamLocomotionBlendDuration = Mathf.Clamp(data.animCamLocomotionBlendDuration, 0f, 0.50f);
            _cameraShake.animCamFireBlendInDuration = Mathf.Clamp(data.animCamFireBlendInDuration, 0f, 0.15f);
            _cameraShake.animCamActionBlendInDuration = Mathf.Clamp(data.animCamActionBlendInDuration, 0f, 0.35f);
            _cameraShake.animCamActionBlendOutDuration = Mathf.Clamp(data.animCamActionBlendOutDuration, 0f, 0.45f);
            _cameraShake.animCamExitToZeroDuration = Mathf.Clamp(data.animCamExitToZeroDuration, 0f, 0.45f);
        }
        if (data.hasProceduralFireRecoilToggle)
        {
            _cameraShake.enableProceduralFireRecoil = data.enableProceduralFireRecoil;
        }
        if (data.hasPersistentFireRecoilSettings)
        {
            _cameraShake.enablePersistentFireRecoil = data.enablePersistentFireRecoil;
            _cameraShake.SetPersistentRecoilProfile(1, SanitizePersistentRecoilProfile(data.pistolPersistentRecoil, 1));
            _cameraShake.SetPersistentRecoilProfile(2, SanitizePersistentRecoilProfile(data.shotgunPersistentRecoil, 2));
            _cameraShake.SetPersistentRecoilProfile(3, SanitizePersistentRecoilProfile(data.riflePersistentRecoil, 3));
        }
        else
        {
            _cameraShake.enablePersistentFireRecoil = true;
            _cameraShake.ResetPersistentRecoilProfilesToIdeal();
        }
        _cameraShake.SetBobProfile(1, SanitizeBobProfile(data.pistolBob, 1));
        _cameraShake.SetBobProfile(2, SanitizeBobProfile(data.shotgunBob, 2));
        _cameraShake.SetBobProfile(3, SanitizeBobProfile(data.rifleBob, 3));
        if (data.hasWolfensteinFeelSettings)
        {
            _cameraShake.enableWolfensteinLocomotionFeel = data.enableWolfensteinLocomotionFeel;
            _cameraShake.wolfensteinStrafeRoll = Mathf.Clamp(data.wolfensteinStrafeRoll, 0f, 6f);
            _cameraShake.wolfensteinStepImpactWeight = Mathf.Clamp(data.wolfensteinStepImpactWeight, 0f, 2f);
            _cameraShake.wolfensteinStopPlantWeight = Mathf.Clamp(data.wolfensteinStopPlantWeight, 0f, 2f);
            _cameraShake.wolfensteinHybridAnimCamScale = Mathf.Clamp01(data.wolfensteinHybridAnimCamScale);
            if (data.hasWolfensteinStepTremorSettings)
            {
                _cameraShake.wolfensteinStepMicroTremor = Mathf.Clamp01(data.wolfensteinStepMicroTremor);
            }
            if (data.hasWolfensteinCadenceSettings && data.wolfensteinStepCadenceMultiplier > 0.01f)
            {
                _cameraShake.wolfensteinStepCadenceMultiplier = Mathf.Clamp(data.wolfensteinStepCadenceMultiplier, 0.5f, 3.0f);
            }
            wolfensteinWeaponInertiaWeight = Mathf.Clamp(data.wolfensteinWeaponInertiaWeight, 0f, 2f);
        }
        if (data.hasGlobalStepDipV1)
        {
            _cameraShake.useGlobalLocomotionBob = data.useGlobalLocomotionBob;
            _cameraShake.globalBobProfili = SanitizeGlobalBobProfile(data.globalBob);
            weaponStepDip = SanitizeWeaponStepDip(data.weaponStepDip);
        }
        else
        {
            _cameraShake.useGlobalLocomotionBob = true;
            _cameraShake.globalBobProfili = CameraHeadBobProfile.CreateIdealGlobal();
            _cameraShake.wolfensteinStepCadenceMultiplier = 1.0f;
            weaponStepDip = WeaponStepDipConfig.CreateDefault();
        }
    }

    private void ApplyCharacterTabData(CharacterControlSaveData data)
    {
        if (data == null) return;

        float fov = data.baseFOV > 0.01f ? Mathf.Clamp(data.baseFOV, 45f, 105f) : 75f;
        if (_cameraShake != null)
        {
            _cameraShake.SetBaseFOV(fov);
            _cameraShake.sprintFOVOffset = Mathf.Clamp(data.sprintFOVOffset, 0f, 20f);
            _cameraShake.fovTransitionSpeed = data.fovTransitionSpeed > 0.01f ? Mathf.Clamp(data.fovTransitionSpeed, 2f, 25f) : 10f;
        }
        else if (_fpsCamera != null)
        {
            _fpsCamera.SetFieldOfView(fov);
        }

        if (_moveController != null)
        {
            _moveController.charspeed = data.charspeed > 0.01f ? Mathf.Clamp(data.charspeed, 3f, 25f) : 10f;
            _moveController.sprintMultiplier = data.sprintMultiplier > 0.01f ? Mathf.Clamp(data.sprintMultiplier, 1.1f, 3.5f) : 2f;
            _moveController.JumpVelocity = data.jumpVelocity > 0.01f ? Mathf.Clamp(data.jumpVelocity, 4f, 24f) : 12f;
            if (data.hasMovementWeightSettings)
            {
                _moveController.groundAcceleration = data.groundAcceleration > 0.01f ? Mathf.Clamp(data.groundAcceleration, 20f, 250f) : 74f;
                _moveController.groundDeceleration = data.groundDeceleration > 0.01f ? Mathf.Clamp(data.groundDeceleration, 40f, 600f) : 320f;
                _moveController.strafeSpeedMultiplier = data.strafeSpeedMultiplier > 0.01f ? Mathf.Clamp(data.strafeSpeedMultiplier, 0.55f, 1.0f) : 0.84f;
                _moveController.airAcceleration = data.airAcceleration > 0.01f ? Mathf.Clamp(data.airAcceleration, 5f, 80f) : 18f;
            }
            if (data.hasCoDMovementSettings)
            {
                _moveController.backwardSpeedMultiplier = data.backwardSpeedMultiplier > 0.01f ? Mathf.Clamp(data.backwardSpeedMultiplier, 0.50f, 1.0f) : 0.76f;
                _moveController.sprintAcceleration = data.sprintAcceleration > 0.01f ? Mathf.Clamp(data.sprintAcceleration, 15f, 200f) : 55f;
                _moveController.counterDirectionMultiplier = data.counterDirectionMultiplier > 0.01f ? Mathf.Clamp(data.counterDirectionMultiplier, 1.0f, 4.0f) : 2.2f;
                _moveController.sprintForwardOnly = data.sprintForwardOnly;
                _moveController.weaponWeightInfluence = Mathf.Clamp(data.weaponWeightInfluence, 0f, 1.5f);
                _moveController.landingRecoverySlowdown = Mathf.Clamp(data.landingRecoverySlowdown, 0f, 0.6f);
                _moveController.landingCameraDipAmount = Mathf.Clamp(data.landingCameraDipAmount, 0f, 2.0f);
            }
        }

        if (_player != null)
        {
            _player.SetInfiniteHealth(data.infiniteHealth);
        }

        if (_fpsCamera != null)
        {
            _fpsCamera.fareHassasiyeti = data.mouseSensitivity > 0.01f ? Mathf.Clamp(data.mouseSensitivity, 15f, 300f) : 126f;
            _fpsCamera.fareYumusatma = false;
            _fpsCamera.yumusatmaHizi = data.mouseSmoothSpeed > 0.01f ? Mathf.Clamp(data.mouseSmoothSpeed, 5f, 35f) : 24f;
            _fpsCamera.fareTersY = data.invertY;
            _fpsCamera.slowMoLookCompensation = Mathf.Clamp01(data.slowMoLookCompensation);
        }

        if (_slideController != null)
        {
            _slideController.crouchSpeedMultiplier = data.crouchSpeedMultiplier > 0.01f ? Mathf.Clamp(data.crouchSpeedMultiplier, 0.25f, 0.90f) : 0.55f;
            _slideController.holdToSlide = data.holdToSlide;

            float slideInit = data.slideInitialSpeed > 0.01f ? Mathf.Clamp(data.slideInitialSpeed, 10f, 40f) : 23f;
            float slideMax = data.slideMaxSpeed > 0.01f ? Mathf.Clamp(data.slideMaxSpeed, 12f, 45f) : 27f;
            slideMax = Mathf.Max(slideInit, slideMax);
            _slideController.slideInitialSpeed = slideInit;
            _slideController.slideMaxSpeed = slideMax;

            _slideController.slideDuration = data.slideDuration > 0.01f ? Mathf.Clamp(data.slideDuration, 0.25f, 2.0f) : 0.78f;
            _slideController.slideCooldown = Mathf.Clamp(data.slideCooldown, 0f, 1.5f);
            _slideController.slideCameraRollAngle = Mathf.Clamp(data.slideRollAngle, 0f, 18f);
            _slideController.slideFOVBoost = Mathf.Clamp(data.slideFOVBoost, 0f, 20f);
            _slideController.slideJumpHorizontalBoost = data.slideJumpBoost > 0.01f ? Mathf.Clamp(data.slideJumpBoost, 0.8f, 1.6f) : 1.12f;
            _slideController.slideJumpUpVelocity = data.slideJumpUpVel > 0.01f ? Mathf.Clamp(data.slideJumpUpVel, 4f, 24f) : 12f;
            if (data.hasDishonoredSlideSettings)
            {
                _slideController.slideEndSpeed = data.slideEndSpeed > 0.01f ? Mathf.Clamp(data.slideEndSpeed, 2f, 20f) : 4.8f;
                _slideController.enterBlendSpeed = data.slideEnterBlendSpeed > 0.01f ? Mathf.Clamp(data.slideEnterBlendSpeed, 4f, 30f) : 11.5f;
                _slideController.exitBlendSpeed = data.slideExitBlendSpeed > 0.01f ? Mathf.Clamp(data.slideExitBlendSpeed, 3f, 25f) : 7.8f;
                _slideController.slideCameraDropY = data.slideCameraDropY < -0.01f ? Mathf.Clamp(data.slideCameraDropY, -1.2f, -0.2f) : -0.78f;
                _slideController.slideProgressiveExtraDropY = Mathf.Clamp(data.slideProgressiveExtraDropY, -0.40f, 0f);
                _slideController.slideLeanBackPitch = Mathf.Clamp(data.slideLeanBackPitch, -6f, 0f);
                _slideController.slideSwayRollAmplitude = Mathf.Clamp(data.slideSwayRollAmplitude, 0f, 4f);
                _slideController.slideFrictionRumbleWeight = Mathf.Clamp(data.slideFrictionRumbleWeight, 0f, 2f);
                _slideController.cancelSlideOnWallHit = data.cancelSlideOnWallHit;
            }
        }

        if (_slowMoController != null)
        {
            _slowMoController.toggleMode = data.slowMoToggleMode;
            _slowMoController.infiniteEnergy = data.slowMoInfiniteEnergy;
            _slowMoController.showHudBar = data.slowMoShowHud;
            _slowMoController.slowTimeScale = data.slowTimeScale > 0.01f ? Mathf.Clamp(data.slowTimeScale, 0.05f, 0.85f) : 0.25f;
            _slowMoController.drainPerSecond = data.slowMoDrainPerSec > 0.01f ? Mathf.Clamp(data.slowMoDrainPerSec, 5f, 80f) : 26f;
            _slowMoController.regenPerSecond = data.slowMoRegenPerSec > 0.01f ? Mathf.Clamp(data.slowMoRegenPerSec, 5f, 60f) : 16f;
            _slowMoController.slowMoFOVOffset = Mathf.Clamp(data.slowMoFOVOffset, -15f, 5f);
        }

        if (data.version >= 3 && _kickController != null)
        {
            _kickController.enableKick = data.enableKick;
            _kickController.showPrototypeLegVisual = data.showKickLegVisual;
            _kickController.kickCooldown = data.kickCooldown > 0.01f ? Mathf.Clamp(data.kickCooldown, 0.25f, 1.5f) : 0.55f;
            _kickController.kickRange = data.kickRange > 0.01f ? Mathf.Clamp(data.kickRange, 1.5f, 4.5f) : 2.85f;
            _kickController.enemyDamage = data.kickDamage > 0.01f ? Mathf.Clamp(data.kickDamage, 10f, 150f) : 55f;
            _kickController.enemyKnockbackForce = data.kickKnockback > 0.01f ? Mathf.Clamp(data.kickKnockback, 4f, 28f) : 13.5f;
            _kickController.propLaunchForce = data.propLaunchForce > 0.01f ? Mathf.Clamp(data.propLaunchForce, 5f, 55f) : 24f;
            _kickController.cameraPunchStrength = Mathf.Clamp(data.kickCameraPunch, 0f, 2.5f);
            _kickController.weaponDipStrength = Mathf.Clamp(data.kickWeaponDip, 0f, 2.0f);
        }
    }

    public void ImportCharacterAndBobFromJson(string json)
    {
        CharacterControlSaveData data = ParseCharacterSaveData(json);
        if (data == null) return;

        CacheReferences();
        ApplyCameraBobData(data);
        ApplyCharacterTabData(data);
    }

    private static CameraHeadBobProfile SanitizeBobProfile(CameraHeadBobProfile incoming, int gunId)
    {
        if (incoming == null || incoming.IsUninitializedZero())
        {
            return CameraHeadBobProfile.CreateIdealForGun(gunId);
        }

        CameraHeadBobProfile fallback = CameraHeadBobProfile.CreateIdealForGun(gunId);
        CameraHeadBobProfile p = incoming.Clone();

        if (string.IsNullOrEmpty(p.weaponName)) p.weaponName = fallback.weaponName;
        p.overallMultiplier = Mathf.Clamp(p.overallMultiplier, 0f, 2.5f);
        p.bobDamping = p.bobDamping > 0.01f ? Mathf.Clamp(p.bobDamping, 3f, 25f) : fallback.bobDamping;
        p.strafeRoll = Mathf.Clamp(p.strafeRoll, 0f, 6f);
        p.walkFrequency = p.walkFrequency > 0.01f ? Mathf.Clamp(p.walkFrequency, 3f, 30f) : fallback.walkFrequency;
        p.walkPosX = Mathf.Clamp(p.walkPosX, 0f, 0.12f);
        p.walkPosY = Mathf.Clamp(p.walkPosY, 0f, 0.12f);
        p.walkRoll = Mathf.Clamp(p.walkRoll, 0f, 6f);
        p.walkPitch = Mathf.Clamp(p.walkPitch, 0f, 6f);
        p.walkYaw = Mathf.Clamp(p.walkYaw, 0f, 4f);
        p.sprintFrequency = p.sprintFrequency > 0.01f ? Mathf.Clamp(p.sprintFrequency, 4f, 36f) : fallback.sprintFrequency;
        p.sprintPosX = Mathf.Clamp(p.sprintPosX, 0f, 0.18f);
        p.sprintPosY = Mathf.Clamp(p.sprintPosY, 0f, 0.18f);
        p.sprintRoll = Mathf.Clamp(p.sprintRoll, 0f, 10f);
        p.sprintPitch = Mathf.Clamp(p.sprintPitch, 0f, 8f);
        p.sprintYaw = Mathf.Clamp(p.sprintYaw, 0f, 4f);
        return p;
    }

    private static CameraHeadBobProfile SanitizeGlobalBobProfile(CameraHeadBobProfile incoming)
    {
        CameraHeadBobProfile fallback = CameraHeadBobProfile.CreateIdealGlobal();
        if (incoming == null || incoming.IsUninitializedZero())
        {
            return fallback;
        }

        CameraHeadBobProfile p = incoming.Clone();
        if (string.IsNullOrEmpty(p.weaponName)) p.weaponName = fallback.weaponName;
        p.overallMultiplier = Mathf.Clamp(p.overallMultiplier, 0f, 2.5f);
        p.bobDamping = p.bobDamping > 0.01f ? Mathf.Clamp(p.bobDamping, 3f, 25f) : fallback.bobDamping;
        p.strafeRoll = Mathf.Clamp(p.strafeRoll, 0f, 6f);
        p.walkFrequency = p.walkFrequency > 0.01f ? Mathf.Clamp(p.walkFrequency, 3f, 30f) : fallback.walkFrequency;
        p.walkPosX = Mathf.Clamp(p.walkPosX, 0f, 0.12f);
        p.walkPosY = Mathf.Clamp(p.walkPosY, 0f, 0.14f);
        p.walkRoll = Mathf.Clamp(p.walkRoll, 0f, 6f);
        p.walkPitch = Mathf.Clamp(p.walkPitch, 0f, 6f);
        p.walkYaw = Mathf.Clamp(p.walkYaw, 0f, 4f);
        p.sprintFrequency = p.sprintFrequency > 0.01f ? Mathf.Clamp(p.sprintFrequency, 4f, 36f) : fallback.sprintFrequency;
        p.sprintPosX = Mathf.Clamp(p.sprintPosX, 0f, 0.18f);
        p.sprintPosY = Mathf.Clamp(p.sprintPosY, 0f, 0.20f);
        p.sprintRoll = Mathf.Clamp(p.sprintRoll, 0f, 10f);
        p.sprintPitch = Mathf.Clamp(p.sprintPitch, 0f, 8f);
        p.sprintYaw = Mathf.Clamp(p.sprintYaw, 0f, 4f);
        return p;
    }

    private static WeaponStepDipConfig SanitizeWeaponStepDip(WeaponStepDipConfig incoming)
    {
        if (incoming == null || incoming.IsUninitializedZero())
        {
            return WeaponStepDipConfig.CreateDefault();
        }

        WeaponStepDipConfig c = incoming.Clone();
        c.phaseLagRadians = Mathf.Clamp(c.phaseLagRadians, 0f, 1.5f);
        c.liftBias = Mathf.Clamp(c.liftBias, 0f, 0.65f);
        c.impactKickScale = Mathf.Clamp(c.impactKickScale, 0f, 2f);
        c.walkPitchDip = Mathf.Clamp(c.walkPitchDip, 0f, 12f);
        c.walkPosY = Mathf.Clamp(c.walkPosY, 0f, 0.08f);
        c.walkPosX = Mathf.Clamp(c.walkPosX, 0f, 0.06f);
        c.walkPosZ = Mathf.Clamp(c.walkPosZ, 0f, 0.05f);
        c.walkRoll = Mathf.Clamp(c.walkRoll, 0f, 10f);
        c.runPitchDip = Mathf.Clamp(c.runPitchDip, 0f, 18f);
        c.runPosY = Mathf.Clamp(c.runPosY, 0f, 0.12f);
        c.runPosX = Mathf.Clamp(c.runPosX, 0f, 0.08f);
        c.runPosZ = Mathf.Clamp(c.runPosZ, 0f, 0.06f);
        c.runRoll = Mathf.Clamp(c.runRoll, 0f, 14f);
        return c;
    }

    private static PersistentRecoilProfile SanitizePersistentRecoilProfile(PersistentRecoilProfile incoming, int gunId)
    {
        if (incoming == null || incoming.IsUninitializedZero())
        {
            return PersistentRecoilProfile.CreateIdealForGun(gunId);
        }

        PersistentRecoilProfile fallback = PersistentRecoilProfile.CreateIdealForGun(gunId);
        PersistentRecoilProfile p = incoming.Clone();

        if (string.IsNullOrEmpty(p.weaponName)) p.weaponName = fallback.weaponName;
        p.pitchKick = Mathf.Clamp(p.pitchKick, 0f, 6f);
        p.yawKick = Mathf.Clamp(p.yawKick, 0f, 3f);
        p.dualHandYawBias = Mathf.Clamp01(p.dualHandYawBias);
        p.kickSnappiness = p.kickSnappiness > 0.01f ? Mathf.Clamp(p.kickSnappiness, 8f, 60f) : fallback.kickSnappiness;
        p.recoveryRatio = Mathf.Clamp01(p.recoveryRatio);
        p.recoverySpeed = p.recoverySpeed > 0.01f ? Mathf.Clamp(p.recoverySpeed, 2f, 25f) : fallback.recoverySpeed;
        return p;
    }

    public void SaveSettings()
    {
        string swayJson = ExportToJson();
        string charJson = ExportCharacterAndBobToJson();
        _startupSwayJson = swayJson;
        _startupCharJson = charJson;

        PlayerPrefs.SetString(PrefsKey, swayJson);
        PlayerPrefs.SetString(CharPrefsKey, charJson);
        PlayerPrefs.Save();

#if UNITY_EDITOR
        UnityEditor.SessionState.SetString(EditorPendingSaveKey, swayJson);
        UnityEditor.SessionState.SetString(CharEditorPendingSaveKey, charJson);
#endif
        if (_crosshairSystem != null) _crosshairSystem.SaveSettings();
        WeaponMotionBlurSettings.Save();
        _saveFeedbackMessage = "✓ Tum Sway, Bob, Karakter & Crosshair ayarlari kaydedildi!";
        _saveFeedbackTimer = 2.5f;
    }

    public void ResetAllToIdeal()
    {
        ResetSwayTabToIdeal();
    }

    public void ResetSwayTabToIdeal()
    {
        string savedJson = PlayerPrefs.HasKey(PrefsKey) ? PlayerPrefs.GetString(PrefsKey, "") : "";
        if (string.IsNullOrEmpty(savedJson)) savedJson = _startupSwayJson;
        if (!string.IsNullOrEmpty(savedJson))
        {
            ImportFromJson(savedJson);
        }
        WeaponMotionBlurSettings.ReloadFromSaved();
        _saveFeedbackMessage = "✓ Silah Sway son kaydedilen ayarlara donduruldu!";
        _saveFeedbackTimer = 2.5f;
    }

    public void ResetCameraBobTabToIdeal()
    {
        CacheReferences();
        string savedCharJson = PlayerPrefs.HasKey(CharPrefsKey) ? PlayerPrefs.GetString(CharPrefsKey, "") : "";
        if (string.IsNullOrEmpty(savedCharJson)) savedCharJson = _startupCharJson;
        CharacterControlSaveData data = ParseCharacterSaveData(savedCharJson);
        ApplyCameraBobData(data);
        _saveFeedbackMessage = "✓ Kamera Bob son kaydedilen ayarlara donduruldu!";
        _saveFeedbackTimer = 2.5f;
    }

    public void ResetCharacterTabToDefaults()
    {
        CacheReferences();
        string savedCharJson = PlayerPrefs.HasKey(CharPrefsKey) ? PlayerPrefs.GetString(CharPrefsKey, "") : "";
        if (string.IsNullOrEmpty(savedCharJson)) savedCharJson = _startupCharJson;
        CharacterControlSaveData data = ParseCharacterSaveData(savedCharJson);
        ApplyCharacterTabData(data);
        _saveFeedbackMessage = "✓ Karakter sekmesi son kaydedilen ayarlara donduruldu!";
        _saveFeedbackTimer = 2.5f;
    }

    public void ResetCrosshairTabToDefaults()
    {
        CacheReferences();
        if (_crosshairSystem != null) _crosshairSystem.RevertToLastSaved();
        _saveFeedbackMessage = "✓ Crosshair son kaydedilen ayarlara donduruldu!";
        _saveFeedbackTimer = 2.5f;
    }

    // =========================================================================
    // CANLI OYUN ICI KONTROL PANELI (F9 ARAYUZU)
    // =========================================================================

    private void ApplyPendingUiChangesBeforeLayout()
    {
        if (_pendingCategoryTab >= 0)
        {
            _selectedCategoryTab = _pendingCategoryTab;
            _pendingCategoryTab = -1;
        }
        if (_pendingTabGunId >= 1)
        {
            _selectedTabGunId = _pendingTabGunId;
            _pendingTabGunId = -1;
        }
        if (_pendingStateTab >= 0 && _pendingStateTab <= 5)
        {
            _selectedStateIndex = _pendingStateTab;
            _pendingStateTab = -1;
        }
        if (_resetScrollOnLayout)
        {
            _scrollPos = Vector2.zero;
            _resetScrollOnLayout = false;
        }
    }

    private void DrawGuiInternal()
    {
        if (!_showMenu || !enableInGameMenu) return;

        if (Event.current.type == EventType.Layout)
        {
            ApplyPendingUiChangesBeforeLayout();
        }

        float maxH = Mathf.Max(360f, Screen.height - 40f);
        float maxW = Mathf.Max(380f, Screen.width - 40f);
        _windowRect.width = Mathf.Min(510f, maxW);
        _windowRect.height = Mathf.Min(650f, maxH);
        _windowRect.x = Mathf.Clamp(_windowRect.x, 10f, Mathf.Max(10f, Screen.width - _windowRect.width - 10f));
        _windowRect.y = Mathf.Clamp(_windowRect.y, 10f, Mathf.Max(10f, Screen.height - _windowRect.height - 10f));

        Color prevBg = GUI.backgroundColor;
        GUI.backgroundColor = new Color(0.11f, 0.13f, 0.18f, 0.96f);
        _windowRect = GUI.Window(998, _windowRect, DrawSwayWindow, "🎮 KARAKTER, KAMERA & SWAY MERKEZI [F9]");
        GUI.backgroundColor = prevBg;
    }

    private void DrawSwayWindow(int windowID)
    {
        GUILayout.Space(4);

        // Ust kategori sekmeleri
        GUILayout.BeginHorizontal();
        DrawCategoryTabButton(0, "🎯 Sway");
        DrawCategoryTabButton(1, "🎥 Kamera Bob");
        DrawCategoryTabButton(2, "🏃 Karakter");
        DrawCategoryTabButton(3, "✚ Crosshair");
        GUILayout.EndHorizontal();

        GUILayout.Space(6);

        if (_selectedCategoryTab == 0)
        {
            DrawSwayTab();
        }
        else if (_selectedCategoryTab == 1)
        {
            DrawCameraBobTab();
        }
        else if (_selectedCategoryTab == 2)
        {
            DrawCharacterTab();
        }
        else
        {
            DrawCrosshairTab();
        }

        if (_saveFeedbackTimer > 0f && !string.IsNullOrEmpty(_saveFeedbackMessage))
        {
            GUI.color = new Color(0.45f, 1f, 0.55f);
            GUILayout.Label($"<b>{_saveFeedbackMessage}</b>");
            GUI.color = Color.white;
        }

        GUILayout.Space(6);
        GUILayout.BeginHorizontal();
        GUI.color = new Color(0.35f, 0.85f, 0.45f);
        if (GUILayout.Button("💾 KAYDET"))
        {
            SaveSettings();
        }

        GUI.color = new Color(0.95f, 0.75f, 0.30f);
        if (GUILayout.Button("🔄 SEKMEYI SIFIRLA"))
        {
            if (_selectedCategoryTab == 0) ResetSwayTabToIdeal();
            else if (_selectedCategoryTab == 1) ResetCameraBobTabToIdeal();
            else if (_selectedCategoryTab == 2) ResetCharacterTabToDefaults();
            else ResetCrosshairTabToDefaults();
        }

        GUI.color = Color.white;
        if (GUILayout.Button("KAPAT [F9]"))
        {
            SetMenuVisible(false);
        }
        GUILayout.EndHorizontal();

        GUI.DragWindow(new Rect(0, 0, 10000, 24));
    }

    private void DrawCategoryTabButton(int tabIndex, string label)
    {
        bool selected = _selectedCategoryTab == tabIndex;
        GUI.color = selected ? new Color(0.35f, 0.85f, 1f) : new Color(0.85f, 0.88f, 0.94f);
        if (GUILayout.Button(selected ? $"<b>[{label}]</b>" : label, GUILayout.Height(26)))
        {
            if (_selectedCategoryTab != tabIndex)
            {
                _pendingCategoryTab = tabIndex;
                _resetScrollOnLayout = true;
            }
        }
        GUI.color = Color.white;
    }

    private static readonly string[] SwayStateLabels =
    {
        "Idle (Durma)",
        "Walk (WASD)",
        "Run (Kosu)",
        "Fire (Ates)",
        "Reload (Sarjor)",
        "Equip (Cekme)"
    };

    private void DrawStateTabButton(int stateIdx)
    {
        bool selected = _selectedStateIndex == stateIdx;
        bool isLive = (int)_liveWeaponState == stateIdx;
        string lbl = isLive ? $"{SwayStateLabels[stateIdx]} ●" : SwayStateLabels[stateIdx];
        GUI.color = selected ? new Color(0.35f, 0.85f, 1f) : (isLive ? new Color(0.55f, 0.98f, 0.68f) : Color.white);
        if (GUILayout.Button(selected ? $"<b>[{lbl}]</b>" : lbl, GUILayout.Height(24)))
        {
            if (_selectedStateIndex != stateIdx)
            {
                _pendingStateTab = stateIdx;
            }
        }
        GUI.color = Color.white;
    }

    private void DrawSwayTab()
    {
        GUILayout.BeginHorizontal();
        enableSway = GUILayout.Toggle(enableSway, " Sallanma Aktif");
        invertLookSway = GUILayout.Toggle(invertLookSway, " Ters Yon (Acik=Ileri / Kapali=Geriden)");
        GUILayout.EndHorizontal();

        GUILayout.Space(6);

        GUILayout.BeginHorizontal();
        DrawTabButton(1, "1: Tabanca");
        DrawTabButton(2, "2: Pompali");
        DrawTabButton(3, "3: Tufek");
        GUILayout.EndHorizontal();

        DrawSwitchHeldWeaponHint();

        GUILayout.Space(4);
        DrawPresetButtons(_selectedTabGunId);
        GUILayout.Space(6);

        WeaponSwayProfile activeProfile = GetProfile(_selectedTabGunId);
        if (activeProfile != null)
        {
            activeProfile.EnsureStateConfigs(_selectedTabGunId);
            _scrollPos = GUILayout.BeginScrollView(_scrollPos, GUILayout.ExpandHeight(true));

            GUILayout.Label($"<b>--- {activeProfile.weaponName.ToUpperInvariant()} PROFILI ---</b>");
            DrawSlider("Genel Siddet", ref activeProfile.overallIntensity, 0f, 2.5f, "F2", "x");

            GUILayout.Space(6);
            GUILayout.Label("<b>--- STATE BAZLI NAMLU ROTASYONU (KAMERA DONUSU) ---</b>");
            GUILayout.BeginHorizontal();
            GUI.color = new Color(0.55f, 0.98f, 0.68f);
            GUILayout.Label($"Canli Aktif State: <b>{SwayStateLabels[(int)_liveWeaponState]}</b>");
            GUI.color = Color.white;
            if (_selectedStateIndex != (int)_liveWeaponState)
            {
                GUI.color = new Color(0.45f, 0.88f, 1f);
                if (GUILayout.Button("Aktif State'i Sec", GUILayout.Width(130)))
                {
                    _pendingStateTab = (int)_liveWeaponState;
                }
                GUI.color = Color.white;
            }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            DrawStateTabButton(0);
            DrawStateTabButton(1);
            DrawStateTabButton(2);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            DrawStateTabButton(3);
            DrawStateTabButton(4);
            DrawStateTabButton(5);
            GUILayout.EndHorizontal();

            WeaponLiveState editedState = (WeaponLiveState)Mathf.Clamp(_selectedStateIndex, 0, 5);
            WeaponStateSwayConfig stateCfg = activeProfile.GetStateConfig(editedState);
            if (stateCfg != null)
            {
                GUILayout.Space(3);
                GUI.color = new Color(0.65f, 0.90f, 1f);
                GUILayout.Label($"<b>Secili State: {SwayStateLabels[_selectedStateIndex]}</b>");
                GUI.color = Color.white;

                DrawSlider("Namlu Yatay Donus (Yaw)", ref stateCfg.lookRotYaw, 0f, 28f, "F1", "°");
                DrawSlider("Max Namlu Acisi (Max Yaw)", ref stateCfg.maxLookRotYaw, 0f, 35f, "F1", "°");
                DrawSlider("Namlu Dikey Donus (Pitch)", ref stateCfg.lookRotPitch, 0f, 20f, "F1", "°");
                DrawSlider("Bilek Yatisi (Roll)", ref stateCfg.lookRotRoll, 0f, 22f, "F1", "°");
                DrawSlider("Bodycam Serbest Namlu", ref stateCfg.bodycamDriftScale, 0f, 2.0f, "F2", "x");
                DrawSlider("State Yay Tepki Hizi", ref stateCfg.responseSpeedScale, 0.30f, 2.50f, "F2", "x");

                GUI.color = new Color(0.92f, 0.85f, 0.45f);
                if (GUILayout.Button("Bu State Ayarini Tum State'lere Kopyala", GUILayout.Height(22)))
                {
                    activeProfile.ApplyStateConfigToAllStates(stateCfg);
                    _saveFeedbackMessage = $"✓ {SwayStateLabels[_selectedStateIndex]} ayari tum state'lere kopyalandi!";
                    _saveFeedbackTimer = 2.0f;
                }
                GUI.color = Color.white;
            }

            GUILayout.Space(6);
            GUILayout.Label("<b>Namlu Pivot & WASD Kilidi</b>");
            activeProfile.lockWasdLateralPosition = GUILayout.Toggle(activeProfile.lockWasdLateralPosition, " WASD Yana/Ileri Kayma Kapali (Sadece Namlu Rotasyonu)");
            DrawSlider("Namlu Donus Merkezi (Grip Pivot)", ref activeProfile.barrelPivotDepth, 0f, 0.65f, "F2", " m");

            GUILayout.Space(6);
            GUILayout.Label("<b>Pozisyon Kaymasi & Sinirlar (Opsiyonel)</b>");
            DrawSlider("Yatay Kayma (Pos X - 0=Saf Rot)", ref activeProfile.lookPosX, 0f, 0.10f, "F3");
            DrawSlider("Dikey Kayma (Pos Y)", ref activeProfile.lookPosY, 0f, 0.10f, "F3");
            DrawSlider("Max Dikey Namlu (Max Pitch)", ref activeProfile.maxLookRotPitch, 1f, 22f, "F1", "°");
            DrawSlider("Max Bilek Yatisi (Max Roll)", ref activeProfile.maxLookRotRoll, 1f, 25f, "F1", "°");

            GUILayout.Space(6);
            GUILayout.Label("<b>Bodycam Serbest Namlu & Yay Fizigi</b>");
            DrawSlider("Bodycam Genel Kayma", ref activeProfile.bodycamDriftAmount, 0f, 2.0f, "F2");
            DrawSlider("Bodycam Max Aci", ref activeProfile.bodycamMaxAngle, 0f, 15f, "F1", "°");
            DrawSlider("Bodycam Toparlanma", ref activeProfile.bodycamRecenterSpeed, 1f, 15f, "F1");
            DrawSlider("Yay Sertligi / Hiz", ref activeProfile.springFrequency, 4f, 28f, "F1");
            DrawSlider("Yay Sonumleme", ref activeProfile.springDamping, 0.35f, 1.35f, "F2");

            GUILayout.Space(6);
            GUILayout.Label("<b>Hareket, Ziplama ve Nefes</b>");
            DrawSlider("A/D Namlu Acisi (Yaw)", ref activeProfile.strafeYawOffset, 0f, 5f, "F1", "°");
            DrawSlider("A/D Yana Yatis (Roll)", ref activeProfile.strafeTiltRoll, 0f, 10f, "F1", "°");
            activeProfile.invertStrafeTilt = GUILayout.Toggle(activeProfile.invertStrafeTilt, " A/D Yatis Yonu Ters (Acik=Eylemsizlik / Kapali=Gidis)");
            DrawSlider("Ates Ederken A/D Yatis Orani", ref activeProfile.strafeTiltFireMultiplier, 0f, 1f, "F2", "x");
            bool prevGuiEnabled = GUI.enabled;
            GUI.enabled = !activeProfile.lockWasdLateralPosition;
            DrawSlider("A/D Yana Kayma (Pos X)", ref activeProfile.strafePosX, 0f, 0.05f, "F3");
            DrawSlider("W/S Ileri Kayma (Pos Z)", ref activeProfile.forwardPosZ, 0f, 0.05f, "F3");
            GUI.enabled = prevGuiEnabled;
            DrawSlider("Ziplama / Inme Agirligi", ref activeProfile.jumpSwayAmount, 0f, 2.5f, "F2");

            float prevBreathRot = activeProfile.breathRotAmount;
            DrawSlider("Nefes Salinimi", ref activeProfile.breathRotAmount, 0f, 2.5f, "F2", "°");
            if (!Mathf.Approximately(prevBreathRot, activeProfile.breathRotAmount))
            {
                activeProfile.breathPosAmount = activeProfile.breathRotAmount * 0.0058f;
            }

            DrawSlider("Yuruyus Prosedurel Bob", ref activeProfile.walkBobAmount, 0f, 2.0f, "F2");

            GUILayout.Space(6);
            GUILayout.Label("<b>Silah Motion Blur (CoD MW - Sadece Silah)</b>");
            WeaponMotionBlurSettings.Enabled = GUILayout.Toggle(WeaponMotionBlurSettings.Enabled, " Silah Motion Blur Aktif");
            if (WeaponMotionBlurSettings.Enabled)
            {
                float wmbInt = WeaponMotionBlurSettings.Intensity;
                DrawSlider("Blur Siddeti", ref wmbInt, 0.0f, 2.0f, "F2", "x");
                WeaponMotionBlurSettings.Intensity = wmbInt;
            }

            GUILayout.EndScrollView();
        }
    }

    private void DrawCameraBobTab()
    {
        CacheReferences();
        if (_cameraShake == null)
        {
            GUILayout.Label("CameraShake bileseni bulunamadi.");
            return;
        }

        GUILayout.BeginHorizontal();
        _cameraShake.enableHeadBob = GUILayout.Toggle(_cameraShake.enableHeadBob, " Kamera Sallantisi Aktif");
        bool prevDynFov = _cameraShake.enableDynamicFOV;
        _cameraShake.enableDynamicFOV = GUILayout.Toggle(_cameraShake.enableDynamicFOV, " Dinamik FOV");
        if (prevDynFov && !_cameraShake.enableDynamicFOV)
        {
            _cameraShake.SetBaseFOV(_cameraShake.baseFOV);
        }
        GUILayout.EndHorizontal();

        _cameraShake.enableReloadCameraShake = GUILayout.Toggle(_cameraShake.enableReloadCameraShake, " Reload Kamera Titresimi (CoD)");
        bool prevGuiEnabled = GUI.enabled;
        GUI.enabled = _cameraShake.enableReloadCameraShake;
        GUILayout.BeginHorizontal();
        GUILayout.Label($"Reload Titresim Siddeti: {_cameraShake.reloadShakeIntensity:F2}x", GUILayout.Width(195));
        _cameraShake.reloadShakeIntensity = GUILayout.HorizontalSlider(_cameraShake.reloadShakeIntensity, 0f, 2.5f);
        GUILayout.EndHorizontal();
        GUI.enabled = prevGuiEnabled;

        _cameraShake.enableAnimationCameraShake = GUILayout.Toggle(_cameraShake.enableAnimationCameraShake, " Blender Animasyon Kamera Titresimi");
        GUI.enabled = _cameraShake.enableAnimationCameraShake;
        GUILayout.BeginHorizontal();
        GUILayout.Label($"Blender Kamera Siddeti: {_cameraShake.animCameraShakeIntensity:F2}x", GUILayout.Width(195));
        _cameraShake.animCameraShakeIntensity = GUILayout.HorizontalSlider(_cameraShake.animCameraShakeIntensity, 0f, 2.5f);
        GUILayout.EndHorizontal();
        _cameraShake.decoupleArmatureFromAnimCamera = GUILayout.Toggle(
            _cameraShake.decoupleArmatureFromAnimCamera,
            " Kamera ve Kollar Bagimsiz (Armature Decouple)");
        _cameraShake.enableAnimCameraFovKick = GUILayout.Toggle(
            _cameraShake.enableAnimCameraFovKick,
            " Animasyon Kamera FOV Etkisi");
        GUILayout.Space(4);
        GUILayout.Label("<b>--- 🌊 KAMERA SHAKE STATE GEÇİŞ YUMUŞAKLIĞI ---</b>");
        DrawCamBlendSlider("Hareket Arası (Idle↔Walk↔Run)", ref _cameraShake.animCamLocomotionBlendDuration, 0f, 0.50f);
        DrawCamBlendSlider("→ Ateş (Fire) Girişi", ref _cameraShake.animCamFireBlendInDuration, 0f, 0.15f);
        DrawCamBlendSlider("→ Aksiyon (Reload/Equip) Girişi", ref _cameraShake.animCamActionBlendInDuration, 0f, 0.35f);
        DrawCamBlendSlider("Aksiyon → Hareket Çıkışı", ref _cameraShake.animCamActionBlendOutDuration, 0f, 0.45f);
        DrawCamBlendSlider("Eğrisiz State'e Dönüş (→ 0)", ref _cameraShake.animCamExitToZeroDuration, 0f, 0.45f);
        if (_cameraShake.HasAnimatedCameraDatabase)
        {
            string clipInfo = string.IsNullOrEmpty(_cameraShake.LastAnimCameraClipName) ? "-" : _cameraShake.LastAnimCameraClipName;
            GUI.color = _cameraShake.IsAnimatedCameraBoneActive ? new Color(0.45f, 1f, 0.55f) : new Color(0.75f, 0.92f, 0.80f);
            GUILayout.Label($"Blender Kamera: {_cameraShake.LoadedAnimCameraClipCount} klip hazir | Son Klip: {clipInfo} | Anlik: {_cameraShake.CurrentAnimCameraAngleDeg:F2}° | Son Pik: {_cameraShake.LastPeakAnimCameraAngleDeg:F2}°");
        }
        else
        {
            GUI.color = new Color(1f, 0.82f, 0.35f);
            GUILayout.Label("Blender Kamera: Resources/AnimCameraCurves.json yuklenemedi!");
        }
        GUI.color = Color.white;
        GUI.enabled = prevGuiEnabled;

        _cameraShake.enableProceduralFireRecoil = GUILayout.Toggle(
            _cameraShake.enableProceduralFireRecoil,
            " Eski Kodsal Ates Sallantisi (Prosedurel Recoil)");

        GUILayout.Space(6);

        GUILayout.BeginHorizontal();
        DrawTabButton(1, "1: Tabanca");
        DrawTabButton(2, "2: Pompali");
        DrawTabButton(3, "3: Tufek");
        GUILayout.EndHorizontal();

        DrawSwitchHeldWeaponHint();

        GUILayout.Space(4);
        DrawBobPresetButtons(_selectedTabGunId);
        GUILayout.Space(6);

        CameraHeadBobProfile bobProfile = _cameraShake.GetBobProfile(_selectedTabGunId);
        PersistentRecoilProfile recoilProfile = _cameraShake.GetPersistentRecoilProfile(_selectedTabGunId);
        if (bobProfile != null || recoilProfile != null)
        {
            _scrollPos = GUILayout.BeginScrollView(_scrollPos, GUILayout.ExpandHeight(true));

            if (recoilProfile != null)
            {
                GUILayout.Label($"<b>--- {recoilProfile.weaponName.ToUpperInvariant()} KALICI GERI TEPME ---</b>");
                _cameraShake.enablePersistentFireRecoil = GUILayout.Toggle(
                    _cameraShake.enablePersistentFireRecoil,
                    " Kalici Ates Tepmesi Aktif (Crosshair Yeni Yerde Kalir)");

                bool recoilGuiEnabled = GUI.enabled;
                GUI.enabled = _cameraShake.enablePersistentFireRecoil;

                GUILayout.BeginHorizontal();
                GUI.color = new Color(0.55f, 0.92f, 0.70f);
                if (GUILayout.Button("Tam Kalici (%0 Donus)"))
                {
                    _cameraShake.SetPersistentRecoilProfile(_selectedTabGunId, PersistentRecoilProfile.CreateIdealForGun(_selectedTabGunId));
                    recoilProfile = _cameraShake.GetPersistentRecoilProfile(_selectedTabGunId);
                }
                GUI.color = new Color(1f, 0.78f, 0.42f);
                if (GUILayout.Button("Hafif CoD (%30 Donus)"))
                {
                    _cameraShake.SetPersistentRecoilProfile(_selectedTabGunId, PersistentRecoilProfile.CreateHybridCoDForGun(_selectedTabGunId));
                    recoilProfile = _cameraShake.GetPersistentRecoilProfile(_selectedTabGunId);
                }
                GUI.color = Color.white;
                GUILayout.EndHorizontal();

                DrawSlider("Yukari Kayma (Pitch)", ref recoilProfile.pitchKick, 0f, 6f, "F2", "°");
                DrawSlider("Yatay Sapma (±Yaw)", ref recoilProfile.yawKick, 0f, 3f, "F2", "°");
                float dualBiasPct = recoilProfile.dualHandYawBias * 100f;
                DrawSlider("Cift Silah El Yonu Egilimi", ref dualBiasPct, 0f, 100f, "F0", "%");
                recoilProfile.dualHandYawBias = Mathf.Clamp01(dualBiasPct / 100f);
                DrawSlider("Kayma Hizi (Snappiness)", ref recoilProfile.kickSnappiness, 8f, 60f, "F0");
                float recPct = recoilProfile.recoveryRatio * 100f;
                DrawSlider("Otomatik Geri Donus (%0=Kalir)", ref recPct, 0f, 100f, "F0", "%");
                recoilProfile.recoveryRatio = Mathf.Clamp01(recPct / 100f);
                if (recoilProfile.recoveryRatio > 0.001f)
                {
                    DrawSlider("Geri Donus Hizi", ref recoilProfile.recoverySpeed, 2f, 25f, "F1");
                }

                GUI.enabled = recoilGuiEnabled;
                GUILayout.Space(8);
            }

            if (bobProfile != null)
            {
                if (weaponStepDip == null) weaponStepDip = WeaponStepDipConfig.CreateDefault();
                CameraHeadBobProfile gBob = _cameraShake.GetActiveGlobalBobProfile();

                GUILayout.Space(8);
                GUILayout.Label("<b>--- WOLFENSTEIN AGIRLIK & ARMATUR ADIM SENKRONU ---</b>");
                GUILayout.BeginHorizontal();
                _cameraShake.enableWolfensteinLocomotionFeel = GUILayout.Toggle(_cameraShake.enableWolfensteinLocomotionFeel, " Wolfenstein Agirlik & Adim Senkronu");
                if (GUILayout.Button("Varsayilan", GUILayout.Width(82), GUILayout.Height(20)))
                {
                    _cameraShake.useGlobalLocomotionBob = true;
                    _cameraShake.ResetWolfensteinFeelToDefaults();
                    _cameraShake.wolfensteinStepCadenceMultiplier = 1.0f;
                    _cameraShake.globalBobProfili = CameraHeadBobProfile.CreateIdealGlobal();
                    wolfensteinWeaponInertiaWeight = 1.0f;
                    weaponStepDip = WeaponStepDipConfig.CreateDefault();
                }
                GUILayout.EndHorizontal();

                if (_cameraShake.enableWolfensteinLocomotionFeel)
                {
                    weaponStepDip.enableWeaponStepDip = GUILayout.Toggle(weaponStepDip.enableWeaponStepDip, " Silah / Armatur Adim Inmesi (Baslangicta Acik)");
                    if (weaponStepDip.enableWeaponStepDip)
                    {
                        weaponStepDip.keepStepDipDuringFire = GUILayout.Toggle(weaponStepDip.keepStepDipDuringFire, " Ates Ederken Silah Inmesi Acik");
                        weaponStepDip.keepStepDipDuringReload = GUILayout.Toggle(weaponStepDip.keepStepDipDuringReload, " Reload Yaparken Silah Inmesi Acik");
                        DrawSlider("Silah Agirlik Gecikmesi (Phase Lag)", ref weaponStepDip.phaseLagRadians, 0f, 1.5f, "F2", " rad");
                        DrawSlider("Ayak Kalkis Yukselme Payi (Lift Bias)", ref weaponStepDip.liftBias, 0f, 0.65f, "F2");
                        DrawSlider("Topuk Vurus Silah Darbesi", ref weaponStepDip.impactKickScale, 0f, 2f, "F2", "x");
                    }

                    DrawSlider("A/D Kamera Yatisi (Strafe Roll)", ref _cameraShake.wolfensteinStrafeRoll, 0f, 6f, "F2", "°");
                    DrawSlider("Topuk Vurus Agirligi", ref _cameraShake.wolfensteinStepImpactWeight, 0f, 2f, "F2", "x");
                    DrawSlider("Durus / Kalkis Oturma", ref _cameraShake.wolfensteinStopPlantWeight, 0f, 2f, "F2", "x");
                    DrawSlider("Hibrit Blender Salinim Orani", ref _cameraShake.wolfensteinHybridAnimCamScale, 0f, 1f, "F2", "x");
                    DrawSlider("Adim Mikro-Titresim (Tabanca)", ref _cameraShake.wolfensteinStepMicroTremor, 0f, 1f, "F2", "x");
                    DrawSlider("Genel Tempo Carpani", ref _cameraShake.wolfensteinStepCadenceMultiplier, 0.5f, 3.0f, "F2", "x");
                    DrawSlider("Silah Kalkis / Durus Agirligi", ref wolfensteinWeaponInertiaWeight, 0f, 2f, "F2", "x");
                }

                GUILayout.Space(8);
                GUILayout.Label("<b>--- GENEL ADIM AYARLARI (TUM SILAHLARDA ORTAK) ---</b>");
                DrawSlider("Genel Kamera Bob Siddeti", ref gBob.overallMultiplier, 0f, 2.5f, "F2", "x");
                DrawSlider("Kamera Yumusatma (Damping)", ref gBob.bobDamping, 3f, 25f, "F1");

                GUILayout.Space(6);
                GUILayout.Label("<b>--- YURUYUS (SPRINT / WASD) ---</b>");
                DrawSlider("Adim Sikligi (Frekans)", ref gBob.walkFrequency, 3f, 30f, "F1");
                DrawSlider("Kamera Yukari/Asagi (Pos Y)", ref gBob.walkPosY, 0f, 0.14f, "F3", " m");
                DrawSlider("Kamera Yatay (Pos X)", ref gBob.walkPosX, 0f, 0.12f, "F3", " m");
                DrawSlider("Kamera Yukari/Asagi Rot. (Pitch)", ref gBob.walkPitch, 0f, 6f, "F2", "°");
                DrawSlider("Kamera Yana Yatis (Roll)", ref gBob.walkRoll, 0f, 6f, "F2", "°");
                DrawSlider("Kamera Omuz Sapmasi (Yaw)", ref gBob.walkYaw, 0f, 4f, "F2", "°");
                if (weaponStepDip.enableWeaponStepDip)
                {
                    DrawSlider("Silah One Egilme Rot. (Pitch)", ref weaponStepDip.walkPitchDip, 0f, 12f, "F2", "°");
                    DrawSlider("Silah Asagi/Yukari Cokme (Pos Y)", ref weaponStepDip.walkPosY, 0f, 0.08f, "F3", " m");
                    DrawSlider("Silah Yatay Salinim (Pos X)", ref weaponStepDip.walkPosX, 0f, 0.06f, "F3", " m");
                    DrawSlider("Silah Ileri/Geri (Pos Z)", ref weaponStepDip.walkPosZ, 0f, 0.05f, "F3", " m");
                    DrawSlider("Silah Yana Yatis (Roll)", ref weaponStepDip.walkRoll, 0f, 10f, "F2", "°");
                }

                GUILayout.Space(6);
                GUILayout.Label("<b>--- HIZLI KOSU (RUNNING / SHIFT) ---</b>");
                DrawSlider("Kosu Adim Sikligi (Frekans)", ref gBob.sprintFrequency, 4f, 36f, "F1");
                DrawSlider("Kamera Yukari/Asagi (Pos Y)", ref gBob.sprintPosY, 0f, 0.20f, "F3", " m");
                DrawSlider("Kamera Yatay (Pos X)", ref gBob.sprintPosX, 0f, 0.18f, "F3", " m");
                DrawSlider("Kamera Yukari/Asagi Rot. (Pitch)", ref gBob.sprintPitch, 0f, 8f, "F2", "°");
                DrawSlider("Kamera Yana Yatis (Roll)", ref gBob.sprintRoll, 0f, 10f, "F2", "°");
                DrawSlider("Kamera Omuz Sapmasi (Yaw)", ref gBob.sprintYaw, 0f, 4f, "F2", "°");
                if (weaponStepDip.enableWeaponStepDip)
                {
                    DrawSlider("Silah One Egilme Rot. (Pitch)", ref weaponStepDip.runPitchDip, 0f, 18f, "F2", "°");
                    DrawSlider("Silah Asagi/Yukari Cokme (Pos Y)", ref weaponStepDip.runPosY, 0f, 0.12f, "F3", " m");
                    DrawSlider("Silah Yatay Salinim (Pos X)", ref weaponStepDip.runPosX, 0f, 0.08f, "F3", " m");
                    DrawSlider("Silah Ileri/Geri (Pos Z)", ref weaponStepDip.runPosZ, 0f, 0.06f, "F3", " m");
                    DrawSlider("Silah Yana Yatis (Roll)", ref weaponStepDip.runRoll, 0f, 14f, "F2", "°");
                }
            }

            GUILayout.EndScrollView();
        }
    }

    private void DrawCharacterTab()
    {
        CacheReferences();

        _scrollPos = GUILayout.BeginScrollView(_scrollPos, GUILayout.ExpandHeight(true));

        if (_player != null)
        {
            GUILayout.Label("<b>--- CAN & TEST KORUMASI ---</b>");
            GUILayout.BeginHorizontal();
            bool prevGod = _player.infiniteHealth;
            GUI.color = prevGod ? new Color(0.45f, 1f, 0.55f) : Color.white;
            bool nextGod = GUILayout.Toggle(prevGod, " 🛡️ Sonsuz Can (Olumsuzluk / God Mode)", GUILayout.Width(270));
            GUI.color = Color.white;
            if (nextGod != prevGod)
            {
                _player.SetInfiniteHealth(nextGod);
            }
            if (GUILayout.Button("❤️ Cani Full'e", GUILayout.Width(105), GUILayout.Height(22)))
            {
                _player.Heal(9999f);
            }
            GUILayout.EndHorizontal();
            GUILayout.Space(6);
        }

        GUILayout.Label("<b>--- HAREKET & ZIPLAMA (CoD AGIRLIKLI) ---</b>");
        if (_moveController != null)
        {
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("CoD Taktiksel", GUILayout.Height(22)))
            {
                _moveController.ApplyCoDTacticalPreset();
            }
            if (GUILayout.Button("CoD Agir", GUILayout.Height(22)))
            {
                _moveController.ApplyCoDHeavyPreset();
            }
            if (GUILayout.Button("Hizli / Agresif", GUILayout.Height(22)))
            {
                _moveController.ApplyCoDAggressivePreset();
            }
            GUILayout.EndHorizontal();
            GUILayout.Space(3);

            DrawSlider("Yurume Hizi", ref _moveController.charspeed, 3f, 25f, "F1", " m/s");
            DrawSlider("Kosu Carpani", ref _moveController.sprintMultiplier, 1.1f, 3.5f, "F2", "x");
            DrawSlider("Ziplama Gucu", ref _moveController.JumpVelocity, 4f, 24f, "F1", " m/s");
            DrawSlider("Yer Ivmesi (Yurume)", ref _moveController.groundAcceleration, 20f, 250f, "F0");
            DrawSlider("Kosu Ivmesi (Sprint)", ref _moveController.sprintAcceleration, 15f, 200f, "F0");
            DrawSlider("Durma Freni (Kaymasiz)", ref _moveController.groundDeceleration, 40f, 600f, "F0");
            DrawSlider("Ters Yon Fren Carpani", ref _moveController.counterDirectionMultiplier, 1.0f, 4.0f, "F2", "x");
            DrawSlider("Yan Yuruyus (Strafe) Orani", ref _moveController.strafeSpeedMultiplier, 0.55f, 1.00f, "F2", "x");
            DrawSlider("Geri Yuruyus (S) Orani", ref _moveController.backwardSpeedMultiplier, 0.50f, 1.00f, "F2", "x");
            _moveController.sprintForwardOnly = GUILayout.Toggle(_moveController.sprintForwardOnly, " Sadece Ileri (W) Kosu");
            DrawSlider("Silah Agirlik Etkisi", ref _moveController.weaponWeightInfluence, 0f, 1.5f, "F2", "x");
            DrawSlider("Hava Kontrolu (Air Accel)", ref _moveController.airAcceleration, 5f, 80f, "F0");
            DrawSlider("Inis Yavaslama Etkisi", ref _moveController.landingRecoverySlowdown, 0f, 0.6f, "F2");
            DrawSlider("Inis Kamera Cokusu", ref _moveController.landingCameraDipAmount, 0f, 2.0f, "F2", "x");
        }
        if (_slideController != null)
        {
            DrawSlider("Cokme Hiz Carpani", ref _slideController.crouchSpeedMultiplier, 0.25f, 0.90f, "F2", "x");
        }

        GUILayout.Space(8);
        GUILayout.Label("<b>--- KAMERA & FARE ---</b>");
        if (_fpsCamera != null)
        {
            DrawSlider("Fare Hassasiyeti", ref _fpsCamera.fareHassasiyeti, 15f, 300f, "F0");
            _fpsCamera.fareTersY = GUILayout.Toggle(_fpsCamera.fareTersY, " Ters Y (Invert)");
            GUI.color = new Color(0.65f, 0.95f, 0.72f);
            GUILayout.Label("Ham 1:1 Fare Girisi Aktif (Yumusatma / Ivme Kapali)");
            GUI.color = Color.white;
            DrawSlider("Slow-Mo Fare Telafisi", ref _fpsCamera.slowMoLookCompensation, 0f, 1f, "F2");
        }

        if (_cameraShake != null || _fpsCamera != null)
        {
            float fovVal = _cameraShake != null ? _cameraShake.baseFOV : _fpsCamera.fieldOfView;
            float prevFov = fovVal;
            DrawSlider("Temel FOV", ref fovVal, 45f, 105f, "F0", "°");
            if (!Mathf.Approximately(prevFov, fovVal))
            {
                if (_cameraShake != null) _cameraShake.SetBaseFOV(fovVal);
                else _fpsCamera.SetFieldOfView(fovVal);
            }
        }

        if (_cameraShake != null)
        {
            DrawSlider("Kosu FOV Genislemesi", ref _cameraShake.sprintFOVOffset, 0f, 20f, "F1", "°");
            DrawSlider("FOV Gecis Hizi", ref _cameraShake.fovTransitionSpeed, 2f, 25f, "F1");
        }

        GUILayout.Space(8);
        GUILayout.Label("<b>--- KAYMA (SLIDE) ---</b>");
        if (_slideController != null)
        {
            GUILayout.BeginHorizontal();
            _slideController.holdToSlide = GUILayout.Toggle(_slideController.holdToSlide, " Basili Tutarak Kay (Hold)");
            if (GUILayout.Button("Dishonored Varsayilan", GUILayout.Width(148), GUILayout.Height(20)))
            {
                _slideController.ResetDishonoredSlideDefaults();
            }
            GUILayout.EndHorizontal();
            _slideController.cancelSlideOnWallHit = GUILayout.Toggle(_slideController.cancelSlideOnWallHit, " Duvara Carpinca Kaymayi Iptal Et");

            DrawSlider("Baslangic Hizi", ref _slideController.slideInitialSpeed, 10f, 40f, "F1", " m/s");
            if (_slideController.slideInitialSpeed > _slideController.slideMaxSpeed)
            {
                _slideController.slideMaxSpeed = _slideController.slideInitialSpeed;
            }

            DrawSlider("Maksimum Hiz", ref _slideController.slideMaxSpeed, 12f, 45f, "F1", " m/s");
            if (_slideController.slideMaxSpeed < _slideController.slideInitialSpeed)
            {
                _slideController.slideInitialSpeed = _slideController.slideMaxSpeed;
            }

            DrawSlider("Kayma Suresi", ref _slideController.slideDuration, 0.25f, 2.0f, "F2", " sn");
            DrawSlider("Bekleme (Cooldown)", ref _slideController.slideCooldown, 0f, 1.5f, "F2", " sn");
            DrawSlider("Kayma Roll Acisi", ref _slideController.slideCameraRollAngle, 0f, 18f, "F1", "°");
            DrawSlider("Kayma FOV Artisi", ref _slideController.slideFOVBoost, 0f, 20f, "F1", "°");
            DrawSlider("Ek Dibe Oturma (Y)", ref _slideController.slideProgressiveExtraDropY, -0.40f, 0f, "F2", " m");
            DrawSlider("Geri Yaslanma Acisi", ref _slideController.slideLeanBackPitch, -6f, 0f, "F1", "°");
            DrawSlider("Kayma Yana Salinimi", ref _slideController.slideSwayRollAmplitude, 0f, 4f, "F2", "°");
            DrawSlider("Zemin Surtunme Titresimi", ref _slideController.slideFrictionRumbleWeight, 0f, 2f, "F2", "x");
            DrawSlider("Slide-Jump Hiz Carpani", ref _slideController.slideJumpHorizontalBoost, 0.80f, 1.60f, "F2", "x");
            DrawSlider("Slide-Jump Ziplama", ref _slideController.slideJumpUpVelocity, 4f, 24f, "F1", " m/s");
        }

        GUILayout.Space(8);
        GUILayout.Label("<b>--- ZAMAN YAVASLATMA (SLOW-MO) ---</b>");
        if (_slowMoController != null)
        {
            GUILayout.BeginHorizontal();
            _slowMoController.toggleMode = GUILayout.Toggle(_slowMoController.toggleMode, " Ac-Kapa");
            _slowMoController.infiniteEnergy = GUILayout.Toggle(_slowMoController.infiniteEnergy, " Sinirsiz Enerji");
            _slowMoController.showHudBar = GUILayout.Toggle(_slowMoController.showHudBar, " HUD Bar");
            GUILayout.EndHorizontal();

            DrawSlider("Yavas Zaman Orani", ref _slowMoController.slowTimeScale, 0.05f, 0.85f, "F2", "x");
            DrawSlider("Enerji Harcama (/sn)", ref _slowMoController.drainPerSecond, 5f, 80f, "F1");
            DrawSlider("Enerji Yenilenme (/sn)", ref _slowMoController.regenPerSecond, 5f, 60f, "F1");
            DrawSlider("Slow-Mo FOV Zoom", ref _slowMoController.slowMoFOVOffset, -15f, 5f, "F1", "°");
        }

        GUILayout.Space(8);
        GUILayout.Label("<b>--- TEKME (KICK [F / V]) ---</b>");
        if (_kickController != null)
        {
            GUILayout.BeginHorizontal();
            _kickController.enableKick = GUILayout.Toggle(_kickController.enableKick, " Tekme Aktif");
            _kickController.showPrototypeLegVisual = GUILayout.Toggle(_kickController.showPrototypeLegVisual, " Prototip Bacak");
            GUILayout.EndHorizontal();

            DrawSlider("Bekleme (Cooldown)", ref _kickController.kickCooldown, 0.25f, 1.5f, "F2", " sn");
            DrawSlider("Tekme Menzili", ref _kickController.kickRange, 1.5f, 4.5f, "F2", " m");
            DrawSlider("Dusman Hasari", ref _kickController.enemyDamage, 10f, 150f, "F0");
            DrawSlider("Savurma Gucu", ref _kickController.enemyKnockbackForce, 4f, 28f, "F1");
            DrawSlider("Obje Firlatma", ref _kickController.propLaunchForce, 5f, 55f, "F1");
            DrawSlider("Kamera Darbesi", ref _kickController.cameraPunchStrength, 0f, 2.5f, "F2", "x");
            DrawSlider("Silah Egilmesi", ref _kickController.weaponDipStrength, 0f, 2.0f, "F2", "x");
        }

        GUILayout.Space(8);
        GUILayout.Label("<b>--- CROSSHAIR & NISANGAH ---</b>");
        GUI.color = new Color(0.45f, 0.95f, 0.75f);
        if (GUILayout.Button("✚ Crosshair & Nisangah Ayarlarina Git", GUILayout.Height(28)))
        {
            _pendingCategoryTab = 3;
            _resetScrollOnLayout = true;
        }

        GUILayout.Space(6);
        GUILayout.Label("<b>--- SILAH DUVAR KALDIRMA & ARMATUR [F5] ---</b>");
        GUI.color = new Color(0.55f, 0.90f, 1f);
        if (GUILayout.Button("🧱 [F5] Silah Duvar Kaldirma & Armatur Panelini Ac", GUILayout.Height(28)))
        {
            var depthUi = ArmatureDepthTweakUI.Instance ?? FindFirstObjectByType<ArmatureDepthTweakUI>();
            if (depthUi != null)
            {
                depthUi.OpenPanel(0);
                SetMenuVisible(false);
            }
        }
        GUI.color = Color.white;

        GUILayout.EndScrollView();
    }

    private void DrawSwitchHeldWeaponHint()
    {
        if (_player == null || _player.Right_Gun_ID == _selectedTabGunId)
            return;

        GUILayout.BeginHorizontal();
        GUI.color = new Color(1f, 0.85f, 0.45f);
        GUILayout.Label("Su an baska silah elde:");
        GUI.color = new Color(0.55f, 0.85f, 1f);
        string btnLabel = _selectedTabGunId == 2
            ? "💥 Pompaliya Gec"
            : (_selectedTabGunId == 3 ? "🔫 Tufege Gec" : "🔫 Tabancaya Gec");
        if (GUILayout.Button(btnLabel, GUILayout.Width(165)))
        {
            _player.SwitchToWeaponForTest(_selectedTabGunId);
            _lastSyncedPlayerGunId = _selectedTabGunId;
        }
        GUI.color = Color.white;
        GUILayout.EndHorizontal();
    }

    private void DrawTabButton(int gunId, string label)
    {
        bool selected = _selectedTabGunId == gunId;
        bool isHeld = _player != null && _player.Right_Gun_ID == gunId;
        string display = isHeld ? $"{label} ★" : label;
        GUI.color = selected ? new Color(0.35f, 0.78f, 1f) : Color.white;
        if (GUILayout.Button(selected ? $"[{display}]" : display))
        {
            _pendingTabGunId = gunId;
        }
        GUI.color = Color.white;
    }

    private void DrawCrosshairTab()
    {
        CacheReferences();
        if (_crosshairSystem == null)
        {
            GUILayout.Label("DynamicCrosshairSystem bileseni bulunamadi.");
            return;
        }

        GUILayout.BeginHorizontal();
        _crosshairSystem.enableCrosshair = GUILayout.Toggle(_crosshairSystem.enableCrosshair, " Crosshair");
        _crosshairSystem.enableSway = GUILayout.Toggle(_crosshairSystem.enableSway, " Sway");
        _crosshairSystem.invertSwayDirection = GUILayout.Toggle(_crosshairSystem.invertSwayDirection, " Ters Sway");
        GUILayout.EndHorizontal();

        GUILayout.Space(4);
        GUILayout.BeginHorizontal();
        GUILayout.Label("Renk:", GUILayout.Width(42));
        DrawCrosshairColorBtn(0, "Beyaz");
        DrawCrosshairColorBtn(1, "Yesil");
        DrawCrosshairColorBtn(2, "Turkuaz");
        DrawCrosshairColorBtn(3, "Sari");
        DrawCrosshairColorBtn(4, "Turuncu");
        GUILayout.EndHorizontal();

        DrawSlider("Genel Opaklik", ref _crosshairSystem.globalOpacity, 0.2f, 1.0f, "F2");

        GUILayout.BeginHorizontal();
        GUILayout.Label("Reload Modu:", GUILayout.Width(86));
        DrawCrosshairReloadModeBtn(0, "Donen + Acilan");
        DrawCrosshairReloadModeBtn(1, "Nefes Alan");
        DrawCrosshairReloadModeBtn(2, "Mini Bar");
        GUILayout.EndHorizontal();

        GUILayout.Space(6);
        GUILayout.BeginHorizontal();
        DrawTabButton(1, "1: Tabanca");
        DrawTabButton(2, "2: Pompali");
        DrawTabButton(3, "3: Tufek");
        GUILayout.EndHorizontal();

        DrawSwitchHeldWeaponHint();
        GUILayout.Space(4);

        // Hazir Profiller
        GUILayout.BeginHorizontal();
        GUI.color = new Color(0.55f, 0.92f, 0.70f);
        if (GUILayout.Button("🎮 CoD Modern"))
        {
            _crosshairSystem.SetProfile(_selectedTabGunId, CrosshairWeaponProfile.CreateCoDModernForGun(_selectedTabGunId));
        }
        GUI.color = new Color(0.55f, 0.75f, 1f);
        if (GUILayout.Button("⚡ Siki Rekabetci"))
        {
            _crosshairSystem.SetProfile(_selectedTabGunId, CrosshairWeaponProfile.CreateTightCompetitiveForGun(_selectedTabGunId));
        }
        GUI.color = new Color(1f, 0.65f, 0.40f);
        if (GUILayout.Button("📹 Oynak Bodycam"))
        {
            _crosshairSystem.SetProfile(_selectedTabGunId, CrosshairWeaponProfile.CreateLooseBodycamForGun(_selectedTabGunId));
        }
        GUI.color = Color.white;
        GUILayout.EndHorizontal();

        GUILayout.Space(6);

        CrosshairWeaponProfile cp = _crosshairSystem.GetProfile(_selectedTabGunId);
        if (cp != null)
        {
            _scrollPos = GUILayout.BeginScrollView(_scrollPos, GUILayout.ExpandHeight(true));

            GUILayout.Label($"<b>--- {cp.weaponName.ToUpperInvariant()} CROSSHAIR PROFILI ---</b>");
            cp.showCenterDot = GUILayout.Toggle(cp.showCenterDot, " Ortada Nokta (Center Dot)");
            DrawSlider("Cizgi Uzunlugu", ref cp.lineLength, 3f, 28f, "F1", " px");
            DrawSlider("Cizgi Kalinligi", ref cp.lineThickness, 1f, 5f, "F1", " px");
            DrawSlider("Temel Bosluk (Gap)", ref cp.baseGap, 2f, 36f, "F1", " px");
            bool prevEnabled = GUI.enabled;
            GUI.enabled = cp.showCenterDot;
            DrawSlider("Orta Nokta Boyutu", ref cp.centerDotSize, 1.5f, 7f, "F1", " px");
            GUI.enabled = prevEnabled;

            GUILayout.Space(6);
            GUILayout.Label("<b>Ates Acilmasi & Kapanmasi (Bloom)</b>");
            DrawSliderWithTest(
                "Ates Sekmesi (Kick)", ref cp.fireBloomKick, 0.5f, 20f,
                "💥 Test", new Color(1f, 0.72f, 0.35f),
                () => _crosshairSystem.TriggerTestFire(_selectedTabGunId), "F1", " px");
            DrawSlider("Maksimum Acilma", ref cp.maxFireBloom, 5f, 70f, "F1", " px");
            DrawSlider("Acilma Hizi", ref cp.bloomExpandSpeed, 8f, 80f, "F1");
            DrawSlider("Kapanma Hizi", ref cp.bloomRecoverySpeed, 5f, 80f, "F1");

            GUILayout.Space(6);
            GUILayout.Label("<b>Hareket, Kosu & Parkur Tepkisi</b>");
            DrawSlider("Yurume Acilmasi", ref cp.walkBloom, 0f, 20f, "F1", " px");
            DrawSlider("Kosu (Sprint) Acilmasi", ref cp.sprintBloom, 0f, 40f, "F1", " px");
            DrawSlider("Hava Acilmasi", ref cp.airBloom, 0f, 40f, "F1", " px");
            DrawSlider("Kayma / Duvar Acilmasi", ref cp.slideBloom, 0f, 30f, "F1", " px");
            DrawSlider("Kosu Salinimi", ref cp.sprintBobAmplitude, 0f, 12f, "F1", " px");
            DrawSlider("Kosu Opakligi", ref cp.sprintAlpha, 0.15f, 1.0f, "F2");

            GUILayout.Space(6);
            GUILayout.Label("<b>Kamera Sway (Saga Cevirince Saga Oynama)</b>");
            DrawSliderWithTest(
                "Yatay Donus Sway X", ref cp.lookSwayX, 0f, 40f,
                "↔ Test", new Color(0.55f, 0.95f, 0.68f),
                () => _crosshairSystem.TriggerTestSway(32f), "F1", " px");
            DrawSlider("Dikey Donus Sway Y", ref cp.lookSwayY, 0f, 35f, "F1", " px");
            DrawSlider("Max Yatay Sapma", ref cp.maxSwayOffsetX, 0f, 75f, "F1", " px");
            DrawSlider("Max Dikey Sapma", ref cp.maxSwayOffsetY, 0f, 55f, "F1", " px");
            DrawSlider("Strafe (A/D) Sway", ref cp.strafeSwayX, 0f, 25f, "F1", " px");
            DrawSlider("Yay Hizi (Frekans)", ref cp.swaySpringFrequency, 4f, 30f, "F1");
            DrawSlider("Yay Yumusakligi (Damp)", ref cp.swaySpringDamping, 0.30f, 1.35f, "F2");

            GUILayout.Space(6);
            GUILayout.Label("<b>Reload Tepkisi</b>");
            DrawSliderWithTest(
                "Reload Genisleme", ref cp.reloadGapBonus, 0f, 30f,
                "🔄 Test", new Color(0.55f, 0.88f, 1f),
                () => _crosshairSystem.TriggerTestReload(1.6f), "F1", " px");
            DrawSlider("Reload Soluklugu", ref cp.reloadLineAlpha, 0.10f, 1.0f, "F2");
            DrawSlider("Reload Donus Hizi", ref cp.reloadRotateSpeed, 0f, 540f, "F0", "°/sn");

            GUILayout.EndScrollView();
        }
    }

    private void DrawCrosshairColorBtn(int idx, string label)
    {
        bool sel = _crosshairSystem.colorPresetIndex == idx;
        GUI.color = sel ? new Color(0.35f, 0.85f, 1f) : Color.white;
        if (GUILayout.Button(sel ? $"[{label}]" : label))
        {
            _crosshairSystem.colorPresetIndex = idx;
        }
        GUI.color = Color.white;
    }

    private void DrawCrosshairReloadModeBtn(int modeIdx, string label)
    {
        bool sel = _crosshairSystem.reloadReactionMode == modeIdx;
        GUI.color = sel ? new Color(0.35f, 0.85f, 1f) : Color.white;
        if (GUILayout.Button(sel ? $"[{label}]" : label))
        {
            _crosshairSystem.reloadReactionMode = modeIdx;
        }
        GUI.color = Color.white;
    }

    private void DrawPresetButtons(int gunId)
    {
        GUILayout.BeginHorizontal();
        GUI.color = new Color(0.55f, 0.92f, 0.70f);
        if (GUILayout.Button("🎮 Ideal (Onerilen)"))
        {
            SetProfile(gunId, WeaponSwayProfile.CreateIdealForGun(gunId));
        }

        GUI.color = new Color(1f, 0.65f, 0.40f);
        if (GUILayout.Button("📹 Agir Bodycam"))
        {
            SetProfile(gunId, WeaponSwayProfile.CreateHeavyBodycamForGun(gunId));
        }

        GUI.color = new Color(0.55f, 0.75f, 1f);
        if (GUILayout.Button("⚡ Siki CoD"))
        {
            SetProfile(gunId, WeaponSwayProfile.CreateSnappyCoDForGun(gunId));
        }
        GUI.color = Color.white;
        GUILayout.EndHorizontal();
    }

    private void DrawBobPresetButtons(int gunId)
    {
        if (_cameraShake == null) return;

        GUILayout.BeginHorizontal();
        GUI.color = new Color(0.55f, 0.92f, 0.70f);
        if (GUILayout.Button("🎮 Dengeli (Onerilen)"))
        {
            if (_cameraShake.useGlobalLocomotionBob)
            {
                _cameraShake.globalBobProfili = CameraHeadBobProfile.CreateIdealGlobal();
                weaponStepDip = WeaponStepDipConfig.CreateDefault();
            }
            else
            {
                _cameraShake.SetBobProfile(gunId, CameraHeadBobProfile.CreateIdealForGun(gunId));
            }
        }

        GUI.color = new Color(1f, 0.65f, 0.40f);
        if (GUILayout.Button("📹 Bodycam"))
        {
            if (_cameraShake.useGlobalLocomotionBob)
            {
                CameraHeadBobProfile p = CameraHeadBobProfile.CreateIdealGlobal();
                p.overallMultiplier = 1.35f;
                p.bobDamping = 10f;
                p.walkRoll *= 1.45f;
                p.walkPitch *= 1.45f;
                p.sprintRoll *= 1.45f;
                p.sprintPitch *= 1.45f;
                _cameraShake.globalBobProfili = p;
                WeaponStepDipConfig w = WeaponStepDipConfig.CreateDefault();
                w.walkPitchDip *= 1.35f;
                w.runPitchDip *= 1.35f;
                w.walkRoll *= 1.35f;
                w.runRoll *= 1.35f;
                weaponStepDip = w;
            }
            else
            {
                _cameraShake.SetBobProfile(gunId, CameraHeadBobProfile.CreateCinematicForGun(gunId));
            }
        }

        GUI.color = new Color(0.55f, 0.75f, 1f);
        if (GUILayout.Button("⚡ Hafif Espor"))
        {
            if (_cameraShake.useGlobalLocomotionBob)
            {
                CameraHeadBobProfile p = CameraHeadBobProfile.CreateIdealGlobal();
                p.overallMultiplier = 0.55f;
                p.bobDamping = 18f;
                p.walkRoll *= 0.60f;
                p.walkPitch *= 0.60f;
                p.sprintRoll *= 0.60f;
                p.sprintPitch *= 0.60f;
                _cameraShake.globalBobProfili = p;
                WeaponStepDipConfig w = WeaponStepDipConfig.CreateDefault();
                w.walkPitchDip *= 0.55f;
                w.runPitchDip *= 0.55f;
                w.walkPosY *= 0.55f;
                w.runPosY *= 0.55f;
                w.walkRoll *= 0.55f;
                w.runRoll *= 0.55f;
                weaponStepDip = w;
            }
            else
            {
                _cameraShake.SetBobProfile(gunId, CameraHeadBobProfile.CreateSubtleForGun(gunId));
            }
        }
        GUI.color = Color.white;
        GUILayout.EndHorizontal();
    }

    private static void DrawCamBlendSlider(string label, ref float val, float min, float max)
    {
        DrawSlider(label, ref val, min, max, "F3", "s");
    }

    private static void DrawSlider(string label, ref float val, float min, float max, string format = "F2", string suffix = "")
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label($"{label}: {val.ToString(format)}{suffix}", GUILayout.Width(210));
        val = GUILayout.HorizontalSlider(val, min, max);
        GUILayout.EndHorizontal();
    }

    private static void DrawSliderWithTest(string label, ref float val, float min, float max, string btnLabel, Color btnColor, Action onTest, string format = "F2", string suffix = "", float btnWidth = 68f)
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label($"{label}: {val.ToString(format)}{suffix}", GUILayout.Width(210));
        val = GUILayout.HorizontalSlider(val, min, max);
        Color prev = GUI.color;
        GUI.color = btnColor;
        if (GUILayout.Button(btnLabel, GUILayout.Width(btnWidth), GUILayout.Height(20)))
        {
            onTest?.Invoke();
        }
        GUI.color = prev;
        GUILayout.EndHorizontal();
    }
}
