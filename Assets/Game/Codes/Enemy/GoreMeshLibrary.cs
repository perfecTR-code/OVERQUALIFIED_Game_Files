using System.Collections.Generic;
using UnityEngine;

public enum GoreSlotType
{
    SeveredUpperArm = 0,
    SeveredLowerArmOrHand = 1,
    SeveredUpperLeg = 2,
    SeveredLowerLegOrFoot = 3,

    NeckStumpMeat = 4,
    ArmStumpMeat = 5,
    LegStumpMeat = 6,

    ArmBoneTip = 7,
    LegBoneTip = 8,
    NeckBoneTip = 9,

    HeadshotGibs = 10,

    ExplosionSkull = 11,
    ExplosionJaw = 12,
    ExplosionRibcage = 13,
    ExplosionPelvis = 14,
    ExplosionLongBones = 15,
    ExplosionMeatChunks = 16,
    ExplosionFloorHeaps = 17,

    DamagedHeadReplacement = 18
}

[System.Serializable]
public struct GoreCatalogEntry
{
    public string category;
    public string displayName;
    public GameObject prefab;
}

[System.Serializable]
public class GoreSlotConfig
{
    public GameObject[] prefabs = new GameObject[0];
    public Material overrideMaterial;
    [Range(0.2f, 3.5f)] public float scaleMultiplier = 1.0f;
    public Vector3 rotationOffset = Vector3.zero;
    public Vector3 positionOffset = Vector3.zero;
    public bool enabled = true;
}

/// <summary>
/// Satin alinan 3D Gore / Skeleton / Flesh / BodyPart varliklarini 18 ayrilmis anatomi slotu,
/// ozel boyut/rotasyon/ofset ve materyal ayarlariyla build-safe Resources uzerinden saglayan kutuphane.
/// </summary>
[CreateAssetMenu(fileName = "GoreMeshLibrary", menuName = "Gore/Gore Mesh Library")]
public class GoreMeshLibrary : ScriptableObject
{
    private static GoreMeshLibrary _cached;

    public static GoreMeshLibrary Load()
    {
        if (_cached == null)
        {
            _cached = Resources.Load<GoreMeshLibrary>("GoreMeshLibrary");
        }
        return _cached;
    }

    public static void ClearCache()
    {
        _cached = null;
    }

    [Header("=== URP GORE MATERYALLERİ ===")]
    public Material fleshSkeletonMat;
    public Material cleanSkeletonMat;
    public Material fleshHeapMat;
    public Material maleBodyMat;
    public Material maleBodyMat02;
    public Material femaleBodyMat01;
    public Material femaleBodyMat02;

    [Header("=== KOPAN UZUVLAR (AYRILTILMIŞ) ===")]
    public GoreSlotConfig severedUpperArm = new GoreSlotConfig();
    public GoreSlotConfig severedLowerArmOrHand = new GoreSlotConfig();
    public GoreSlotConfig severedUpperLeg = new GoreSlotConfig();
    public GoreSlotConfig severedLowerLegOrFoot = new GoreSlotConfig();

    [Header("=== KESİK ET KÜTÜKLERİ ===")]
    public GoreSlotConfig neckStumpMeat = new GoreSlotConfig();
    public GoreSlotConfig armStumpMeat = new GoreSlotConfig();
    public GoreSlotConfig legStumpMeat = new GoreSlotConfig();

    [Header("=== KIRIK KEMİK UÇLARI ===")]
    public GoreSlotConfig armBoneTip = new GoreSlotConfig();
    public GoreSlotConfig legBoneTip = new GoreSlotConfig();
    public GoreSlotConfig neckBoneTip = new GoreSlotConfig();

    [Header("=== HEADSHOT & PATLAMA PARÇALARI ===")]
    public GoreSlotConfig headshotGibs = new GoreSlotConfig();
    public GoreSlotConfig explosionSkull = new GoreSlotConfig();
    public GoreSlotConfig explosionJaw = new GoreSlotConfig();
    public GoreSlotConfig explosionRibcage = new GoreSlotConfig();
    public GoreSlotConfig explosionPelvis = new GoreSlotConfig();
    public GoreSlotConfig explosionLongBones = new GoreSlotConfig();
    public GoreSlotConfig explosionMeatChunks = new GoreSlotConfig();
    public GoreSlotConfig explosionFloorHeaps = new GoreSlotConfig();

    [Header("=== HASARLI / YARISI PATLAK KAFA DEĞİŞİMİ ===")]
    public GoreSlotConfig damagedHeadReplacement = new GoreSlotConfig();

