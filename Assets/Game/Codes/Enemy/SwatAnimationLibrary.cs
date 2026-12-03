using System;
using UnityEngine;

/// <summary>
/// SWAT düşmanlarının sahip olduğu tüm 27 Mixamo animasyon klipini kategorilere göre tutan
/// ve oyun içi [F4] kontrol arayüzünden canlı alternatif seçimi sağlayan kütüphane.
/// </summary>
[CreateAssetMenu(fileName = "SwatAnimationLibrary", menuName = "OVERQUALIFIED/SWAT Animation Library")]
public class SwatAnimationLibrary : ScriptableObject
{
    public const int SlotCount = 15;

    public static readonly string[] SlotNames =
    {
        "Boşta Durma (Idle)",
        "Tüfek Nişan (Rifle Aim)",
        "Tüfek Ateş (Rifle Fire)",
        "Yakın Saldırı (Melee)",
        "Vurulma — Dururken",
        "Vurulma — Yürürken",
        "Vurulma — Koşarken",
        "Omuz Vuruşu Düşüşü",
        "Bacak / Sakarlık Takılma",
        "Kasık Vuruşu Tepkisi",
        "Kalkma — Sırt Üstü",
        "Kalkma — Yüz Üstü",
        "Ölüm — Önden",
        "Ölüm — Arkadan",
        "Ölüm — Yürürken"
    };

    public static readonly string[] SlotCategories =
    {
        "Idle",
        "Idle",
        "Combat",
        "Combat",
        "Hit",
        "Hit",
        "Hit",
        "Fall",
        "Fall",
        "Fall",
        "GetUp",
        "GetUp",
        "Death",
        "Death",
        "Death"
    };

    [Serializable]
    public struct ClipEntry
    {
        public string id;
        public string displayName;
        public string category;
        public AnimationClip clip;
    }

    [Header("=== TEMEL ANİMATOR VE TÜM KLİPLER ===")]
    public RuntimeAnimatorController baseController;
    public ClipEntry[] allClips;

    [Header("=== VARSAYILAN SLOT KLİPLERİ ===")]
    public AnimationClip defaultIdle;
    public AnimationClip defaultRifleAim;
    public AnimationClip defaultRifleFire;
    public AnimationClip defaultMeleePunch;
    public AnimationClip defaultHitStanding;
    public AnimationClip defaultHitWalking;
    public AnimationClip defaultHitRunning;
    public AnimationClip defaultShoulderFall;
    public AnimationClip defaultLegTrip;
    public AnimationClip defaultGroinHit;
    public AnimationClip defaultGetUpFaceUp;
    public AnimationClip defaultGetUpFaceDown;
    public AnimationClip defaultDeathFront;
    public AnimationClip defaultDeathBack;
    public AnimationClip defaultDeathWalk;
    public AnimationClip agonyCrawlFaceUp;
    public AnimationClip agonyCrawlFaceDown;

    public AnimationClip GetClipById(string id)
    {
        if (string.IsNullOrEmpty(id) || allClips == null) return null;
        for (int i = 0; i < allClips.Length; i++)
        {
            if (allClips[i].id == id)
            {
                return allClips[i].clip;
            }
        }
        return null;
    }

    public string GetIdForClip(AnimationClip targetClip)
    {
        if (targetClip == null || allClips == null) return "";
        for (int i = 0; i < allClips.Length; i++)
        {
            if (allClips[i].clip == targetClip)
            {
                return allClips[i].id;
            }
        }
        return "";
    }

    public string GetDisplayNameForClip(AnimationClip targetClip)
    {
        if (targetClip == null) return "(Yok)";
        if (allClips != null)
        {
            for (int i = 0; i < allClips.Length; i++)
            {
                if (allClips[i].clip == targetClip)
                {
                    return allClips[i].displayName;
                }
            }
        }
        return targetClip.name;
    }

    public AnimationClip GetSlotDefaultClip(int slotIndex)
    {
        switch (slotIndex)
        {
            case 0: return defaultIdle;
            case 1: return defaultRifleAim;
            case 2: return defaultRifleFire;
            case 3: return defaultMeleePunch;
            case 4: return defaultHitStanding;
            case 5: return defaultHitWalking;
            case 6: return defaultHitRunning;
            case 7: return defaultShoulderFall;
            case 8: return defaultLegTrip;
            case 9: return defaultGroinHit;
            case 10: return defaultGetUpFaceUp;
            case 11: return defaultGetUpFaceDown;
            case 12: return defaultDeathFront;
            case 13: return defaultDeathBack;
            case 14: return defaultDeathWalk;
            default: return null;
        }
    }
}
