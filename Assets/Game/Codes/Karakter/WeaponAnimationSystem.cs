using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Animations;

public enum PlayerMovementState
{
    Idle = 0, // Hareketsiz duruş
    Walk = 1, // WASD ile yürüme / silah hazır (Double_Hand_Pistol_Sprint)
    Run = 2   // Shift + WASD ile hızlı koşu / depar (Double_Hand_Pistol_Run)
}

public enum WeaponLiveState
{
    Idle = 0,
    Walk = 1,
    Run = 2,
    Fire = 3,
    Reload = 4,
    Equip = 5
}

/// <summary>
/// Kod Tabanlı Silah ve Kol Animasyon Sistemi (Pure C# Playables API)
/// Mecanim AnimatorController'ın tüm kısıtlamalarını, gecikmelerini ve hatalarını aşar.
/// 
/// Özellikler:
/// 1. AnimatorController gerektirmez, doğrudan AnimationClip oynatır ve pürüzsüz harmanlar (Mixer).
/// 2. WASD basıldığı an Idle'ı ANINDA keser (sıfır gecikmeli Call of Duty tarzı geçiş).
/// 3. Ateş (Fire), Doldurma (Reload) ve Çekme (Equip) animasyonlarını anında tetikler ve kesebilir.
/// 4. Pompalı (Shotgun) için 3 aşamalı (Preparation -> Tek tek fişek doldurma loop -> Pompalama) sekansı destekler.
/// 5. Inspector veya kod üzerinden tüm klipleri otomatik bağlar.
/// </summary>
public class WeaponAnimationSystem : MonoBehaviour
{
    public static WeaponAnimationSystem Instance { get; private set; }

    [Header("=== HEDEF ANIMATOR ===")]
    [Tooltip("Kol modelinin üzerindeki Animator bileşeni (HandWithGloves)")]
    public Animator targetAnimator;

    [Header("=== TABANCA (PISTOL) KLİPLERİ ===")]
    public AnimationClip pistolIdle;
    [Tooltip("WASD basıldığında oynatılacak yürüme/sprint animasyonu")]
    public AnimationClip pistolWalk;
    [Tooltip("Shift + WASD basıldığında oynatılacak hızlı koşu/depar animasyonu")]
    public AnimationClip pistolRun;
    public AnimationClip pistolFire;
    public AnimationClip pistolReload;
    public AnimationClip pistolEquip;
    public AnimationClip pistolUnequip;

    [Header("=== POMPALI (SHOTGUN) KLİPLERİ ===")]
    public AnimationClip shotgunIdle;
    [Tooltip("WASD basıldığında oynatılacak Sprint/Yürüme animasyonu (Shotgun_Sprint_Fixed)")]
    public AnimationClip shotgunWalk;
    [Tooltip("Shift + WASD başlangıcında oynatılacak hazırlık animasyonu (Shotgun_Run_Prep_Fixed)")]
    public AnimationClip shotgunRunPrep;
    [Tooltip("Shift + WASD sırasında döngüde oynatılacak hızlı koşu animasyonu (Shotgun_Run_Fixed)")]
    public AnimationClip shotgunRun;
    [Tooltip("Shift + WASD bittiğinde oynatılacak çıkış animasyonu (Shotgun_Run_After_Fixed)")]
    public AnimationClip shotgunRunAfter;
    public AnimationClip shotgunFire;
    public AnimationClip shotgunEquip;
    public AnimationClip shotgunPrepBefore;
    public AnimationClip shotgunReloadInsert;
    public AnimationClip shotgunPrepAfter;

    [Header("=== TÜFEK (RIFLE / AK-74) KLİPLERİ ===")]
    public AnimationClip rifleIdle;
    [Tooltip("WASD basıldığında oynatılacak Sprint/Yürüme animasyonu (Rifle_Sprint_Fixed)")]
    public AnimationClip rifleWalk;
    [Tooltip("Shift + WASD başlangıcında oynatılacak hazırlık animasyonu (Rifle_Run_Prep_Fixed)")]
    public AnimationClip rifleRunPrep;
    [Tooltip("Shift + WASD sırasında döngüde oynatılacak hızlı koşu animasyonu (Rifle_Run_Fixed)")]
    public AnimationClip rifleRun;
    [Tooltip("Shift + WASD bittiğinde oynatılacak çıkış animasyonu (Rifle_Run_After_Fixed)")]
    public AnimationClip rifleRunAfter;
    public AnimationClip rifleFire;
    public AnimationClip rifleReload;
    public AnimationClip rifleEquip;

    [Header("=== SOL EL SIMETRIK 2 ELLI RELOAD KLIPLERI (GEMINI) ===")]
    public AnimationClip leftDoubleHandPistolReload;
    public AnimationClip leftDoubleHandRifleReload;
    public AnimationClip leftDoubleHandShotgunPrepBefore;
    public AnimationClip leftDoubleHandShotgunReloadInsert;
    public AnimationClip leftDoubleHandShotgunPrepAfter;

    private bool _isMirroredLeftTwoHandReload = false;
    private bool _holdingMirroredExitPose = false;

    [Header("=== GEÇİŞ VE YUMUŞATMA (SMOOTH CROSSFADE) ===")]
    [Tooltip("Hareketsizlik (Idle) duruşuna geçiş yumuşatma süresi (saniye)")]
    public float idleTransitionDuration = 0.18f;

    [Tooltip("Yürüme/Sprint (Walk) hazır pozisyonuna geçiş yumuşatma süresi (saniye)")]
    public float walkTransitionDuration = 0.18f;

    [Tooltip("Tabanca (Pistol) hızlı koşu hazırlık/geçiş süresi (saniye) - Hızlı ve çevik geçiş")]
    public float pistolRunTransitionDuration = 0.12f;

    [Tooltip("Hızlı Koşu (Run) depar pozisyonuna genel geçiş süresi (saniye)")]
    public float runTransitionDuration = 0.14f;

    [Tooltip("Ateş animasyonuna giriş yumuşatma süresi (saniye)")]
    public float fireFadeInDuration = 0.04f;

    [Tooltip("Ateş sonrası normale dönüş süresi (saniye)")]
    public float fireFadeOutDuration = 0.10f;

    [Tooltip("Şarjör değiştirme (Reload) giriş yumuşatma süresi (saniye)")]
    public float reloadFadeInDuration = 0.08f;

    [Tooltip("Şarjör değiştirme (Reload) çıkış yumuşatma süresi (saniye)")]
    public float reloadFadeOutDuration = 0.12f;

    [Tooltip("Silah çekme (Equip) giriş yumuşatma süresi (saniye)")]
    public float equipFadeInDuration = 0.06f;

    [Tooltip("Silah çekme (Equip) çıkış yumuşatma süresi (saniye)")]
    public float equipFadeOutDuration = 0.08f;

    [Tooltip("İki elli tabanca Equip sonrası Idle/Walk/Run geçiş yumuşatma süresi (saniye)")]
    [Range(0.04f, 0.40f)]
    public float pistolEquipFadeOutDuration = 0.16f;

    [Tooltip("Silah bırakma (Unequip) giriş yumuşatma süresi (saniye)")]
    public float unequipFadeInDuration = 0.04f;

    [Tooltip("Silah bırakma (Unequip) çıkış yumuşatma süresi (saniye)")]
    public float unequipFadeOutDuration = 0.05f;

    [Tooltip("Tabanca duruş (Idle) animasyonu hız çarpanı")]
    public float pistolIdleSpeed = 1.0f;

    [Tooltip("Tabanca yürüme/sprint (WASD) animasyonu hız çarpanı")]
    public float pistolWalkSpeed = 1.0f;

    [Tooltip("Tabanca hızlı koşu (Shift+WASD) animasyonu hız çarpanı")]
    public float pistolRunSpeed = 1.0f;

    [Tooltip("Tabanca ateş (Fire) animasyon hız çarpanı")]
    public float pistolAnimSpeed = 1.0f;

    [Tooltip("Tabanca şarjör doldurma (Reload) animasyon hız çarpanı (Örn: 0.28 = ~2.08 sn, 0.30 = ~1.94 sn)")]
    public float pistolReloadAnimSpeed = 0.28f;
    [Tooltip("Çift silah modunda sol el 2 elli tabanca reload animasyonu hız çarpanı")]
    public float leftTwoHandPistolReloadAnimSpeed = 0.35f;

    [Tooltip("Tabanca silah çekme (Equip) animasyonu hız çarpanı")]
    public float pistolEquipAnimSpeed = 1.0f;

    [Tooltip("Tabanca silah bırakma (Unequip) animasyonu hız çarpanı")]
    public float pistolUnequipAnimSpeed = 1.0f;

    [Tooltip("Tüfek (Rifle / AK-74) Idle duruş hız çarpanı")]
    public float rifleIdleSpeed = 1.0f;

    [Tooltip("Tüfek (Rifle / AK-74) Sprint/Yürüme (WASD) animasyonu hız çarpanı")]
    public float rifleWalkSpeed = 1.0f;

    [Tooltip("Tüfek (Rifle / AK-74) ateş animasyonu hız çarpanı (Kısa klibin her atışta net görünmesi için 0.65 önerilir)")]
    public float rifleFireAnimSpeed = 0.65f;

    [Tooltip("Tüfek koşu hazırlık (Preparation) hız çarpanı")]
    public float rifleRunPrepSpeed = 1.0f;

    [Tooltip("Tüfek koşu (Running loop) animasyonu hız çarpanı")]
    public float rifleRunSpeed = 1.0f;

    [Tooltip("Tüfek koşu çıkış (Running After) hız çarpanı")]
    public float rifleRunAfterSpeed = 1.0f;

    [Tooltip("Tüfek şarjör değiştirme (Reload) animasyonu hız çarpanı")]
    public float rifleReloadAnimSpeed = 1.0f;

    [Tooltip("Tüfek silah çekme (Equip) animasyonu hız çarpanı")]
    public float rifleEquipAnimSpeed = 1.0f;

    [Tooltip("Tüfek Prep <-> Running <-> After geçiş yumuşaklığı (saniye)")]
    [Range(0.01f, 0.30f)]
    public float rifleRunPhaseBlendDuration = 0.04f;

    [Header("=== POMPALI (SHOTGUN) ANİMASYON HIZLARI ===")]
    public float shotgunIdleSpeed = 1.0f;
    public float shotgunWalkSpeed = 1.0f;
    public float shotgunRunPrepSpeed = 1.0f;
    public float shotgunRunSpeed = 1.0f;
    public float shotgunRunAfterSpeed = 1.0f;
    [Range(0.01f, 0.30f)]
    public float shotgunRunPhaseBlendDuration = 0.04f;
    public float shotgunFireAnimSpeed = 1.0f;
    public float shotgunReloadPrepBeforeSpeed = 1.0f;
    public float shotgunReloadInsertSpeed = 1.0f;
    public float shotgunReloadPrepAfterSpeed = 1.0f;
    public float shotgunEquipAnimSpeed = 1.0f;

    [Serializable]
    public struct DualHandWeaponClips
    {
        public AnimationClip idle;
        public AnimationClip walk;
        public AnimationClip run;
        public AnimationClip runPrep;
        public AnimationClip runAfter;
        public AnimationClip fire;
        public AnimationClip reload;
        public AnimationClip equip;
        public AnimationClip unequip;
        public AnimationClip reloadPrepBefore;
        public AnimationClip reloadPrepAfter;

        public AnimationClip weaponIdle;
        public AnimationClip weaponWalk;
        public AnimationClip weaponRun;
        public AnimationClip weaponRunPrep;
        public AnimationClip weaponRunAfter;
        public AnimationClip weaponFire;
        public AnimationClip weaponReload;
        public AnimationClip weaponEquip;
        public AnimationClip weaponUnequip;
        public AnimationClip weaponReloadPrepBefore;
        public AnimationClip weaponReloadPrepAfter;
    }

    [Serializable]
    public class DualWieldWeaponSpeedConfig
    {
        public float idleSpeed = 1.0f;
        public float walkSpeed = 1.0f;
        public float runPrepSpeed = 1.0f;
        public float runSpeed = 1.0f;
        public float runAfterSpeed = 1.0f;
        [Range(0.01f, 0.30f)] public float runPhaseBlendDuration = 0.04f;
        public float fireAnimSpeed = 1.0f;
        public float reloadAnimSpeed = 1.0f;
        public float reloadBottomHoldDuration = 0.0f;
        public float equipAnimSpeed = 1.0f;
        public float unequipAnimSpeed = 1.0f;
    }

    public const float DualRightPistolReloadHoldStartNorm = 22f / 77f;
    public const float DualRightPistolReloadHoldEndNorm = 48f / 77f;
    public const float DualRightPistolReloadMovingRatio = (22f + (77f - 48f)) / 77f; // 51 / 77

    [Serializable]
    public class WeaponTransitionConfig
    {
        [Range(0.01f, 0.40f)] public float generalSmoothness = 0.14f;
        [Range(0.01f, 0.50f)] public float idleTransition = 0.18f;
        [Range(0.01f, 0.50f)] public float walkTransition = 0.18f;
        [Range(0.01f, 0.50f)] public float runTransition = 0.14f;
        [Range(0.00f, 0.25f)] public float fireFadeIn = 0.02f;
        [Range(0.00f, 0.40f)] public float fireFadeOut = 0.08f;
        [Range(0.00f, 0.30f)] public float reloadFadeIn = 0.08f;
        [Range(0.00f, 0.40f)] public float reloadFadeOut = 0.12f;
        public bool hasReloadStateTransitions = true;
        [Range(0.00f, 0.40f)] public float reloadFromIdleFadeIn = 0.08f;
        [Range(0.00f, 0.40f)] public float reloadFromWalkFadeIn = 0.10f;
        [Range(0.00f, 0.40f)] public float reloadFromRunFadeIn = 0.14f;
        [Range(0.00f, 0.40f)] public float reloadFromFireFadeIn = 0.08f;
        [Range(0.00f, 0.40f)] public float reloadToIdleFadeOut = 0.12f;
        [Range(0.00f, 0.40f)] public float reloadToWalkFadeOut = 0.14f;
        [Range(0.00f, 0.40f)] public float reloadToRunFadeOut = 0.14f;
        [Range(0.01f, 0.40f)] public float reloadInterruptFadeOut = 0.10f;
        [Range(0.00f, 0.30f)] public float equipFadeIn = 0.06f;
        [Range(0.00f, 0.45f)] public float equipFadeOut = 0.08f;
        [Range(0.00f, 0.30f)] public float unequipFadeIn = 0.04f;
        [Range(0.00f, 0.30f)] public float unequipFadeOut = 0.05f;
        [Range(0.01f, 0.30f)] public float interruptFadeOut = 0.06f;

        public WeaponTransitionConfig Clone() => (WeaponTransitionConfig)MemberwiseClone();

        public bool IsUninitializedZero()
        {
            return idleTransition <= 0.001f
                   && walkTransition <= 0.001f
                   && runTransition <= 0.001f
                   && interruptFadeOut <= 0.001f;
        }

        public void CopyFrom(WeaponTransitionConfig other)
        {
            if (other == null) return;
            generalSmoothness = other.generalSmoothness;
            idleTransition = other.idleTransition;
            walkTransition = other.walkTransition;
            runTransition = other.runTransition;
            fireFadeIn = other.fireFadeIn;
            fireFadeOut = other.fireFadeOut;
            reloadFadeIn = other.reloadFadeIn;
            reloadFadeOut = other.reloadFadeOut;
            hasReloadStateTransitions = other.hasReloadStateTransitions;
            reloadFromIdleFadeIn = other.reloadFromIdleFadeIn;
            reloadFromWalkFadeIn = other.reloadFromWalkFadeIn;
            reloadFromRunFadeIn = other.reloadFromRunFadeIn;
            reloadFromFireFadeIn = other.reloadFromFireFadeIn;
            reloadToIdleFadeOut = other.reloadToIdleFadeOut;
            reloadToWalkFadeOut = other.reloadToWalkFadeOut;
            reloadToRunFadeOut = other.reloadToRunFadeOut;
            reloadInterruptFadeOut = other.reloadInterruptFadeOut;
            equipFadeIn = other.equipFadeIn;
            equipFadeOut = other.equipFadeOut;
            unequipFadeIn = other.unequipFadeIn;
            unequipFadeOut = other.unequipFadeOut;
            interruptFadeOut = other.interruptFadeOut;
        }

        public float GetUnifiedSmoothness()
        {
            return generalSmoothness > 0.005f
                ? Mathf.Clamp(generalSmoothness, 0.01f, 0.40f)
                : Mathf.Clamp(idleTransition > 0.005f ? idleTransition : 0.14f, 0.01f, 0.40f);
        }

        public void ApplyUnifiedSmoothness(float value)
        {
            float v = Mathf.Clamp(value, 0.01f, 0.40f);
            generalSmoothness = v;
            idleTransition = v;
            walkTransition = v;
            runTransition = v;
            fireFadeIn = Mathf.Clamp(v * 0.20f, 0f, 0.04f);
            fireFadeOut = Mathf.Clamp(v * 0.65f, 0.01f, 0.35f);
            reloadFadeIn = v;
            reloadFadeOut = v;
            hasReloadStateTransitions = true;
            reloadFromIdleFadeIn = v;
            reloadFromWalkFadeIn = v;
            reloadFromRunFadeIn = v;
            reloadFromFireFadeIn = v;
            reloadToIdleFadeOut = v;
            reloadToWalkFadeOut = v;
            reloadToRunFadeOut = v;
            reloadInterruptFadeOut = Mathf.Max(0.01f, v * 0.85f);
            equipFadeIn = Mathf.Clamp(v * 0.50f, 0.01f, 0.25f);
            equipFadeOut = v;
            unequipFadeIn = Mathf.Clamp(v * 0.35f, 0.01f, 0.20f);
            unequipFadeOut = Mathf.Clamp(v * 0.45f, 0.01f, 0.20f);
            interruptFadeOut = Mathf.Max(0.01f, v * 0.60f);
        }

        public float GetReloadEntryFadeIn(bool wasFiring, PlayerMovementState moveState)
        {
            if (!hasReloadStateTransitions) return Mathf.Clamp(reloadFadeIn, 0f, 0.40f);
            if (wasFiring) return Mathf.Clamp(reloadFromFireFadeIn, 0f, 0.40f);
            if (moveState == PlayerMovementState.Run) return Mathf.Clamp(reloadFromRunFadeIn, 0f, 0.40f);
            if (moveState == PlayerMovementState.Walk) return Mathf.Clamp(reloadFromWalkFadeIn, 0f, 0.40f);
            return Mathf.Clamp(reloadFromIdleFadeIn, 0f, 0.40f);
        }

        public float GetReloadExitFadeOut(PlayerMovementState moveState)
        {
            if (!hasReloadStateTransitions) return Mathf.Clamp(reloadFadeOut, 0f, 0.40f);
            if (moveState == PlayerMovementState.Run) return Mathf.Clamp(reloadToRunFadeOut, 0f, 0.40f);
            if (moveState == PlayerMovementState.Walk) return Mathf.Clamp(reloadToWalkFadeOut, 0f, 0.40f);
            return Mathf.Clamp(reloadToIdleFadeOut, 0f, 0.40f);
        }

        public float GetReloadInterruptFadeOut(PlayerMovementState moveState)
        {
            if (!hasReloadStateTransitions) return Mathf.Clamp(interruptFadeOut, 0.01f, 0.40f);
            if (moveState == PlayerMovementState.Run) return Mathf.Clamp(reloadToRunFadeOut, 0.01f, 0.40f);
            return Mathf.Clamp(reloadInterruptFadeOut, 0.01f, 0.40f);
        }

        public static WeaponTransitionConfig CreateDefaultTwoHandPistol() => new WeaponTransitionConfig
        {
            idleTransition = 0.18f,
            walkTransition = 0.18f,
            runTransition = 0.12f,
            fireFadeIn = 0f,
            fireFadeOut = 0.015f,
            reloadFadeIn = 0.08f,
            reloadFadeOut = 0.12f,
            hasReloadStateTransitions = true,
            reloadFromIdleFadeIn = 0.08f,
            reloadFromWalkFadeIn = 0.10f,
            reloadFromRunFadeIn = 0.14f,
            reloadFromFireFadeIn = 0.08f,
            reloadToIdleFadeOut = 0.12f,
            reloadToWalkFadeOut = 0.14f,
            reloadToRunFadeOut = 0.14f,
            reloadInterruptFadeOut = 0.10f,
            equipFadeIn = 0.025f,
            equipFadeOut = 0.16f,
            unequipFadeIn = 0.04f,
            unequipFadeOut = 0.05f,
            interruptFadeOut = 0.06f
        };

        public static WeaponTransitionConfig CreateDefaultTwoHandShotgun() => new WeaponTransitionConfig
        {
            idleTransition = 0.18f,
            walkTransition = 0.18f,
            runTransition = 0.14f,
            fireFadeIn = 0.04f,
            fireFadeOut = 0.10f,
            reloadFadeIn = 0.02f,
            reloadFadeOut = 0.05f,
            hasReloadStateTransitions = true,
            reloadFromIdleFadeIn = 0.02f,
            reloadFromWalkFadeIn = 0.04f,
            reloadFromRunFadeIn = 0.08f,
            reloadFromFireFadeIn = 0.03f,
            reloadToIdleFadeOut = 0.05f,
            reloadToWalkFadeOut = 0.07f,
            reloadToRunFadeOut = 0.09f,
            reloadInterruptFadeOut = 0.08f,
            equipFadeIn = 0.06f,
            equipFadeOut = 0.08f,
            unequipFadeIn = 0.04f,
            unequipFadeOut = 0.05f,
            interruptFadeOut = 0.06f
        };

        public static WeaponTransitionConfig CreateDefaultTwoHandRifle() => new WeaponTransitionConfig
        {
            idleTransition = 0.18f,
            walkTransition = 0.18f,
            runTransition = 0.14f,
            fireFadeIn = 0f,
            fireFadeOut = 0.025f,
            reloadFadeIn = 0.08f,
            reloadFadeOut = 0.12f,
            hasReloadStateTransitions = true,
            reloadFromIdleFadeIn = 0.08f,
            reloadFromWalkFadeIn = 0.10f,
            reloadFromRunFadeIn = 0.14f,
            reloadFromFireFadeIn = 0.08f,
            reloadToIdleFadeOut = 0.12f,
            reloadToWalkFadeOut = 0.14f,
            reloadToRunFadeOut = 0.14f,
            reloadInterruptFadeOut = 0.10f,
            equipFadeIn = 0.06f,
            equipFadeOut = 0.08f,
            unequipFadeIn = 0.04f,
            unequipFadeOut = 0.05f,
            interruptFadeOut = 0.06f
        };

        public static WeaponTransitionConfig CreateDefaultDualPistol() => new WeaponTransitionConfig
        {
            idleTransition = 0.18f,
            walkTransition = 0.18f,
            runTransition = 0.14f,
            fireFadeIn = 0f,
            fireFadeOut = 0.012f,
            reloadFadeIn = 0.08f,
            reloadFadeOut = 0.12f,
            hasReloadStateTransitions = true,
            reloadFromIdleFadeIn = 0.08f,
            reloadFromWalkFadeIn = 0.10f,
            reloadFromRunFadeIn = 0.14f,
            reloadFromFireFadeIn = 0.08f,
            reloadToIdleFadeOut = 0.12f,
            reloadToWalkFadeOut = 0.14f,
            reloadToRunFadeOut = 0.14f,
            reloadInterruptFadeOut = 0.10f,
            equipFadeIn = 0.06f,
            equipFadeOut = 0.08f,
            unequipFadeIn = 0.04f,
            unequipFadeOut = 0.05f,
            interruptFadeOut = 0.06f
        };