    [Header("=== OYUN İÇİ KATALOG (F4 MODEL SEÇİCİ) ===")]
    public GoreCatalogEntry[] catalogModels = new GoreCatalogEntry[0];

    [HideInInspector] public bool hasCorrectedMaleAnatV5 = false;
    [HideInInspector] public bool hasVerifiedAllSlotsV8 = false;

    public GoreSlotConfig GetSlot(GoreSlotType slotType)
    {
        switch (slotType)
        {
            case GoreSlotType.SeveredUpperArm:
                if (severedUpperArm == null) severedUpperArm = new GoreSlotConfig();
                return severedUpperArm;
            case GoreSlotType.SeveredLowerArmOrHand:
                if (severedLowerArmOrHand == null) severedLowerArmOrHand = new GoreSlotConfig();
                return severedLowerArmOrHand;
            case GoreSlotType.SeveredUpperLeg:
                if (severedUpperLeg == null) severedUpperLeg = new GoreSlotConfig();
                return severedUpperLeg;
            case GoreSlotType.SeveredLowerLegOrFoot:
                if (severedLowerLegOrFoot == null) severedLowerLegOrFoot = new GoreSlotConfig();
                return severedLowerLegOrFoot;
            case GoreSlotType.NeckStumpMeat:
                if (neckStumpMeat == null) neckStumpMeat = new GoreSlotConfig();
                return neckStumpMeat;
            case GoreSlotType.ArmStumpMeat:
                if (armStumpMeat == null) armStumpMeat = new GoreSlotConfig();
                return armStumpMeat;
            case GoreSlotType.LegStumpMeat:
                if (legStumpMeat == null) legStumpMeat = new GoreSlotConfig();
                return legStumpMeat;
            case GoreSlotType.ArmBoneTip:
                if (armBoneTip == null) armBoneTip = new GoreSlotConfig();
                return armBoneTip;
            case GoreSlotType.LegBoneTip:
                if (legBoneTip == null) legBoneTip = new GoreSlotConfig();
                return legBoneTip;
            case GoreSlotType.NeckBoneTip:
                if (neckBoneTip == null) neckBoneTip = new GoreSlotConfig();
                return neckBoneTip;
            case GoreSlotType.HeadshotGibs:
                if (headshotGibs == null) headshotGibs = new GoreSlotConfig();
                return headshotGibs;
            case GoreSlotType.ExplosionSkull:
                if (explosionSkull == null) explosionSkull = new GoreSlotConfig();
                return explosionSkull;
            case GoreSlotType.ExplosionJaw:
                if (explosionJaw == null) explosionJaw = new GoreSlotConfig();
                return explosionJaw;
            case GoreSlotType.ExplosionRibcage:
                if (explosionRibcage == null) explosionRibcage = new GoreSlotConfig();
                return explosionRibcage;
            case GoreSlotType.ExplosionPelvis:
                if (explosionPelvis == null) explosionPelvis = new GoreSlotConfig();
                return explosionPelvis;
            case GoreSlotType.ExplosionLongBones:
                if (explosionLongBones == null) explosionLongBones = new GoreSlotConfig();
                return explosionLongBones;
            case GoreSlotType.ExplosionMeatChunks:
                if (explosionMeatChunks == null) explosionMeatChunks = new GoreSlotConfig();
                return explosionMeatChunks;
            case GoreSlotType.ExplosionFloorHeaps:
                if (explosionFloorHeaps == null) explosionFloorHeaps = new GoreSlotConfig();
                return explosionFloorHeaps;
            case GoreSlotType.DamagedHeadReplacement:
                if (damagedHeadReplacement == null) damagedHeadReplacement = new GoreSlotConfig();
                return damagedHeadReplacement;
            default:
                return null;
        }
    }

