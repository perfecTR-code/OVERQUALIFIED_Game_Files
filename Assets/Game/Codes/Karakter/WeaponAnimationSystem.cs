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
[DefaultExecutionOrder(5)]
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
    private Transform _cachedLeftHandBone;
    private readonly bool[] _hasLeftAnimatedHandPose = new bool[4];
    private readonly Vector3[] _leftAnimatedHandPos = new Vector3[4];
    private readonly Quaternion[] _leftAnimatedHandRot = new Quaternion[4];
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

        public void CopyFrom(DualWieldWeaponSpeedConfig other)
        {
            if (other == null) return;
            idleSpeed = other.idleSpeed;
            walkSpeed = other.walkSpeed;
            runPrepSpeed = other.runPrepSpeed;
            runSpeed = other.runSpeed;
            runAfterSpeed = other.runAfterSpeed;
            runPhaseBlendDuration = other.runPhaseBlendDuration;
            fireAnimSpeed = other.fireAnimSpeed;
            reloadAnimSpeed = other.reloadAnimSpeed;
            reloadBottomHoldDuration = other.reloadBottomHoldDuration;
            equipAnimSpeed = other.equipAnimSpeed;
            unequipAnimSpeed = other.unequipAnimSpeed;
        }
    }

    public const float DualRightPistolReloadHoldStartNorm = 22f / 70f;
    public const float DualRightPistolReloadHoldEndNorm = 48f / 70f;
    public const float DualRightPistolReloadMovingRatio = (22f + (70f - 48f)) / 70f; // 44 / 70

    [Serializable]
    public class WeaponTransitionConfig
    {
        [Range(0.01f, 0.40f)] public float generalSmoothness = 0.14f;
        [Range(0.01f, 0.50f)] public float idleTransition = 0.18f;
        [Range(0.01f, 0.50f)] public float walkTransition = 0.18f;
        [Range(0.01f, 0.50f)] public float runTransition = 0.14f;
        [Range(0.00f, 0.25f)] public float fireFadeIn = 0.02f;
        [Range(0.00f, 0.40f)] public float fireFadeOut = 0.08f;
        [Range(0.02f, 0.30f)] public float fireFromRunTransition = 0.085f;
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
            fireFromRunTransition = other.fireFromRunTransition;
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
            fireFromRunTransition = Mathf.Clamp(v * 0.60f, 0.02f, 0.25f);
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

        if (twoHandPistolTransitions.fireFromRunTransition <= 0.005f) twoHandPistolTransitions.fireFromRunTransition = 0.085f;
        if (twoHandShotgunTransitions.fireFromRunTransition <= 0.005f) twoHandShotgunTransitions.fireFromRunTransition = 0.085f;
        if (twoHandRifleTransitions.fireFromRunTransition <= 0.005f) twoHandRifleTransitions.fireFromRunTransition = 0.085f;
        if (dualPistolTransitions.fireFromRunTransition <= 0.005f) dualPistolTransitions.fireFromRunTransition = 0.085f;
        if (dualShotgunTransitions.fireFromRunTransition <= 0.005f) dualShotgunTransitions.fireFromRunTransition = 0.085f;
        if (dualRifleTransitions.fireFromRunTransition <= 0.005f) dualRifleTransitions.fireFromRunTransition = 0.085f;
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
    public DualWieldWeaponSpeedConfig dualLeftPistolSpeeds = new DualWieldWeaponSpeedConfig { reloadBottomHoldDuration = 0.55f };
    public DualWieldWeaponSpeedConfig dualLeftShotgunSpeeds = new DualWieldWeaponSpeedConfig();
    public DualWieldWeaponSpeedConfig dualLeftRifleSpeeds = new DualWieldWeaponSpeedConfig { fireAnimSpeed = 0.65f };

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
        public bool suppressActionCameraShake;
        public readonly AdditiveFireChannel additiveFire = new AdditiveFireChannel();
        public float fireRunExitTimer;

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

    private sealed class AdditiveFireChannel
    {
        public bool isActive;
        public AnimationClip armClip;
        public AnimationClip weaponClip;
        public float time;
        public float speed = 1f;
        public float clipLength;
        public float fadeOutDuration = 0.025f;
        public float currentWeight;
        public Action onComplete;

        // Seri atışta sert kesilmeyi önleyen kısa önceki atış kuyruğu
        public bool hasPrevTail;
        public AnimationClip prevArmClip;
        public AnimationClip prevWeaponClip;
        public float prevTime;
        public float prevStartWeight;
        public float prevTailElapsed;
        public float prevTailDuration = 0.04f;

        // Bir sonraki kare başında additive öncesi pozu geri yükleme tamponları
        public bool hasSavedPreAdditive;
        public Transform[] savedTransforms;
        public Vector3[] savedLocalPos;
        public Quaternion[] savedLocalRot;
        public int savedCount;

        // Kemik ve silah alt parça önbelleği (GC-free)
        public Transform cachedArmRoot;
        public Transform[] armBones;
        public bool[] armBoneSkip;
        public Vector3[] armBasePos;
        public Vector3[] armRefPos;
        public Vector3[] armCurPos;
        public Vector3[] armPrevPos;
        public Quaternion[] armBaseRot;
        public Quaternion[] armRefRot;
        public Quaternion[] armCurRot;
        public Quaternion[] armPrevRot;

        public Transform cachedHandBone;
        public Transform cachedCameraBone;
        public bool cameraBoneSearched;
        public GameObject cachedWeaponGo;
        public Transform[] weaponChildren;
        public Vector3[] childBasePos;
        public Vector3[] childRefPos;
        public Vector3[] childCurPos;
        public Vector3[] childPrevPos;
        public Quaternion[] childBaseRot;
        public Quaternion[] childRefRot;
        public Quaternion[] childCurRot;
        public Quaternion[] childPrevRot;

        // Cached t=0 reference pose (invalidated when clip/rig changes)
        public AnimationClip cachedRefArmClip;
        public Transform cachedRefArmRoot;
        public AnimationClip cachedRefWeaponClip;
        public GameObject cachedRefWeaponGo;
        public Vector3 cachedRefRelPos;
        public Quaternion cachedRefRelRot = Quaternion.identity;
    }

    private sealed class CachedClipInfo
    {
        public string name;
        public float length;
        public bool isLooping;
        public AnimatedCameraCurveDatabase.CurveHandle curveHandle;
        public bool curveChecked;
    }

    private static readonly Dictionary<AnimationClip, CachedClipInfo> s_ClipInfoCache = new Dictionary<AnimationClip, CachedClipInfo>(64);
    private readonly Dictionary<GameObject, WeaponMagazineReload> _magReloadCache = new Dictionary<GameObject, WeaponMagazineReload>(8);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticClipInfoCache()
    {
        s_ClipInfoCache.Clear();
    }

    private static CachedClipInfo GetOrCacheClipInfo(AnimationClip clip)
    {
        if (clip == null) return null;
        if (s_ClipInfoCache.TryGetValue(clip, out CachedClipInfo info))
        {
            return info;
        }
        info = new CachedClipInfo
        {
            name = clip.name,
            length = clip.length,
            isLooping = clip.isLooping
        };
        s_ClipInfoCache[clip] = info;
        return info;
    }

    private static bool TryEvalClipCamera(AnimationClip clip, float sampleTime, out Vector3 eulerDeg, out Vector3 posMeters, out CachedClipInfo info)
    {
        eulerDeg = Vector3.zero;
        posMeters = Vector3.zero;
        info = GetOrCacheClipInfo(clip);
        if (info == null) return false;
        if (!info.curveChecked)
        {
            info.curveChecked = true;
            AnimatedCameraCurveDatabase.TryGetHandle(info.name, out info.curveHandle);
        }
        if (info.curveHandle == null) return false;
        return AnimatedCameraCurveDatabase.TryEvaluate(info.curveHandle, sampleTime, out eulerDeg, out posMeters);
    }

    private WeaponMagazineReload GetCachedMagReload(GameObject weaponGo)
    {
        if (weaponGo == null) return null;
        if (_magReloadCache.TryGetValue(weaponGo, out WeaponMagazineReload cached))
        {
            return cached;
        }
        WeaponMagazineReload found = weaponGo.GetComponentInChildren<WeaponMagazineReload>(true);
        _magReloadCache[weaponGo] = found;
        return found;
    }

    private static IEnumerator WaitSecondsZeroAlloc(float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            yield return null;
        }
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
    private readonly AdditiveFireChannel _twoHandAdditiveFire = new AdditiveFireChannel();
    private float _twoHandFireRunExitTimer = 0f;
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
    public PlayerMovementState CurrentMovementState => _currentMovementState;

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
        return GetDualWeaponSpeeds(weaponId, isLeftHand: false);
    }

    public DualWieldWeaponSpeedConfig GetDualWeaponSpeeds(int weaponId, bool isLeftHand)
    {
        if (isLeftHand)
        {
            if (weaponId == 1)
            {
                if (dualLeftPistolSpeeds == null) dualLeftPistolSpeeds = new DualWieldWeaponSpeedConfig { reloadBottomHoldDuration = 0.55f };
                return dualLeftPistolSpeeds;
            }
            if (weaponId == 2)
            {
                if (dualLeftShotgunSpeeds == null) dualLeftShotgunSpeeds = new DualWieldWeaponSpeedConfig();
                return dualLeftShotgunSpeeds;
            }
            if (dualLeftRifleSpeeds == null) dualLeftRifleSpeeds = new DualWieldWeaponSpeedConfig { fireAnimSpeed = 0.65f };
            return dualLeftRifleSpeeds;
        }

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

        float spd = Mathf.Max(0.1f, GetDualWeaponSpeeds(2, isLeftHand).reloadAnimSpeed * GetDualHandSpeedMultiplier(isLeftHand));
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

        AnimatedCameraCurveDatabase.Prewarm();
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
        ClearAllLeftTemporaryTwoHandOverrides();
        _actionCoroutine = null;
        _fadeOutCoroutine = null;
        _twoHandFireRunExitTimer = 0f;
        StopAdditiveFire(_twoHandAdditiveFire, GetRegisteredWeapon(false, 1));

        _dualRightHand.isActionPlaying = false;
        _dualRightHand.activeActionState = WeaponLiveState.Idle;
        _dualRightHand.isShotgunFiring = false;
        _dualRightHand.isPistolEquipping = false;
        _dualRightHand.suppressActionCameraShake = false;
        _dualRightHand.actionCoroutine = null;
        _dualRightHand.fadeOutCoroutine = null;
        _dualRightHand.fireRunExitTimer = 0f;
        StopDualAdditiveFire(_dualRightHand);

        _dualLeftHand.isActionPlaying = false;
        _dualLeftHand.activeActionState = WeaponLiveState.Idle;
        _dualLeftHand.isShotgunFiring = false;
        _dualLeftHand.isPistolEquipping = false;
        _dualLeftHand.suppressActionCameraShake = false;
        _dualLeftHand.actionCoroutine = null;
        _dualLeftHand.fadeOutCoroutine = null;
        _dualLeftHand.fireRunExitTimer = 0f;
        StopDualAdditiveFire(_dualLeftHand);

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
            targetAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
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
        RestoreAdditivePrePose(_twoHandAdditiveFire);
        RestoreAdditivePrePose(_dualRightHand.additiveFire);
        RestoreAdditivePrePose(_dualLeftHand.additiveFire);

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
                    SetPlayableTimeClean(_runPlayable, 0);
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

        // Uzun süreli döngüsel 2H kliplerde double/float zaman birikimini güvenli aralıkta sar
        WrapLoopingPlayableTimeIfLarge(_idlePlayable);
        WrapLoopingPlayableTimeIfLarge(_walkPlayable);
        WrapLoopingPlayableTimeIfLarge(_runPlayable);

        // Katman 0 + Katman 1/2 Dual-Wield harmanlama ve kanal güncellemeleri
        float dt = Time.deltaTime;
        AdvanceAdditiveFire(_twoHandAdditiveFire, dt, GetRegisteredWeapon(false, 1));
        AdvanceAdditiveFire(_dualRightHand.additiveFire, dt, _dualRightHand.attachedWeaponGo);
        AdvanceAdditiveFire(_dualLeftHand.additiveFire, dt, _dualLeftHand.attachedWeaponGo);
        if (_currentMovementState == PlayerMovementState.Run)
        {
            _twoHandFireRunExitTimer = 0f;
        }
        else if (_twoHandFireRunExitTimer > 0f)
        {
            _twoHandFireRunExitTimer = Mathf.Max(0f, _twoHandFireRunExitTimer - dt);
        }
        if (_layerMixer.IsValid())
        {
            float activeDualBlendDur = _dualBlendDurationOverride > 0.001f
                ? _dualBlendDurationOverride
                : dualWieldBlendDuration;
            float blendStep = (dt <= 0.0001f)
                ? 0f
                : (activeDualBlendDur > 0.001f ? (dt / activeDualBlendDur) : 1f);
            _dualBlend = Mathf.MoveTowards(_dualBlend, _targetDualBlend, blendStep);
            if (Mathf.Abs(_dualBlend - _targetDualBlend) <= 0.0001f)
            {
                _dualBlend = _targetDualBlend;
                _dualBlendDurationOverride = -1f;
            }
            float smoothDual = _dualBlend * _dualBlend * (3f - 2f * _dualBlend);
            _layerMixer.SetInputWeight(1, smoothDual);
            _layerMixer.SetInputWeight(2, smoothDual);

            if (_holdingMirroredExitPose && _dualBlend >= 0.995f)
            {
                _holdingMirroredExitPose = false;
                _isMirroredLeftTwoHandReload = false;
                if (_actionCoroutine != null)
                {
                    StopCoroutine(_actionCoroutine);
                    _actionCoroutine = null;
                }
                HardStopAction();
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
            float idleSmooth = Mathf.Max(0.005f, tr.idleTransition);
            float walkSmooth = Mathf.Max(0.005f, tr.walkTransition);
            if (_twoHandFireRunExitTimer > 0f && _currentWeaponID == 1)
            {
                float runExitSmooth = Mathf.Clamp(tr.fireFromRunTransition, 0.02f, 0.30f);
                idleSmooth = runExitSmooth;
                walkSmooth = runExitSmooth;
                activeRunDuration = runExitSmooth;
            }

            _currentWeightIdle     = Mathf.SmoothDamp(_currentWeightIdle,     _targetWeightIdle,     ref _velWeightIdle,     idleSmooth,         Mathf.Infinity, dt);
            _currentWeightWalk     = Mathf.SmoothDamp(_currentWeightWalk,     _targetWeightWalk,     ref _velWeightWalk,     walkSmooth,         Mathf.Infinity, dt);
            _currentWeightRun      = Mathf.SmoothDamp(_currentWeightRun,      _targetWeightRun,      ref _velWeightRun,      activeRunDuration,  Mathf.Infinity, dt);
            _currentWeightRunPrep  = Mathf.SmoothDamp(_currentWeightRunPrep,  _targetWeightRunPrep,  ref _velWeightRunPrep,  phaseBlend,         Mathf.Infinity, dt);
            _currentWeightRunAfter = Mathf.SmoothDamp(_currentWeightRunAfter, _targetWeightRunAfter, ref _velWeightRunAfter, phaseBlend,         Mathf.Infinity, dt);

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
        if (_isDualWieldMode)
        {
            ApplyDualAdditiveFire(_dualRightHand);
            ApplyDualAdditiveFire(_dualLeftHand);
            ApplyDualWeaponSocketAdjustments(_dualRightHand);
            ApplyDualWeaponSocketAdjustments(_dualLeftHand);
            CaptureLeftAnimatedHandAlignment(_dualLeftHand, allowDuringAction: false);
        }
        else if (_currentWeaponID == 1)
        {
            ApplyTwoHandAdditiveFire();
        }
    }

    private static Quaternion NormalizeSafeDelta(Quaternion q)
    {
        float magSq = q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w;
        if (float.IsNaN(magSq) || float.IsInfinity(magSq) || magSq < 0.000001f)
            return Quaternion.identity;
        float invMag = 1f / Mathf.Sqrt(magSq);
        float x = q.x * invMag;
        float y = q.y * invMag;
        float z = q.z * invMag;
        float w = q.w * invMag;
        if (w < 0f)
        {
            x = -x; y = -y; z = -z; w = -w;
        }
        return new Quaternion(x, y, z, w);
    }

    private static void EnsureSavedBufferCapacity(AdditiveFireChannel af, int required)
    {
        if (af.savedTransforms == null || af.savedTransforms.Length < required)
        {
            af.savedTransforms = new Transform[required];
            af.savedLocalPos = new Vector3[required];
            af.savedLocalRot = new Quaternion[required];
        }
    }

    private static void RestoreAdditivePrePose(AdditiveFireChannel af)
    {
        if (af == null || !af.hasSavedPreAdditive || af.savedTransforms == null)
            return;

        for (int i = 0; i < af.savedCount; i++)
        {
            Transform tr = af.savedTransforms[i];
            if (tr == null) continue;
            tr.localPosition = af.savedLocalPos[i];
            tr.localRotation = af.savedLocalRot[i];
        }
        af.hasSavedPreAdditive = false;
        af.savedCount = 0;
    }

    private void StopDualAdditiveFire(DualHandChannel ch)
    {
        if (ch == null) return;
        RestoreDualWeaponPreOffsetPose(ch);
        StopAdditiveFire(ch.additiveFire, ch.attachedWeaponGo);
    }

    private void StopAdditiveFire(AdditiveFireChannel af, GameObject weaponGoToRestore = null)
    {
        if (af == null) return;
        RestoreAdditivePrePose(af);
        af.isActive = false;
        af.hasPrevTail = false;
        af.currentWeight = 0f;
        af.time = 0f;
        af.onComplete = null;
        af.armClip = null;
        af.weaponClip = null;
        af.prevArmClip = null;
        af.prevWeaponClip = null;

        if (weaponGoToRestore != null)
        {
            WeaponMagazineReload mag = GetCachedMagReload(weaponGoToRestore);
            if (mag == null || !mag.IsReloading)
            {
                RestoreWeaponChildRestPoses(weaponGoToRestore);
            }
        }
    }

    private static void TriggerAdditiveFire(AdditiveFireChannel af, AnimationClip armClip, AnimationClip weaponClip, float speed, float fadeOut, Action onComplete)
    {
        if (af == null || armClip == null)
        {
            onComplete?.Invoke();
            return;
        }

        if (af.isActive && af.armClip != null && af.currentWeight > 0.01f)
        {
            af.prevArmClip = af.armClip;
            af.prevWeaponClip = af.weaponClip;
            af.prevTime = af.time;
            af.prevStartWeight = af.currentWeight;
            af.prevTailElapsed = 0f;
            af.prevTailDuration = 0.04f;
            af.hasPrevTail = true;
        }
        else
        {
            af.hasPrevTail = false;
        }

        af.isActive = true;
        af.armClip = armClip;
        af.weaponClip = weaponClip;
        af.time = 0f;
        af.speed = Mathf.Max(0.1f, speed);
        af.clipLength = Mathf.Max(0.01f, armClip.length);
        af.fadeOutDuration = Mathf.Clamp(fadeOut, 0.015f, 0.08f);
        af.currentWeight = 1f;
        af.onComplete = onComplete;
    }

    private void AdvanceAdditiveFire(AdditiveFireChannel af, float dt, GameObject weaponGoForRestore)
    {
        if (af == null || !af.isActive || dt <= 0.0001f)
            return;

        af.time += dt * af.speed;
        if (af.hasPrevTail)
        {
            af.prevTailElapsed += dt;
            if (af.prevTailElapsed >= af.prevTailDuration)
            {
                af.hasPrevTail = false;
            }
        }

        if (af.time >= af.clipLength)
        {
            Action cb = af.onComplete;
            StopAdditiveFire(af, weaponGoForRestore);
            cb?.Invoke();
            return;
        }

        float remain = (af.clipLength - af.time) / Mathf.Max(0.01f, af.speed);
        if (remain < af.fadeOutDuration && af.fadeOutDuration > 0.001f)
        {
            float u = Mathf.Clamp01(remain / af.fadeOutDuration);
            af.currentWeight = u * u * (3f - 2f * u);
        }
        else
        {
            af.currentWeight = 1f;
        }
    }

    private static void EnsureAdditiveArmCache(AdditiveFireChannel af, Transform armRoot)
    {
        if (af.cachedArmRoot == armRoot && af.armBones != null && af.armBones.Length > 0)
            return;

        af.cachedArmRoot = armRoot;
        if (armRoot == null)
        {
            af.armBones = Array.Empty<Transform>();
            af.armBoneSkip = Array.Empty<bool>();
            return;
        }

        Transform[] bones = armRoot.GetComponentsInChildren<Transform>(true);
        int count = bones.Length;
        af.armBones = bones;
        af.armBoneSkip = new bool[count];
        for (int i = 0; i < count; i++)
        {
            Transform tr = bones[i];
            // Soket kök objesi (Pistol_L vb.) ve kamera kemiği asla additive ile değiştirilmez
            af.armBoneSkip[i] = (tr == null || tr.GetComponent<FPSWeaponSocket>() != null || tr.name == "camera");
        }

        af.armBasePos = new Vector3[count];
        af.armRefPos = new Vector3[count];
        af.armCurPos = new Vector3[count];
        af.armPrevPos = new Vector3[count];
        af.armBaseRot = new Quaternion[count];
        af.armRefRot = new Quaternion[count];
        af.armCurRot = new Quaternion[count];
        af.armPrevRot = new Quaternion[count];
        af.cachedRefArmClip = null;
        af.cachedRefArmRoot = null;
        af.cachedRefWeaponClip = null;
        af.cachedRefWeaponGo = null;
    }

    private static void EnsureAdditiveWeaponChildCache(AdditiveFireChannel af, GameObject weaponGo)
    {
        if (af.cachedWeaponGo == weaponGo && af.weaponChildren != null)
            return;

        af.cachedWeaponGo = weaponGo;
        if (weaponGo == null)
        {
            af.weaponChildren = Array.Empty<Transform>();
            return;
        }

        Transform root = weaponGo.transform;
        Transform[] all = weaponGo.GetComponentsInChildren<Transform>(true);
        int count = Mathf.Max(0, all.Length - 1);
        Transform[] children = new Transform[count];
        int idx = 0;
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] == root) continue;
            children[idx++] = all[i];
        }

        af.weaponChildren = children;
        af.childBasePos = new Vector3[count];
        af.childRefPos = new Vector3[count];
        af.childCurPos = new Vector3[count];
        af.childPrevPos = new Vector3[count];
        af.childBaseRot = new Quaternion[count];
        af.childRefRot = new Quaternion[count];
        af.childCurRot = new Quaternion[count];
        af.childPrevRot = new Quaternion[count];
        af.cachedRefWeaponClip = null;
        af.cachedRefWeaponGo = null;
    }

    private void ApplyTwoHandAdditiveFire()
    {
        AdditiveFireChannel af = _twoHandAdditiveFire;
        if (!af.isActive || af.armClip == null || targetAnimator == null)
            return;

        Transform armRoot = af.cachedArmRoot != null ? af.cachedArmRoot : targetAnimator.transform.Find("Armature");
        if (armRoot == null) return;

        EnsureAdditiveArmCache(af, armRoot);
        Transform[] bones = af.armBones;
        bool[] skip = af.armBoneSkip;
        int boneCount = bones.Length;
        if (boneCount == 0) return;

        if (!af.cameraBoneSearched)
        {
            af.cameraBoneSearched = true;
            for (int i = 0; i < boneCount; i++)
            {
                if (bones[i] != null && bones[i].name == "camera")
                {
                    af.cachedCameraBone = bones[i];
                    break;
                }
            }
        }
        bool hasCamBone = af.cachedCameraBone != null;
        Vector3 savedCamPos = hasCamBone ? af.cachedCameraBone.localPosition : Vector3.zero;
        Quaternion savedCamRot = hasCamBone ? af.cachedCameraBone.localRotation : Quaternion.identity;

        // Adım A: Mevcut canlı (Idle/Walk/Run) pozunu kaydet
        EnsureSavedBufferCapacity(af, boneCount);
        int sIdx = 0;
        for (int i = 0; i < boneCount; i++)
        {
            Transform tr = bones[i];
            if (skip[i] || tr == null) continue;
            Vector3 lp = tr.localPosition;
            Quaternion lr = tr.localRotation;
            af.armBasePos[i] = lp;
            af.armBaseRot[i] = lr;
            af.savedTransforms[sIdx] = tr;
            af.savedLocalPos[sIdx] = lp;
            af.savedLocalRot[sIdx] = lr;
            sIdx++;
        }
        af.savedCount = sIdx;
        af.hasSavedPreAdditive = true;

        // Adım B: Referans (t = 0) pozunu klip değişmedikçe önbellekten kullan
        if (af.cachedRefArmClip != af.armClip || af.cachedRefArmRoot != armRoot)
        {
            af.armClip.SampleAnimation(targetAnimator.gameObject, 0f);
            for (int i = 0; i < boneCount; i++)
            {
                Transform tr = bones[i];
                if (skip[i] || tr == null) continue;
                af.armRefPos[i] = tr.localPosition;
                af.armRefRot[i] = tr.localRotation;
            }
            af.cachedRefArmClip = af.armClip;
            af.cachedRefArmRoot = armRoot;
        }

        // Adım C: Seri atışta önceki atış kuyruğu
        float prevW = 0f;
        if (af.hasPrevTail && af.prevArmClip == af.armClip && af.prevTailDuration > 0.001f)
        {
            float p = Mathf.Clamp01(af.prevTailElapsed / af.prevTailDuration);
            prevW = af.prevStartWeight * (1f - (p * p * (3f - 2f * p)));
            if (prevW > 0.001f)
            {
                af.prevArmClip.SampleAnimation(targetAnimator.gameObject, Mathf.Clamp(af.prevTime, 0f, af.prevArmClip.length));
                for (int i = 0; i < boneCount; i++)
                {
                    Transform tr = bones[i];
                    if (skip[i] || tr == null) continue;
                    af.armPrevPos[i] = tr.localPosition;
                    af.armPrevRot[i] = tr.localRotation;
                }
            }
        }

        // Adım D: Güncel ateş karesini örnekle
        float sampleT = Mathf.Clamp(af.time, 0f, af.clipLength);
        af.armClip.SampleAnimation(targetAnimator.gameObject, sampleT);
        for (int i = 0; i < boneCount; i++)
        {
            Transform tr = bones[i];
            if (skip[i] || tr == null) continue;
            af.armCurPos[i] = tr.localPosition;
            af.armCurRot[i] = tr.localRotation;
        }

        // Adım E: Farkları (delta) canlı pozun üzerine ekle (önce camera kemiğini SampleAnimation etkisinden kurtar)
        if (hasCamBone)
        {
            af.cachedCameraBone.localPosition = savedCamPos;
            af.cachedCameraBone.localRotation = savedCamRot;
        }
        float w = af.currentWeight;
        float denom = w + prevW;
        float curBlend = (prevW > 0.001f && denom > 0.001f) ? (w / denom) : 1f;
        float prevBlend = (prevW > 0.001f && denom > 0.001f) ? (prevW / denom) : 0f;
        float totalW = (prevW > 0.001f) ? Mathf.Max(w, prevW) : w;
        for (int i = 0; i < boneCount; i++)
        {
            Transform tr = bones[i];
            if (skip[i] || tr == null) continue;
            Vector3 dPos;
            Quaternion dRot;
            if (prevW > 0.001f)
            {
                Vector3 rawCurPos = af.armCurPos[i] - af.armRefPos[i];
                Vector3 rawPrevPos = af.armPrevPos[i] - af.armRefPos[i];
                dPos = (rawCurPos * curBlend + rawPrevPos * prevBlend) * totalW;

                Quaternion rawCurRot = NormalizeSafeDelta(Quaternion.Inverse(af.armRefRot[i]) * af.armCurRot[i]);
                Quaternion rawPrevRot = NormalizeSafeDelta(Quaternion.Inverse(af.armRefRot[i]) * af.armPrevRot[i]);
                dRot = Quaternion.Slerp(Quaternion.identity, Quaternion.Slerp(rawPrevRot, rawCurRot, curBlend), totalW);
            }
            else
            {
                dPos = (af.armCurPos[i] - af.armRefPos[i]) * w;
                dRot = Quaternion.Slerp(Quaternion.identity, NormalizeSafeDelta(Quaternion.Inverse(af.armRefRot[i]) * af.armCurRot[i]), w);
            }
            tr.localPosition = af.armBasePos[i] + dPos;
            tr.localRotation = af.armBaseRot[i] * dRot;
        }
    }

    private void ApplyDualAdditiveFire(DualHandChannel ch)
    {
        if (ch == null) return;
        AdditiveFireChannel af = ch.additiveFire;
        if (!af.isActive || af.armClip == null || targetAnimator == null)
            return;

        string armPath = ch.isLeftHand
            ? "Armature/pose_controller/body/shoulder_L.L"
            : "Armature/pose_controller/body/shoulder_L.R";
        Transform armRoot = af.cachedArmRoot != null ? af.cachedArmRoot : targetAnimator.transform.Find(armPath);
        if (armRoot == null) return;

        EnsureAdditiveArmCache(af, armRoot);
        if (af.cachedHandBone == null)
        {
            string handName = ch.isLeftHand ? "hand_L.L" : "hand_L.R";
            for (int i = 0; i < af.armBones.Length; i++)
            {
                if (af.armBones[i] != null && af.armBones[i].name == handName)
                {
                    af.cachedHandBone = af.armBones[i];
                    break;
                }
            }
        }
        Transform handBone = af.cachedHandBone;
        Transform[] bones = af.armBones;
        bool[] skip = af.armBoneSkip;
        int boneCount = bones.Length;
        if (boneCount == 0) return;

        bool animateWeapon = ch.hasAnimatedWeapon
            && ch.attachedWeaponGo != null
            && ch.weaponRigGo != null
            && ch.attachedWeaponGo.activeInHierarchy
            && af.weaponClip != null
            && handBone != null;

        Transform weaponTr = null;
        int childCount = 0;
        Vector3 baseGripPos = Vector3.zero;
        Quaternion baseGripRot = Quaternion.identity;
        if (animateWeapon)
        {
            weaponTr = ch.attachedWeaponGo.transform;
            EnsureAdditiveWeaponChildCache(af, ch.attachedWeaponGo);
            childCount = af.weaponChildren.Length;
        }

        // Adım A: Mevcut canlı pozu ve el-silah kavrama (grip) ilişkisini kaydet
        int maxSave = boneCount + (animateWeapon ? (1 + childCount) : 0);
        EnsureSavedBufferCapacity(af, maxSave);
        int sIdx = 0;
        for (int i = 0; i < boneCount; i++)
        {
            Transform tr = bones[i];
            if (skip[i] || tr == null) continue;
            Vector3 lp = tr.localPosition;
            Quaternion lr = tr.localRotation;
            af.armBasePos[i] = lp;
            af.armBaseRot[i] = lr;
            af.savedTransforms[sIdx] = tr;
            af.savedLocalPos[sIdx] = lp;
            af.savedLocalRot[sIdx] = lr;
            sIdx++;
        }

        if (animateWeapon)
        {
            baseGripPos = handBone.InverseTransformPoint(weaponTr.position);
            baseGripRot = Quaternion.Inverse(handBone.rotation) * weaponTr.rotation;
            af.savedTransforms[sIdx] = weaponTr;
            af.savedLocalPos[sIdx] = weaponTr.localPosition;
            af.savedLocalRot[sIdx] = weaponTr.localRotation;
            sIdx++;

            for (int j = 0; j < childCount; j++)
            {
                Transform ct = af.weaponChildren[j];
                if (ct == null) continue;
                Vector3 clp = ct.localPosition;
                Quaternion clr = ct.localRotation;
                af.childBasePos[j] = clp;
                af.childBaseRot[j] = clr;
                af.savedTransforms[sIdx] = ct;
                af.savedLocalPos[sIdx] = clp;
                af.savedLocalRot[sIdx] = clr;
                sIdx++;
            }
        }
        af.savedCount = sIdx;
        af.hasSavedPreAdditive = true;

        // Adım B: Referans (t = 0) pozunu klip değişmedikçe önbellekten kullan
        if (af.cachedRefArmClip != af.armClip || af.cachedRefArmRoot != armRoot)
        {
            af.armClip.SampleAnimation(targetAnimator.gameObject, 0f);
            for (int i = 0; i < boneCount; i++)
            {
                Transform tr = bones[i];
                if (skip[i] || tr == null) continue;
                af.armRefPos[i] = tr.localPosition;
                af.armRefRot[i] = tr.localRotation;
            }
            af.cachedRefArmClip = af.armClip;
            af.cachedRefArmRoot = armRoot;
            af.cachedRefWeaponClip = null;
        }
        Vector3 refRelPos = Vector3.zero;
        Quaternion refRelRot = Quaternion.identity;
        if (animateWeapon)
        {
            if (af.cachedRefWeaponClip != af.weaponClip || af.cachedRefWeaponGo != ch.weaponRigGo)
            {
                af.armClip.SampleAnimation(targetAnimator.gameObject, 0f);
                af.weaponClip.SampleAnimation(ch.weaponRigGo, 0f);
                af.cachedRefRelPos = handBone.InverseTransformPoint(weaponTr.position);
                af.cachedRefRelRot = Quaternion.Inverse(handBone.rotation) * weaponTr.rotation;
                for (int j = 0; j < childCount; j++)
                {
                    Transform ct = af.weaponChildren[j];
                    if (ct == null) continue;
                    af.childRefPos[j] = ct.localPosition;
                    af.childRefRot[j] = ct.localRotation;
                }
                af.cachedRefWeaponClip = af.weaponClip;
                af.cachedRefWeaponGo = ch.weaponRigGo;
            }
            refRelPos = af.cachedRefRelPos;
            refRelRot = af.cachedRefRelRot;
        }

        // Adım C: Seri atışta önceki atış kuyruğu
        float prevW = 0f;
        Vector3 prevRelPos = Vector3.zero;
        Quaternion prevRelRot = Quaternion.identity;
        if (af.hasPrevTail
            && af.prevArmClip == af.armClip
            && (!animateWeapon || af.prevWeaponClip == af.weaponClip)
            && af.prevTailDuration > 0.001f)
        {
            float p = Mathf.Clamp01(af.prevTailElapsed / af.prevTailDuration);
            prevW = af.prevStartWeight * (1f - (p * p * (3f - 2f * p)));
            if (prevW > 0.001f)
            {
                float prevArmT = Mathf.Clamp(af.prevTime, 0f, af.prevArmClip.length);
                af.prevArmClip.SampleAnimation(targetAnimator.gameObject, prevArmT);
                for (int i = 0; i < boneCount; i++)
                {
                    Transform tr = bones[i];
                    if (skip[i] || tr == null) continue;
                    af.armPrevPos[i] = tr.localPosition;
                    af.armPrevRot[i] = tr.localRotation;
                }
                if (animateWeapon)
                {
                    float prevWpnT = (af.prevArmClip.length > 0.001f)
                        ? Mathf.Clamp(prevArmT * (af.prevWeaponClip.length / af.prevArmClip.length), 0f, af.prevWeaponClip.length)
                        : prevArmT;
                    af.prevWeaponClip.SampleAnimation(ch.weaponRigGo, prevWpnT);
                    prevRelPos = handBone.InverseTransformPoint(weaponTr.position);
                    prevRelRot = Quaternion.Inverse(handBone.rotation) * weaponTr.rotation;
                    for (int j = 0; j < childCount; j++)
                    {
                        Transform ct = af.weaponChildren[j];
                        if (ct == null) continue;
                        af.childPrevPos[j] = ct.localPosition;
                        af.childPrevRot[j] = ct.localRotation;
                    }
                }
            }
        }

        // Adım D: Güncel ateş karesini örnekle
        float sampleT = Mathf.Clamp(af.time, 0f, af.clipLength);
        af.armClip.SampleAnimation(targetAnimator.gameObject, sampleT);
        for (int i = 0; i < boneCount; i++)
        {
            Transform tr = bones[i];
            if (skip[i] || tr == null) continue;
            af.armCurPos[i] = tr.localPosition;
            af.armCurRot[i] = tr.localRotation;
        }
        Vector3 curRelPos = Vector3.zero;
        Quaternion curRelRot = Quaternion.identity;
        if (animateWeapon)
        {
            float wpnT = (af.clipLength > 0.001f)
                ? Mathf.Clamp(sampleT * (af.weaponClip.length / af.clipLength), 0f, af.weaponClip.length)
                : sampleT;
            af.weaponClip.SampleAnimation(ch.weaponRigGo, wpnT);
            curRelPos = handBone.InverseTransformPoint(weaponTr.position);
            curRelRot = Quaternion.Inverse(handBone.rotation) * weaponTr.rotation;
            for (int j = 0; j < childCount; j++)
            {
                Transform ct = af.weaponChildren[j];
                if (ct == null) continue;
                af.childCurPos[j] = ct.localPosition;
                af.childCurRot[j] = ct.localRotation;
            }
        }

        // Adım E: Farkları canlı pozun üzerine ekle (önce kol kemikleri, sonra el-relative silah + sürgü/tetik)
        float w = af.currentWeight;
        float denom = w + prevW;
        float curBlend = (prevW > 0.001f && denom > 0.001f) ? (w / denom) : 1f;
        float prevBlend = (prevW > 0.001f && denom > 0.001f) ? (prevW / denom) : 0f;
        float totalW = (prevW > 0.001f) ? Mathf.Max(w, prevW) : w;
        for (int i = 0; i < boneCount; i++)
        {
            Transform tr = bones[i];
            if (skip[i] || tr == null) continue;
            Vector3 dPos;
            Quaternion dRot;
            if (prevW > 0.001f)
            {
                Vector3 rawCurPos = af.armCurPos[i] - af.armRefPos[i];
                Vector3 rawPrevPos = af.armPrevPos[i] - af.armRefPos[i];
                dPos = (rawCurPos * curBlend + rawPrevPos * prevBlend) * totalW;

                Quaternion rawCurRot = NormalizeSafeDelta(Quaternion.Inverse(af.armRefRot[i]) * af.armCurRot[i]);
                Quaternion rawPrevRot = NormalizeSafeDelta(Quaternion.Inverse(af.armRefRot[i]) * af.armPrevRot[i]);
                dRot = Quaternion.Slerp(Quaternion.identity, Quaternion.Slerp(rawPrevRot, rawCurRot, curBlend), totalW);
            }
            else
            {
                dPos = (af.armCurPos[i] - af.armRefPos[i]) * w;
                dRot = Quaternion.Slerp(Quaternion.identity, NormalizeSafeDelta(Quaternion.Inverse(af.armRefRot[i]) * af.armCurRot[i]), w);
            }
            tr.localPosition = af.armBasePos[i] + dPos;
            tr.localRotation = af.armBaseRot[i] * dRot;
        }

        if (animateWeapon)
        {
            Vector3 relDPos;
            Quaternion relDRot;
            if (prevW > 0.001f)
            {
                Vector3 rawCurRelPos = curRelPos - refRelPos;
                Vector3 rawPrevRelPos = prevRelPos - refRelPos;
                relDPos = (rawCurRelPos * curBlend + rawPrevRelPos * prevBlend) * totalW;

                Quaternion rawCurRelRot = NormalizeSafeDelta(Quaternion.Inverse(refRelRot) * curRelRot);
                Quaternion rawPrevRelRot = NormalizeSafeDelta(Quaternion.Inverse(refRelRot) * prevRelRot);
                relDRot = Quaternion.Slerp(Quaternion.identity, Quaternion.Slerp(rawPrevRelRot, rawCurRelRot, curBlend), totalW);
            }
            else
            {
                relDPos = (curRelPos - refRelPos) * w;
                relDRot = Quaternion.Slerp(Quaternion.identity, NormalizeSafeDelta(Quaternion.Inverse(refRelRot) * curRelRot), w);
            }
            weaponTr.position = handBone.TransformPoint(baseGripPos + relDPos);
            weaponTr.rotation = handBone.rotation * (baseGripRot * relDRot);

            for (int j = 0; j < childCount; j++)
            {
                Transform ct = af.weaponChildren[j];
                if (ct == null) continue;
                Vector3 cdPos;
                Quaternion cdRot;
                if (prevW > 0.001f)
                {
                    Vector3 rawCurCdPos = af.childCurPos[j] - af.childRefPos[j];
                    Vector3 rawPrevCdPos = af.childPrevPos[j] - af.childRefPos[j];
                    cdPos = (rawCurCdPos * curBlend + rawPrevCdPos * prevBlend) * totalW;

                    Quaternion rawCurCdRot = NormalizeSafeDelta(Quaternion.Inverse(af.childRefRot[j]) * af.childCurRot[j]);
                    Quaternion rawPrevCdRot = NormalizeSafeDelta(Quaternion.Inverse(af.childRefRot[j]) * af.childPrevRot[j]);
                    cdRot = Quaternion.Slerp(Quaternion.identity, Quaternion.Slerp(rawPrevCdRot, rawCurCdRot, curBlend), totalW);
                }
                else
                {
                    cdPos = (af.childCurPos[j] - af.childRefPos[j]) * w;
                    cdRot = Quaternion.Slerp(Quaternion.identity, NormalizeSafeDelta(Quaternion.Inverse(af.childRefRot[j]) * af.childCurRot[j]), w);
                }
                ct.localPosition = af.childBasePos[j] + cdPos;
                ct.localRotation = af.childBaseRot[j] * cdRot;
            }
        }
    }

    private Transform ResolveLeftHandBone()
    {
        if (_cachedLeftHandBone != null) return _cachedLeftHandBone;
        if (targetAnimator == null) return null;
        Transform[] children = targetAnimator.transform.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < children.Length; i++)
        {
            if (children[i] != null && children[i].name.Equals("hand_L.L", StringComparison.OrdinalIgnoreCase))
            {
                _cachedLeftHandBone = children[i];
                break;
            }
        }
        return _cachedLeftHandBone;
    }

    private bool IsLeftChannelInPureIdle(DualHandChannel ch)
    {
        if (ch == null || !ch.isLeftHand) return false;
        if (ch.isActionPlaying || ch.additiveFire.isActive || _dualBlend < 0.99f) return false;
        if (_isActionPlaying || _currentMovementState != PlayerMovementState.Idle) return false;
        if (ch.runPhase != RunTransitionPhase.None || _runPhase != RunTransitionPhase.None) return false;

        float total = ch.currIdle + ch.currWalk + ch.currRun + ch.currPrep + ch.currAfter;
        if (total <= 0.0001f
            || (ch.currIdle / total) < 0.99f
            || ch.currRun > 0.005f
            || ch.currPrep > 0.005f
            || ch.currAfter > 0.005f)
        {
            return false;
        }

        float l0Total = _currentWeightIdle + _currentWeightWalk + _currentWeightRun + _currentWeightRunPrep + _currentWeightRunAfter;
        if (l0Total > 0.0001f && (_currentWeightIdle / l0Total) < 0.98f)
        {
            return false;
        }

        return true;
    }

    private void CaptureLeftAnimatedHandAlignment(DualHandChannel ch, bool allowDuringAction)
    {
        if (ch == null || !ch.isLeftHand || !ch.hasAnimatedWeapon || ch.attachedWeaponGo == null || !ch.attachedWeaponGo.activeInHierarchy)
            return;

        int gunId = ch.weaponId;
        if (gunId < 1 || gunId > 3) return;
        if (!allowDuringAction && !IsLeftChannelInPureIdle(ch)) return;

        Transform handL = ResolveLeftHandBone();
        if (handL == null) return;

        Transform wTr = ch.attachedWeaponGo.transform;
        Vector3 relPos = handL.InverseTransformPoint(wTr.position);
        Quaternion relRot = Quaternion.Inverse(handL.rotation) * wTr.rotation;
        if (float.IsNaN(relPos.x) || float.IsInfinity(relPos.x)
            || float.IsNaN(relPos.y) || float.IsInfinity(relPos.y)
            || float.IsNaN(relPos.z) || float.IsInfinity(relPos.z)
            || float.IsNaN(relRot.x) || float.IsInfinity(relRot.x)
            || float.IsNaN(relRot.y) || float.IsInfinity(relRot.y)
            || float.IsNaN(relRot.z) || float.IsInfinity(relRot.z)
            || float.IsNaN(relRot.w) || float.IsInfinity(relRot.w))
            return;

        _leftAnimatedHandPos[gunId] = relPos;
        _leftAnimatedHandRot[gunId] = relRot;
        _hasLeftAnimatedHandPose[gunId] = true;
    }

    private bool TryCaptureLeftAnimatedHandAlignmentFromIdleClip(DualHandChannel ch)
    {
        if (ch == null || !ch.isLeftHand || !ch.hasAnimatedWeapon || ch.attachedWeaponGo == null || ch.weaponRigGo == null || targetAnimator == null)
            return false;

        int gunId = ch.weaponId;
        if (gunId < 1 || gunId > 3) return false;

        Transform handL = ResolveLeftHandBone();
        if (handL == null) return false;

        DualHandWeaponClips clips = GetDualClips(gunId, isLeft: true);
        if (clips.idle == null || clips.weaponIdle == null) return false;

        Transform animRoot = targetAnimator.transform;
        List<Transform> chain = new List<Transform>(12);
        List<Vector3> savedPos = new List<Vector3>(12);
        List<Quaternion> savedRot = new List<Quaternion>(12);

        Transform cur = handL;
        while (cur != null && cur != animRoot && chain.Count < 16)
        {
            chain.Add(cur);
            savedPos.Add(cur.localPosition);
            savedRot.Add(cur.localRotation);
            cur = cur.parent;
        }

        Transform wTr = ch.attachedWeaponGo.transform;
        Vector3 savedWPos = wTr.localPosition;
        Quaternion savedWRot = wTr.localRotation;
        Vector3 savedWScale = wTr.localScale;
        bool hadAppliedOffset = ch.hasAppliedWeaponOffset;
        Vector3 prevLastPos = ch.lastAnimLocalPos;
        Quaternion prevLastRot = ch.lastAnimLocalRot;

        bool captured = false;
        try
        {
            clips.idle.SampleAnimation(targetAnimator.gameObject, 0f);
            clips.weaponIdle.SampleAnimation(ch.weaponRigGo, 0f);
            ApplyDualWeaponSocketAdjustments(ch);

            Vector3 relPos = handL.InverseTransformPoint(wTr.position);
            Quaternion relRot = Quaternion.Inverse(handL.rotation) * wTr.rotation;
            if (!float.IsNaN(relPos.x) && !float.IsInfinity(relPos.x)
                && !float.IsNaN(relPos.y) && !float.IsInfinity(relPos.y)
                && !float.IsNaN(relPos.z) && !float.IsInfinity(relPos.z)
                && !float.IsNaN(relRot.x) && !float.IsInfinity(relRot.x)
                && !float.IsNaN(relRot.y) && !float.IsInfinity(relRot.y)
                && !float.IsNaN(relRot.z) && !float.IsInfinity(relRot.z)
                && !float.IsNaN(relRot.w) && !float.IsInfinity(relRot.w))
            {
                _leftAnimatedHandPos[gunId] = relPos;
                _leftAnimatedHandRot[gunId] = relRot;
                _hasLeftAnimatedHandPose[gunId] = true;
                captured = true;
            }
        }
        finally
        {
            for (int i = 0; i < chain.Count; i++)
            {
                Transform b = chain[i];
                if (b == null) continue;
                b.localPosition = savedPos[i];
                b.localRotation = savedRot[i];
            }
            if (wTr != null)
            {
                wTr.localPosition = savedWPos;
                wTr.localRotation = savedWRot;
                wTr.localScale = savedWScale;
            }
            ch.hasAppliedWeaponOffset = hadAppliedOffset;
            ch.lastAnimLocalPos = prevLastPos;
            ch.lastAnimLocalRot = prevLastRot;
        }

        return captured;
    }

    private void ClearAllLeftTemporaryTwoHandOverrides()
    {
        for (int gunId = 1; gunId <= 3; gunId++)
        {
            GameObject wGo = GetRegisteredWeapon(true, gunId);
            if (wGo == null) continue;
            FPSWeaponSocket sock = wGo.GetComponent<FPSWeaponSocket>();
            if (sock != null)
            {
                sock.ClearTemporaryTwoHandOverride();
            }
        }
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
                SetPlayableTimeClean(_runPrepPlayable, 0);
            }
            else if (_runPhase == RunTransitionPhase.After)
            {
                float afterProgress = Mathf.Clamp01((float)_runAfterPlayable.GetTime() / _runAfterClipLength);
                _runPhase = RunTransitionPhase.Prep;
                _runPrepPlayable.SetSpeed(prepSpeed);
                SetPlayableTimeClean(_runPrepPlayable, (1f - afterProgress) * _runPrepClipLength);
            }
        }
        else
        {
            float afterSpeed = Mathf.Max(0.1f, ActiveRunAfterSpeed);
            if (_runPhase == RunTransitionPhase.Running)
            {
                _runPhase = RunTransitionPhase.After;
                _runAfterPlayable.SetSpeed(afterSpeed);
                SetPlayableTimeClean(_runAfterPlayable, 0);
            }
            else if (_runPhase == RunTransitionPhase.Prep)
            {
                float prepProgress = Mathf.Clamp01((float)_runPrepPlayable.GetTime() / _runPrepClipLength);
                if (prepProgress >= 0.30f)
                {
                    _runPhase = RunTransitionPhase.After;
                    _runAfterPlayable.SetSpeed(afterSpeed);
                    SetPlayableTimeClean(_runAfterPlayable, (1f - prepProgress) * _runAfterClipLength);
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
        _twoHandFireRunExitTimer = 0f;
        StopAdditiveFire(_twoHandAdditiveFire, GetRegisteredWeapon(false, 1));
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
            DualHandWeaponClips clips = GetDualClips(ch.weaponId, isLeftHand);
            DualWieldWeaponSpeedConfig dualSpd = GetDualWeaponSpeeds(ch.weaponId, isLeftHand);
            WeaponTransitionConfig dualTr = GetTransitionConfig(true, ch.weaponId);

            float speed = Mathf.Max(0.1f, dualSpd.fireAnimSpeed * GetDualHandSpeedMultiplier(isLeftHand));
            float fadeIn = Mathf.Max(0f, dualTr.fireFadeIn);
            float fadeOut = Mathf.Max(0f, dualTr.fireFadeOut);

            if (ch.weaponId == 1)
            {
                DualHandChannel otherCh = isLeftHand ? _dualRightHand : _dualLeftHand;
                bool wasInRun = ch.runPhase != RunTransitionPhase.None
                    || (ch.currRun + ch.currPrep + ch.currAfter) > 0.05f
                    || (otherCh.weaponId == 1 && (otherCh.runPhase != RunTransitionPhase.None || (otherCh.currRun + otherCh.currPrep + otherCh.currAfter) > 0.05f));
                if (wasInRun)
                {
                    float runExitTimer = Mathf.Clamp(dualTr.fireFromRunTransition * 3.0f, 0.14f, 0.90f);
                    SmoothCancelDualRunPhase(ch);
                    ch.fireRunExitTimer = runExitTimer;
                    if (otherCh.weaponId == 1)
                    {
                        SmoothCancelDualRunPhase(otherCh);
                        otherCh.fireRunExitTimer = runExitTimer;
                    }
                }
                if (ch.isActionPlaying || ch.actionPlayable.IsValid() || ch.fadeOutCoroutine != null)
                {
                    HardStopDualAction(ch);
                }
                if (clips.fire != null)
                {
                    TriggerAdditiveFire(ch.additiveFire, clips.fire, clips.weaponFire, speed, Mathf.Clamp(dualTr.fireFadeOut, 0.015f, 0.08f), onComplete);
                    if (isLeftHand && WeaponSwaySystem.Instance != null)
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

            CancelDualChannelRunPhase(ch);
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

        if (_currentWeaponID == 1)
        {
            WeaponTransitionConfig pistolTr = GetTransitionConfig(false, 1);
            if (_currentWeightRun > 0.05f || _runPhase != RunTransitionPhase.None)
            {
                _twoHandFireRunExitTimer = Mathf.Clamp(pistolTr.fireFromRunTransition * 3.0f, 0.14f, 0.90f);
            }
            if (_isActionPlaying || _actionPlayable.IsValid() || _fadeOutCoroutine != null)
            {
                HardStopAction();
            }
            if (pistolFire != null)
            {
                float pistolSpd = Mathf.Max(0.1f, pistolAnimSpeed);
                TriggerAdditiveFire(_twoHandAdditiveFire, pistolFire, null, pistolSpd, Mathf.Clamp(pistolTr.fireFadeOut, 0.015f, 0.08f), onComplete);
                if (WeaponSwaySystem.Instance != null)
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

        CancelRunPhase();

        WeaponTransitionConfig tr = GetTransitionConfig(false, _currentWeaponID);
        AnimationClip clip = null;
        float singleSpeed = 1.0f;
        float singleFadeIn = Mathf.Max(0f, tr.fireFadeIn);
        float singleFadeOut = Mathf.Max(0f, tr.fireFadeOut);

        if (_currentWeaponID == 2)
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
        bool wasFiring = (_isActionPlaying && _activeActionState == WeaponLiveState.Fire) || _twoHandAdditiveFire.isActive;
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
        bool wasFiring = (_isActionPlaying && _activeActionState == WeaponLiveState.Fire) || _twoHandAdditiveFire.isActive;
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
            float fadeIn = _isMirroredLeftTwoHandReload ? 0.06f : tr.GetReloadEntryFadeIn(wasFiring, entryMoveState);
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
        bool wasFiring = (_isActionPlaying && _activeActionState == WeaponLiveState.Fire) || _twoHandAdditiveFire.isActive;
        PlayerMovementState entryMoveState = _currentMovementState;
        CancelRunPhase();
        AnimationClip beforeClip = (_isMirroredLeftTwoHandReload && leftDoubleHandShotgunPrepBefore != null)
            ? leftDoubleHandShotgunPrepBefore
            : shotgunPrepBefore;
        if (beforeClip != null)
        {
            WeaponTransitionConfig tr = GetTransitionConfig(false, 2);
            float fadeIn = _isMirroredLeftTwoHandReload ? 0.06f : tr.GetReloadEntryFadeIn(wasFiring, entryMoveState);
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

        _twoHandFireRunExitTimer = 0f;
        StopAdditiveFire(_twoHandAdditiveFire, GetRegisteredWeapon(false, 1));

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
            yield return WaitSecondsZeroAlloc(playDuration);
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
        ClearAllLeftTemporaryTwoHandOverrides();
        _actionCoroutine = null;

        GameObject currentTwoHandWpn = GetRegisteredWeapon(false, _currentWeaponID);
        if (currentTwoHandWpn != null)
        {
            WeaponMagazineReload mag = GetCachedMagReload(currentTwoHandWpn);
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

    private static void SetPlayableTimeClean(AnimationClipPlayable playable, double time)
    {
        if (!playable.IsValid()) return;
        playable.SetTime(time);
        playable.SetTime(time);
    }

    private static void ResetDualPlayablePairTime(AnimationClipPlayable armPlayable, AnimationClipPlayable weaponPlayable, double time)
    {
        SetPlayableTimeClean(armPlayable, time);
        SetPlayableTimeClean(weaponPlayable, time);
    }

    private static void WrapLoopingPlayableTimeIfLarge(AnimationClipPlayable playable)
    {
        if (!playable.IsValid()) return;
        CachedClipInfo info = GetOrCacheClipInfo(playable.GetAnimationClip());
        if (info == null || !info.isLooping || info.length <= 0.01f) return;

        double t = playable.GetTime();
        double limit = info.length * 64.0;
        if (t >= limit || t < 0.0)
        {
            double wrapped = t % info.length;
            if (wrapped < 0.0) wrapped += info.length;
            SetPlayableTimeClean(playable, wrapped);
        }
    }

    private static void SyncDualPlayablePairTime(AnimationClipPlayable armPlayable, AnimationClipPlayable weaponPlayable, bool forceSnap = false)
    {
        if (!armPlayable.IsValid() || !weaponPlayable.IsValid()) return;

        CachedClipInfo armInfo = GetOrCacheClipInfo(armPlayable.GetAnimationClip());
        CachedClipInfo wpnInfo = GetOrCacheClipInfo(weaponPlayable.GetAnimationClip());
        double armTime = armPlayable.GetTime();

        if (armInfo != null && armInfo.isLooping && armInfo.length > 0.01f)
        {
            double limit = armInfo.length * 64.0;
            if (armTime >= limit || armTime < 0.0)
            {
                double wrapped = armTime % armInfo.length;
                if (wrapped < 0.0) wrapped += armInfo.length;
                SetPlayableTimeClean(armPlayable, wrapped);
                armTime = wrapped;
                forceSnap = true;
            }
        }

        double targetWpnTime = armTime;
        if (armInfo != null && wpnInfo != null && armInfo.length > 0.01f && wpnInfo.length > 0.01f
            && Math.Abs(armInfo.length - wpnInfo.length) > 0.002)
        {
            if (armInfo.isLooping)
            {
                double norm = (armTime % armInfo.length) / armInfo.length;
                if (norm < 0.0) norm += 1.0;
                targetWpnTime = norm * wpnInfo.length;
            }
            else
            {
                double norm = Math.Max(0.0, Math.Min(1.0, armTime / armInfo.length));
                targetWpnTime = norm * wpnInfo.length;
            }
        }

        double wpnTime = weaponPlayable.GetTime();
        double delta = Math.Abs(wpnTime - targetWpnTime);
        if (forceSnap || delta > 0.0005)
        {
            if (forceSnap || delta > 0.02)
            {
                SetPlayableTimeClean(weaponPlayable, targetWpnTime);
            }
            else
            {
                weaponPlayable.SetTime(targetWpnTime);
            }
        }
    }

    private static float ScaleWeaponSpeedToArm(AnimationClipPlayable armPlayable, AnimationClipPlayable weaponPlayable, float baseSpeed)
    {
        if (!armPlayable.IsValid() || !weaponPlayable.IsValid()) return baseSpeed;
        AnimationClip armClip = armPlayable.GetAnimationClip();
        AnimationClip wpnClip = weaponPlayable.GetAnimationClip();
        if (armClip != null && wpnClip != null && armClip.length > 0.01f && wpnClip.length > 0.01f
            && Math.Abs(armClip.length - wpnClip.length) > 0.002)
        {
            return baseSpeed * (wpnClip.length / armClip.length);
        }
        return baseSpeed;
    }

    private static void SyncAllDualChannelPlayableTimes(DualHandChannel ch, bool forceSnap = false)
    {
        if (ch == null) return;
        SyncDualPlayablePairTime(ch.idlePlayable, ch.weaponIdlePlayable, forceSnap);
        SyncDualPlayablePairTime(ch.walkPlayable, ch.weaponWalkPlayable, forceSnap);
        SyncDualPlayablePairTime(ch.runPlayable, ch.weaponRunPlayable, forceSnap);
        SyncDualPlayablePairTime(ch.runPrepPlayable, ch.weaponRunPrepPlayable, forceSnap);
        SyncDualPlayablePairTime(ch.runAfterPlayable, ch.weaponRunAfterPlayable, forceSnap);
        SyncDualPlayablePairTime(ch.actionPlayable, ch.weaponActionPlayable, forceSnap);
    }

    private void ResetTwoHandIdleToStart()
    {
        SetPlayableTimeClean(_idlePlayable, 0);
    }

    private static void ResetDualChannelIdleToStart(DualHandChannel ch)
    {
        if (ch == null) return;
        ResetDualPlayablePairTime(ch.idlePlayable, ch.weaponIdlePlayable, 0);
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
        _twoHandFireRunExitTimer = 0f;
        StopAdditiveFire(_twoHandAdditiveFire, GetRegisteredWeapon(false, 1));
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
        ? (_dualRightHand.isActionPlaying || _dualLeftHand.isActionPlaying || _dualRightHand.additiveFire.isActive || _dualLeftHand.additiveFire.isActive)
        : (_isActionPlaying || _twoHandAdditiveFire.isActive);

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
            if (_dualRightHand.additiveFire.isActive || _dualLeftHand.additiveFire.isActive)
            {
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
        if (_twoHandAdditiveFire.isActive)
        {
            return WeaponLiveState.Fire;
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

        CachedClipInfo info = GetOrCacheClipInfo(clip);
        float rawTime = (float)playable.GetTime();
        float sampleTime = (info.isLooping && info.length > 0.0001f)
            ? Mathf.Repeat(rawTime, info.length)
            : rawTime;

        if (TryEvalClipCamera(clip, sampleTime, out Vector3 sampleEuler, out Vector3 samplePos, out info))
        {
            accumEuler += sampleEuler * weight;
            accumPos += samplePos * weight;
            if (weight > dominantWeight)
            {
                dominantWeight = weight;
                dominantClip = info.name;
                dominantClipTime = sampleTime;
                dominantClipIsLooping = info.isLooping;
            }
        }
    }

    private static void TrySampleAdditiveFireCamera(
        AdditiveFireChannel af,
        ref Vector3 accumEuler,
        ref Vector3 accumPos,
        ref string dominantClip,
        ref float dominantWeight,
        ref float dominantClipTime,
        ref bool dominantClipIsLooping)
    {
        if (af == null || !af.isActive || af.armClip == null || af.currentWeight <= 0.001f)
            return;

        float sampleTime = Mathf.Clamp(af.time, 0f, af.clipLength);
        if (TryEvalClipCamera(af.armClip, sampleTime, out Vector3 sampleEuler, out Vector3 samplePos, out CachedClipInfo info))
        {
            accumEuler += sampleEuler * af.currentWeight;
            accumPos += samplePos * af.currentWeight;
            if (af.currentWeight > dominantWeight)
            {
                dominantWeight = af.currentWeight;
                dominantClip = info.name;
                dominantClipTime = sampleTime;
                dominantClipIsLooping = false;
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

        if (!ch.suppressActionCameraShake)
        {
            float camActionW = (ch.isActionPlaying && ch.activeActionState == WeaponLiveState.Equip && actionW > 0.04f)
                ? Mathf.Clamp01(actionW * 2.5f)
                : actionW;
            TrySamplePlayableCamera(ch.actionPlayable, camActionW, ref accumEuler, ref accumPos, ref dominantClip, ref dominantWeight, ref dominantClipTime, ref dominantClipIsLooping);
            TrySampleAdditiveFireCamera(ch.additiveFire, ref accumEuler, ref accumPos, ref dominantClip, ref dominantWeight, ref dominantClipTime, ref dominantClipIsLooping);
        }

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
            TrySampleAdditiveFireCamera(_twoHandAdditiveFire, ref eulerDeg, ref posMeters, ref activeClipName, ref dominantWeight, ref activeClipTime, ref activeClipIsLooping);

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
    public float GetPistolReloadClipLength() => pistolReload != null ? pistolReload.length : (72f / 120f);
    public float GetLeftTwoHandPistolReloadClipLength() => leftDoubleHandPistolReload != null ? leftDoubleHandPistolReload.length : (71f / 120f);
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
        if (_isActionPlaying || _twoHandAdditiveFire.isActive) return "Aksiyon (Fire/Reload/Equip)";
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
        SyncAllDualChannelPlayableTimes(ch, forceSnap: true);
    }

    private void DetachDualWeapon(DualHandChannel ch)
    {
        if (ch == null) return;

        ch.fireRunExitTimer = 0f;
        StopDualAdditiveFire(ch);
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
        ClearAllLeftTemporaryTwoHandOverrides();
        _twoHandFireRunExitTimer = 0f;
        StopAdditiveFire(_twoHandAdditiveFire, GetRegisteredWeapon(false, 1));
        _dualRightHand.fireRunExitTimer = 0f;
        _dualLeftHand.fireRunExitTimer = 0f;
        StopDualAdditiveFire(_dualRightHand);
        StopDualAdditiveFire(_dualLeftHand);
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
        ch.fireRunExitTimer = 0f;
        StopDualAdditiveFire(ch);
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
            bool rWasFiring = (_dualRightHand.isActionPlaying && _dualRightHand.activeActionState == WeaponLiveState.Fire) || _dualRightHand.additiveFire.isActive;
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
                    float holdDur = Mathf.Clamp(GetDualWeaponSpeeds(1, false).reloadBottomHoldDuration, 0f, 2.50f);
                    float rSpeed;
                    if (desiredDuration > 0.05f)
                    {
                        holdDur = Mathf.Min(holdDur, Mathf.Max(0f, desiredDuration - 0.12f));
                        rSpeed = (rClips.reload.length * DualRightPistolReloadMovingRatio) / Mathf.Max(0.10f, desiredDuration - holdDur);
                    }
                    else
                    {
                        rSpeed = Mathf.Max(0.10f, GetDualWeaponSpeeds(1, false).reloadAnimSpeed * GetDualHandSpeedMultiplier(false));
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
                    float fallbackR = Mathf.Max(0.1f, GetDualWeaponSpeeds(_dualRightHand.weaponId, false).reloadAnimSpeed * GetDualHandSpeedMultiplier(false));
                    float rSpeed = desiredDuration > 0.05f ? (rClips.reload.length / desiredDuration) : fallbackR;
                    PlayDualHandAction(_dualRightHand, rClips.reload, rClips.weaponReload, rSpeed, rFadeIn, rFadeOut, null, allowExtendedFadeOut: (rFadeOut > 0.03f), actionState: WeaponLiveState.Reload, useLiveReloadExitFadeOut: true);
                }
                rightStarted = true;
            }
        }

        if (reloadLeft && !IsDualHandActionLocked(true))
        {
            bool lWasFiring = (_dualLeftHand.isActionPlaying && _dualLeftHand.activeActionState == WeaponLiveState.Fire) || _dualLeftHand.additiveFire.isActive;
            PlayerMovementState entryMoveState = _currentMovementState;
            CancelDualChannelRunPhase(_dualLeftHand);
            DualHandWeaponClips lClips = GetDualClips(_dualLeftHand.weaponId, isLeft: true);
            if (lClips.reload != null)
            {
                float fallbackL = Mathf.Max(0.1f, GetDualWeaponSpeeds(_dualLeftHand.weaponId, true).reloadAnimSpeed * GetDualHandSpeedMultiplier(true));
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
        bool wasFiring = (ch.isActionPlaying && ch.activeActionState == WeaponLiveState.Fire) || ch.additiveFire.isActive;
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
                float holdDur = Mathf.Clamp(GetDualWeaponSpeeds(1, false).reloadBottomHoldDuration, 0f, 2.50f);
                float speed;
                if (desiredDuration > 0.05f)
                {
                    holdDur = Mathf.Min(holdDur, Mathf.Max(0f, desiredDuration - 0.12f));
                    speed = (clips.reload.length * DualRightPistolReloadMovingRatio) / Mathf.Max(0.10f, desiredDuration - holdDur);
                }
                else
                {
                    speed = Mathf.Max(0.10f, GetDualWeaponSpeeds(1, false).reloadAnimSpeed * GetDualHandSpeedMultiplier(false));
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
                float fallback = Mathf.Max(0.1f, GetDualWeaponSpeeds(ch.weaponId, isLeftHand).reloadAnimSpeed * GetDualHandSpeedMultiplier(isLeftHand));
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
        bool wasFiring = (ch.isActionPlaying && ch.activeActionState == WeaponLiveState.Fire) || ch.additiveFire.isActive;
        PlayerMovementState entryMoveState = _currentMovementState;
        CancelDualChannelRunPhase(ch);
        DualHandWeaponClips clips = GetDualClips(2, isLeftHand);
        if (clips.reloadPrepBefore != null)
        {
            float speed = Mathf.Max(0.1f, GetDualWeaponSpeeds(2, isLeftHand).reloadAnimSpeed * GetDualHandSpeedMultiplier(isLeftHand));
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
            float speed = Mathf.Max(0.1f, GetDualWeaponSpeeds(2, isLeftHand).reloadAnimSpeed * GetDualHandSpeedMultiplier(isLeftHand));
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
            float speed = Mathf.Max(0.1f, GetDualWeaponSpeeds(2, isLeftHand).reloadAnimSpeed * GetDualHandSpeedMultiplier(isLeftHand));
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
        float speed = Mathf.Max(0.1f, GetDualWeaponSpeeds(2, isLeftHand).reloadAnimSpeed * GetDualHandSpeedMultiplier(isLeftHand));
        return len / speed;
    }

    public float GetDualShotgunInsertDuration(bool isLeftHand)
    {
        DualHandWeaponClips clips = GetDualClips(2, isLeftHand);
        float len = clips.reload != null ? clips.reload.length : 0.45f;
        float speed = Mathf.Max(0.1f, GetDualWeaponSpeeds(2, isLeftHand).reloadAnimSpeed * GetDualHandSpeedMultiplier(isLeftHand));
        return len / speed;
    }

    public float GetDualShotgunPrepAfterDuration(bool isLeftHand)
    {
        DualHandWeaponClips clips = GetDualClips(2, isLeftHand);
        AnimationClip clip = clips.reloadPrepAfter != null ? clips.reloadPrepAfter : clips.reloadPrepBefore;
        float len = clip != null ? clip.length : 0.25f;
        float speed = Mathf.Max(0.1f, GetDualWeaponSpeeds(2, isLeftHand).reloadAnimSpeed * GetDualHandSpeedMultiplier(isLeftHand));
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

    private void PlayDualHandEquip(DualHandChannel ch, float extraSpeedMultiplier = 1f, bool allowInterrupt = false, Action onComplete = null, bool suppressCameraShake = false, bool smoothReloadReturn = false)
    {
        if (!allowInterrupt && (ch.isShotgunFiring || ch.isPistolEquipping) && ch.isActionPlaying) return;
        DualHandWeaponClips clips = GetDualClips(ch.weaponId, ch.isLeftHand);
        if (clips.equip != null)
        {
            float spd = Mathf.Max(0.1f, GetDualWeaponSpeeds(ch.weaponId, ch.isLeftHand).equipAnimSpeed * GetDualHandSpeedMultiplier(ch.isLeftHand) * Mathf.Max(0.25f, extraSpeedMultiplier));
            WeaponTransitionConfig tr = GetTransitionConfig(true, ch.weaponId);
            bool isPistol = ch.weaponId == 1;
            float fadeIn = smoothReloadReturn
                ? Mathf.Clamp(Mathf.Max(tr.equipFadeIn, 0.06f), 0.05f, 0.12f)
                : (isPistol ? Mathf.Min(tr.equipFadeIn, 0.012f) : tr.equipFadeIn);
            float fadeOut = smoothReloadReturn ? Mathf.Max(tr.equipFadeOut, 0.08f) : tr.equipFadeOut;
            PlayDualHandAction(
                ch, clips.equip, clips.weaponEquip, spd, fadeIn, fadeOut, onComplete,
                isNonInterruptiblePistolEquip: (!allowInterrupt && isPistol),
                allowExtendedFadeOut: (!isPistol && fadeOut > 0.03f),
                actionState: WeaponLiveState.Equip,
                holdFullClipBeforeFadeOut: isPistol,
                suppressCameraShake: suppressCameraShake);
        }
        else if (onComplete != null)
        {
            onComplete.Invoke();
        }
    }

    public void PlayDualHandEquip(bool isLeftHand, float extraSpeedMultiplier = 1f, bool allowInterrupt = false, Action onComplete = null, bool suppressCameraShake = false, bool smoothReloadReturn = false)
    {
        if (!_isDualWieldMode || !_graph.IsValid())
        {
            if (onComplete != null) onComplete.Invoke();
            return;
        }
        PlayDualHandEquip(isLeftHand ? _dualLeftHand : _dualRightHand, extraSpeedMultiplier, allowInterrupt, onComplete, suppressCameraShake, smoothReloadReturn);
    }

    public float GetDualHandUnequipDuration(bool isLeftHand, float extraSpeedMultiplier = 1f)
    {
        DualHandChannel ch = isLeftHand ? _dualLeftHand : _dualRightHand;
        DualHandWeaponClips clips = GetDualClips(ch.weaponId, isLeftHand);
        if (clips.unequip == null) return 0f;
        float spd = Mathf.Max(0.1f, GetDualWeaponSpeeds(ch.weaponId, isLeftHand).unequipAnimSpeed * GetDualHandSpeedMultiplier(isLeftHand) * Mathf.Max(0.25f, extraSpeedMultiplier));
        return Mathf.Max(0.03f, clips.unequip.length / spd);
    }

    public float GetDualHandEquipDuration(bool isLeftHand, float extraSpeedMultiplier = 1f)
    {
        DualHandChannel ch = isLeftHand ? _dualLeftHand : _dualRightHand;
        DualHandWeaponClips clips = GetDualClips(ch.weaponId, isLeftHand);
        if (clips.equip == null) return 0f;
        float spd = Mathf.Max(0.1f, GetDualWeaponSpeeds(ch.weaponId, isLeftHand).equipAnimSpeed * GetDualHandSpeedMultiplier(isLeftHand) * Mathf.Max(0.25f, extraSpeedMultiplier));
        return Mathf.Max(0.03f, clips.equip.length / spd);
    }

    public void EnterTemporaryTwoHandReload(int targetGunId, float blendDuration = -1f, bool mirroredForLeftHand = false)
    {
        _dualBlendDurationOverride = blendDuration > 0.001f
            ? blendDuration
            : Mathf.Max(0.02f, dualReloadModeBlendDuration);

        InterruptAllDualActions(smooth: false);
        _dualRightHand.fireRunExitTimer = 0f;
        _dualLeftHand.fireRunExitTimer = 0f;
        StopDualAdditiveFire(_dualRightHand);
        StopDualAdditiveFire(_dualLeftHand);

        if (_dualLeftHand.weaponId >= 1 && _dualLeftHand.weaponId <= 3
            && !_hasLeftAnimatedHandPose[_dualLeftHand.weaponId])
        {
            if (!TryCaptureLeftAnimatedHandAlignmentFromIdleClip(_dualLeftHand))
            {
                CaptureLeftAnimatedHandAlignment(_dualLeftHand, allowDuringAction: false);
            }
        }

        DetachDualWeapon(_dualRightHand);
        DetachDualWeapon(_dualLeftHand);
        ClearAllLeftTemporaryTwoHandOverrides();

        if (mirroredForLeftHand && targetGunId >= 1 && targetGunId <= 3 && _hasLeftAnimatedHandPose[targetGunId])
        {
            GameObject leftWpn = GetRegisteredWeapon(true, targetGunId);
            if (leftWpn != null && leftWpn.TryGetComponent<FPSWeaponSocket>(out var sock))
            {
                sock.EnsureParentedToHand();
                sock.SetTemporaryTwoHandOverride(_leftAnimatedHandPos[targetGunId], _leftAnimatedHandRot[targetGunId]);
            }
        }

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

    public void ExitTemporaryTwoHandReload(int rightWeaponId, int leftWeaponId, bool playLeftEquip, bool playRightEquip, float equipSpeedMultiplier = 1f, float blendDuration = -1f, bool suppressEquipCameraShake = false, bool holdExitPose = false)
    {
        if ((_isMirroredLeftTwoHandReload || holdExitPose) && _actionPlayable.IsValid() && gameObject.activeInHierarchy)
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

        _twoHandFireRunExitTimer = 0f;
        StopAdditiveFire(_twoHandAdditiveFire, GetRegisteredWeapon(false, 1));
        ClearAllLeftTemporaryTwoHandOverrides();
        SetDualWieldMode(true, rightWeaponId, leftWeaponId, playLeftEquip: false, playRightEquip: false);

        if (playLeftEquip)
        {
            PlayDualHandEquip(true, equipSpeedMultiplier, allowInterrupt: true, onComplete: null, suppressCameraShake: suppressEquipCameraShake, smoothReloadReturn: suppressEquipCameraShake);
        }
        if (playRightEquip)
        {
            PlayDualHandEquip(false, equipSpeedMultiplier, allowInterrupt: true, onComplete: null, suppressCameraShake: suppressEquipCameraShake, smoothReloadReturn: suppressEquipCameraShake);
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
            float spd = Mathf.Max(0.1f, GetDualWeaponSpeeds(ch.weaponId, isLeftHand).unequipAnimSpeed * GetDualHandSpeedMultiplier(isLeftHand) * Mathf.Max(0.25f, extraSpeedMultiplier));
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

        SyncAllDualChannelPlayableTimes(ch, forceSnap: true);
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

        DualWieldWeaponSpeedConfig dualSpd = GetDualWeaponSpeeds(ch.weaponId, ch.isLeftHand);
        float handMul = GetDualHandSpeedMultiplier(ch.isLeftHand);
        float prepSpd = Mathf.Max(0.1f, dualSpd.runPrepSpeed * handMul);
        float afterSpd = Mathf.Max(0.1f, dualSpd.runAfterSpeed * handMul);

        if (state == PlayerMovementState.Run)
        {
            if (ch.runPhase == RunTransitionPhase.None)
            {
                ch.runPhase = RunTransitionPhase.Prep;
                ch.runPrepPlayable.SetSpeed(prepSpd);
                if (ch.weaponRunPrepPlayable.IsValid()) ch.weaponRunPrepPlayable.SetSpeed(prepSpd);
                ResetDualPlayablePairTime(ch.runPrepPlayable, ch.weaponRunPrepPlayable, 0);
            }
            else if (ch.runPhase == RunTransitionPhase.After)
            {
                float prog = Mathf.Clamp01((float)ch.runAfterPlayable.GetTime() / ch.runAfterLength);
                double startTime = (1f - prog) * ch.runPrepLength;
                ch.runPhase = RunTransitionPhase.Prep;
                ch.runPrepPlayable.SetSpeed(prepSpd);
                if (ch.weaponRunPrepPlayable.IsValid()) ch.weaponRunPrepPlayable.SetSpeed(prepSpd);
                ResetDualPlayablePairTime(ch.runPrepPlayable, ch.weaponRunPrepPlayable, startTime);
            }
        }
        else
        {
            if (ch.runPhase == RunTransitionPhase.Running)
            {
                ch.runPhase = RunTransitionPhase.After;
                ch.runAfterPlayable.SetSpeed(afterSpd);
                if (ch.weaponRunAfterPlayable.IsValid()) ch.weaponRunAfterPlayable.SetSpeed(afterSpd);
                ResetDualPlayablePairTime(ch.runAfterPlayable, ch.weaponRunAfterPlayable, 0);
            }
            else if (ch.runPhase == RunTransitionPhase.Prep)
            {
                float prog = Mathf.Clamp01((float)ch.runPrepPlayable.GetTime() / ch.runPrepLength);
                if (prog >= 0.30f)
                {
                    double startTime = (1f - prog) * ch.runAfterLength;
                    ch.runPhase = RunTransitionPhase.After;
                    ch.runAfterPlayable.SetSpeed(afterSpd);
                    if (ch.weaponRunAfterPlayable.IsValid()) ch.weaponRunAfterPlayable.SetSpeed(afterSpd);
                    ResetDualPlayablePairTime(ch.runAfterPlayable, ch.weaponRunAfterPlayable, startTime);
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

    private void SmoothCancelDualRunPhase(DualHandChannel ch)
    {
        ch.runPhase = RunTransitionPhase.None;
        SyncDualTargetWeights(ch, _currentMovementState);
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

        DualWieldWeaponSpeedConfig dualSpd = GetDualWeaponSpeeds(ch.weaponId, ch.isLeftHand);
        float handMul = GetDualHandSpeedMultiplier(ch.isLeftHand);
        float tempo = Mathf.Clamp(LocomotionTempoScale, 0.30f, 1.35f);
        float idleSpd = dualSpd.idleSpeed * handMul;
        float walkSpd = dualSpd.walkSpeed * handMul * tempo;
        float runSpd = dualSpd.runSpeed * handMul * tempo;
        float prepSpd = dualSpd.runPrepSpeed * handMul;
        float afterSpd = dualSpd.runAfterSpeed * handMul;

        DualHandWeaponClips clips = GetDualClips(ch.weaponId, ch.isLeftHand);
        float idleS = Mathf.Max(0.05f, idleSpd);
        float walkS = Mathf.Max(0.05f, walkSpd);
        float runS = Mathf.Max(0.05f, runSpd);
        float prepS = Mathf.Max(0.05f, prepSpd);
        float afterS = Mathf.Max(0.05f, afterSpd);

        if (ch.idlePlayable.IsValid() && clips.idle != null) ch.idlePlayable.SetSpeed(idleS);
        if (ch.walkPlayable.IsValid()) ch.walkPlayable.SetSpeed(walkS);
        if (ch.runPlayable.IsValid()) ch.runPlayable.SetSpeed(runS);
        if (ch.runPrepPlayable.IsValid()) ch.runPrepPlayable.SetSpeed(prepS);
        if (ch.runAfterPlayable.IsValid()) ch.runAfterPlayable.SetSpeed(afterS);

        if (ch.weaponIdlePlayable.IsValid() && clips.weaponIdle != null)
            ch.weaponIdlePlayable.SetSpeed(ScaleWeaponSpeedToArm(ch.idlePlayable, ch.weaponIdlePlayable, idleS));
        if (ch.weaponWalkPlayable.IsValid())
            ch.weaponWalkPlayable.SetSpeed(ScaleWeaponSpeedToArm(ch.walkPlayable, ch.weaponWalkPlayable, walkS));
        if (ch.weaponRunPlayable.IsValid())
            ch.weaponRunPlayable.SetSpeed(ScaleWeaponSpeedToArm(ch.runPlayable, ch.weaponRunPlayable, runS));
        if (ch.weaponRunPrepPlayable.IsValid())
            ch.weaponRunPrepPlayable.SetSpeed(ScaleWeaponSpeedToArm(ch.runPrepPlayable, ch.weaponRunPrepPlayable, prepS));
        if (ch.weaponRunAfterPlayable.IsValid())
            ch.weaponRunAfterPlayable.SetSpeed(ScaleWeaponSpeedToArm(ch.runAfterPlayable, ch.weaponRunAfterPlayable, afterS));

        if (DualHasRunStage(ch))
        {
            if (ch.runPhase == RunTransitionPhase.Prep)
            {
                float lead = Mathf.Clamp(0.02f * Mathf.Max(0.1f, prepSpd), 0.005f, ch.runPrepLength * 0.25f);
                if (ch.runPrepPlayable.GetTime() >= ch.runPrepLength - lead)
                {
                    ch.runPhase = RunTransitionPhase.Running;
                    ResetDualPlayablePairTime(ch.runPlayable, ch.weaponRunPlayable, 0);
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

        // Kol ve silah playable zamanlarını her kare faz-kilitli tut (uzun koşularda el yuvasından kaymayı önler)
        SyncAllDualChannelPlayableTimes(ch, forceSnap: false);

        if (dt <= 0.0001f) return;

        if (_currentMovementState == PlayerMovementState.Run)
        {
            ch.fireRunExitTimer = 0f;
        }
        else if (ch.fireRunExitTimer > 0f)
        {
            ch.fireRunExitTimer = Mathf.Max(0f, ch.fireRunExitTimer - dt);
        }

        float phaseBlend = Mathf.Clamp(dualSpd.runPhaseBlendDuration, 0.01f, 0.30f);
        WeaponTransitionConfig tr = GetTransitionConfig(true, ch.weaponId);
        float activeRunDur = DualHasRunStage(ch) ? phaseBlend : Mathf.Max(0.005f, tr.runTransition);
        float idleDur = Mathf.Max(0.005f, tr.idleTransition);
        float walkDur = Mathf.Max(0.005f, tr.walkTransition);
        float prepDur = phaseBlend;
        float afterDur = phaseBlend;
        if (ch.fireRunExitTimer > 0f && ch.weaponId == 1)
        {
            float runExitSmooth = Mathf.Clamp(tr.fireFromRunTransition, 0.02f, 0.30f);
            idleDur = runExitSmooth;
            walkDur = runExitSmooth;
            activeRunDur = runExitSmooth;
            prepDur = runExitSmooth;
            afterDur = runExitSmooth;
        }

        ch.currIdle = Mathf.SmoothDamp(ch.currIdle, ch.targetIdle, ref ch.velIdle, idleDur, Mathf.Infinity, dt);
        ch.currWalk = Mathf.SmoothDamp(ch.currWalk, ch.targetWalk, ref ch.velWalk, walkDur, Mathf.Infinity, dt);
        ch.currRun = Mathf.SmoothDamp(ch.currRun, ch.targetRun, ref ch.velRun, activeRunDur, Mathf.Infinity, dt);
        ch.currPrep = Mathf.SmoothDamp(ch.currPrep, ch.targetPrep, ref ch.velPrep, prepDur, Mathf.Infinity, dt);
        ch.currAfter = Mathf.SmoothDamp(ch.currAfter, ch.targetAfter, ref ch.velAfter, afterDur, Mathf.Infinity, dt);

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

    private void PlayDualHandAction(DualHandChannel ch, AnimationClip clip, AnimationClip weaponClip, float speed, float fadeIn, float fadeOut, Action onComplete, bool isNonInterruptibleShotgunFire = false, bool isNonInterruptiblePistolEquip = false, bool allowExtendedFadeOut = false, WeaponLiveState actionState = WeaponLiveState.Fire, bool useLiveReloadExitFadeOut = false, float holdStartNorm = -1f, float holdEndNorm = -1f, float holdDuration = -1f, bool holdFullClipBeforeFadeOut = false, bool suppressCameraShake = false)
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

        ch.fireRunExitTimer = 0f;
        StopDualAdditiveFire(ch);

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
        ch.suppressActionCameraShake = suppressCameraShake;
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
        SetPlayableTimeClean(ch.actionPlayable, 0);
        _graph.Connect(ch.actionPlayable, 0, ch.rootMixer, 1);

        bool hasWeaponAction = weaponClip != null && ch.weaponRootMixer.IsValid();
        if (hasWeaponAction)
        {
            ch.weaponActionPlayable = AnimationClipPlayable.Create(_graph, weaponClip);
            ch.weaponActionPlayable.SetSpeed(speed);
            SetPlayableTimeClean(ch.weaponActionPlayable, 0);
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
                yield return WaitSecondsZeroAlloc(dropRemain);
            }

            if (holdDuration <= 0.005f)
            {
                double jumpTime = clip.length * holdEndNorm;
                SetPlayableTimeClean(ch.actionPlayable, jumpTime);
                if (hasWeaponAction)
                {
                    double wpnJumpTime = (weaponClip != null && clip.length > 0.01f && weaponClip.length > 0.01f)
                        ? (weaponClip.length * holdEndNorm)
                        : jumpTime;
                    SetPlayableTimeClean(ch.weaponActionPlayable, wpnJumpTime);
                }
            }
            else
            {
                float holdSpeed = bakedHoldClipSpan / holdDuration;
                if (ch.actionPlayable.IsValid()) ch.actionPlayable.SetSpeed(holdSpeed);
                if (hasWeaponAction && ch.weaponActionPlayable.IsValid()) ch.weaponActionPlayable.SetSpeed(holdSpeed);
                yield return WaitSecondsZeroAlloc(holdDuration);
                if (ch.actionPlayable.IsValid()) ch.actionPlayable.SetSpeed(speed);
                if (hasWeaponAction && ch.weaponActionPlayable.IsValid()) ch.weaponActionPlayable.SetSpeed(speed);
            }

            if (riseRealDur > 0f)
            {
                yield return WaitSecondsZeroAlloc(riseRealDur);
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
        ch.suppressActionCameraShake = false;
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
        ch.suppressActionCameraShake = false;
        ch.fireRunExitTimer = 0f;
        StopDualAdditiveFire(ch);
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