        public static WeaponTransitionConfig CreateDefaultDualShotgun() => new WeaponTransitionConfig
        {
            idleTransition = 0.18f,
            walkTransition = 0.18f,
            runTransition = 0.14f,
            fireFadeIn = 0.04f,
            fireFadeOut = 0.10f,
            reloadFadeIn = 0.02f,
            reloadFadeOut = 0.05f,
            hasReloadStateTransitions = true,
            reloadFromIdleFadeIn = 0.02f,
            reloadFromWalkFadeIn = 0.04f,
            reloadFromRunFadeIn = 0.08f,
            reloadFromFireFadeIn = 0.03f,
            reloadToIdleFadeOut = 0.05f,
            reloadToWalkFadeOut = 0.07f,
            reloadToRunFadeOut = 0.09f,
            reloadInterruptFadeOut = 0.08f,
            equipFadeIn = 0.06f,
            equipFadeOut = 0.08f,
            unequipFadeIn = 0.04f,
            unequipFadeOut = 0.05f,
            interruptFadeOut = 0.06f
        };

        public static WeaponTransitionConfig CreateDefaultDualRifle() => new WeaponTransitionConfig
        {
            idleTransition = 0.18f,
            walkTransition = 0.18f,
            runTransition = 0.14f,
            fireFadeIn = 0f,
            fireFadeOut = 0.025f,
            reloadFadeIn = 0.08f,
            reloadFadeOut = 0.12f,
            hasReloadStateTransitions = true,
            reloadFromIdleFadeIn = 0.08f,
            reloadFromWalkFadeIn = 0.10f,
            reloadFromRunFadeIn = 0.14f,
            reloadFromFireFadeIn = 0.08f,
            reloadToIdleFadeOut = 0.12f,
            reloadToWalkFadeOut = 0.14f,
            reloadToRunFadeOut = 0.14f,
            reloadInterruptFadeOut = 0.10f,
            equipFadeIn = 0.06f,
            equipFadeOut = 0.08f,
            unequipFadeIn = 0.04f,
            unequipFadeOut = 0.05f,
            interruptFadeOut = 0.06f
        };

        public static WeaponTransitionConfig CreateDefaultFor(bool isDual, int weaponId)
        {
            if (isDual)
            {
                if (weaponId == 1) return CreateDefaultDualPistol();
                if (weaponId == 2) return CreateDefaultDualShotgun();
                return CreateDefaultDualRifle();
            }
            if (weaponId == 1) return CreateDefaultTwoHandPistol();
            if (weaponId == 2) return CreateDefaultTwoHandShotgun();
            return CreateDefaultTwoHandRifle();
        }
    }

    [Header("=== SİLAH BAZLI GEÇİŞ YUMUŞAKLIĞI (CROSSFADE) ===")]
    public WeaponTransitionConfig twoHandPistolTransitions = WeaponTransitionConfig.CreateDefaultTwoHandPistol();
    public WeaponTransitionConfig twoHandShotgunTransitions = WeaponTransitionConfig.CreateDefaultTwoHandShotgun();
    public WeaponTransitionConfig twoHandRifleTransitions = WeaponTransitionConfig.CreateDefaultTwoHandRifle();
    public WeaponTransitionConfig dualPistolTransitions = WeaponTransitionConfig.CreateDefaultDualPistol();
    public WeaponTransitionConfig dualShotgunTransitions = WeaponTransitionConfig.CreateDefaultDualShotgun();
    public WeaponTransitionConfig dualRifleTransitions = WeaponTransitionConfig.CreateDefaultDualRifle();

    public void EnsureTransitionConfigsInitialized()
    {
        if (twoHandPistolTransitions == null || twoHandPistolTransitions.IsUninitializedZero()) twoHandPistolTransitions = WeaponTransitionConfig.CreateDefaultTwoHandPistol();
        if (twoHandShotgunTransitions == null || twoHandShotgunTransitions.IsUninitializedZero()) twoHandShotgunTransitions = WeaponTransitionConfig.CreateDefaultTwoHandShotgun();
        if (twoHandRifleTransitions == null || twoHandRifleTransitions.IsUninitializedZero()) twoHandRifleTransitions = WeaponTransitionConfig.CreateDefaultTwoHandRifle();
        if (dualPistolTransitions == null || dualPistolTransitions.IsUninitializedZero()) dualPistolTransitions = WeaponTransitionConfig.CreateDefaultDualPistol();
        if (dualShotgunTransitions == null || dualShotgunTransitions.IsUninitializedZero()) dualShotgunTransitions = WeaponTransitionConfig.CreateDefaultDualShotgun();
        if (dualRifleTransitions == null || dualRifleTransitions.IsUninitializedZero()) dualRifleTransitions = WeaponTransitionConfig.CreateDefaultDualRifle();
    }

    public WeaponTransitionConfig GetTransitionConfig(bool isDual, int weaponId)
    {
        EnsureTransitionConfigsInitialized();
        if (isDual)
        {
            if (weaponId == 1) return dualPistolTransitions;
            if (weaponId == 2) return dualShotgunTransitions;
            return dualRifleTransitions;
        }
        if (weaponId == 1) return twoHandPistolTransitions;
        if (weaponId == 2) return twoHandShotgunTransitions;
        return twoHandRifleTransitions;
    }

    [Header("=== ÇİFT SİLAH (DUAL WIELD) TEK EL KLİPLERİ ===")]
    public DualHandWeaponClips leftPistolClips;
    public DualHandWeaponClips leftShotgunClips;
    public DualHandWeaponClips leftRifleClips;
    public DualHandWeaponClips rightPistolClips;
    public DualHandWeaponClips rightShotgunClips;
    public DualHandWeaponClips rightRifleClips;

    [Range(0.04f, 0.40f)]
    public float dualWieldBlendDuration = 0.14f;
    [Tooltip("Çift el reload sırasında diğer silahı indirme (Unequip) ekstra hız çarpanı")]
    [Range(0.50f, 4.00f)]
    public float dualReloadUnequipSpeedMultiplier = 1.65f;
    [Tooltip("Çift el reload sonrası diğer silahı geri kaldırma (Equip) ekstra hız çarpanı")]
    [Range(0.50f, 4.00f)]
    public float dualReloadEquipSpeedMultiplier = 1.65f;
    [Tooltip("Çift el reload'da 2 elli moda giriş/çıkış animasyon harmanlama süresi (saniye)")]
    [Range(0.02f, 0.30f)]
    public float dualReloadModeBlendDuration = 0.09f;

    [Header("=== ÇİFT SİLAH (DUAL WIELD) BAĞIMSIZ HIZ AYARLARI ===")]
    public bool enableIndependentDualWeaponClips = true;
    [Tooltip("Çift silah (Dual Wield) modunda AK-47 aktifken el/kol (Armature) meshlerini görünmez yapar")]
    public bool hideArmsInDualRifle = false;
    [Range(0.50f, 2.00f)] public float dualRightHandSpeedMultiplier = 1.0f;
    [Range(0.50f, 2.00f)] public float dualLeftHandSpeedMultiplier = 1.0f;
    public DualWieldWeaponSpeedConfig dualPistolSpeeds = new DualWieldWeaponSpeedConfig { reloadBottomHoldDuration = 0.55f };
    public DualWieldWeaponSpeedConfig dualShotgunSpeeds = new DualWieldWeaponSpeedConfig();
    public DualWieldWeaponSpeedConfig dualRifleSpeeds = new DualWieldWeaponSpeedConfig { fireAnimSpeed = 0.65f };

    private enum RunTransitionPhase
    {
        None = 0,
        Prep = 1,
        Running = 2,
        After = 3
    }

    private sealed class DualHandChannel
    {
        public bool isLeftHand;
        public int weaponId = 1;
        public AnimationMixerPlayable rootMixer;
        public AnimationMixerPlayable movementMixer;
        public AnimationClipPlayable idlePlayable;
        public AnimationClipPlayable walkPlayable;
        public AnimationClipPlayable runPlayable;
        public AnimationClipPlayable runPrepPlayable;
        public AnimationClipPlayable runAfterPlayable;
        public AnimationClipPlayable actionPlayable;

        public RunTransitionPhase runPhase = RunTransitionPhase.None;
        public float runPrepLength = 0f;
        public float runAfterLength = 0f;

        public float targetIdle = 1f, targetWalk = 0f, targetRun = 0f, targetPrep = 0f, targetAfter = 0f;
        public float currIdle = 1f, currWalk = 0f, currRun = 0f, currPrep = 0f, currAfter = 0f;
        public float velIdle = 0f, velWalk = 0f, velRun = 0f, velPrep = 0f, velAfter = 0f;

        public Coroutine actionCoroutine;
        public Coroutine fadeOutCoroutine;
        public bool isActionPlaying;
        public WeaponLiveState activeActionState = WeaponLiveState.Idle;
        public bool isShotgunFiring;
        public bool isPistolEquipping;

        // Çift el silahlarının el kemiğinden bağımsız kendi .blend animasyonunu oynatan Playable kanalı
        public GameObject weaponRigGo;
        public Animator weaponAnimator;
        public AnimationPlayableOutput weaponOutput;
        public AnimationMixerPlayable weaponRootMixer;
        public AnimationMixerPlayable weaponMovementMixer;
        public AnimationClipPlayable weaponIdlePlayable;
        public AnimationClipPlayable weaponWalkPlayable;
        public AnimationClipPlayable weaponRunPlayable;
        public AnimationClipPlayable weaponRunPrepPlayable;
        public AnimationClipPlayable weaponRunAfterPlayable;
        public AnimationClipPlayable weaponActionPlayable;
        public GameObject attachedWeaponGo;
        public bool hasAnimatedWeapon;
        public bool hasAppliedWeaponOffset;
        public Vector3 lastAnimLocalPos;
        public Quaternion lastAnimLocalRot;
    }

    private sealed class WeaponRestCache
    {
        public GameObject weaponGo;
        public bool hasDualRigMetrics;
        public Vector3 dualLocalScale;
        public Vector3 attachSocketPos;
        public Vector3 attachSocketRot;
        public Vector3 attachSocketScale;
        public Matrix4x4 attachHandToRigMatrix;
        public Transform[] childTransforms;
        public Vector3[] childLocalPos;
        public Quaternion[] childLocalRot;
        public Vector3[] childLocalScale;
    }

    // Playable Graph Altyapısı
    private PlayableGraph _graph;
    private AnimationLayerMixerPlayable _layerMixer;
    private AnimationMixerPlayable _rootMixer;
    private AnimationMixerPlayable _movementMixer;
    private AnimationClipPlayable _idlePlayable;
    private AnimationClipPlayable _walkPlayable;
    private AnimationClipPlayable _runPlayable;
    private AnimationClipPlayable _runPrepPlayable;
    private AnimationClipPlayable _runAfterPlayable;
    private AnimationClipPlayable _actionPlayable;

    private readonly DualHandChannel _dualRightHand = new DualHandChannel { isLeftHand = false };
    private readonly DualHandChannel _dualLeftHand = new DualHandChannel { isLeftHand = true };
    private readonly GameObject[] _rightWeapons = new GameObject[4];
    private readonly GameObject[] _leftWeapons = new GameObject[4];
    private readonly Dictionary<GameObject, WeaponRestCache> _weaponRestCaches = new Dictionary<GameObject, WeaponRestCache>(8);
    private readonly List<SkinnedMeshRenderer> _armMeshRenderers = new List<SkinnedMeshRenderer>(4);
    private AvatarMask _rightArmMask;
    private AvatarMask _leftArmMask;
    private bool _isDualWieldMode = false;
    private float _dualBlend = 0f;
    private float _targetDualBlend = 0f;
    private float _dualBlendDurationOverride = -1f;
    private int _dualRightWeaponID = 1;
    private int _dualLeftWeaponID = 1;

    public bool IsDualWieldActive => _isDualWieldMode;
    public int DualRightWeaponID => _dualRightWeaponID;
    public int DualLeftWeaponID => _dualLeftWeaponID;

    public void RegisterDualWeaponObjects(
        GameObject rightPistol,
        GameObject rightShotgun,
        GameObject rightRifle,
        GameObject leftPistol,
        GameObject leftShotgun,
        GameObject leftRifle)
    {
        _rightWeapons[1] = rightPistol;
        _rightWeapons[2] = rightShotgun;
        _rightWeapons[3] = rightRifle;

        _leftWeapons[1] = leftPistol;
        _leftWeapons[2] = leftShotgun;
        _leftWeapons[3] = leftRifle;

        GetOrCaptureWeaponRestCache(rightPistol, null);
        GetOrCaptureWeaponRestCache(rightShotgun, null);
        GetOrCaptureWeaponRestCache(rightRifle, null);
    }

    public bool IsTwoHandedPistolSlideClipActive => !_isDualWieldMode && _currentWeaponID == 1 && pistolFire != null;
    public bool IsTwoHandShotgunFiring => !_isDualWieldMode && _isTwoHandShotgunFiring && _isActionPlaying;
    public bool IsTwoHandPistolEquipping => !_isDualWieldMode && _isTwoHandPistolEquipping && _isActionPlaying;
    public bool IsTwoHandPistolUnequipping => !_isDualWieldMode && _isTwoHandPistolUnequipping && _isActionPlaying;
    public bool IsTwoHandActionLocked => IsTwoHandShotgunFiring || IsTwoHandPistolEquipping || IsTwoHandPistolUnequipping;

    public bool IsDualShotgunFiring(bool isLeftHand)
    {
        if (!_isDualWieldMode) return false;
        DualHandChannel ch = isLeftHand ? _dualLeftHand : _dualRightHand;
        return ch.isShotgunFiring && ch.isActionPlaying;
    }

    public bool IsDualPistolEquipping(bool isLeftHand)
    {
        if (!_isDualWieldMode) return false;
        DualHandChannel ch = isLeftHand ? _dualLeftHand : _dualRightHand;
        return ch.isPistolEquipping && ch.isActionPlaying;
    }

    public bool IsDualHandActionLocked(bool isLeftHand) => IsDualShotgunFiring(isLeftHand) || IsDualPistolEquipping(isLeftHand);

    public bool IsShotgunFiring(bool isLeftHand)
    {
        return _isDualWieldMode ? IsDualShotgunFiring(isLeftHand) : IsTwoHandShotgunFiring;
    }

    public bool IsHandActionLocked(bool isLeftHand) => _isDualWieldMode ? IsDualHandActionLocked(isLeftHand) : IsTwoHandActionLocked;

    public bool IsAnyShotgunFiring => _isDualWieldMode
        ? (IsDualShotgunFiring(false) || IsDualShotgunFiring(true))
        : IsTwoHandShotgunFiring;

    public bool IsAnyHandActionLocked => _isDualWieldMode
        ? (IsDualHandActionLocked(false) || IsDualHandActionLocked(true))
        : IsTwoHandActionLocked;

    public bool IsDualWeaponAnimated(bool isLeftHand)
    {
        if (!_isDualWieldMode) return false;
        return isLeftHand ? _dualLeftHand.hasAnimatedWeapon : _dualRightHand.hasAnimatedWeapon;
    }

    public DualWieldWeaponSpeedConfig GetDualWeaponSpeeds(int weaponId)
    {
        if (weaponId == 1)
        {
            if (dualPistolSpeeds == null) dualPistolSpeeds = new DualWieldWeaponSpeedConfig { reloadBottomHoldDuration = 0.55f };
            return dualPistolSpeeds;
        }
        if (weaponId == 2)
        {
            if (dualShotgunSpeeds == null) dualShotgunSpeeds = new DualWieldWeaponSpeedConfig();
            return dualShotgunSpeeds;
        }
        if (dualRifleSpeeds == null) dualRifleSpeeds = new DualWieldWeaponSpeedConfig { fireAnimSpeed = 0.65f };
        return dualRifleSpeeds;
    }

    private float GetDualHandSpeedMultiplier(bool isLeftHand)
    {
        return Mathf.Clamp(isLeftHand ? dualLeftHandSpeedMultiplier : dualRightHandSpeedMultiplier, 0.25f, 3.0f);
    }

    public void SetIndependentDualWeaponClipsEnabled(bool enabled)
    {
        enableIndependentDualWeaponClips = enabled;
        if (_isDualWieldMode && _graph.IsValid())
        {
            AttachDualWeapon(_dualRightHand, _dualRightWeaponID);
            AttachDualWeapon(_dualLeftHand, _dualLeftWeaponID);
        }
    }

    public void SetHideArmsInDualRifle(bool hide)
    {
        hideArmsInDualRifle = hide;
        UpdateArmMeshVisibility();
    }