    public static string GetSlotDisplayName(GoreSlotType slotType)
    {
        switch (slotType)
        {
            case GoreSlotType.SeveredUpperArm:       return "Kopan Üst Kol (Tam Kol)";
            case GoreSlotType.SeveredLowerArmOrHand: return "Kopan Alt Kol / El";
            case GoreSlotType.SeveredUpperLeg:       return "Kopan Üst Bacak (Tam Bacak)";
            case GoreSlotType.SeveredLowerLegOrFoot: return "Kopan Alt Bacak / Ayak";
            case GoreSlotType.NeckStumpMeat:         return "Boyun Et Kütüğü";
            case GoreSlotType.ArmStumpMeat:          return "Kol Et Kütüğü";
            case GoreSlotType.LegStumpMeat:          return "Bacak Et Kütüğü";
            case GoreSlotType.ArmBoneTip:            return "Kol Kırık Kemik Ucu";
            case GoreSlotType.LegBoneTip:            return "Bacak Kırık Kemik Ucu";
            case GoreSlotType.NeckBoneTip:           return "Boyun / Çene Kemik Ucu";
            case GoreSlotType.HeadshotGibs:          return "Headshot Fırlayan Parçalar";
            case GoreSlotType.ExplosionSkull:        return "Patlama: Kafatası";
            case GoreSlotType.ExplosionJaw:          return "Patlama: Alt Çene";
            case GoreSlotType.ExplosionRibcage:      return "Patlama: Kaburga Kafesi";
            case GoreSlotType.ExplosionPelvis:       return "Patlama: Pelvis (Leğen)";
            case GoreSlotType.ExplosionLongBones:    return "Patlama: Uzun / El-Ayak Kemikleri";
            case GoreSlotType.ExplosionMeatChunks:   return "Patlama: Et & Uzuv Parçaları";
            case GoreSlotType.ExplosionFloorHeaps:   return "Patlama: Zemin Et Yığınları";
            case GoreSlotType.DamagedHeadReplacement: return "Hasarlı / Yarısı Patlak Kafa";
            default:                                 return slotType.ToString();
        }
    }

    public static float GetSlotDefaultBaseSize(GoreSlotType slotType)
    {
        switch (slotType)
        {
            case GoreSlotType.SeveredUpperArm:        return 0.62f;
            case GoreSlotType.SeveredLowerArmOrHand:  return 0.34f;
            case GoreSlotType.SeveredUpperLeg:        return 0.74f;
            case GoreSlotType.SeveredLowerLegOrFoot:  return 0.44f;
            case GoreSlotType.NeckStumpMeat:          return 0.17f;
            case GoreSlotType.ArmStumpMeat:           return 0.14f;
            case GoreSlotType.LegStumpMeat:           return 0.18f;
            case GoreSlotType.ArmBoneTip:             return 0.13f;
            case GoreSlotType.LegBoneTip:             return 0.17f;
            case GoreSlotType.NeckBoneTip:            return 0.14f;
            case GoreSlotType.HeadshotGibs:           return 0.12f;
            case GoreSlotType.ExplosionSkull:         return 0.21f;
            case GoreSlotType.ExplosionJaw:           return 0.12f;
            case GoreSlotType.ExplosionRibcage:       return 0.42f;
            case GoreSlotType.ExplosionPelvis:        return 0.26f;
            case GoreSlotType.ExplosionLongBones:     return 0.35f;
            case GoreSlotType.ExplosionMeatChunks:    return 0.18f;
            case GoreSlotType.ExplosionFloorHeaps:    return 0.66f;
            case GoreSlotType.DamagedHeadReplacement: return 0.26f;
            default:                                  return 0.20f;
        }
    }

    public static bool IsSlotAlignLongAxisToZ(GoreSlotType slotType)
    {
        return slotType == GoreSlotType.ArmBoneTip
            || slotType == GoreSlotType.LegBoneTip
            || slotType == GoreSlotType.NeckBoneTip;
    }

    public static bool IsSlotAlignLongAxisToY(GoreSlotType slotType)
    {
        return slotType == GoreSlotType.SeveredUpperArm
            || slotType == GoreSlotType.SeveredLowerArmOrHand
            || slotType == GoreSlotType.SeveredUpperLeg
            || slotType == GoreSlotType.SeveredLowerLegOrFoot;
    }

    public static GameObject PickRandom(GoreSlotConfig slot)
    {
        if (slot == null || !slot.enabled) return null;
        return PickRandom(slot.prefabs);
    }

    /// <summary>
    /// Verilen prefab dizisinden null olmayan rastgele bir oge dondurur.
    /// </summary>
    public static GameObject PickRandom(GameObject[] arr)
    {
        if (arr == null || arr.Length == 0) return null;

        int validCount = 0;
        for (int i = 0; i < arr.Length; i++)
        {
            if (arr[i] != null) validCount++;
        }
        if (validCount == 0) return null;

        int pick = Random.Range(0, validCount);
        for (int i = 0; i < arr.Length; i++)
        {
            if (arr[i] == null) continue;
            if (pick == 0) return arr[i];
            pick--;
        }
        return null;
    }
}