    private void CacheArmMeshRenderers()
    {
        _armMeshRenderers.Clear();
        if (targetAnimator == null) return;

        SkinnedMeshRenderer[] renderers = targetAnimator.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            SkinnedMeshRenderer r = renderers[i];
            if (r != null && r.GetComponentInParent<FPSWeaponSocket>() == null)
            {
                _armMeshRenderers.Add(r);
            }
        }
    }

    private void UpdateArmMeshVisibility()
    {
        if (_armMeshRenderers.Count == 0)
        {
            CacheArmMeshRenderers();
        }

        bool shouldHide = hideArmsInDualRifle && _isDualWieldMode && (_dualRightWeaponID == 3 || _dualLeftWeaponID == 3);
        for (int i = 0; i < _armMeshRenderers.Count; i++)
        {
            SkinnedMeshRenderer r = _armMeshRenderers[i];
            if (r != null)
            {
                r.enabled = !shouldHide;
            }
        }
    }

    public float GetDualClipLength(bool isLeftHand, int weaponId, string slotName)
    {
        DualHandWeaponClips clips = GetDualClips(weaponId, isLeftHand);
        AnimationClip clip = null;
        switch (slotName)
        {
            case "fire": clip = clips.fire; break;
            case "reload": clip = clips.reload; break;
            case "equip": clip = clips.equip; break;
            case "runPrep": clip = clips.runPrep; break;
            case "runAfter": clip = clips.runAfter; break;
            case "reloadPrepBefore": clip = clips.reloadPrepBefore; break;
            case "reloadPrepAfter": clip = clips.reloadPrepAfter; break;
        }
        return clip != null ? clip.length : 0.5f;
    }

    public string GetDualDebugStatusLabel()
    {
        string modeLabel = _isDualWieldMode ? "AKTİF" : "2 Ellide (Hazır)";
        string rName = _dualRightWeaponID == 1 ? "Tabanca" : (_dualRightWeaponID == 2 ? "Pompalı" : "AK-74");
        string lName = _dualLeftWeaponID == 1 ? "Tabanca" : (_dualLeftWeaponID == 2 ? "Pompalı" : "AK-74");
        string rMode = _dualRightHand.hasAnimatedWeapon ? "Anim" : "Soket";
        string lMode = _dualLeftHand.hasAnimatedWeapon ? "Anim" : "Soket";
        return $"{modeLabel} | Sol: {lName}({lMode}) | Sağ: {rName}({rMode})";
    }

    public void PlayDualEquip(bool isLeftHand)
    {
        if (!_isDualWieldMode || !_graph.IsValid()) return;
        PlayDualHandEquip(isLeftHand ? _dualLeftHand : _dualRightHand);
    }

    public void PlayDualShotgunPrep(bool isLeftHand, bool isAfter)
    {
        if (!_isDualWieldMode || !_graph.IsValid()) return;
        DualHandChannel ch = isLeftHand ? _dualLeftHand : _dualRightHand;
        DualHandWeaponClips clips = GetDualClips(2, isLeftHand);
        AnimationClip clip = isAfter
            ? (clips.reloadPrepAfter != null ? clips.reloadPrepAfter : clips.reloadPrepBefore)
            : (clips.reloadPrepBefore != null ? clips.reloadPrepBefore : clips.reloadPrepAfter);
        AnimationClip wClip = isAfter
            ? (clips.weaponReloadPrepAfter != null ? clips.weaponReloadPrepAfter : clips.weaponReloadPrepBefore)
            : (clips.weaponReloadPrepBefore != null ? clips.weaponReloadPrepBefore : clips.weaponReloadPrepAfter);
        if (clip == null) return;

        float spd = Mathf.Max(0.1f, GetDualWeaponSpeeds(2).reloadAnimSpeed * GetDualHandSpeedMultiplier(isLeftHand));
        PlayDualHandAction(ch, clip, wClip, spd, 0.03f, 0.06f, null, actionState: WeaponLiveState.Reload);
    }

    private int _currentWeaponID = 1; // 1: Pistol, 2: Shotgun, 3: Rifle
    private PlayerMovementState _currentMovementState = PlayerMovementState.Idle;
    private RunTransitionPhase _runPhase = RunTransitionPhase.None;
    private float _runPrepClipLength = 0f;
    private float _runAfterClipLength = 0f;

    // Hareket Ağırlıkları (Crossfade)
    private float _targetWeightIdle = 1f;
    private float _targetWeightWalk = 0f;
    private float _targetWeightRun = 0f;
    private float _targetWeightRunPrep = 0f;
    private float _targetWeightRunAfter = 0f;

    private float _currentWeightIdle = 1f;
    private float _currentWeightWalk = 0f;
    private float _currentWeightRun = 0f;
    private float _currentWeightRunPrep = 0f;
    private float _currentWeightRunAfter = 0f;

    // SmoothDamp hız takip değişkenleri (Doğal ivmelenme ve yavaşlama için)
    private float _velWeightIdle = 0f;
    private float _velWeightWalk = 0f;
    private float _velWeightRun = 0f;
    private float _velWeightRunPrep = 0f;
    private float _velWeightRunAfter = 0f;

    private Coroutine _actionCoroutine = null;
    private Coroutine _fadeOutCoroutine = null;
    private bool _isActionPlaying = false;
    private WeaponLiveState _activeActionState = WeaponLiveState.Idle;
    private bool _isTwoHandShotgunFiring = false;
    private bool _isTwoHandPistolEquipping = false;
    private bool _isTwoHandPistolUnequipping = false;

    void Awake()
    {
        if (Instance == null) Instance = this;

        EnsureTransitionConfigsInitialized();
        FindTargetAnimator();
        AutoLoadClipsIfNull();
    }

    void Start()
    {
        InitGraph();
        SetWeapon(_currentWeaponID, playEquip: false);
    }

    void OnEnable()
    {
        if (!_graph.IsValid() && targetAnimator != null)
        {
            InitGraph();
            SetWeapon(_currentWeaponID, playEquip: false);
        }
    }

    void OnDisable()
    {
        _isActionPlaying = false;
        _activeActionState = WeaponLiveState.Idle;
        _isTwoHandShotgunFiring = false;
        _isTwoHandPistolEquipping = false;
        _isTwoHandPistolUnequipping = false;
        _holdingMirroredExitPose = false;
        _isMirroredLeftTwoHandReload = false;
        _actionCoroutine = null;
        _fadeOutCoroutine = null;

        _dualRightHand.isActionPlaying = false;
        _dualRightHand.activeActionState = WeaponLiveState.Idle;
        _dualRightHand.isShotgunFiring = false;
        _dualRightHand.isPistolEquipping = false;
        _dualRightHand.actionCoroutine = null;
        _dualRightHand.fadeOutCoroutine = null;

        _dualLeftHand.isActionPlaying = false;
        _dualLeftHand.activeActionState = WeaponLiveState.Idle;
        _dualLeftHand.isShotgunFiring = false;
        _dualLeftHand.isPistolEquipping = false;
        _dualLeftHand.actionCoroutine = null;
        _dualLeftHand.fadeOutCoroutine = null;

        if (_graph.IsValid())
        {
            _graph.Stop();
        }
    }

    void OnDestroy()
    {
        for (int i = 0; i < _armMeshRenderers.Count; i++)
        {
            SkinnedMeshRenderer r = _armMeshRenderers[i];
            if (r != null)
            {
                r.enabled = true;
            }
        }
        if (_graph.IsValid())
        {
            DetachDualWeapon(_dualRightHand);
            DetachDualWeapon(_dualLeftHand);
            _graph.Destroy();
        }
        DestroyDualMasks();
    }

    private void DestroyDualMasks()
    {
        if (_rightArmMask != null)
        {
            Destroy(_rightArmMask);
            _rightArmMask = null;
        }
        if (_leftArmMask != null)
        {
            Destroy(_leftArmMask);
            _leftArmMask = null;
        }
    }

    /// <summary>
    /// Kol objesindeki Animator'ı bulur ve Mecanim controller'ını sıfırlar.
    /// </summary>
    public void FindTargetAnimator()
    {
        if (targetAnimator == null)
        {
            targetAnimator = GetComponentInChildren<Animator>(true);
        }

        if (targetAnimator == null)
        {
            GameObject armsGo = GameObject.Find("HandWithGloves");
            if (armsGo != null) targetAnimator = armsGo.GetComponent<Animator>();
        }

        if (targetAnimator != null)
        {
            // Mecanim state machine ve controller'ı devre dışı bırakıyoruz ki arka planda çakışma ve uyarı vermesin
            targetAnimator.runtimeAnimatorController = null;
        }
    }

    /// <summary>
    /// PlayableGraph altyapısını kurar.
    /// Root Mixer (2 Port):
    ///   Port 0 -> Movement Mixer (0: Idle, 1: Walk, 2: Run, 3: RunPrep, 4: RunAfter)
    ///   Port 1 -> Action Playable (Fire, Reload, Equip vb.)
    /// </summary>
    private void InitGraph()
    {
        FindTargetAnimator();
        CacheArmMeshRenderers();
        UpdateArmMeshVisibility();
        if (targetAnimator == null)
        {
            Debug.LogWarning("[WeaponAnimationSystem] targetAnimator bulunamadı!");
            return;
        }

        if (_graph.IsValid())
        {
            DetachDualWeapon(_dualRightHand);
            DetachDualWeapon(_dualLeftHand);
            _graph.Destroy();
        }
        DestroyDualMasks();

        _graph = PlayableGraph.Create("WeaponAnimationSystemGraph");
        _graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);

        var output = AnimationPlayableOutput.Create(_graph, "WeaponAnimationOutput", targetAnimator);

        _layerMixer = AnimationLayerMixerPlayable.Create(_graph, 3);
        output.SetSourcePlayable(_layerMixer);

        // Katman 0: Tekli (2 elli) ana mikser — mevcut sistemle %100 aynı
        _rootMixer = AnimationMixerPlayable.Create(_graph, 2);
        _movementMixer = AnimationMixerPlayable.Create(_graph, 5);
        _graph.Connect(_movementMixer, 0, _rootMixer, 0);
        _rootMixer.SetInputWeight(0, 1.0f);
        _rootMixer.SetInputWeight(1, 0.0f);
        _graph.Connect(_rootMixer, 0, _layerMixer, 0);
        _layerMixer.SetInputWeight(0, 1.0f);

        // Katman 1 (Sağ El) ve Katman 2 (Sol El): Dual-Wield bağımsız katmanları
        BuildGenericArmMasks(targetAnimator.transform);

        InitDualChannel(_dualRightHand, 1, _rightArmMask);
        InitDualChannel(_dualLeftHand, 2, _leftArmMask);

        _dualBlend = _isDualWieldMode ? 1f : 0f;
        _targetDualBlend = _dualBlend;
        _layerMixer.SetInputWeight(1, _dualBlend);
        _layerMixer.SetInputWeight(2, _dualBlend);

        _graph.Play();
    }

    private void InitDualChannel(DualHandChannel ch, uint layerIndex, AvatarMask mask)
    {
        ch.rootMixer = AnimationMixerPlayable.Create(_graph, 2);
        ch.movementMixer = AnimationMixerPlayable.Create(_graph, 5);
        _graph.Connect(ch.movementMixer, 0, ch.rootMixer, 0);
        ch.rootMixer.SetInputWeight(0, 1.0f);
        ch.rootMixer.SetInputWeight(1, 0.0f);

        _graph.Connect(ch.rootMixer, 0, _layerMixer, (int)layerIndex);
        _layerMixer.SetLayerAdditive(layerIndex, false);
        if (mask != null)
        {
            _layerMixer.SetLayerMaskFromAvatarMask(layerIndex, mask);
        }
        _layerMixer.SetInputWeight((int)layerIndex, 0.0f);

        EnsureDualWeaponRig(ch);
        ch.weaponRootMixer = AnimationMixerPlayable.Create(_graph, 2);
        ch.weaponMovementMixer = AnimationMixerPlayable.Create(_graph, 5);
        _graph.Connect(ch.weaponMovementMixer, 0, ch.weaponRootMixer, 0);
        ch.weaponRootMixer.SetInputWeight(0, 1.0f);
        ch.weaponRootMixer.SetInputWeight(1, 0.0f);

        string outName = ch.isLeftHand ? "DualLeftWeaponOutput" : "DualRightWeaponOutput";
        ch.weaponOutput = AnimationPlayableOutput.Create(_graph, outName, ch.weaponAnimator);
        ch.weaponOutput.SetSourcePlayable(ch.weaponRootMixer);
        ch.weaponOutput.SetTarget(null);
    }

    private void EnsureDualWeaponRig(DualHandChannel ch)
    {
        if (targetAnimator == null) return;
        string rigName = ch.isLeftHand ? "_DualLeftWeaponRig" : "_DualRightWeaponRig";
        Transform parentTr = targetAnimator.transform;
        Transform existing = parentTr.Find(rigName);

        if (existing == null)
        {
            GameObject rigGo = new GameObject(rigName);
            rigGo.transform.SetParent(parentTr, false);
            rigGo.transform.localPosition = Vector3.zero;
            rigGo.transform.localRotation = Quaternion.identity;
            rigGo.transform.localScale = Vector3.one;
            ch.weaponRigGo = rigGo;
        }
        else
        {
            ch.weaponRigGo = existing.gameObject;
            ch.weaponRigGo.transform.localPosition = Vector3.zero;
            ch.weaponRigGo.transform.localRotation = Quaternion.identity;
            ch.weaponRigGo.transform.localScale = Vector3.one;
        }

        ch.weaponAnimator = ch.weaponRigGo.GetComponent<Animator>();
        if (ch.weaponAnimator == null)
        {
            ch.weaponAnimator = ch.weaponRigGo.AddComponent<Animator>();
        }
        ch.weaponAnimator.runtimeAnimatorController = null;
        ch.weaponAnimator.applyRootMotion = false;
        ch.weaponAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        ch.weaponAnimator.enabled = false;
    }

    private void BuildGenericArmMasks(Transform animatorRoot)
    {
        _rightArmMask = new AvatarMask();
        _leftArmMask = new AvatarMask();
        if (animatorRoot == null) return;

        List<string> paths = new List<string>(96);
        CollectArmatureMaskPaths(animatorRoot, animatorRoot, paths);

        _rightArmMask.transformCount = paths.Count;
        _leftArmMask.transformCount = paths.Count;

        for (int i = 0; i < paths.Count; i++)
        {
            string p = paths[i];
            bool isLeftArm = p.Contains("shoulder_L.L");
            bool isRightArm = p.Contains("shoulder_L.R");

            // İkili modda Katman 0 gövdeyi (Armature/pose_controller/body) ve kök pozunu korur;
            // Katman 1 yalnızca Sağ Kolu, Katman 2 yalnızca Sol Kolu sürer.
            bool rightActive = isRightArm && !isLeftArm;
            bool leftActive = isLeftArm && !isRightArm;

            _rightArmMask.SetTransformPath(i, p);
            _rightArmMask.SetTransformActive(i, rightActive);

            _leftArmMask.SetTransformPath(i, p);
            _leftArmMask.SetTransformActive(i, leftActive);
        }
    }

    private static void CollectArmatureMaskPaths(Transform current, Transform root, List<string> outPaths)
    {
        if (current == null) return;

        // Silah modellerinin alt hiyerarşisini ve Dual Weapon Rig'leri maske dışına al (sadece Armature kemikleri)
        if (current != root && (current.GetComponent<FPSWeaponSocket>() != null || current.name == "_DualRightWeaponRig" || current.name == "_DualLeftWeaponRig"))
            return;

        if (current == root)
        {
            outPaths.Add(string.Empty);
        }
        else
        {
            string rel = current.name;
            Transform cur = current.parent;
            while (cur != null && cur != root)
            {
                rel = cur.name + "/" + rel;
                cur = cur.parent;
            }
            if (rel.StartsWith("Armature", StringComparison.Ordinal))
            {
                outPaths.Add(rel);
            }
        }

        for (int i = 0; i < current.childCount; i++)
        {
            CollectArmatureMaskPaths(current.GetChild(i), root, outPaths);
        }
    }

    private bool HasRunStageClips =>
        (_currentWeaponID == 2 || _currentWeaponID == 3)
        && _runPrepPlayable.IsValid()
        && _runAfterPlayable.IsValid()
        && _runPrepClipLength > 0.01f
        && _runAfterClipLength > 0.01f;

    private float ActiveRunPrepSpeed => _currentWeaponID == 2
        ? Mathf.Max(0.05f, shotgunRunPrepSpeed)
        : Mathf.Max(0.05f, rifleRunPrepSpeed);

    private float ActiveRunAfterSpeed => _currentWeaponID == 2
        ? Mathf.Max(0.05f, shotgunRunAfterSpeed)
        : Mathf.Max(0.05f, rifleRunAfterSpeed);

    private float ActiveRunPhaseBlend => _currentWeaponID == 2
        ? Mathf.Clamp(shotgunRunPhaseBlendDuration, 0.01f, 0.30f)
        : Mathf.Clamp(rifleRunPhaseBlendDuration, 0.01f, 0.30f);

    public float LocomotionTempoScale { get; set; } = 1f;

    private void ApplyMovementClipSpeeds(float idle, float walk, float run, float prep, float after)
    {
        float tempo = Mathf.Clamp(LocomotionTempoScale, 0.30f, 1.35f);
        if (_idlePlayable.IsValid())     _idlePlayable.SetSpeed(Mathf.Max(0.05f, idle));
        if (_walkPlayable.IsValid())     _walkPlayable.SetSpeed(Mathf.Max(0.05f, walk * tempo));
        if (_runPlayable.IsValid())      _runPlayable.SetSpeed(Mathf.Max(0.05f, run * tempo));
        if (_runPrepPlayable.IsValid())  _runPrepPlayable.SetSpeed(Mathf.Max(0.05f, prep));
        if (_runAfterPlayable.IsValid()) _runAfterPlayable.SetSpeed(Mathf.Max(0.05f, after));
    }

    void Update()
    {
        RestoreDualWeaponPreOffsetPose(_dualRightHand);
        RestoreDualWeaponPreOffsetPose(_dualLeftHand);

        if (!_graph.IsValid() || !_movementMixer.IsValid()) return;

        // Hareket kliplerine canlı oynatma hızlarını uygula
        if (_currentWeaponID == 3)
        {
            ApplyMovementClipSpeeds(rifleIdleSpeed, rifleWalkSpeed, rifleRunSpeed, rifleRunPrepSpeed, rifleRunAfterSpeed);
        }
        else if (_currentWeaponID == 2)
        {
            ApplyMovementClipSpeeds(shotgunIdleSpeed, shotgunWalkSpeed, shotgunRunSpeed, shotgunRunPrepSpeed, shotgunRunAfterSpeed);
        }
        else
        {
            ApplyMovementClipSpeeds(pistolIdleSpeed, pistolWalkSpeed, pistolRunSpeed, 1.0f, 1.0f);
        }

        // 3 aşamalı koşu (Prep -> Running -> After) otomatik faz geçişleri
        if (HasRunStageClips)
        {
            if (_runPhase == RunTransitionPhase.Prep)
            {
                float prepSpeed = Mathf.Max(0.1f, ActiveRunPrepSpeed);
                float lead = Mathf.Clamp(0.02f * prepSpeed, 0.005f, _runPrepClipLength * 0.25f);
                if (_runPrepPlayable.GetTime() >= _runPrepClipLength - lead)
                {
                    _runPhase = RunTransitionPhase.Running;
                    if (_runPlayable.IsValid()) _runPlayable.SetTime(0);
                    SyncMovementTargetWeights();
                }
            }
            else if (_runPhase == RunTransitionPhase.After)
            {
                float afterSpeed = Mathf.Max(0.1f, ActiveRunAfterSpeed);
                float lead = Mathf.Clamp(0.02f * afterSpeed, 0.005f, _runAfterClipLength * 0.25f);
                if (_runAfterPlayable.GetTime() >= _runAfterClipLength - lead)
                {
                    _runPhase = RunTransitionPhase.None;
                    SyncMovementTargetWeights();
                }
            }
        }

        // Katman 0 + Katman 1/2 Dual-Wield harmanlama ve kanal güncellemeleri
        float dt = Time.deltaTime;
        if (_layerMixer.IsValid())
        {
            float activeDualBlendDur = _dualBlendDurationOverride > 0.001f
                ? _dualBlendDurationOverride
                : dualWieldBlendDuration;
            float blendStep = (dt > 0.0001f && activeDualBlendDur > 0.001f)
                ? (dt / activeDualBlendDur)
                : 1f;
            _dualBlend = Mathf.MoveTowards(_dualBlend, _targetDualBlend, blendStep);
            if (Mathf.Abs(_dualBlend - _targetDualBlend) <= 0.0001f)
            {
                _dualBlend = _targetDualBlend;
                _dualBlendDurationOverride = -1f;
            }
            _layerMixer.SetInputWeight(1, _dualBlend);
            _layerMixer.SetInputWeight(2, _dualBlend);

            if (_holdingMirroredExitPose && _dualBlend >= 0.995f)
            {
                _holdingMirroredExitPose = false;
                _isMirroredLeftTwoHandReload = false;
                InterruptAction(smooth: false, force: true);
            }
        }

        if (_isDualWieldMode || _dualBlend > 0.001f)
        {
            UpdateDualChannel(_dualRightHand, dt);
            UpdateDualChannel(_dualLeftHand, dt);
        }

        // Ani sıçrama (snap/teleport) ve silahın bir anda havaya dikilmesini önleyen
        // Ease-In Ease-Out (SmoothDamp) organik ağırlık harmanlaması
        if (dt > 0.0001f)
        {
            WeaponTransitionConfig tr = GetTransitionConfig(false, _currentWeaponID);
            float phaseBlend = ActiveRunPhaseBlend;
            float runSmooth = Mathf.Max(0.005f, tr.runTransition);
            float activeRunDuration = (_currentWeaponID == 1)
                ? runSmooth
                : (HasRunStageClips ? phaseBlend : runSmooth);

            _currentWeightIdle     = Mathf.SmoothDamp(_currentWeightIdle,     _targetWeightIdle,     ref _velWeightIdle,     Mathf.Max(0.005f, tr.idleTransition), Mathf.Infinity, dt);
            _currentWeightWalk     = Mathf.SmoothDamp(_currentWeightWalk,     _targetWeightWalk,     ref _velWeightWalk,     Mathf.Max(0.005f, tr.walkTransition), Mathf.Infinity, dt);
            _currentWeightRun      = Mathf.SmoothDamp(_currentWeightRun,      _targetWeightRun,      ref _velWeightRun,      activeRunDuration,                    Mathf.Infinity, dt);
            _currentWeightRunPrep  = Mathf.SmoothDamp(_currentWeightRunPrep,  _targetWeightRunPrep,  ref _velWeightRunPrep,  phaseBlend,             Mathf.Infinity, dt);
            _currentWeightRunAfter = Mathf.SmoothDamp(_currentWeightRunAfter, _targetWeightRunAfter, ref _velWeightRunAfter, phaseBlend,             Mathf.Infinity, dt);

            // Ağırlıkların toplamını normalize et (kolların küçülmesini veya deformasyonunu önler)
            float total = _currentWeightIdle + _currentWeightWalk + _currentWeightRun + _currentWeightRunPrep + _currentWeightRunAfter;
            if (total > 0.0001f)
            {
                _movementMixer.SetInputWeight(0, _currentWeightIdle     / total);
                _movementMixer.SetInputWeight(1, _currentWeightWalk     / total);
                _movementMixer.SetInputWeight(2, _currentWeightRun      / total);
                _movementMixer.SetInputWeight(3, _currentWeightRunPrep  / total);
                _movementMixer.SetInputWeight(4, _currentWeightRunAfter / total);
            }
        }
    }

    void LateUpdate()
    {
        if (!_isDualWieldMode) return;
        ApplyDualWeaponSocketAdjustments(_dualRightHand);
        ApplyDualWeaponSocketAdjustments(_dualLeftHand);
    }

    private static void RestoreDualWeaponPreOffsetPose(DualHandChannel ch)
    {
        if (ch == null || !ch.hasAppliedWeaponOffset || ch.attachedWeaponGo == null)
            return;

        Transform wTr = ch.attachedWeaponGo.transform;
        wTr.localPosition = ch.lastAnimLocalPos;
        wTr.localRotation = ch.lastAnimLocalRot;
        ch.hasAppliedWeaponOffset = false;
    }

    private void ApplyDualWeaponSocketAdjustments(DualHandChannel ch)
    {
        if (ch == null || !ch.hasAnimatedWeapon || ch.attachedWeaponGo == null || ch.weaponRigGo == null)
            return;

        Transform wTr = ch.attachedWeaponGo.transform;
        ch.lastAnimLocalPos = wTr.localPosition;
        ch.lastAnimLocalRot = wTr.localRotation;
        ch.hasAppliedWeaponOffset = true;

        _weaponRestCaches.TryGetValue(ch.attachedWeaponGo, out WeaponRestCache cache);
        FPSWeaponSocket socket = ch.attachedWeaponGo.GetComponent<FPSWeaponSocket>();
        if (socket == null || cache == null)
        {
            if (cache != null)
            {
                wTr.localScale = cache.dualLocalScale;
            }
            return;
        }

        Vector3 sRatio = new Vector3(
            Mathf.Abs(cache.attachSocketScale.x) > 0.0001f && Mathf.Abs(socket.scaleOffset.x) > 0.0001f ? socket.scaleOffset.x / cache.attachSocketScale.x : 1f,
            Mathf.Abs(cache.attachSocketScale.y) > 0.0001f && Mathf.Abs(socket.scaleOffset.y) > 0.0001f ? socket.scaleOffset.y / cache.attachSocketScale.y : 1f,
            Mathf.Abs(cache.attachSocketScale.z) > 0.0001f && Mathf.Abs(socket.scaleOffset.z) > 0.0001f ? socket.scaleOffset.z / cache.attachSocketScale.z : 1f);
        Vector3 rawMul = socket.dualScaleMultiplier;
        Vector3 dualMul = new Vector3(
            !float.IsNaN(rawMul.x) && !float.IsInfinity(rawMul.x) && Mathf.Abs(rawMul.x) > 0.0001f ? rawMul.x : 1f,
            !float.IsNaN(rawMul.y) && !float.IsInfinity(rawMul.y) && Mathf.Abs(rawMul.y) > 0.0001f ? rawMul.y : 1f,
            !float.IsNaN(rawMul.z) && !float.IsInfinity(rawMul.z) && Mathf.Abs(rawMul.z) > 0.0001f ? rawMul.z : 1f);
        wTr.localScale = new Vector3(
            cache.dualLocalScale.x * sRatio.x * dualMul.x,
            cache.dualLocalScale.y * sRatio.y * dualMul.y,
            cache.dualLocalScale.z * sRatio.z * dualMul.z);

        Vector3 dualPos = socket.dualPositionOffset;
        if (float.IsNaN(dualPos.x) || float.IsInfinity(dualPos.x) || float.IsNaN(dualPos.y) || float.IsInfinity(dualPos.y) || float.IsNaN(dualPos.z) || float.IsInfinity(dualPos.z))
        {
            dualPos = Vector3.zero;
        }
        Vector3 rigLossy = ch.weaponRigGo.transform.lossyScale;
        Vector3 dualRigDelta = new Vector3(
            Mathf.Abs(rigLossy.x) > 0.0001f ? dualPos.x / rigLossy.x : dualPos.x,
            Mathf.Abs(rigLossy.y) > 0.0001f ? dualPos.y / rigLossy.y : dualPos.y,
            Mathf.Abs(rigLossy.z) > 0.0001f ? dualPos.z / rigLossy.z : dualPos.z);

        wTr.localPosition = ch.lastAnimLocalPos + dualRigDelta;

        Vector3 dualRotEuler = socket.dualRotationOffset;
        if (float.IsNaN(dualRotEuler.x) || float.IsInfinity(dualRotEuler.x) || float.IsNaN(dualRotEuler.y) || float.IsInfinity(dualRotEuler.y) || float.IsNaN(dualRotEuler.z) || float.IsInfinity(dualRotEuler.z))
        {
            dualRotEuler = Vector3.zero;
        }
        wTr.localRotation = ch.lastAnimLocalRot * Quaternion.Euler(dualRotEuler);
    }

    /// <summary>
    /// Karakterin hareket durumuna göre yumuşak ve akıcı (Smooth Crossfade) geçiş başlatır.
    /// Idle, Walk (WASD) veya Run (Shift+WASD; Tüfek ve Pompalı için 3 aşamalı Prep -> Running -> After)
    /// </summary>
    public void SetMovementState(PlayerMovementState state)
    {
        _currentMovementState = state;

        if (_isDualWieldMode)
        {
            SetDualChannelMovementState(_dualRightHand, state);
            SetDualChannelMovementState(_dualLeftHand, state);
        }

        if (!HasRunStageClips)
        {
            _runPhase = RunTransitionPhase.None;
            SyncMovementTargetWeights();
            return;
        }

        if (state == PlayerMovementState.Run)
        {
            float prepSpeed = Mathf.Max(0.1f, ActiveRunPrepSpeed);
            if (_runPhase == RunTransitionPhase.None)
            {
                _runPhase = RunTransitionPhase.Prep;
                _runPrepPlayable.SetSpeed(prepSpeed);
                _runPrepPlayable.SetTime(0);
            }
            else if (_runPhase == RunTransitionPhase.After)
            {
                float afterProgress = Mathf.Clamp01((float)_runAfterPlayable.GetTime() / _runAfterClipLength);
                _runPhase = RunTransitionPhase.Prep;
                _runPrepPlayable.SetSpeed(prepSpeed);
                _runPrepPlayable.SetTime((1f - afterProgress) * _runPrepClipLength);
            }
        }
        else
        {
            float afterSpeed = Mathf.Max(0.1f, ActiveRunAfterSpeed);
            if (_runPhase == RunTransitionPhase.Running)
            {
                _runPhase = RunTransitionPhase.After;
                _runAfterPlayable.SetSpeed(afterSpeed);
                _runAfterPlayable.SetTime(0);
            }
            else if (_runPhase == RunTransitionPhase.Prep)
            {
                float prepProgress = Mathf.Clamp01((float)_runPrepPlayable.GetTime() / _runPrepClipLength);
                if (prepProgress >= 0.30f)
                {
                    _runPhase = RunTransitionPhase.After;
                    _runAfterPlayable.SetSpeed(afterSpeed);
                    _runAfterPlayable.SetTime((1f - prepProgress) * _runAfterClipLength);
                }
                else
                {
                    _runPhase = RunTransitionPhase.None;
                }
            }
        }

        SyncMovementTargetWeights();
    }

    private void SyncMovementTargetWeights()
    {
        if (HasRunStageClips && _runPhase != RunTransitionPhase.None)
        {
            _targetWeightIdle     = 0f;
            _targetWeightWalk     = 0f;
            _targetWeightRun      = (_runPhase == RunTransitionPhase.Running) ? 1f : 0f;
            _targetWeightRunPrep  = (_runPhase == RunTransitionPhase.Prep)    ? 1f : 0f;
            _targetWeightRunAfter = (_runPhase == RunTransitionPhase.After)   ? 1f : 0f;
            return;
        }

        _targetWeightIdle     = (_currentMovementState == PlayerMovementState.Idle) ? 1f : 0f;
        _targetWeightWalk     = (_currentMovementState == PlayerMovementState.Walk) ? 1f : 0f;
        _targetWeightRun      = (_currentMovementState == PlayerMovementState.Run)  ? 1f : 0f;
        _targetWeightRunPrep  = 0f;
        _targetWeightRunAfter = 0f;
    }

    /// <summary>
    /// Devam eden 3 aşamalı koşu (Preparation/After) fazını anında temizleyip doğrudan Walk/Idle'a indirir.
    /// </summary>
    public void CancelRunPhase()
    {
        _runPhase = RunTransitionPhase.None;
        _targetWeightRunPrep = 0f;
        _currentWeightRunPrep = 0f;
        _velWeightRunPrep = 0f;
        _targetWeightRunAfter = 0f;
        _currentWeightRunAfter = 0f;
        _velWeightRunAfter = 0f;
        SyncMovementTargetWeights();

        if (_movementMixer.IsValid())
        {
            _movementMixer.SetInputWeight(3, 0f);
            _movementMixer.SetInputWeight(4, 0f);
        }

        if (_isDualWieldMode)
        {
            CancelDualChannelRunPhase(_dualRightHand);
            CancelDualChannelRunPhase(_dualLeftHand);
        }
    }

    /// <summary>
    /// Karakterin hareket durumuna göre animasyon hızını günceller.
    /// speed: 0.0f = Duruyor (Idle), 0.5f = Yürüyor (Walk), 1.0f = Koşuyor (Run)
    /// </summary>
    public void SetMovementSpeed(float speed)
    {
        if (speed <= 0.05f) SetMovementState(PlayerMovementState.Idle);
        else if (speed <= 0.75f) SetMovementState(PlayerMovementState.Walk);
        else SetMovementState(PlayerMovementState.Run);
    }

    /// <summary>
    /// Silah değiştiğinde çağrılır (1: Pistol, 2: Shotgun, 3: Rifle).
    /// </summary>
    public void SetWeapon(int weaponID, bool playEquip = true)
    {
        _currentWeaponID = weaponID;
        CancelRunPhase();
        InterruptAction();
        UpdateMovementPlayables();
        UpdateArmMeshVisibility();

        if (playEquip)
        {
            PlayEquip();
        }
    }

    private void DisconnectMovementPort(int port, ref AnimationClipPlayable playable)
    {
        if (playable.IsValid())
        {
            _graph.Disconnect(_movementMixer, port);
            playable.Destroy();
        }
    }

    private void ConnectMovementClip(int port, AnimationClip clip, ref AnimationClipPlayable playable)
    {
        if (clip != null)
        {
            playable = AnimationClipPlayable.Create(_graph, clip);
            _graph.Connect(playable, 0, _movementMixer, port);
        }
    }

    private void UpdateMovementPlayables()
    {
        if (!_graph.IsValid() || !_movementMixer.IsValid()) return;

        AnimationClip idleClip = null;
        AnimationClip walkClip = null;
        AnimationClip runClip = null;
        AnimationClip runPrepClip = null;
        AnimationClip runAfterClip = null;

        if (_currentWeaponID == 1)
        {
            idleClip = pistolIdle;
            walkClip = pistolWalk != null ? pistolWalk : pistolRun;
            runClip = pistolRun;
        }
        else if (_currentWeaponID == 2)
        {
            idleClip = shotgunIdle;
            walkClip = shotgunWalk != null ? shotgunWalk : (shotgunRun != null ? shotgunRun : shotgunIdle);
            runClip = shotgunRun;
            runPrepClip = shotgunRunPrep;
            runAfterClip = shotgunRunAfter;
        }
        else if (_currentWeaponID == 3)
        {
            idleClip = rifleIdle;
            walkClip = rifleWalk != null ? rifleWalk : rifleIdle;
            runClip = rifleRun;
            runPrepClip = rifleRunPrep;
            runAfterClip = rifleRunAfter;
        }

        // Eski playables'ları temizle
        DisconnectMovementPort(0, ref _idlePlayable);
        DisconnectMovementPort(1, ref _walkPlayable);
        DisconnectMovementPort(2, ref _runPlayable);
        DisconnectMovementPort(3, ref _runPrepPlayable);
        DisconnectMovementPort(4, ref _runAfterPlayable);

        // Yeni klipleri bağla
        ConnectMovementClip(0, idleClip, ref _idlePlayable);
        ConnectMovementClip(1, walkClip, ref _walkPlayable);
        ConnectMovementClip(2, runClip, ref _runPlayable);
        ConnectMovementClip(3, runPrepClip, ref _runPrepPlayable);
        ConnectMovementClip(4, runAfterClip, ref _runAfterPlayable);

        _runPrepClipLength = (runPrepClip != null) ? runPrepClip.length : 0f;
        _runAfterClipLength = (runAfterClip != null) ? runAfterClip.length : 0f;
        _runPhase = RunTransitionPhase.None;

        _currentMovementState = PlayerMovementState.Idle;
        SyncMovementTargetWeights();

        _currentWeightIdle     = 1f;
        _currentWeightWalk     = 0f;
        _currentWeightRun      = 0f;
        _currentWeightRunPrep  = 0f;
        _currentWeightRunAfter = 0f;

        _velWeightIdle     = 0f;
        _velWeightWalk     = 0f;
        _velWeightRun      = 0f;
        _velWeightRunPrep  = 0f;
        _velWeightRunAfter = 0f;

        _movementMixer.SetInputWeight(0, 1.0f);
        _movementMixer.SetInputWeight(1, 0.0f);
        _movementMixer.SetInputWeight(2, 0.0f);
        _movementMixer.SetInputWeight(3, 0.0f);
        _movementMixer.SetInputWeight(4, 0.0f);
    }

    // =========================================================================
    // AKSİYON METOTLARI (FIRE, RELOAD, EQUIP, SHOTGUN RELOAD)
    // =========================================================================

    /// <summary>
    /// Aktif silah için anlık ateş animasyonunu oynatır.
    /// </summary>
    public void PlayFire(Action onComplete = null)
    {
        PlayFire(false, onComplete);
    }

    public void PlayFire(bool isLeftHand, Action onComplete = null)
    {
        if (_isDualWieldMode)
        {
            DualHandChannel ch = isLeftHand ? _dualLeftHand : _dualRightHand;
            if ((ch.isShotgunFiring || ch.isPistolEquipping) && ch.isActionPlaying)
            {
                return;
            }
            CancelDualChannelRunPhase(ch);
            DualHandWeaponClips clips = GetDualClips(ch.weaponId, isLeftHand);
            DualWieldWeaponSpeedConfig dualSpd = GetDualWeaponSpeeds(ch.weaponId);
            WeaponTransitionConfig dualTr = GetTransitionConfig(true, ch.weaponId);

            float speed = Mathf.Max(0.1f, dualSpd.fireAnimSpeed * GetDualHandSpeedMultiplier(isLeftHand));
            float fadeIn = Mathf.Max(0f, dualTr.fireFadeIn);
            float fadeOut = Mathf.Max(0f, dualTr.fireFadeOut);

            if (clips.fire != null)
            {
                PlayDualHandAction(
                    ch,
                    clips.fire,
                    clips.weaponFire,
                    speed,
                    fadeIn,
                    fadeOut,
                    onComplete,
                    isNonInterruptibleShotgunFire: (ch.weaponId == 2),
                    allowExtendedFadeOut: (fadeOut > 0.03f),
                    actionState: WeaponLiveState.Fire);
                if (isLeftHand && ch.weaponId == 1 && WeaponSwaySystem.Instance != null)
                {
                    WeaponSwaySystem.Instance.TriggerTwoHandPistolFireTremor();
                }
            }
            else if (onComplete != null)
            {
                onComplete.Invoke();
            }
            return;
        }

        if (IsTwoHandActionLocked)
        {
            return;
        }

        CancelRunPhase();

        WeaponTransitionConfig tr = GetTransitionConfig(false, _currentWeaponID);
        AnimationClip clip = null;
        float singleSpeed = 1.0f;
        float singleFadeIn = Mathf.Max(0f, tr.fireFadeIn);
        float singleFadeOut = Mathf.Max(0f, tr.fireFadeOut);

        if (_currentWeaponID == 1)
        {
            clip = pistolFire;
            singleSpeed = Mathf.Max(0.1f, pistolAnimSpeed);
        }
        else if (_currentWeaponID == 2)
        {
            clip = shotgunFire;
            singleSpeed = Mathf.Max(0.1f, shotgunFireAnimSpeed);
        }
        else if (_currentWeaponID == 3)
        {
            clip = rifleFire;
            singleSpeed = Mathf.Max(0.1f, rifleFireAnimSpeed);
        }

        if (clip != null)
        {
            PlayAction(
                clip,
                singleSpeed,
                singleFadeIn,
                singleFadeOut,
                onComplete,
                isNonInterruptibleShotgunFire: (_currentWeaponID == 2),
                allowExtendedFadeOut: (singleFadeOut > 0.03f),
                actionState: WeaponLiveState.Fire);
            if (_currentWeaponID == 1 && WeaponSwaySystem.Instance != null)
            {
                WeaponSwaySystem.Instance.TriggerTwoHandPistolFireTremor();
            }
        }
        else if (onComplete != null)
        {
            onComplete.Invoke();
        }
    }

    /// <summary>
    /// Aktif silah için şarjör değiştirme animasyonunu oynatır.
    /// </summary>
    public void PlayReload(Action onComplete = null)
    {
        if (IsTwoHandActionLocked) return;
        bool wasFiring = _isActionPlaying && _activeActionState == WeaponLiveState.Fire;
        PlayerMovementState entryMoveState = _currentMovementState;
        CancelRunPhase();

        AnimationClip clip = null;
        float speed = 1.0f;

        if (_currentWeaponID == 1)
        {
            bool useLeftClip = _isMirroredLeftTwoHandReload && leftDoubleHandPistolReload != null;
            clip = useLeftClip ? leftDoubleHandPistolReload : pistolReload;
            speed = Mathf.Max(0.05f, useLeftClip ? leftTwoHandPistolReloadAnimSpeed : pistolReloadAnimSpeed);
        }
        else if (_currentWeaponID == 3)
        {
            clip = (_isMirroredLeftTwoHandReload && leftDoubleHandRifleReload != null)
                ? leftDoubleHandRifleReload
                : rifleReload;
            speed = Mathf.Max(0.05f, rifleReloadAnimSpeed);
        }

        if (clip != null)
        {
            WeaponTransitionConfig tr = GetTransitionConfig(false, _currentWeaponID);
            bool isTwoHandPistolReload = _currentWeaponID == 1;
            float fadeIn = tr.GetReloadEntryFadeIn(wasFiring, entryMoveState);
            float fadeOut = tr.GetReloadExitFadeOut(_currentMovementState);
            bool allowExt = !isTwoHandPistolReload && (fadeOut > 0.03f);
            PlayAction(clip, speed, fadeIn, fadeOut, onComplete, allowExtendedFadeOut: allowExt, actionState: WeaponLiveState.Reload, holdFullClipBeforeFadeOut: isTwoHandPistolReload, useLiveReloadExitFadeOut: true);
        }
        else
        {
            onComplete?.Invoke();
        }
    }

    /// <summary>
    /// Aktif silah için şarjör değiştirme animasyonunu belirtilen toplam süreye tam senkronize şekilde oynatır.
    /// </summary>
    public void PlayReloadWithDuration(float desiredDuration, Action onComplete = null)
    {
        if (IsTwoHandActionLocked) return;
        bool wasFiring = _isActionPlaying && _activeActionState == WeaponLiveState.Fire;
        PlayerMovementState entryMoveState = _currentMovementState;
        CancelRunPhase();

        AnimationClip clip = null;
        float speed = 1.0f;

        if (_currentWeaponID == 1)
        {
            bool useLeftClip = _isMirroredLeftTwoHandReload && leftDoubleHandPistolReload != null;
            clip = useLeftClip ? leftDoubleHandPistolReload : pistolReload;
            float fallbackSpeed = useLeftClip ? leftTwoHandPistolReloadAnimSpeed : pistolReloadAnimSpeed;
            speed = (clip != null && desiredDuration > 0.05f) ? (clip.length / desiredDuration) : fallbackSpeed;
        }
        else if (_currentWeaponID == 3)
        {
            clip = (_isMirroredLeftTwoHandReload && leftDoubleHandRifleReload != null)
                ? leftDoubleHandRifleReload
                : rifleReload;
            speed = (clip != null && desiredDuration > 0.05f) ? (clip.length / desiredDuration) : 1.0f;
        }

        if (clip != null)
        {
            WeaponTransitionConfig tr = GetTransitionConfig(false, _currentWeaponID);
            bool isTwoHandPistolReload = _currentWeaponID == 1;
            bool holdFull = isTwoHandPistolReload || _isMirroredLeftTwoHandReload;
            float fadeIn = _isMirroredLeftTwoHandReload ? 0.02f : tr.GetReloadEntryFadeIn(wasFiring, entryMoveState);
            float fadeOut = tr.GetReloadExitFadeOut(_currentMovementState);
            bool allowExt = !holdFull && (fadeOut > 0.03f);
            PlayAction(clip, speed, fadeIn, fadeOut, onComplete, allowExtendedFadeOut: allowExt, actionState: WeaponLiveState.Reload, holdFullClipBeforeFadeOut: holdFull, useLiveReloadExitFadeOut: true);
        }
        else
        {
            onComplete?.Invoke();
        }
    }

    /// <summary>
    /// Silahı çekme (Equip) animasyonunu oynatır.
    /// </summary>
    public void PlayEquip(Action onComplete = null)
    {
        if (IsTwoHandActionLocked) return;
        AnimationClip clip = null;
        float speed = 1.0f;
        if (_currentWeaponID == 1)
        {
            clip = pistolEquip;
            speed = Mathf.Max(0.05f, pistolEquipAnimSpeed);
        }
        else if (_currentWeaponID == 2)
        {
            clip = shotgunEquip;
            speed = Mathf.Max(0.05f, shotgunEquipAnimSpeed);
        }
        else if (_currentWeaponID == 3)
        {
            clip = rifleEquip;
            speed = Mathf.Max(0.05f, rifleEquipAnimSpeed);
        }

        if (clip != null)
        {
            WeaponTransitionConfig tr = GetTransitionConfig(false, _currentWeaponID);
            if (_currentWeaponID == 1)
            {
                PlayAction(clip, speed, tr.equipFadeIn, tr.equipFadeOut, onComplete, isNonInterruptiblePistolEquip: true, allowExtendedFadeOut: true, actionState: WeaponLiveState.Equip, holdFullClipBeforeFadeOut: true);
            }
            else
            {
                PlayAction(clip, speed, tr.equipFadeIn, tr.equipFadeOut, onComplete, isNonInterruptiblePistolEquip: false, allowExtendedFadeOut: (tr.equipFadeOut > 0.03f), actionState: WeaponLiveState.Equip);
            }
        }
        else
        {
            onComplete?.Invoke();
        }
    }

    /// <summary>
    /// İki elli tabanca için silah bırakma (Unequip) animasyonunu kesilemez olarak oynatır.
    /// </summary>
    public void PlayUnequip(Action onComplete = null)
    {
        if (IsTwoHandActionLocked) return;
        CancelRunPhase();
        if (_currentWeaponID == 1 && pistolUnequip != null)
        {
            WeaponTransitionConfig tr = GetTransitionConfig(false, 1);
            PlayAction(
                pistolUnequip,
                Mathf.Max(0.05f, pistolUnequipAnimSpeed),
                tr.unequipFadeIn,
                tr.unequipFadeOut,
                onComplete,
                isNonInterruptiblePistolUnequip: true,
                allowExtendedFadeOut: (tr.unequipFadeOut > 0.03f),
                actionState: WeaponLiveState.Equip);
        }
        else
        {
            if (onComplete != null) onComplete();
        }
    }

    /// <summary>
    /// Pompalı için doldurma başlangıç hazırlığı (Preparation Before)
    /// </summary>
    public void PlayShotgunPrepBefore(Action onComplete = null)
    {
        if (IsTwoHandActionLocked) return;
        bool wasFiring = _isActionPlaying && _activeActionState == WeaponLiveState.Fire;
        PlayerMovementState entryMoveState = _currentMovementState;
        CancelRunPhase();
        AnimationClip beforeClip = (_isMirroredLeftTwoHandReload && leftDoubleHandShotgunPrepBefore != null)
            ? leftDoubleHandShotgunPrepBefore
            : shotgunPrepBefore;
        if (beforeClip != null)
        {
            WeaponTransitionConfig tr = GetTransitionConfig(false, 2);
            float fadeIn = _isMirroredLeftTwoHandReload ? 0.02f : tr.GetReloadEntryFadeIn(wasFiring, entryMoveState);
            PlayAction(beforeClip, Mathf.Max(0.05f, shotgunReloadPrepBeforeSpeed), fadeIn, 0.02f, onComplete, actionState: WeaponLiveState.Reload);
        }
        else
        {
            onComplete?.Invoke();
        }
    }

    /// <summary>
    /// Pompalı için tek bir fişek takma animasyonu (Reload Insert)
    /// </summary>
    public void PlayShotgunReloadInsert(Action onComplete = null)
    {
        if (IsTwoHandActionLocked) return;
        AnimationClip insertClip = (_isMirroredLeftTwoHandReload && leftDoubleHandShotgunReloadInsert != null)
            ? leftDoubleHandShotgunReloadInsert
            : shotgunReloadInsert;
        if (insertClip != null)
        {
            PlayAction(insertClip, Mathf.Max(0.05f, shotgunReloadInsertSpeed), 0.01f, 0.02f, onComplete, actionState: WeaponLiveState.Reload);
        }
        else
        {
            onComplete?.Invoke();
        }
    }

    /// <summary>
    /// Pompalı için dolum sonrası pompalama ve eski konuma dönüş (Preparation After / Pump)
    /// </summary>
    public void PlayShotgunPrepAfter(Action onComplete = null)
    {
        if (IsTwoHandActionLocked) return;
        AnimationClip afterClip = (_isMirroredLeftTwoHandReload && leftDoubleHandShotgunPrepAfter != null)
            ? leftDoubleHandShotgunPrepAfter
            : shotgunPrepAfter;
        if (afterClip != null)
        {
            WeaponTransitionConfig tr = GetTransitionConfig(false, 2);
            float fadeOut = tr.GetReloadExitFadeOut(_currentMovementState);
            bool holdFull = _isMirroredLeftTwoHandReload;
            PlayAction(afterClip, Mathf.Max(0.05f, shotgunReloadPrepAfterSpeed), 0.02f, fadeOut, onComplete, allowExtendedFadeOut: (!holdFull && fadeOut > 0.03f), actionState: WeaponLiveState.Reload, holdFullClipBeforeFadeOut: holdFull, useLiveReloadExitFadeOut: true);
        }
        else
        {
            onComplete?.Invoke();
        }
    }

    /// <summary>
    /// Tek seferlik bir animasyon klibini kök mikserdeki Action katmanında oynatır.
    /// Önceki aksiyon varsa anında keser (interrupt).
    /// </summary>
    public void PlayAction(AnimationClip clip, float speed = 1.0f, float fadeIn = 0.02f, float fadeOut = 0.08f, Action onComplete = null, bool isNonInterruptibleShotgunFire = false, bool isNonInterruptiblePistolEquip = false, bool isNonInterruptiblePistolUnequip = false, bool allowExtendedFadeOut = false, WeaponLiveState actionState = WeaponLiveState.Fire, bool holdFullClipBeforeFadeOut = false, bool useLiveReloadExitFadeOut = false)
    {
        if ((_isTwoHandShotgunFiring || _isTwoHandPistolEquipping || _isTwoHandPistolUnequipping) && _isActionPlaying)
        {
            return;
        }

        if (clip == null || !_graph.IsValid() || !_rootMixer.IsValid())
        {
            onComplete?.Invoke();
            return;
        }

        if (_actionCoroutine != null)
        {
            StopCoroutine(_actionCoroutine);
            _actionCoroutine = null;
        }

        if (_fadeOutCoroutine != null)
        {
            StopCoroutine(_fadeOutCoroutine);
            _fadeOutCoroutine = null;
        }

        _activeActionState = actionState;
        _isTwoHandShotgunFiring = isNonInterruptibleShotgunFire;
        _isTwoHandPistolEquipping = isNonInterruptiblePistolEquip;
        _isTwoHandPistolUnequipping = isNonInterruptiblePistolUnequip;
        _actionCoroutine = StartCoroutine(ActionRoutine(clip, speed, fadeIn, fadeOut, onComplete, allowExtendedFadeOut, holdFullClipBeforeFadeOut, useLiveReloadExitFadeOut));
    }

    private IEnumerator ActionRoutine(AnimationClip clip, float speed, float fadeIn, float fadeOut, Action onComplete, bool allowExtendedFadeOut = false, bool holdFullClipBeforeFadeOut = false, bool useLiveReloadExitFadeOut = false)
    {
        _isActionPlaying = true;

        if (_actionPlayable.IsValid())
        {
            _graph.Disconnect(_rootMixer, 1);
            _actionPlayable.Destroy();
        }

        _actionPlayable = AnimationClipPlayable.Create(_graph, clip);
        _actionPlayable.SetSpeed(speed);
        _actionPlayable.SetTime(0);
        _graph.Connect(_actionPlayable, 0, _rootMixer, 1);

        float clipDuration = clip.length / Mathf.Max(0.01f, Mathf.Abs(speed));
        bool extendedFadeActive = false;
        if (holdFullClipBeforeFadeOut)
        {
            fadeIn = Mathf.Min(fadeIn, clipDuration * 0.25f);
        }
        else if (allowExtendedFadeOut && (fadeIn + fadeOut > clipDuration * 0.75f))
        {
            fadeIn = Mathf.Min(fadeIn, clipDuration * 0.25f);
            extendedFadeActive = true;
        }
        else
        {
            float maxBlendTotal = clipDuration * 0.75f;
            float blendSum = fadeIn + fadeOut;
            if (blendSum > maxBlendTotal && blendSum > 0.0001f)
            {
                float ratio = maxBlendTotal / blendSum;
                fadeIn *= ratio;
                fadeOut *= ratio;
            }
        }

        // Fade In: Hızlıca veya anında Action katmanına geç
        if (fadeIn <= 0.002f)
        {
            _rootMixer.SetInputWeight(0, 0f);
            _rootMixer.SetInputWeight(1, 1f);
        }
        else
        {
            float t = 0f;
            while (t < fadeIn)
            {
                t += Time.deltaTime;
                float rawW = Mathf.Clamp01(t / fadeIn);
                float w = rawW * rawW * (3f - 2f * rawW);
                _rootMixer.SetInputWeight(0, 1f - w);
                _rootMixer.SetInputWeight(1, w);
                yield return null;
            }
            _rootMixer.SetInputWeight(0, 0f);
            _rootMixer.SetInputWeight(1, 1f);
        }

        float actualFadeIn = fadeIn > 0.002f ? fadeIn : 0f;
        float playDuration;
        if (holdFullClipBeforeFadeOut)
        {
            playDuration = Mathf.Max(0f, clipDuration - actualFadeIn);
        }
        else if (extendedFadeActive)
        {
            playDuration = Mathf.Max(0f, clipDuration * 0.80f - actualFadeIn);
        }
        else
        {
            playDuration = Mathf.Max(0f, clipDuration - actualFadeIn - fadeOut);
        }
        float remainingClipAfterFadeStart = Mathf.Max(0f, clipDuration - actualFadeIn - playDuration);

        if (playDuration > 0f)
        {
            yield return new WaitForSeconds(playDuration);
        }

        if (useLiveReloadExitFadeOut)
        {
            WeaponTransitionConfig liveTr = GetTransitionConfig(false, _currentWeaponID);
            if (liveTr != null)
            {
                fadeOut = liveTr.GetReloadExitFadeOut(_currentMovementState);
            }
        }

        // Fade Out: Yumuşakça ana hareket katmanına (Idle/Run) geri dön
        ResetTwoHandIdleToStart();
        if (fadeOut <= 0.002f)
        {
            _rootMixer.SetInputWeight(0, 1f);
            _rootMixer.SetInputWeight(1, 0f);
        }
        else
        {
            float t = 0f;
            while (t < fadeOut)
            {
                t += Time.deltaTime;
                float rawW = Mathf.Clamp01(t / fadeOut);
                float w = rawW * rawW * (3f - 2f * rawW);
                _rootMixer.SetInputWeight(0, w);
                _rootMixer.SetInputWeight(1, 1f - w);
                if ((allowExtendedFadeOut || holdFullClipBeforeFadeOut) && _isTwoHandPistolEquipping && t >= remainingClipAfterFadeStart)
                {
                    _isTwoHandPistolEquipping = false;
                }
                yield return null;
            }
            _rootMixer.SetInputWeight(0, 1f);
            _rootMixer.SetInputWeight(1, 0f);
        }

        if (_actionPlayable.IsValid())
        {
            _graph.Disconnect(_rootMixer, 1);
            _actionPlayable.Destroy();
        }

        _isActionPlaying = false;
        _activeActionState = WeaponLiveState.Idle;
        _isTwoHandShotgunFiring = false;
        _isTwoHandPistolEquipping = false;
        _isTwoHandPistolUnequipping = false;
        _holdingMirroredExitPose = false;
        _isMirroredLeftTwoHandReload = false;
        _actionCoroutine = null;

        GameObject currentTwoHandWpn = GetRegisteredWeapon(false, _currentWeaponID);
        if (currentTwoHandWpn != null)
        {
            WeaponMagazineReload mag = currentTwoHandWpn.GetComponentInChildren<WeaponMagazineReload>(true);
            if (mag == null || !mag.IsReloading)
            {
                RestoreWeaponChildRestPoses(currentTwoHandWpn);
            }
        }

        if (onComplete != null) onComplete.Invoke();
    }

    /// <summary>
    /// Çalışan herhangi bir aksiyon animasyonunu (ör: reload, equip) durdurur ve Idle/Run'a yumuşakça döner.
    /// </summary>
    public void InterruptAction(bool smooth = true, bool force = false)
    {
        if (force || !((_isTwoHandShotgunFiring || _isTwoHandPistolEquipping || _isTwoHandPistolUnequipping) && _isActionPlaying))
        {
            if (_actionCoroutine != null)
            {
                StopCoroutine(_actionCoroutine);
                _actionCoroutine = null;
            }

            if (_fadeOutCoroutine != null)
            {
                StopCoroutine(_fadeOutCoroutine);
                _fadeOutCoroutine = null;
            }

            if (smooth && gameObject.activeInHierarchy && _actionPlayable.IsValid())
            {
                WeaponTransitionConfig tr = GetTransitionConfig(false, _currentWeaponID);
                float intDur = (_activeActionState == WeaponLiveState.Reload)
                    ? tr.GetReloadInterruptFadeOut(_currentMovementState)
                    : Mathf.Clamp(tr.interruptFadeOut, 0.01f, 0.30f);
                _fadeOutCoroutine = StartCoroutine(FastFadeOutRoutine(intDur));
            }
            else
            {
                HardStopAction();
            }
        }

        InterruptAllDualActions(smooth, force);
    }

    public void InterruptAllDualActions(bool smooth = true, bool force = false)
    {
        InterruptDualChannelAction(_dualRightHand, smooth, force);
        InterruptDualChannelAction(_dualLeftHand, smooth, force);
    }

    public void ForceStopAllActionsOnDeath()
    {
        InterruptAction(smooth: false, force: true);
        if (WeaponSwaySystem.Instance != null)
        {
            WeaponSwaySystem.Instance.ResetPistolTremor();
        }
    }

    private void ResetTwoHandIdleToStart()
    {
        if (_idlePlayable.IsValid())
        {
            _idlePlayable.SetTime(0);
            _idlePlayable.SetTime(0);
        }
    }

    private static void ResetDualChannelIdleToStart(DualHandChannel ch)
    {
        if (ch == null) return;
        if (ch.idlePlayable.IsValid())
        {
            ch.idlePlayable.SetTime(0);
            ch.idlePlayable.SetTime(0);
        }
        if (ch.weaponIdlePlayable.IsValid())
        {
            ch.weaponIdlePlayable.SetTime(0);
            ch.weaponIdlePlayable.SetTime(0);
        }
    }

    private IEnumerator FastFadeOutRoutine(float duration)
    {
        if (_currentMovementState == PlayerMovementState.Idle)
        {
            ResetTwoHandIdleToStart();
        }
        float t = 0f;
        float startActionWeight = _rootMixer.IsValid() ? _rootMixer.GetInputWeight(1) : 0f;

        while (t < duration)
        {
            t += Time.deltaTime;
            float factor = Mathf.Clamp01(t / duration);
            if (_rootMixer.IsValid())
            {
                _rootMixer.SetInputWeight(0, factor);
                _rootMixer.SetInputWeight(1, (1f - factor) * startActionWeight);
            }
            yield return null;
        }

        _fadeOutCoroutine = null;
        HardStopAction();
    }

    private void HardStopAction()
    {
        if (_fadeOutCoroutine != null)
        {
            StopCoroutine(_fadeOutCoroutine);
            _fadeOutCoroutine = null;
        }

        if (_actionPlayable.IsValid() && _graph.IsValid())
        {
            _graph.Disconnect(_rootMixer, 1);
            _actionPlayable.Destroy();
        }

        if (_rootMixer.IsValid())
        {
            _rootMixer.SetInputWeight(0, 1f);
            _rootMixer.SetInputWeight(1, 0f);
        }

        _isActionPlaying = false;
        _activeActionState = WeaponLiveState.Idle;
        _isTwoHandShotgunFiring = false;
        _isTwoHandPistolEquipping = false;
        _isTwoHandPistolUnequipping = false;
        _holdingMirroredExitPose = false;
        _isMirroredLeftTwoHandReload = false;
    }

    // =========================================================================
    // SÜRE BİLGİSİ (DURATIONS)
    // =========================================================================

    public float GetShotgunPrepBeforeDuration() => GetShotgunReloadBeforeClipLength() / Mathf.Max(0.05f, shotgunReloadPrepBeforeSpeed);
    public float GetShotgunInsertDuration() => GetShotgunReloadInsertClipLength() / Mathf.Max(0.05f, shotgunReloadInsertSpeed);
    public float GetShotgunPrepAfterDuration() => GetShotgunReloadAfterClipLength() / Mathf.Max(0.05f, shotgunReloadPrepAfterSpeed);

    public float GetReloadDuration(int weaponID)
    {
        if (weaponID == 1)
        {
            float len = pistolReload != null ? pistolReload.length : 0.5833f;
            return len / Mathf.Max(0.05f, pistolReloadAnimSpeed);
        }
        if (weaponID == 3) return rifleReload != null ? rifleReload.length : 0.67f;
        return 1.0f;
    }

    public bool IsActionPlaying() => _isDualWieldMode
        ? (_dualRightHand.isActionPlaying || _dualLeftHand.isActionPlaying)
        : _isActionPlaying;

    /// <summary>
    /// Silah ve kol sisteminin o anki canli state'ini (Idle, Walk, Run, Fire, Reload, Equip) dondurur.
    /// Tek el ve cift el modunu birlesik sekilde raporlar.
    /// </summary>
    public WeaponLiveState GetActiveWeaponState()
    {
        if (_isDualWieldMode)
        {
            bool rPlaying = _dualRightHand.isActionPlaying;
            bool lPlaying = _dualLeftHand.isActionPlaying;
            if (rPlaying || lPlaying)
            {
                if ((rPlaying && _dualRightHand.activeActionState == WeaponLiveState.Reload)
                    || (lPlaying && _dualLeftHand.activeActionState == WeaponLiveState.Reload))
                {
                    return WeaponLiveState.Reload;
                }
                if ((rPlaying && _dualRightHand.activeActionState == WeaponLiveState.Equip)
                    || (lPlaying && _dualLeftHand.activeActionState == WeaponLiveState.Equip))
                {
                    return WeaponLiveState.Equip;
                }
                return WeaponLiveState.Fire;
            }

            if (_currentMovementState == PlayerMovementState.Run
                || _dualRightHand.runPhase == RunTransitionPhase.Prep
                || _dualRightHand.runPhase == RunTransitionPhase.Running
                || _dualLeftHand.runPhase == RunTransitionPhase.Prep
                || _dualLeftHand.runPhase == RunTransitionPhase.Running)
            {
                return WeaponLiveState.Run;
            }
            if (_currentMovementState == PlayerMovementState.Walk)
            {
                return WeaponLiveState.Walk;
            }
            return WeaponLiveState.Idle;
        }

        if (_isActionPlaying)
        {
            return _activeActionState;
        }
        if (_currentMovementState == PlayerMovementState.Run
            || _runPhase == RunTransitionPhase.Prep
            || _runPhase == RunTransitionPhase.Running)
        {
            return WeaponLiveState.Run;
        }
        if (_currentMovementState == PlayerMovementState.Walk)
        {
            return WeaponLiveState.Walk;
        }
        return WeaponLiveState.Idle;
    }

    private static void TrySamplePlayableCamera(
        AnimationClipPlayable playable,
        float weight,
        ref Vector3 accumEuler,
        ref Vector3 accumPos,
        ref string dominantClip,
        ref float dominantWeight,
        ref float dominantClipTime,
        ref bool dominantClipIsLooping)
    {
        if (weight <= 0.001f || !playable.IsValid())
        {
            return;
        }

        AnimationClip clip = playable.GetAnimationClip();
        if (clip == null)
        {
            return;
        }

        float rawTime = (float)playable.GetTime();
        float sampleTime = (clip.isLooping && clip.length > 0.0001f)
            ? Mathf.Repeat(rawTime, clip.length)
            : rawTime;

        if (AnimatedCameraCurveDatabase.TryEvaluate(clip.name, sampleTime, out Vector3 sampleEuler, out Vector3 samplePos))
        {
            accumEuler += sampleEuler * weight;
            accumPos += samplePos * weight;
            if (weight > dominantWeight)
            {
                dominantWeight = weight;
                dominantClip = clip.name;
                dominantClipTime = sampleTime;
                dominantClipIsLooping = clip.isLooping;
            }
        }
    }

    private void SampleDualChannelCamera(
        DualHandChannel ch,
        ref Vector3 accumEuler,
        ref Vector3 accumPos,
        ref string dominantClip,
        ref float dominantWeight,
        ref float dominantClipTime,
        ref bool dominantClipIsLooping)
    {
        if (ch == null || !ch.rootMixer.IsValid()) return;

        float moveW = ch.rootMixer.GetInputWeight(0);
        float actionW = ch.rootMixer.GetInputWeight(1);

        float camActionW = (ch.isActionPlaying && ch.activeActionState == WeaponLiveState.Equip && actionW > 0.04f)
            ? Mathf.Clamp01(actionW * 2.5f)
            : actionW;
        TrySamplePlayableCamera(ch.actionPlayable, camActionW, ref accumEuler, ref accumPos, ref dominantClip, ref dominantWeight, ref dominantClipTime, ref dominantClipIsLooping);

        if (moveW > 0.001f && ch.movementMixer.IsValid())
        {
            TrySamplePlayableCamera(ch.idlePlayable, moveW * ch.movementMixer.GetInputWeight(0), ref accumEuler, ref accumPos, ref dominantClip, ref dominantWeight, ref dominantClipTime, ref dominantClipIsLooping);
            TrySamplePlayableCamera(ch.walkPlayable, moveW * ch.movementMixer.GetInputWeight(1), ref accumEuler, ref accumPos, ref dominantClip, ref dominantWeight, ref dominantClipTime, ref dominantClipIsLooping);
            TrySamplePlayableCamera(ch.runPlayable, moveW * ch.movementMixer.GetInputWeight(2), ref accumEuler, ref accumPos, ref dominantClip, ref dominantWeight, ref dominantClipTime, ref dominantClipIsLooping);
            TrySamplePlayableCamera(ch.runPrepPlayable, moveW * ch.movementMixer.GetInputWeight(3), ref accumEuler, ref accumPos, ref dominantClip, ref dominantWeight, ref dominantClipTime, ref dominantClipIsLooping);
            TrySamplePlayableCamera(ch.runAfterPlayable, moveW * ch.movementMixer.GetInputWeight(4), ref accumEuler, ref accumPos, ref dominantClip, ref dominantWeight, ref dominantClipTime, ref dominantClipIsLooping);
        }
    }

    public bool TryEvaluateActiveCameraEuler(out Vector3 eulerDeg, out string activeClipName)
    {
        return TryEvaluateActiveCameraPose(out eulerDeg, out _, out activeClipName, out _, out _);
    }

    public bool TryEvaluateActiveCameraPose(out Vector3 eulerDeg, out Vector3 posMeters, out string activeClipName)
    {
        return TryEvaluateActiveCameraPose(out eulerDeg, out posMeters, out activeClipName, out _, out _);
    }

    public bool TryEvaluateActiveCameraPose(out Vector3 eulerDeg, out Vector3 posMeters, out string activeClipName, out float activeClipTime)
    {
        return TryEvaluateActiveCameraPose(out eulerDeg, out posMeters, out activeClipName, out activeClipTime, out _);
    }

    public bool TryEvaluateActiveCameraPose(out Vector3 eulerDeg, out Vector3 posMeters, out string activeClipName, out float activeClipTime, out bool activeClipIsLooping)
    {
        eulerDeg = Vector3.zero;
        posMeters = Vector3.zero;
        activeClipName = string.Empty;
        activeClipTime = 0f;
        activeClipIsLooping = false;
        if (!_graph.IsValid())
        {
            return false;
        }

        float dominantWeight = 0f;

        if (_isDualWieldMode)
        {
            SampleDualChannelCamera(_dualRightHand, ref eulerDeg, ref posMeters, ref activeClipName, ref dominantWeight, ref activeClipTime, ref activeClipIsLooping);
            SampleDualChannelCamera(_dualLeftHand, ref eulerDeg, ref posMeters, ref activeClipName, ref dominantWeight, ref activeClipTime, ref activeClipIsLooping);
            return !string.IsNullOrEmpty(activeClipName);
        }

        if (_rootMixer.IsValid())
        {
            float moveW = _rootMixer.GetInputWeight(0);
            float actionW = _rootMixer.GetInputWeight(1);

            TrySamplePlayableCamera(_actionPlayable, actionW, ref eulerDeg, ref posMeters, ref activeClipName, ref dominantWeight, ref activeClipTime, ref activeClipIsLooping);

            if (moveW > 0.001f && _movementMixer.IsValid())
            {
                TrySamplePlayableCamera(_idlePlayable, moveW * _movementMixer.GetInputWeight(0), ref eulerDeg, ref posMeters, ref activeClipName, ref dominantWeight, ref activeClipTime, ref activeClipIsLooping);
                TrySamplePlayableCamera(_walkPlayable, moveW * _movementMixer.GetInputWeight(1), ref eulerDeg, ref posMeters, ref activeClipName, ref dominantWeight, ref activeClipTime, ref activeClipIsLooping);
                TrySamplePlayableCamera(_runPlayable, moveW * _movementMixer.GetInputWeight(2), ref eulerDeg, ref posMeters, ref activeClipName, ref dominantWeight, ref activeClipTime, ref activeClipIsLooping);
                TrySamplePlayableCamera(_runPrepPlayable, moveW * _movementMixer.GetInputWeight(3), ref eulerDeg, ref posMeters, ref activeClipName, ref dominantWeight, ref activeClipTime, ref activeClipIsLooping);
                TrySamplePlayableCamera(_runAfterPlayable, moveW * _movementMixer.GetInputWeight(4), ref eulerDeg, ref posMeters, ref activeClipName, ref dominantWeight, ref activeClipTime, ref activeClipIsLooping);
            }
        }

        return !string.IsNullOrEmpty(activeClipName);
    }

    public float GetPistolFireClipLength() => pistolFire != null ? pistolFire.length : 0.1833f;
    public float GetPistolReloadClipLength() => pistolReload != null ? pistolReload.length : 0.5833f;
    public float GetLeftTwoHandPistolReloadClipLength() => leftDoubleHandPistolReload != null ? leftDoubleHandPistolReload.length : (79f / 120f);
    public float GetPistolEquipClipLength() => pistolEquip != null ? pistolEquip.length : 0.2417f;
    public float GetPistolUnequipClipLength() => pistolUnequip != null ? pistolUnequip.length : 0.1667f;

    public float GetRifleReloadClipLength() => rifleReload != null ? rifleReload.length : 0.67f;
    public float GetRifleFireClipLength() => rifleFire != null ? rifleFire.length : 0.0833f;
    public float GetRiflePrepClipLength() => rifleRunPrep != null ? rifleRunPrep.length : 0.25f;
    public float GetRifleAfterClipLength() => rifleRunAfter != null ? rifleRunAfter.length : 0.36f;

    public float GetShotgunFireClipLength() => shotgunFire != null ? shotgunFire.length : 0.62f;
    public float GetShotgunPrepClipLength() => shotgunRunPrep != null ? shotgunRunPrep.length : 0.24f;
    public float GetShotgunAfterClipLength() => shotgunRunAfter != null ? shotgunRunAfter.length : 0.41f;
    public float GetShotgunReloadBeforeClipLength()
    {
        AnimationClip c = (_isMirroredLeftTwoHandReload && leftDoubleHandShotgunPrepBefore != null) ? leftDoubleHandShotgunPrepBefore : shotgunPrepBefore;
        return c != null ? c.length : 0.13f;
    }
    public float GetShotgunReloadInsertClipLength()
    {
        AnimationClip c = (_isMirroredLeftTwoHandReload && leftDoubleHandShotgunReloadInsert != null) ? leftDoubleHandShotgunReloadInsert : shotgunReloadInsert;
        return c != null ? c.length : 0.17f;
    }
    public float GetShotgunReloadAfterClipLength()
    {
        AnimationClip c = (_isMirroredLeftTwoHandReload && leftDoubleHandShotgunPrepAfter != null) ? leftDoubleHandShotgunPrepAfter : shotgunPrepAfter;
        return c != null ? c.length : 0.31f;
    }

    public string GetActiveMovementStatusLabel()
    {
        if (_isActionPlaying) return "Aksiyon (Fire/Reload/Equip)";
        if (HasRunStageClips && _runPhase == RunTransitionPhase.Prep) return "Kosu Hazirlik (Prep)";
        if (HasRunStageClips && _runPhase == RunTransitionPhase.Running) return "Kosu (Running Loop)";
        if (HasRunStageClips && _runPhase == RunTransitionPhase.After) return "Kosu Bitis (After)";
        if (_currentMovementState == PlayerMovementState.Run) return "Kosu (Shift+WASD)";
        if (_currentMovementState == PlayerMovementState.Walk) return "Sprint / Yurume (WASD)";
        return "Durma (Idle)";
    }

    /// <summary>
    /// Editörde veya çalışma anında klipleri otomatik Assets/Game/Animations altından yükler.
    /// </summary>
    public void AutoLoadClipsIfNull()
    {
#if UNITY_EDITOR
        if (pistolIdle == null) pistolIdle = UnityEditor.AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Animations/Pistol_Idle_Fixed.anim");
        if (pistolWalk == null) pistolWalk = UnityEditor.AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Animations/Pistol_Sprint_Fixed.anim");
        if (pistolWalk == null) pistolWalk = UnityEditor.AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Animations/Double_Hand_Pistol_Sprint.fbx");
        if (pistolRun == null) pistolRun = UnityEditor.AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Animations/Pistol_Run_Fixed.anim");
        if (pistolFire == null) pistolFire = UnityEditor.AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Animations/Pistol_Fire_Fixed.anim");
        if (pistolReload == null) pistolReload = UnityEditor.AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Animations/Pistol_Reload_Fixed.anim");
        if (pistolEquip == null) pistolEquip = UnityEditor.AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Animations/Pistol_Equip_Fixed.anim");
        if (pistolUnequip == null) pistolUnequip = UnityEditor.AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Animations/Pistol_Unequip_Fixed.anim");

        if (shotgunIdle == null) shotgunIdle = UnityEditor.AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Animations/Shotgun_Idle_Fixed.anim");
        if (shotgunWalk == null) shotgunWalk = UnityEditor.AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Animations/Shotgun_Sprint_Fixed.anim");
        if (shotgunRunPrep == null) shotgunRunPrep = UnityEditor.AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Animations/Shotgun_Run_Prep_Fixed.anim");
        if (shotgunRun == null) shotgunRun = UnityEditor.AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Animations/Shotgun_Run_Fixed.anim");
        if (shotgunRunAfter == null) shotgunRunAfter = UnityEditor.AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Animations/Shotgun_Run_After_Fixed.anim");
        if (shotgunFire == null) shotgunFire = UnityEditor.AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Animations/Shotgun_Fire_Fixed.anim");
        if (shotgunEquip == null) shotgunEquip = UnityEditor.AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Animations/Shotgun_Equip_Fixed.anim");
        if (shotgunPrepBefore == null) shotgunPrepBefore = UnityEditor.AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Animations/Shotgun_Preparation_Before_Fixed.anim");
        if (shotgunReloadInsert == null) shotgunReloadInsert = UnityEditor.AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Animations/Shotgun_Reload_Insert_Fixed.anim");
        if (shotgunPrepAfter == null) shotgunPrepAfter = UnityEditor.AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Animations/Shotgun_Preparation_After_Fixed.anim");

        if (rifleIdle == null) rifleIdle = UnityEditor.AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Animations/Rifle_Idle_Fixed.anim");
        if (rifleWalk == null) rifleWalk = UnityEditor.AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Animations/Rifle_Sprint_Fixed.anim");
        if (rifleRunPrep == null) rifleRunPrep = UnityEditor.AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Animations/Rifle_Run_Prep_Fixed.anim");
        if (rifleRun == null) rifleRun = UnityEditor.AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Animations/Rifle_Run_Fixed.anim");
        if (rifleRunAfter == null) rifleRunAfter = UnityEditor.AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Animations/Rifle_Run_After_Fixed.anim");
        if (rifleFire == null) rifleFire = UnityEditor.AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Animations/Rifle_Fire_Fixed.anim");
        if (rifleReload == null) rifleReload = UnityEditor.AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Animations/Rifle_Reload_Fixed.anim");
        if (rifleEquip == null) rifleEquip = UnityEditor.AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Animations/Rifle_Equip_Fixed.anim");

        if (leftDoubleHandPistolReload == null) leftDoubleHandPistolReload = UnityEditor.AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Animations/Left_Double_Hand_Pistol_Reload_Fixed.anim");
        if (leftDoubleHandRifleReload == null) leftDoubleHandRifleReload = UnityEditor.AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Animations/Left_Double_Hand_Rifle_Reload_Fixed.anim");
        if (leftDoubleHandShotgunPrepBefore == null) leftDoubleHandShotgunPrepBefore = UnityEditor.AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Animations/Left_Double_Hand_Shotgun_Preparation_Before_Fixed.anim");
        if (leftDoubleHandShotgunReloadInsert == null) leftDoubleHandShotgunReloadInsert = UnityEditor.AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Animations/Left_Double_Hand_Shotgun_Reload_Insert_Fixed.anim");
        if (leftDoubleHandShotgunPrepAfter == null) leftDoubleHandShotgunPrepAfter = UnityEditor.AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Animations/Left_Double_Hand_Shotgun_Preparation_After_Fixed.anim");
#endif
        AutoLoadDualWieldClipsIfNull();
    }

    // =========================================================================
    // ÇİFT SİLAH (DUAL WIELD) BAĞIMSIZ SOL/SAĞ EL PLAYABLES SİSTEMİ
    // =========================================================================

    private GameObject GetRegisteredWeapon(bool isLeftHand, int weaponId)
    {
        if (weaponId < 1 || weaponId > 3) return null;
        return isLeftHand ? _leftWeapons[weaponId] : _rightWeapons[weaponId];
    }

    private static bool HasAnyDualWeaponClip(DualHandWeaponClips clips)
    {
        return clips.weaponIdle != null
            || clips.weaponFire != null
            || clips.weaponEquip != null
            || clips.weaponWalk != null
            || clips.weaponReload != null;
    }

    private WeaponRestCache GetOrCaptureWeaponRestCache(GameObject wGo, Transform rigParent)
    {
        if (wGo == null) return null;

        Transform tr = wGo.transform;
        FPSWeaponSocket sock = wGo.GetComponent<FPSWeaponSocket>();
        Vector3 attachPos = sock != null ? sock.positionOffset : tr.localPosition;
        Vector3 attachRot = sock != null ? sock.rotationOffset : tr.localEulerAngles;
        Vector3 attachScale = sock != null && sock.scaleOffset != Vector3.zero ? sock.scaleOffset : tr.localScale;
        Matrix4x4 handToRig = (rigParent != null && tr.parent != null)
            ? (rigParent.worldToLocalMatrix * tr.parent.localToWorldMatrix)
            : Matrix4x4.identity;

        Vector3 wLossy = tr.lossyScale;
        Vector3 rLossy = rigParent != null ? rigParent.lossyScale : Vector3.one;
        Vector3 dualScale = new Vector3(
            Mathf.Abs(rLossy.x) > 0.0001f ? wLossy.x / rLossy.x : tr.localScale.x,
            Mathf.Abs(rLossy.y) > 0.0001f ? wLossy.y / rLossy.y : tr.localScale.y,
            Mathf.Abs(rLossy.z) > 0.0001f ? wLossy.z / rLossy.z : tr.localScale.z);

        if (_weaponRestCaches.TryGetValue(wGo, out WeaponRestCache existing))
        {
            if (!existing.hasDualRigMetrics && rigParent != null)
            {
                existing.dualLocalScale = dualScale;
                existing.attachSocketPos = attachPos;
                existing.attachSocketRot = attachRot;
                existing.attachSocketScale = attachScale;
                existing.attachHandToRigMatrix = handToRig;
                existing.hasDualRigMetrics = true;
            }
            return existing;
        }

        Transform[] all = wGo.GetComponentsInChildren<Transform>(true);
        int childCount = Mathf.Max(0, all.Length - 1);
        Transform[] childTrs = new Transform[childCount];
        Vector3[] childPos = new Vector3[childCount];
        Quaternion[] childRot = new Quaternion[childCount];
        Vector3[] childSc = new Vector3[childCount];

        int idx = 0;
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] == tr) continue;
            childTrs[idx] = all[i];
            childPos[idx] = all[i].localPosition;
            childRot[idx] = all[i].localRotation;
            childSc[idx] = all[i].localScale;
            idx++;
        }

        WeaponRestCache cache = new WeaponRestCache
        {
            weaponGo = wGo,
            hasDualRigMetrics = rigParent != null,
            dualLocalScale = dualScale,
            attachSocketPos = attachPos,
            attachSocketRot = attachRot,
            attachSocketScale = attachScale,
            attachHandToRigMatrix = handToRig,
            childTransforms = childTrs,
            childLocalPos = childPos,
            childLocalRot = childRot,
            childLocalScale = childSc
        };
        _weaponRestCaches[wGo] = cache;
        return cache;
    }

    private void RestoreWeaponChildRestPoses(GameObject wGo)
    {
        if (wGo == null) return;
        if (!_weaponRestCaches.TryGetValue(wGo, out WeaponRestCache cache) || cache.childTransforms == null)
            return;

        for (int i = 0; i < cache.childTransforms.Length; i++)
        {
            Transform ct = cache.childTransforms[i];
            if (ct == null) continue;
            ct.localPosition = cache.childLocalPos[i];
            ct.localRotation = cache.childLocalRot[i];
            ct.localScale = cache.childLocalScale[i];
        }
    }

    private void AttachDualWeapon(DualHandChannel ch, int weaponId)
    {
        if (ch == null) return;

        GameObject wGo = GetRegisteredWeapon(ch.isLeftHand, weaponId);
        DualHandWeaponClips clips = GetDualClips(weaponId, ch.isLeftHand);
        if (!enableIndependentDualWeaponClips || wGo == null || !HasAnyDualWeaponClip(clips) || ch.weaponRigGo == null || ch.weaponAnimator == null)
        {
            DetachDualWeapon(ch);
            return;
        }

        if (ch.attachedWeaponGo != null && ch.attachedWeaponGo != wGo)
        {
            DetachDualWeapon(ch);
        }

        FPSWeaponSocket socket = wGo.GetComponent<FPSWeaponSocket>();
        if (socket != null && !_weaponRestCaches.ContainsKey(wGo))
        {
            socket.EnsureParentedToHand();
            socket.ApplyOffsets();
        }

        WeaponRestCache cache = GetOrCaptureWeaponRestCache(wGo, ch.weaponRigGo.transform);

        if (socket != null)
        {
            socket.SetDualAnimationSuspended(true);
        }

        if (wGo.transform.parent != ch.weaponRigGo.transform)
        {
            wGo.transform.SetParent(ch.weaponRigGo.transform, false);
        }

        RestoreWeaponChildRestPoses(wGo);
        if (cache != null)
        {
            wGo.transform.localScale = cache.dualLocalScale;
        }

        ch.weaponAnimator.enabled = true;
        ch.weaponAnimator.Rebind();
        if (ch.weaponOutput.IsOutputValid())
        {
            ch.weaponOutput.SetTarget(ch.weaponAnimator);
        }

        ch.attachedWeaponGo = wGo;
        ch.hasAnimatedWeapon = true;
        ch.hasAppliedWeaponOffset = false;
    }

    private void DetachDualWeapon(DualHandChannel ch)
    {
        if (ch == null) return;

        ch.hasAppliedWeaponOffset = false;
        if (ch.weaponOutput.IsOutputValid())
        {
            ch.weaponOutput.SetTarget(null);
        }
        if (ch.weaponAnimator != null)
        {
            ch.weaponAnimator.enabled = false;
        }

        if (ch.attachedWeaponGo != null)
        {
            RestoreWeaponChildRestPoses(ch.attachedWeaponGo);
            FPSWeaponSocket socket = ch.attachedWeaponGo.GetComponent<FPSWeaponSocket>();
            if (socket != null)
            {
                socket.SetDualAnimationSuspended(false);
            }
            ch.attachedWeaponGo = null;
        }

        ch.hasAnimatedWeapon = false;
    }

    public void SetDualWieldMode(bool enabled, int rightWeaponId, int leftWeaponId, bool playLeftEquip = false, bool playRightEquip = false)
    {
        bool wasDual = _isDualWieldMode;
        _isDualWieldMode = enabled;
        _dualRightWeaponID = Mathf.Clamp(rightWeaponId, 1, 3);
        _dualLeftWeaponID = Mathf.Clamp(leftWeaponId, 1, 3);
        _targetDualBlend = enabled ? 1f : 0f;

        if (!_graph.IsValid())
        {
            UpdateArmMeshVisibility();
            return;
        }

        if (enabled)
        {
            if (_currentWeaponID != _dualRightWeaponID)
            {
                _currentWeaponID = _dualRightWeaponID;
                UpdateMovementPlayables();
            }

            AttachDualWeapon(_dualRightHand, _dualRightWeaponID);
            AttachDualWeapon(_dualLeftHand, _dualLeftWeaponID);

            if (!wasDual || _dualRightHand.weaponId != _dualRightWeaponID)
            {
                UpdateDualChannelMovementPlayables(_dualRightHand, _dualRightWeaponID);
            }
            if (!wasDual || _dualLeftHand.weaponId != _dualLeftWeaponID)
            {
                UpdateDualChannelMovementPlayables(_dualLeftHand, _dualLeftWeaponID);
            }

            SetDualChannelMovementState(_dualRightHand, _currentMovementState);
            SetDualChannelMovementState(_dualLeftHand, _currentMovementState);

            if (playRightEquip) PlayDualHandEquip(_dualRightHand);
            if (playLeftEquip) PlayDualHandEquip(_dualLeftHand);
        }
        else
        {
            if (_holdingMirroredExitPose)
            {
                HardStopAction();
            }
            _isMirroredLeftTwoHandReload = false;
            _holdingMirroredExitPose = false;
            InterruptAllDualActions(smooth: true);
            DetachDualWeapon(_dualRightHand);
            DetachDualWeapon(_dualLeftHand);
            if (_currentWeaponID != _dualRightWeaponID)
            {
                _currentWeaponID = _dualRightWeaponID;
                UpdateMovementPlayables();
            }
            SetMovementState(_currentMovementState);
        }

        UpdateArmMeshVisibility();
    }

    public void SetDualHandWeapon(bool isLeftHand, int weaponId, bool playEquip = true)
    {
        weaponId = Mathf.Clamp(weaponId, 1, 3);
        if (isLeftHand) _dualLeftWeaponID = weaponId;
        else _dualRightWeaponID = weaponId;

        if (!isLeftHand && _currentWeaponID != weaponId)
        {
            _currentWeaponID = weaponId;
            if (!_isDualWieldMode)
            {
                SetWeapon(weaponId, playEquip);
                return;
            }
            UpdateMovementPlayables();
        }

        if (!_graph.IsValid())
        {
            UpdateArmMeshVisibility();
            return;
        }

        DualHandChannel ch = isLeftHand ? _dualLeftHand : _dualRightHand;
        InterruptDualChannelAction(ch, smooth: false);
        if (_isDualWieldMode)
        {
            AttachDualWeapon(ch, weaponId);
        }
        UpdateDualChannelMovementPlayables(ch, weaponId);
        SetDualChannelMovementState(ch, _currentMovementState);

        if (playEquip && _isDualWieldMode)
        {
            PlayDualHandEquip(ch);
        }

        UpdateArmMeshVisibility();
    }

    public void PlayDualReloadWithDuration(bool reloadRight, bool reloadLeft, float desiredDuration, Action onComplete = null)
    {
        if (!_isDualWieldMode)
        {
            PlayReloadWithDuration(desiredDuration, onComplete);
            return;
        }

        if (reloadRight && !reloadLeft)
        {
            PlayDualHandReloadWithDuration(isLeftHand: false, desiredDuration, onComplete);
            return;
        }
        if (reloadLeft && !reloadRight)
        {
            PlayDualHandReloadWithDuration(isLeftHand: true, desiredDuration, onComplete);
            return;
        }

        bool rightStarted = false;
        bool leftStarted = false;

        if (reloadRight && !IsDualHandActionLocked(false))
        {
            bool rWasFiring = _dualRightHand.isActionPlaying && _dualRightHand.activeActionState == WeaponLiveState.Fire;
            PlayerMovementState entryMoveState = _currentMovementState;
            CancelDualChannelRunPhase(_dualRightHand);
            DualHandWeaponClips rClips = GetDualClips(_dualRightHand.weaponId, isLeft: false);
            if (rClips.reload != null)
            {
                WeaponTransitionConfig rTr = GetTransitionConfig(true, _dualRightHand.weaponId);
                float rFadeIn = rTr.GetReloadEntryFadeIn(rWasFiring, entryMoveState);
                float rFadeOut = rTr.GetReloadExitFadeOut(_currentMovementState);
                if (_dualRightHand.weaponId == 1)
                {
                    float holdDur = Mathf.Clamp(GetDualWeaponSpeeds(1).reloadBottomHoldDuration, 0f, 2.50f);
                    float rSpeed;
                    if (desiredDuration > 0.05f)
                    {
                        holdDur = Mathf.Min(holdDur, Mathf.Max(0f, desiredDuration - 0.12f));
                        rSpeed = (rClips.reload.length * DualRightPistolReloadMovingRatio) / Mathf.Max(0.10f, desiredDuration - holdDur);
                    }
                    else
                    {
                        rSpeed = Mathf.Max(0.10f, GetDualWeaponSpeeds(1).reloadAnimSpeed * GetDualHandSpeedMultiplier(false));
                    }
                    PlayDualHandAction(
                        _dualRightHand, rClips.reload, rClips.weaponReload, rSpeed, rFadeIn, rFadeOut, null,
                        allowExtendedFadeOut: false,
                        actionState: WeaponLiveState.Reload,
                        useLiveReloadExitFadeOut: true,
                        holdStartNorm: DualRightPistolReloadHoldStartNorm,
                        holdEndNorm: DualRightPistolReloadHoldEndNorm,
                        holdDuration: holdDur);
                }
                else
                {
                    float fallbackR = Mathf.Max(0.1f, GetDualWeaponSpeeds(_dualRightHand.weaponId).reloadAnimSpeed * GetDualHandSpeedMultiplier(false));
                    float rSpeed = desiredDuration > 0.05f ? (rClips.reload.length / desiredDuration) : fallbackR;
                    PlayDualHandAction(_dualRightHand, rClips.reload, rClips.weaponReload, rSpeed, rFadeIn, rFadeOut, null, allowExtendedFadeOut: (rFadeOut > 0.03f), actionState: WeaponLiveState.Reload, useLiveReloadExitFadeOut: true);
                }
                rightStarted = true;
            }
        }

        if (reloadLeft && !IsDualHandActionLocked(true))
        {
            bool lWasFiring = _dualLeftHand.isActionPlaying && _dualLeftHand.activeActionState == WeaponLiveState.Fire;
            PlayerMovementState entryMoveState = _currentMovementState;
            CancelDualChannelRunPhase(_dualLeftHand);
            DualHandWeaponClips lClips = GetDualClips(_dualLeftHand.weaponId, isLeft: true);
            if (lClips.reload != null)
            {
                float fallbackL = Mathf.Max(0.1f, GetDualWeaponSpeeds(_dualLeftHand.weaponId).reloadAnimSpeed * GetDualHandSpeedMultiplier(true));
                float lSpeed = desiredDuration > 0.05f ? (lClips.reload.length / desiredDuration) : fallbackL;
                WeaponTransitionConfig lTr = GetTransitionConfig(true, _dualLeftHand.weaponId);
                float lFadeIn = lTr.GetReloadEntryFadeIn(lWasFiring, entryMoveState);
                float lFadeOut = lTr.GetReloadExitFadeOut(_currentMovementState);
                PlayDualHandAction(_dualLeftHand, lClips.reload, lClips.weaponReload, lSpeed, lFadeIn, lFadeOut, onComplete, allowExtendedFadeOut: (lFadeOut > 0.03f), actionState: WeaponLiveState.Reload, useLiveReloadExitFadeOut: true);
                leftStarted = true;
            }
        }

        if (!rightStarted && !leftStarted && onComplete != null)
        {
            onComplete.Invoke();
        }
    }

    public void PlayDualHandReloadWithDuration(bool isLeftHand, float desiredDuration, Action onComplete = null)
    {
        if (!_isDualWieldMode)
        {
            PlayReloadWithDuration(desiredDuration, onComplete);
            return;
        }

        DualHandChannel ch = isLeftHand ? _dualLeftHand : _dualRightHand;
        if ((ch.isShotgunFiring || ch.isPistolEquipping) && ch.isActionPlaying) return;
        bool wasFiring = ch.isActionPlaying && ch.activeActionState == WeaponLiveState.Fire;
        PlayerMovementState entryMoveState = _currentMovementState;
        CancelDualChannelRunPhase(ch);
        DualHandWeaponClips clips = GetDualClips(ch.weaponId, isLeftHand);
        if (clips.reload != null)
        {
            WeaponTransitionConfig tr = GetTransitionConfig(true, ch.weaponId);
            float fadeIn = tr.GetReloadEntryFadeIn(wasFiring, entryMoveState);
            float fadeOut = tr.GetReloadExitFadeOut(_currentMovementState);
            if (ch.weaponId == 1 && !isLeftHand)
            {
                float holdDur = Mathf.Clamp(GetDualWeaponSpeeds(1).reloadBottomHoldDuration, 0f, 2.50f);
                float speed;
                if (desiredDuration > 0.05f)
                {
                    holdDur = Mathf.Min(holdDur, Mathf.Max(0f, desiredDuration - 0.12f));
                    speed = (clips.reload.length * DualRightPistolReloadMovingRatio) / Mathf.Max(0.10f, desiredDuration - holdDur);
                }
                else
                {
                    speed = Mathf.Max(0.10f, GetDualWeaponSpeeds(1).reloadAnimSpeed * GetDualHandSpeedMultiplier(false));
                }
                PlayDualHandAction(
                    ch, clips.reload, clips.weaponReload, speed, fadeIn, fadeOut, onComplete,
                    allowExtendedFadeOut: false,
                    actionState: WeaponLiveState.Reload,
                    useLiveReloadExitFadeOut: true,
                    holdStartNorm: DualRightPistolReloadHoldStartNorm,
                    holdEndNorm: DualRightPistolReloadHoldEndNorm,
                    holdDuration: holdDur);
            }
            else
            {
                float fallback = Mathf.Max(0.1f, GetDualWeaponSpeeds(ch.weaponId).reloadAnimSpeed * GetDualHandSpeedMultiplier(isLeftHand));
                float speed = desiredDuration > 0.05f ? (clips.reload.length / desiredDuration) : fallback;
                PlayDualHandAction(ch, clips.reload, clips.weaponReload, speed, fadeIn, fadeOut, onComplete, allowExtendedFadeOut: (fadeOut > 0.03f), actionState: WeaponLiveState.Reload, useLiveReloadExitFadeOut: true);
            }
        }
        else if (onComplete != null)
        {
            onComplete.Invoke();
        }
    }

    public void PlayDualShotgunPrepBefore(bool isLeftHand, Action onComplete = null)
    {
        DualHandChannel ch = isLeftHand ? _dualLeftHand : _dualRightHand;
        if ((ch.isShotgunFiring || ch.isPistolEquipping) && ch.isActionPlaying) return;
        bool wasFiring = ch.isActionPlaying && ch.activeActionState == WeaponLiveState.Fire;
        PlayerMovementState entryMoveState = _currentMovementState;
        CancelDualChannelRunPhase(ch);
        DualHandWeaponClips clips = GetDualClips(2, isLeftHand);
        if (clips.reloadPrepBefore != null)
        {
            float speed = Mathf.Max(0.1f, dualShotgunSpeeds.reloadAnimSpeed * GetDualHandSpeedMultiplier(isLeftHand));
            WeaponTransitionConfig tr = GetTransitionConfig(true, 2);
            float fadeIn = tr.GetReloadEntryFadeIn(wasFiring, entryMoveState);
            PlayDualHandAction(ch, clips.reloadPrepBefore, clips.weaponReloadPrepBefore, speed, fadeIn, 0.02f, onComplete, actionState: WeaponLiveState.Reload);
        }
        else if (onComplete != null)
        {
            onComplete.Invoke();
        }
    }

    public void PlayDualShotgunReloadInsert(bool isLeftHand, Action onComplete = null)
    {
        DualHandChannel ch = isLeftHand ? _dualLeftHand : _dualRightHand;
        if ((ch.isShotgunFiring || ch.isPistolEquipping) && ch.isActionPlaying) return;
        DualHandWeaponClips clips = GetDualClips(2, isLeftHand);
        if (clips.reload != null)
        {
            float speed = Mathf.Max(0.1f, dualShotgunSpeeds.reloadAnimSpeed * GetDualHandSpeedMultiplier(isLeftHand));
            PlayDualHandAction(ch, clips.reload, clips.weaponReload, speed, 0.01f, 0.02f, onComplete, actionState: WeaponLiveState.Reload);
        }
        else if (onComplete != null)
        {
            onComplete.Invoke();
        }
    }

    public void PlayDualShotgunPrepAfter(bool isLeftHand, Action onComplete = null)
    {
        DualHandChannel ch = isLeftHand ? _dualLeftHand : _dualRightHand;
        if ((ch.isShotgunFiring || ch.isPistolEquipping) && ch.isActionPlaying) return;
        DualHandWeaponClips clips = GetDualClips(2, isLeftHand);
        bool useAfter = clips.reloadPrepAfter != null;
        AnimationClip armClip = useAfter ? clips.reloadPrepAfter : clips.reloadPrepBefore;
        AnimationClip wpnClip = useAfter ? clips.weaponReloadPrepAfter : clips.weaponReloadPrepBefore;
        if (armClip != null)
        {
            float speed = Mathf.Max(0.1f, dualShotgunSpeeds.reloadAnimSpeed * GetDualHandSpeedMultiplier(isLeftHand));
            WeaponTransitionConfig tr = GetTransitionConfig(true, 2);
            float fadeOut = tr.GetReloadExitFadeOut(_currentMovementState);
            PlayDualHandAction(ch, armClip, wpnClip, speed, 0.02f, fadeOut, onComplete, allowExtendedFadeOut: (fadeOut > 0.03f), actionState: WeaponLiveState.Reload, useLiveReloadExitFadeOut: true);
        }
        else if (onComplete != null)
        {
            onComplete.Invoke();
        }
    }

    public float GetDualShotgunPrepBeforeDuration(bool isLeftHand)
    {
        DualHandWeaponClips clips = GetDualClips(2, isLeftHand);
        float len = clips.reloadPrepBefore != null ? clips.reloadPrepBefore.length : 0.17f;
        float speed = Mathf.Max(0.1f, dualShotgunSpeeds.reloadAnimSpeed * GetDualHandSpeedMultiplier(isLeftHand));
        return len / speed;
    }

    public float GetDualShotgunInsertDuration(bool isLeftHand)
    {
        DualHandWeaponClips clips = GetDualClips(2, isLeftHand);
        float len = clips.reload != null ? clips.reload.length : 0.45f;
        float speed = Mathf.Max(0.1f, dualShotgunSpeeds.reloadAnimSpeed * GetDualHandSpeedMultiplier(isLeftHand));
        return len / speed;
    }

    public float GetDualShotgunPrepAfterDuration(bool isLeftHand)
    {
        DualHandWeaponClips clips = GetDualClips(2, isLeftHand);
        AnimationClip clip = clips.reloadPrepAfter != null ? clips.reloadPrepAfter : clips.reloadPrepBefore;
        float len = clip != null ? clip.length : 0.25f;
        float speed = Mathf.Max(0.1f, dualShotgunSpeeds.reloadAnimSpeed * GetDualHandSpeedMultiplier(isLeftHand));
        return len / speed;
    }

    public void InterruptDualHandAction(bool isLeftHand, bool smooth = true, bool force = false)
    {
        DualHandChannel ch = isLeftHand ? _dualLeftHand : _dualRightHand;
        InterruptDualChannelAction(ch, smooth, force);
    }

    private DualHandWeaponClips GetDualClips(int weaponId, bool isLeft)
    {
        if (isLeft)
        {
            if (weaponId == 1) return leftPistolClips;
            if (weaponId == 2) return leftShotgunClips;
            return leftRifleClips;
        }
        if (weaponId == 1) return rightPistolClips;
        if (weaponId == 2) return rightShotgunClips;
        return rightRifleClips;
    }

    private void PlayDualHandEquip(DualHandChannel ch, float extraSpeedMultiplier = 1f, bool allowInterrupt = false, Action onComplete = null)
    {
        if (!allowInterrupt && (ch.isShotgunFiring || ch.isPistolEquipping) && ch.isActionPlaying) return;
        DualHandWeaponClips clips = GetDualClips(ch.weaponId, ch.isLeftHand);
        if (clips.equip != null)
        {
            float spd = Mathf.Max(0.1f, GetDualWeaponSpeeds(ch.weaponId).equipAnimSpeed * GetDualHandSpeedMultiplier(ch.isLeftHand) * Mathf.Max(0.25f, extraSpeedMultiplier));
            WeaponTransitionConfig tr = GetTransitionConfig(true, ch.weaponId);
            bool isPistol = ch.weaponId == 1;
            float fadeIn = isPistol ? Mathf.Min(tr.equipFadeIn, 0.012f) : tr.equipFadeIn;
            PlayDualHandAction(
                ch, clips.equip, clips.weaponEquip, spd, fadeIn, tr.equipFadeOut, onComplete,
                isNonInterruptiblePistolEquip: (!allowInterrupt && isPistol),
                allowExtendedFadeOut: (!isPistol && tr.equipFadeOut > 0.03f),
                actionState: WeaponLiveState.Equip,
                holdFullClipBeforeFadeOut: isPistol);
        }
        else if (onComplete != null)
        {
            onComplete.Invoke();
        }
    }

    public void PlayDualHandEquip(bool isLeftHand, float extraSpeedMultiplier = 1f, bool allowInterrupt = false, Action onComplete = null)
    {
        if (!_isDualWieldMode || !_graph.IsValid())
        {
            if (onComplete != null) onComplete.Invoke();
            return;
        }
        PlayDualHandEquip(isLeftHand ? _dualLeftHand : _dualRightHand, extraSpeedMultiplier, allowInterrupt, onComplete);
    }

    public float GetDualHandUnequipDuration(bool isLeftHand, float extraSpeedMultiplier = 1f)
    {
        DualHandChannel ch = isLeftHand ? _dualLeftHand : _dualRightHand;
        DualHandWeaponClips clips = GetDualClips(ch.weaponId, isLeftHand);
        if (clips.unequip == null) return 0f;
        float spd = Mathf.Max(0.1f, GetDualWeaponSpeeds(ch.weaponId).unequipAnimSpeed * GetDualHandSpeedMultiplier(isLeftHand) * Mathf.Max(0.25f, extraSpeedMultiplier));
        return Mathf.Max(0.03f, clips.unequip.length / spd);
    }

    public float GetDualHandEquipDuration(bool isLeftHand, float extraSpeedMultiplier = 1f)
    {
        DualHandChannel ch = isLeftHand ? _dualLeftHand : _dualRightHand;
        DualHandWeaponClips clips = GetDualClips(ch.weaponId, isLeftHand);
        if (clips.equip == null) return 0f;
        float spd = Mathf.Max(0.1f, GetDualWeaponSpeeds(ch.weaponId).equipAnimSpeed * GetDualHandSpeedMultiplier(isLeftHand) * Mathf.Max(0.25f, extraSpeedMultiplier));
        return Mathf.Max(0.03f, clips.equip.length / spd);
    }

    public void EnterTemporaryTwoHandReload(int targetGunId, float blendDuration = -1f, bool mirroredForLeftHand = false)
    {
        _dualBlendDurationOverride = blendDuration > 0.001f
            ? blendDuration
            : Mathf.Max(0.02f, dualReloadModeBlendDuration);

        InterruptAllDualActions(smooth: false);
        DetachDualWeapon(_dualRightHand);
        DetachDualWeapon(_dualLeftHand);

        _isMirroredLeftTwoHandReload = mirroredForLeftHand;
        _holdingMirroredExitPose = false;
        _isDualWieldMode = false;
        _targetDualBlend = 0f;
        _currentWeaponID = Mathf.Clamp(targetGunId, 1, 3);

        if (_graph.IsValid())
        {
            UpdateMovementPlayables();
            SetMovementState(_currentMovementState);
        }
        UpdateArmMeshVisibility();
    }

    public void ExitTemporaryTwoHandReload(int rightWeaponId, int leftWeaponId, bool playLeftEquip, bool playRightEquip, float equipSpeedMultiplier = 1f, float blendDuration = -1f)
    {
        if (_isMirroredLeftTwoHandReload && _actionPlayable.IsValid() && gameObject.activeInHierarchy)
        {
            if (_actionCoroutine != null)
            {
                StopCoroutine(_actionCoroutine);
                _actionCoroutine = null;
            }
            if (_fadeOutCoroutine != null)
            {
                StopCoroutine(_fadeOutCoroutine);
                _fadeOutCoroutine = null;
            }
            _actionPlayable.SetSpeed(0);
            _holdingMirroredExitPose = true;
        }
        else
        {
            _holdingMirroredExitPose = false;
            _isMirroredLeftTwoHandReload = false;
            InterruptAction(smooth: true);
        }

        _dualBlendDurationOverride = blendDuration > 0.001f
            ? blendDuration
            : Mathf.Max(0.02f, dualReloadModeBlendDuration);

        SetDualWieldMode(true, rightWeaponId, leftWeaponId, playLeftEquip: false, playRightEquip: false);

        if (playLeftEquip)
        {
            PlayDualHandEquip(true, equipSpeedMultiplier, allowInterrupt: true);
        }
        if (playRightEquip)
        {
            PlayDualHandEquip(false, equipSpeedMultiplier, allowInterrupt: true);
        }
    }

    public bool HasDualUnequipClip(bool isLeftHand, int weaponId)
    {
        DualHandWeaponClips clips = GetDualClips(weaponId, isLeftHand);
        return clips.unequip != null;
    }

    public void PlayDualHandUnequip(bool isLeftHand, Action onComplete = null, float extraSpeedMultiplier = 1f, bool allowInterrupt = false)
    {
        DualHandChannel ch = isLeftHand ? _dualLeftHand : _dualRightHand;
        if (!allowInterrupt && (ch.isShotgunFiring || ch.isPistolEquipping) && ch.isActionPlaying) return;
        CancelDualChannelRunPhase(ch);
        DualHandWeaponClips clips = GetDualClips(ch.weaponId, isLeftHand);
        if (clips.unequip != null)
        {
            float spd = Mathf.Max(0.1f, GetDualWeaponSpeeds(ch.weaponId).unequipAnimSpeed * GetDualHandSpeedMultiplier(isLeftHand) * Mathf.Max(0.25f, extraSpeedMultiplier));
            WeaponTransitionConfig tr = GetTransitionConfig(true, ch.weaponId);
            bool isPistol = ch.weaponId == 1;
            float fadeIn = isPistol ? Mathf.Min(tr.unequipFadeIn, 0.012f) : tr.unequipFadeIn;
            PlayDualHandAction(
                ch,
                clips.unequip,
                clips.weaponUnequip,
                spd,
                fadeIn,
                tr.unequipFadeOut,
                onComplete,
                isNonInterruptiblePistolEquip: (!allowInterrupt && isPistol),
                allowExtendedFadeOut: (!isPistol && tr.unequipFadeOut > 0.03f),
                actionState: WeaponLiveState.Equip,
                holdFullClipBeforeFadeOut: isPistol);
        }
        else if (onComplete != null)
        {
            onComplete.Invoke();
        }
    }

    private static bool DualHasRunStage(DualHandChannel ch)
    {
        return (ch.weaponId >= 1 && ch.weaponId <= 3)
               && ch.runPrepPlayable.IsValid()
               && ch.runAfterPlayable.IsValid()
               && ch.runPrepLength > 0.01f
               && ch.runAfterLength > 0.01f;
    }

    private void UpdateDualChannelMovementPlayables(DualHandChannel ch, int weaponId)
    {
        ch.weaponId = weaponId;
        if (!_graph.IsValid() || !ch.movementMixer.IsValid()) return;

        DualHandWeaponClips clips = GetDualClips(weaponId, ch.isLeftHand);
        AnimationClip idleClip = clips.idle != null ? clips.idle : clips.fire;
        AnimationClip walkClip = clips.walk != null ? clips.walk : idleClip;
        AnimationClip runClip = clips.run != null ? clips.run : walkClip;
        AnimationClip runPrepClip = clips.runPrep;
        AnimationClip runAfterClip = clips.runAfter;

        DisconnectDualPort(ch.movementMixer, 0, ref ch.idlePlayable);
        DisconnectDualPort(ch.movementMixer, 1, ref ch.walkPlayable);
        DisconnectDualPort(ch.movementMixer, 2, ref ch.runPlayable);
        DisconnectDualPort(ch.movementMixer, 3, ref ch.runPrepPlayable);
        DisconnectDualPort(ch.movementMixer, 4, ref ch.runAfterPlayable);

        ConnectDualPort(ch.movementMixer, 0, idleClip, ref ch.idlePlayable);
        ConnectDualPort(ch.movementMixer, 1, walkClip, ref ch.walkPlayable);
        ConnectDualPort(ch.movementMixer, 2, runClip, ref ch.runPlayable);
        ConnectDualPort(ch.movementMixer, 3, runPrepClip, ref ch.runPrepPlayable);
        ConnectDualPort(ch.movementMixer, 4, runAfterClip, ref ch.runAfterPlayable);

        if (idleClip != null && idleClip == clips.fire && ch.idlePlayable.IsValid())
        {
            ch.idlePlayable.SetSpeed(0);
        }

        if (ch.weaponMovementMixer.IsValid())
        {
            AnimationClip wIdle = clips.weaponIdle != null ? clips.weaponIdle : clips.weaponFire;
            AnimationClip wWalk = clips.weaponWalk != null ? clips.weaponWalk : wIdle;
            AnimationClip wRun = clips.weaponRun != null ? clips.weaponRun : wWalk;
            AnimationClip wRunPrep = clips.weaponRunPrep != null ? clips.weaponRunPrep : wRun;
            AnimationClip wRunAfter = clips.weaponRunAfter != null ? clips.weaponRunAfter : wIdle;

            DisconnectDualPort(ch.weaponMovementMixer, 0, ref ch.weaponIdlePlayable);
            DisconnectDualPort(ch.weaponMovementMixer, 1, ref ch.weaponWalkPlayable);
            DisconnectDualPort(ch.weaponMovementMixer, 2, ref ch.weaponRunPlayable);
            DisconnectDualPort(ch.weaponMovementMixer, 3, ref ch.weaponRunPrepPlayable);
            DisconnectDualPort(ch.weaponMovementMixer, 4, ref ch.weaponRunAfterPlayable);

            ConnectDualPort(ch.weaponMovementMixer, 0, wIdle, ref ch.weaponIdlePlayable);
            ConnectDualPort(ch.weaponMovementMixer, 1, wWalk, ref ch.weaponWalkPlayable);
            ConnectDualPort(ch.weaponMovementMixer, 2, wRun, ref ch.weaponRunPlayable);
            ConnectDualPort(ch.weaponMovementMixer, 3, wRunPrep, ref ch.weaponRunPrepPlayable);
            ConnectDualPort(ch.weaponMovementMixer, 4, wRunAfter, ref ch.weaponRunAfterPlayable);

            if (wIdle != null && wIdle == clips.weaponFire && ch.weaponIdlePlayable.IsValid())
            {
                ch.weaponIdlePlayable.SetSpeed(0);
            }
        }

        ch.runPrepLength = runPrepClip != null ? runPrepClip.length : 0f;
        ch.runAfterLength = runAfterClip != null ? runAfterClip.length : 0f;
        ch.runPhase = RunTransitionPhase.None;

        SyncDualTargetWeights(ch, _currentMovementState);
        ch.currIdle = ch.targetIdle;
        ch.currWalk = ch.targetWalk;
        ch.currRun = ch.targetRun;
        ch.currPrep = 0f;
        ch.currAfter = 0f;
        ch.velIdle = ch.velWalk = ch.velRun = ch.velPrep = ch.velAfter = 0f;

        ch.movementMixer.SetInputWeight(0, ch.currIdle);
        ch.movementMixer.SetInputWeight(1, ch.currWalk);
        ch.movementMixer.SetInputWeight(2, ch.currRun);
        ch.movementMixer.SetInputWeight(3, 0f);
        ch.movementMixer.SetInputWeight(4, 0f);

        if (ch.weaponMovementMixer.IsValid())
        {
            ch.weaponMovementMixer.SetInputWeight(0, ch.currIdle);
            ch.weaponMovementMixer.SetInputWeight(1, ch.currWalk);
            ch.weaponMovementMixer.SetInputWeight(2, ch.currRun);
            ch.weaponMovementMixer.SetInputWeight(3, 0f);
            ch.weaponMovementMixer.SetInputWeight(4, 0f);
        }
    }

    private void DisconnectDualPort(AnimationMixerPlayable mixer, int port, ref AnimationClipPlayable playable)
    {
        if (playable.IsValid())
        {
            _graph.Disconnect(mixer, port);
            playable.Destroy();
        }
    }

    private void ConnectDualPort(AnimationMixerPlayable mixer, int port, AnimationClip clip, ref AnimationClipPlayable playable)
    {
        if (clip != null)
        {
            playable = AnimationClipPlayable.Create(_graph, clip);
            _graph.Connect(playable, 0, mixer, port);
        }
    }

    private void SetDualChannelMovementState(DualHandChannel ch, PlayerMovementState state)
    {
        if (!ch.movementMixer.IsValid()) return;

        if (!DualHasRunStage(ch))
        {
            ch.runPhase = RunTransitionPhase.None;
            SyncDualTargetWeights(ch, state);
            return;
        }

        DualWieldWeaponSpeedConfig dualSpd = GetDualWeaponSpeeds(ch.weaponId);
        float handMul = GetDualHandSpeedMultiplier(ch.isLeftHand);
        float prepSpd = Mathf.Max(0.1f, dualSpd.runPrepSpeed * handMul);
        float afterSpd = Mathf.Max(0.1f, dualSpd.runAfterSpeed * handMul);

        if (state == PlayerMovementState.Run)
        {
            if (ch.runPhase == RunTransitionPhase.None)
            {
                ch.runPhase = RunTransitionPhase.Prep;
                ch.runPrepPlayable.SetSpeed(prepSpd);
                ch.runPrepPlayable.SetTime(0);
                if (ch.weaponRunPrepPlayable.IsValid())
                {
                    ch.weaponRunPrepPlayable.SetSpeed(prepSpd);
                    ch.weaponRunPrepPlayable.SetTime(0);
                }
            }
            else if (ch.runPhase == RunTransitionPhase.After)
            {
                float prog = Mathf.Clamp01((float)ch.runAfterPlayable.GetTime() / ch.runAfterLength);
                double startTime = (1f - prog) * ch.runPrepLength;
                ch.runPhase = RunTransitionPhase.Prep;
                ch.runPrepPlayable.SetSpeed(prepSpd);
                ch.runPrepPlayable.SetTime(startTime);
                if (ch.weaponRunPrepPlayable.IsValid())
                {
                    ch.weaponRunPrepPlayable.SetSpeed(prepSpd);
                    ch.weaponRunPrepPlayable.SetTime(startTime);
                }
            }
        }
        else
        {
            if (ch.runPhase == RunTransitionPhase.Running)
            {
                ch.runPhase = RunTransitionPhase.After;
                ch.runAfterPlayable.SetSpeed(afterSpd);
                ch.runAfterPlayable.SetTime(0);
                if (ch.weaponRunAfterPlayable.IsValid())
                {
                    ch.weaponRunAfterPlayable.SetSpeed(afterSpd);
                    ch.weaponRunAfterPlayable.SetTime(0);
                }
            }
            else if (ch.runPhase == RunTransitionPhase.Prep)
            {
                float prog = Mathf.Clamp01((float)ch.runPrepPlayable.GetTime() / ch.runPrepLength);
                if (prog >= 0.30f)
                {
                    double startTime = (1f - prog) * ch.runAfterLength;
                    ch.runPhase = RunTransitionPhase.After;
                    ch.runAfterPlayable.SetSpeed(afterSpd);
                    ch.runAfterPlayable.SetTime(startTime);
                    if (ch.weaponRunAfterPlayable.IsValid())
                    {
                        ch.weaponRunAfterPlayable.SetSpeed(afterSpd);
                        ch.weaponRunAfterPlayable.SetTime(startTime);
                    }
                }
                else
                {
                    ch.runPhase = RunTransitionPhase.None;
                }
            }
        }

        SyncDualTargetWeights(ch, state);
    }

    private static void SyncDualTargetWeights(DualHandChannel ch, PlayerMovementState moveState)
    {
        if (DualHasRunStage(ch) && ch.runPhase != RunTransitionPhase.None)
        {
            ch.targetIdle = 0f;
            ch.targetWalk = 0f;
            ch.targetRun = ch.runPhase == RunTransitionPhase.Running ? 1f : 0f;
            ch.targetPrep = ch.runPhase == RunTransitionPhase.Prep ? 1f : 0f;
            ch.targetAfter = ch.runPhase == RunTransitionPhase.After ? 1f : 0f;
            return;
        }

        ch.targetIdle = moveState == PlayerMovementState.Idle ? 1f : 0f;
        ch.targetWalk = moveState == PlayerMovementState.Walk ? 1f : 0f;
        ch.targetRun = moveState == PlayerMovementState.Run ? 1f : 0f;
        ch.targetPrep = 0f;
        ch.targetAfter = 0f;
    }

    private void CancelDualChannelRunPhase(DualHandChannel ch)
    {
        ch.runPhase = RunTransitionPhase.None;
        ch.targetPrep = 0f;
        ch.currPrep = 0f;
        ch.velPrep = 0f;
        ch.targetAfter = 0f;
        ch.currAfter = 0f;
        ch.velAfter = 0f;
        SyncDualTargetWeights(ch, _currentMovementState);

        if (ch.movementMixer.IsValid())
        {
            ch.movementMixer.SetInputWeight(3, 0f);
            ch.movementMixer.SetInputWeight(4, 0f);
        }
        if (ch.weaponMovementMixer.IsValid())
        {
            ch.weaponMovementMixer.SetInputWeight(3, 0f);
            ch.weaponMovementMixer.SetInputWeight(4, 0f);
        }
    }

    private void UpdateDualChannel(DualHandChannel ch, float dt)
    {
        if (!ch.movementMixer.IsValid()) return;

        DualWieldWeaponSpeedConfig dualSpd = GetDualWeaponSpeeds(ch.weaponId);
        float handMul = GetDualHandSpeedMultiplier(ch.isLeftHand);
        float tempo = Mathf.Clamp(LocomotionTempoScale, 0.30f, 1.35f);
        float idleSpd = dualSpd.idleSpeed * handMul;
        float walkSpd = dualSpd.walkSpeed * handMul * tempo;
        float runSpd = dualSpd.runSpeed * handMul * tempo;
        float prepSpd = dualSpd.runPrepSpeed * handMul;
        float afterSpd = dualSpd.runAfterSpeed * handMul;

        DualHandWeaponClips clips = GetDualClips(ch.weaponId, ch.isLeftHand);
        if (ch.idlePlayable.IsValid() && clips.idle != null) ch.idlePlayable.SetSpeed(Mathf.Max(0.05f, idleSpd));
        if (ch.walkPlayable.IsValid()) ch.walkPlayable.SetSpeed(Mathf.Max(0.05f, walkSpd));
        if (ch.runPlayable.IsValid()) ch.runPlayable.SetSpeed(Mathf.Max(0.05f, runSpd));
        if (ch.runPrepPlayable.IsValid()) ch.runPrepPlayable.SetSpeed(Mathf.Max(0.05f, prepSpd));
        if (ch.runAfterPlayable.IsValid()) ch.runAfterPlayable.SetSpeed(Mathf.Max(0.05f, afterSpd));

        if (ch.weaponIdlePlayable.IsValid() && clips.weaponIdle != null) ch.weaponIdlePlayable.SetSpeed(Mathf.Max(0.05f, idleSpd));
        if (ch.weaponWalkPlayable.IsValid()) ch.weaponWalkPlayable.SetSpeed(Mathf.Max(0.05f, walkSpd));
        if (ch.weaponRunPlayable.IsValid()) ch.weaponRunPlayable.SetSpeed(Mathf.Max(0.05f, runSpd));
        if (ch.weaponRunPrepPlayable.IsValid()) ch.weaponRunPrepPlayable.SetSpeed(Mathf.Max(0.05f, prepSpd));
        if (ch.weaponRunAfterPlayable.IsValid()) ch.weaponRunAfterPlayable.SetSpeed(Mathf.Max(0.05f, afterSpd));

        if (DualHasRunStage(ch))
        {
            if (ch.runPhase == RunTransitionPhase.Prep)
            {
                float lead = Mathf.Clamp(0.02f * Mathf.Max(0.1f, prepSpd), 0.005f, ch.runPrepLength * 0.25f);
                if (ch.runPrepPlayable.GetTime() >= ch.runPrepLength - lead)
                {
                    ch.runPhase = RunTransitionPhase.Running;
                    if (ch.runPlayable.IsValid()) ch.runPlayable.SetTime(0);
                    if (ch.weaponRunPlayable.IsValid()) ch.weaponRunPlayable.SetTime(0);
                    SyncDualTargetWeights(ch, _currentMovementState);
                }
            }
            else if (ch.runPhase == RunTransitionPhase.After)
            {
                float lead = Mathf.Clamp(0.02f * Mathf.Max(0.1f, afterSpd), 0.005f, ch.runAfterLength * 0.25f);
                if (ch.runAfterPlayable.GetTime() >= ch.runAfterLength - lead)
                {
                    ch.runPhase = RunTransitionPhase.None;
                    SyncDualTargetWeights(ch, _currentMovementState);
                }
            }
        }

        if (dt <= 0.0001f) return;

        float phaseBlend = Mathf.Clamp(dualSpd.runPhaseBlendDuration, 0.01f, 0.30f);
        WeaponTransitionConfig tr = GetTransitionConfig(true, ch.weaponId);
        float activeRunDur = DualHasRunStage(ch) ? phaseBlend : Mathf.Max(0.005f, tr.runTransition);

        ch.currIdle = Mathf.SmoothDamp(ch.currIdle, ch.targetIdle, ref ch.velIdle, Mathf.Max(0.005f, tr.idleTransition), Mathf.Infinity, dt);
        ch.currWalk = Mathf.SmoothDamp(ch.currWalk, ch.targetWalk, ref ch.velWalk, Mathf.Max(0.005f, tr.walkTransition), Mathf.Infinity, dt);
        ch.currRun = Mathf.SmoothDamp(ch.currRun, ch.targetRun, ref ch.velRun, activeRunDur, Mathf.Infinity, dt);
        ch.currPrep = Mathf.SmoothDamp(ch.currPrep, ch.targetPrep, ref ch.velPrep, phaseBlend, Mathf.Infinity, dt);
        ch.currAfter = Mathf.SmoothDamp(ch.currAfter, ch.targetAfter, ref ch.velAfter, phaseBlend, Mathf.Infinity, dt);

        float total = ch.currIdle + ch.currWalk + ch.currRun + ch.currPrep + ch.currAfter;
        if (total > 0.0001f)
        {
            float w0 = ch.currIdle / total;
            float w1 = ch.currWalk / total;
            float w2 = ch.currRun / total;
            float w3 = ch.currPrep / total;
            float w4 = ch.currAfter / total;

            ch.movementMixer.SetInputWeight(0, w0);
            ch.movementMixer.SetInputWeight(1, w1);
            ch.movementMixer.SetInputWeight(2, w2);
            ch.movementMixer.SetInputWeight(3, w3);
            ch.movementMixer.SetInputWeight(4, w4);

            if (ch.weaponMovementMixer.IsValid())
            {
                ch.weaponMovementMixer.SetInputWeight(0, w0);
                ch.weaponMovementMixer.SetInputWeight(1, w1);
                ch.weaponMovementMixer.SetInputWeight(2, w2);
                ch.weaponMovementMixer.SetInputWeight(3, w3);
                ch.weaponMovementMixer.SetInputWeight(4, w4);
            }
        }
    }

    private void PlayDualHandAction(DualHandChannel ch, AnimationClip clip, AnimationClip weaponClip, float speed, float fadeIn, float fadeOut, Action onComplete, bool isNonInterruptibleShotgunFire = false, bool isNonInterruptiblePistolEquip = false, bool allowExtendedFadeOut = false, WeaponLiveState actionState = WeaponLiveState.Fire, bool useLiveReloadExitFadeOut = false, float holdStartNorm = -1f, float holdEndNorm = -1f, float holdDuration = -1f, bool holdFullClipBeforeFadeOut = false)
    {
        if ((ch.isShotgunFiring || ch.isPistolEquipping) && ch.isActionPlaying)
        {
            return;
        }

        if (clip == null || !_graph.IsValid() || !ch.rootMixer.IsValid())
        {
            if (onComplete != null) onComplete.Invoke();
            return;
        }

        if (ch.actionCoroutine != null)
        {
            StopCoroutine(ch.actionCoroutine);
            ch.actionCoroutine = null;
        }
        if (ch.fadeOutCoroutine != null)
        {
            StopCoroutine(ch.fadeOutCoroutine);
            ch.fadeOutCoroutine = null;
        }

        ch.activeActionState = actionState;
        ch.isShotgunFiring = isNonInterruptibleShotgunFire;
        ch.isPistolEquipping = isNonInterruptiblePistolEquip;
        ch.actionCoroutine = StartCoroutine(DualActionRoutine(ch, clip, weaponClip, speed, fadeIn, fadeOut, onComplete, allowExtendedFadeOut, useLiveReloadExitFadeOut, holdStartNorm, holdEndNorm, holdDuration, holdFullClipBeforeFadeOut));
    }

    private void SetDualRootActionWeights(DualHandChannel ch, float moveW, float actionW, bool driveWeapon)
    {
        if (ch.rootMixer.IsValid())
        {
            ch.rootMixer.SetInputWeight(0, moveW);
            ch.rootMixer.SetInputWeight(1, actionW);
        }
        if (ch.weaponRootMixer.IsValid())
        {
            if (driveWeapon)
            {
                ch.weaponRootMixer.SetInputWeight(0, moveW);
                ch.weaponRootMixer.SetInputWeight(1, actionW);
            }
            else
            {
                ch.weaponRootMixer.SetInputWeight(0, 1f);
                ch.weaponRootMixer.SetInputWeight(1, 0f);
            }
        }
    }

    private IEnumerator DualActionRoutine(DualHandChannel ch, AnimationClip clip, AnimationClip weaponClip, float speed, float fadeIn, float fadeOut, Action onComplete, bool allowExtendedFadeOut = false, bool useLiveReloadExitFadeOut = false, float holdStartNorm = -1f, float holdEndNorm = -1f, float holdDuration = -1f, bool holdFullClipBeforeFadeOut = false)
    {
        ch.isActionPlaying = true;

        if (ch.actionPlayable.IsValid())
        {
            _graph.Disconnect(ch.rootMixer, 1);
            ch.actionPlayable.Destroy();
        }
        if (ch.weaponActionPlayable.IsValid() && ch.weaponRootMixer.IsValid())
        {
            _graph.Disconnect(ch.weaponRootMixer, 1);
            ch.weaponActionPlayable.Destroy();
        }

        ch.actionPlayable = AnimationClipPlayable.Create(_graph, clip);
        ch.actionPlayable.SetSpeed(speed);
        ch.actionPlayable.SetTime(0);
        _graph.Connect(ch.actionPlayable, 0, ch.rootMixer, 1);

        bool hasWeaponAction = weaponClip != null && ch.weaponRootMixer.IsValid();
        if (hasWeaponAction)
        {
            ch.weaponActionPlayable = AnimationClipPlayable.Create(_graph, weaponClip);
            ch.weaponActionPlayable.SetSpeed(speed);
            ch.weaponActionPlayable.SetTime(0);
            _graph.Connect(ch.weaponActionPlayable, 0, ch.weaponRootMixer, 1);
        }

        float absSpd = Mathf.Max(0.01f, Mathf.Abs(speed));
        bool useSplitHold = holdStartNorm > 0f && holdEndNorm > holdStartNorm && holdDuration >= 0f;
        float dropRealDur = 0f;
        float bakedHoldClipSpan = 0f;
        float riseRealDur = 0f;
        float clipDuration = clip.length / absSpd;
        bool extendedFadeActive = false;

        if (useSplitHold)
        {
            float dropClipSpan = clip.length * holdStartNorm;
            bakedHoldClipSpan = clip.length * (holdEndNorm - holdStartNorm);
            float riseClipSpan = clip.length * (1f - holdEndNorm);
            dropRealDur = dropClipSpan / absSpd;
            riseRealDur = riseClipSpan / absSpd;
            fadeIn = Mathf.Min(fadeIn, dropRealDur * 0.60f);
        }
        else if (holdFullClipBeforeFadeOut)
        {
            fadeIn = Mathf.Min(fadeIn, clipDuration * 0.20f);
        }
        else if (allowExtendedFadeOut && (fadeIn + fadeOut > clipDuration * 0.75f))
        {
            fadeIn = Mathf.Min(fadeIn, clipDuration * 0.35f);
            extendedFadeActive = true;
        }
        else
        {
            float maxBlendTotal = clipDuration * 0.75f;
            float blendSum = fadeIn + fadeOut;
            if (blendSum > maxBlendTotal && blendSum > 0.0001f)
            {
                float ratio = maxBlendTotal / blendSum;
                fadeIn *= ratio;
                fadeOut *= ratio;
            }
        }

        if (fadeIn <= 0.002f)
        {
            SetDualRootActionWeights(ch, 0f, 1f, hasWeaponAction);
        }
        else
        {
            float t = 0f;
            while (t < fadeIn)
            {
                t += Time.deltaTime;
                float rawW = Mathf.Clamp01(t / fadeIn);
                float w = rawW * rawW * (3f - 2f * rawW);
                SetDualRootActionWeights(ch, 1f - w, w, hasWeaponAction);
                yield return null;
            }
            SetDualRootActionWeights(ch, 0f, 1f, hasWeaponAction);
        }

        float actualFadeIn = fadeIn > 0.002f ? fadeIn : 0f;
        if (useSplitHold)
        {
            float dropRemain = Mathf.Max(0f, dropRealDur - actualFadeIn);
            if (dropRemain > 0f)
            {
                yield return new WaitForSeconds(dropRemain);
            }

            if (holdDuration <= 0.005f)
            {
                double jumpTime = clip.length * holdEndNorm;
                if (ch.actionPlayable.IsValid()) ch.actionPlayable.SetTime(jumpTime);
                if (hasWeaponAction && ch.weaponActionPlayable.IsValid()) ch.weaponActionPlayable.SetTime(jumpTime);
            }
            else
            {
                float holdSpeed = bakedHoldClipSpan / holdDuration;
                if (ch.actionPlayable.IsValid()) ch.actionPlayable.SetSpeed(holdSpeed);
                if (hasWeaponAction && ch.weaponActionPlayable.IsValid()) ch.weaponActionPlayable.SetSpeed(holdSpeed);
                yield return new WaitForSeconds(holdDuration);
                if (ch.actionPlayable.IsValid()) ch.actionPlayable.SetSpeed(speed);
                if (hasWeaponAction && ch.weaponActionPlayable.IsValid()) ch.weaponActionPlayable.SetSpeed(speed);
            }

            if (riseRealDur > 0f)
            {
                yield return new WaitForSeconds(riseRealDur);
            }
        }
        else
        {
            float playDuration;
            if (holdFullClipBeforeFadeOut)
            {
                playDuration = Mathf.Max(0f, clipDuration - actualFadeIn);
            }
            else if (extendedFadeActive)
            {
                playDuration = Mathf.Max(0f, clipDuration * 0.78f - actualFadeIn);
            }
            else
            {
                playDuration = Mathf.Max(0f, clipDuration - actualFadeIn - fadeOut);
            }
            if (playDuration > 0f)
            {
                yield return new WaitForSeconds(playDuration);
            }
        }

        if (useLiveReloadExitFadeOut)
        {
            WeaponTransitionConfig liveTr = GetTransitionConfig(true, ch.weaponId);
            if (liveTr != null)
            {
                fadeOut = liveTr.GetReloadExitFadeOut(_currentMovementState);
            }
        }

        ResetDualChannelIdleToStart(ch);
        if (fadeOut <= 0.002f)
        {
            SetDualRootActionWeights(ch, 1f, 0f, hasWeaponAction);
        }
        else
        {
            float t = 0f;
            while (t < fadeOut)
            {
                t += Time.deltaTime;
                float rawW = Mathf.Clamp01(t / fadeOut);
                float w = rawW * rawW * (3f - 2f * rawW);
                SetDualRootActionWeights(ch, w, 1f - w, hasWeaponAction);
                yield return null;
            }
            SetDualRootActionWeights(ch, 1f, 0f, hasWeaponAction);
        }

        if (ch.actionPlayable.IsValid())
        {
            _graph.Disconnect(ch.rootMixer, 1);
            ch.actionPlayable.Destroy();
        }
        if (ch.weaponActionPlayable.IsValid() && ch.weaponRootMixer.IsValid())
        {
            _graph.Disconnect(ch.weaponRootMixer, 1);
            ch.weaponActionPlayable.Destroy();
        }

        ch.isActionPlaying = false;
        ch.activeActionState = WeaponLiveState.Idle;
        ch.isShotgunFiring = false;
        ch.isPistolEquipping = false;
        ch.actionCoroutine = null;
        if (hasWeaponAction && ch.attachedWeaponGo != null)
        {
            RestoreWeaponChildRestPoses(ch.attachedWeaponGo);
        }
        if (onComplete != null) onComplete.Invoke();
    }

    private void InterruptDualChannelAction(DualHandChannel ch, bool smooth, bool force = false)
    {
        if (!force && (ch.isShotgunFiring || ch.isPistolEquipping) && ch.isActionPlaying) return;

        if (ch.actionCoroutine != null)
        {
            StopCoroutine(ch.actionCoroutine);
            ch.actionCoroutine = null;
        }
        if (ch.fadeOutCoroutine != null)
        {
            StopCoroutine(ch.fadeOutCoroutine);
            ch.fadeOutCoroutine = null;
        }

        if (smooth && gameObject.activeInHierarchy && ch.actionPlayable.IsValid())
        {
            WeaponTransitionConfig tr = GetTransitionConfig(true, ch.weaponId);
            float intDur = (ch.activeActionState == WeaponLiveState.Reload)
                ? tr.GetReloadInterruptFadeOut(_currentMovementState)
                : Mathf.Clamp(tr.interruptFadeOut, 0.01f, 0.30f);
            ch.fadeOutCoroutine = StartCoroutine(DualFastFadeOutRoutine(ch, intDur));
        }
        else
        {
            HardStopDualAction(ch);
        }
    }

    private IEnumerator DualFastFadeOutRoutine(DualHandChannel ch, float duration)
    {
        if (_currentMovementState == PlayerMovementState.Idle)
        {
            ResetDualChannelIdleToStart(ch);
        }
        float t = 0f;
        float startW = ch.rootMixer.IsValid() ? ch.rootMixer.GetInputWeight(1) : 0f;
        bool hasWpn = ch.weaponActionPlayable.IsValid() && ch.weaponRootMixer.IsValid();
        while (t < duration)
        {
            t += Time.deltaTime;
            float rawFactor = Mathf.Clamp01(t / duration);
            float factor = rawFactor * rawFactor * (3f - 2f * rawFactor);
            SetDualRootActionWeights(ch, factor, (1f - factor) * startW, hasWpn);
            yield return null;
        }
        ch.fadeOutCoroutine = null;
        HardStopDualAction(ch);
    }

    private void HardStopDualAction(DualHandChannel ch)
    {
        if (ch.fadeOutCoroutine != null)
        {
            StopCoroutine(ch.fadeOutCoroutine);
            ch.fadeOutCoroutine = null;
        }
        if (ch.actionPlayable.IsValid() && _graph.IsValid())
        {
            _graph.Disconnect(ch.rootMixer, 1);
            ch.actionPlayable.Destroy();
        }
        if (ch.weaponActionPlayable.IsValid() && ch.weaponRootMixer.IsValid() && _graph.IsValid())
        {
            _graph.Disconnect(ch.weaponRootMixer, 1);
            ch.weaponActionPlayable.Destroy();
        }
        SetDualRootActionWeights(ch, 1f, 0f, true);
        ch.isActionPlaying = false;
        ch.activeActionState = WeaponLiveState.Idle;
        ch.isShotgunFiring = false;
        ch.isPistolEquipping = false;
    }

    private static AnimationClip LoadDualClip(string resourceName, string unusedFallbackBlendPath = null)
    {
        AnimationClip clip = Resources.Load<AnimationClip>("DualWieldAnims/" + resourceName);
#if UNITY_EDITOR
        if (clip == null)
        {
            clip = UnityEditor.AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Resources/DualWieldAnims/" + resourceName + ".anim");
        }
#endif
        return clip;
    }

    private static void LoadDualPair(string resourceName, ref AnimationClip armClip, ref AnimationClip weaponClip)
    {
        if (armClip == null) armClip = LoadDualClip(resourceName);
        if (weaponClip == null) weaponClip = LoadDualClip(resourceName + "_Weapon");
    }

    public void AutoLoadDualWieldClipsIfNull()
    {
        // Sol El - Tabanca
        LoadDualPair("Left_Pistol_Fire", ref leftPistolClips.fire, ref leftPistolClips.weaponFire);
        LoadDualPair("Left_Pistol_Idle", ref leftPistolClips.idle, ref leftPistolClips.weaponIdle);
        LoadDualPair("Left_Pistol_Walk", ref leftPistolClips.walk, ref leftPistolClips.weaponWalk);
        LoadDualPair("Left_Pistol_RunPrep", ref leftPistolClips.runPrep, ref leftPistolClips.weaponRunPrep);
        LoadDualPair("Left_Pistol_Run", ref leftPistolClips.run, ref leftPistolClips.weaponRun);
        LoadDualPair("Left_Pistol_RunAfter", ref leftPistolClips.runAfter, ref leftPistolClips.weaponRunAfter);
        LoadDualPair("Left_Pistol_Reload", ref leftPistolClips.reload, ref leftPistolClips.weaponReload);
        LoadDualPair("Left_Pistol_Equip", ref leftPistolClips.equip, ref leftPistolClips.weaponEquip);
        LoadDualPair("Left_Pistol_Unequip", ref leftPistolClips.unequip, ref leftPistolClips.weaponUnequip);

        // Sol El - Tüfek
        LoadDualPair("Left_Rifle_Idle", ref leftRifleClips.idle, ref leftRifleClips.weaponIdle);
        LoadDualPair("Left_Rifle_Walk", ref leftRifleClips.walk, ref leftRifleClips.weaponWalk);
        LoadDualPair("Left_Rifle_RunPrep", ref leftRifleClips.runPrep, ref leftRifleClips.weaponRunPrep);
        LoadDualPair("Left_Rifle_Run", ref leftRifleClips.run, ref leftRifleClips.weaponRun);
        LoadDualPair("Left_Rifle_RunAfter", ref leftRifleClips.runAfter, ref leftRifleClips.weaponRunAfter);
        LoadDualPair("Left_Rifle_Fire", ref leftRifleClips.fire, ref leftRifleClips.weaponFire);
        LoadDualPair("Left_Rifle_Reload", ref leftRifleClips.reload, ref leftRifleClips.weaponReload);
        LoadDualPair("Left_Rifle_Equip", ref leftRifleClips.equip, ref leftRifleClips.weaponEquip);
        LoadDualPair("Left_Rifle_Unequip", ref leftRifleClips.unequip, ref leftRifleClips.weaponUnequip);

        // Sol El - Pompalı
        LoadDualPair("Left_Shotgun_Idle", ref leftShotgunClips.idle, ref leftShotgunClips.weaponIdle);
        LoadDualPair("Left_Shotgun_RunPrep", ref leftShotgunClips.runPrep, ref leftShotgunClips.weaponRunPrep);
        LoadDualPair("Left_Shotgun_Run", ref leftShotgunClips.run, ref leftShotgunClips.weaponRun);
        LoadDualPair("Left_Shotgun_RunAfter", ref leftShotgunClips.runAfter, ref leftShotgunClips.weaponRunAfter);
        LoadDualPair("Left_Shotgun_Fire", ref leftShotgunClips.fire, ref leftShotgunClips.weaponFire);
        LoadDualPair("Left_Shotgun_Reload", ref leftShotgunClips.reload, ref leftShotgunClips.weaponReload);
        LoadDualPair("Left_Shotgun_ReloadPrep", ref leftShotgunClips.reloadPrepBefore, ref leftShotgunClips.weaponReloadPrepBefore);
        LoadDualPair("Left_Shotgun_ReloadPrepAfter", ref leftShotgunClips.reloadPrepAfter, ref leftShotgunClips.weaponReloadPrepAfter);
        LoadDualPair("Left_Shotgun_Equip", ref leftShotgunClips.equip, ref leftShotgunClips.weaponEquip);
        LoadDualPair("Left_Shotgun_Unequip", ref leftShotgunClips.unequip, ref leftShotgunClips.weaponUnequip);

        // Sağ El - Tabanca
        LoadDualPair("Right_Pistol_Fire", ref rightPistolClips.fire, ref rightPistolClips.weaponFire);
        LoadDualPair("Right_Pistol_Idle", ref rightPistolClips.idle, ref rightPistolClips.weaponIdle);
        LoadDualPair("Right_Pistol_Walk", ref rightPistolClips.walk, ref rightPistolClips.weaponWalk);
        LoadDualPair("Right_Pistol_RunPrep", ref rightPistolClips.runPrep, ref rightPistolClips.weaponRunPrep);
        LoadDualPair("Right_Pistol_Run", ref rightPistolClips.run, ref rightPistolClips.weaponRun);
        LoadDualPair("Right_Pistol_RunAfter", ref rightPistolClips.runAfter, ref rightPistolClips.weaponRunAfter);
        LoadDualPair("Right_Pistol_Reload", ref rightPistolClips.reload, ref rightPistolClips.weaponReload);
        LoadDualPair("Right_Pistol_Equip", ref rightPistolClips.equip, ref rightPistolClips.weaponEquip);
        LoadDualPair("Right_Pistol_Unequip", ref rightPistolClips.unequip, ref rightPistolClips.weaponUnequip);

        // Sağ El - Tüfek
        LoadDualPair("Right_Rifle_Idle", ref rightRifleClips.idle, ref rightRifleClips.weaponIdle);
        LoadDualPair("Right_Rifle_Walk", ref rightRifleClips.walk, ref rightRifleClips.weaponWalk);
        LoadDualPair("Right_Rifle_RunPrep", ref rightRifleClips.runPrep, ref rightRifleClips.weaponRunPrep);
        LoadDualPair("Right_Rifle_Run", ref rightRifleClips.run, ref rightRifleClips.weaponRun);
        LoadDualPair("Right_Rifle_RunAfter", ref rightRifleClips.runAfter, ref rightRifleClips.weaponRunAfter);
        LoadDualPair("Right_Rifle_Fire", ref rightRifleClips.fire, ref rightRifleClips.weaponFire);
        LoadDualPair("Right_Rifle_Reload", ref rightRifleClips.reload, ref rightRifleClips.weaponReload);
        LoadDualPair("Right_Rifle_Equip", ref rightRifleClips.equip, ref rightRifleClips.weaponEquip);
        LoadDualPair("Right_Rifle_Unequip", ref rightRifleClips.unequip, ref rightRifleClips.weaponUnequip);

        // Sağ El - Pompalı
        LoadDualPair("Right_Shotgun_Fire", ref rightShotgunClips.fire, ref rightShotgunClips.weaponFire);
        LoadDualPair("Right_Shotgun_Idle", ref rightShotgunClips.idle, ref rightShotgunClips.weaponIdle);
        LoadDualPair("Right_Shotgun_RunPrep", ref rightShotgunClips.runPrep, ref rightShotgunClips.weaponRunPrep);
        LoadDualPair("Right_Shotgun_Run", ref rightShotgunClips.run, ref rightShotgunClips.weaponRun);
        LoadDualPair("Right_Shotgun_RunAfter", ref rightShotgunClips.runAfter, ref rightShotgunClips.weaponRunAfter);
        LoadDualPair("Right_Shotgun_ReloadPrepBefore", ref rightShotgunClips.reloadPrepBefore, ref rightShotgunClips.weaponReloadPrepBefore);
        LoadDualPair("Right_Shotgun_Reload", ref rightShotgunClips.reload, ref rightShotgunClips.weaponReload);
        LoadDualPair("Right_Shotgun_ReloadPrepAfter", ref rightShotgunClips.reloadPrepAfter, ref rightShotgunClips.weaponReloadPrepAfter);
        LoadDualPair("Right_Shotgun_Equip", ref rightShotgunClips.equip, ref rightShotgunClips.weaponEquip);
        LoadDualPair("Right_Shotgun_Unequip", ref rightShotgunClips.unequip, ref rightShotgunClips.weaponUnequip);
    }

    void Reset()
    {
        FindTargetAnimator();
        AutoLoadClipsIfNull();
    }
}
