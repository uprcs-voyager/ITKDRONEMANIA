using System;
using UnityEngine;
using System.Collections.Generic;

public static class ProgressionManager
{
    public const int IndustrialSkinIndex = 2;
    public const int IndustrialRequiredCollectibles = 1;
    public const int TotalCollectiblesCount = 3;

    private const string EquipSenterKey = "Equip_Senter";
    private const string EquipMLRSKey = "Equip_MLRS";
    private const string AllCollectiblesCompletedKey = "Progression_AllCollectiblesCompleted";

    /// <summary>
    /// Menghitung total collectibles unik yang pernah ditemukan pemain secara permanen (0..3).
    /// </summary>
    

    private static readonly HashSet<CollectibleId> sessionCollected = new HashSet<CollectibleId>();

    public static void ResetSessionCollectibles()
    {
        sessionCollected.Clear();
    }


    public static bool RegisterSessionCollectible(CollectibleId id)
    {
        sessionCollected.Add(id);

        if (sessionCollected.Count >= TotalCollectiblesCount)
        {
            CommitAllCollectiblesPermanently();
            return true;
        }

        return false;
    }

    public static int GetSessionCollectiblesCount()
    {
        return sessionCollected.Count;
    }



    /// <summary>
    /// Menyimpan seluruh progress collectibles dan level progression secara permanen
    /// setelah pemain menuntaskan pengumpulan 3/3 dalam satu sesi.
    /// </summary>
    private static void CommitAllCollectiblesPermanently()
    {
        PlayerPrefs.SetInt(AllCollectiblesCompletedKey, 1);

        foreach (CollectibleId id in Enum.GetValues(typeof(CollectibleId)))
        {
            PlayerPrefs.SetInt($"Collectible_Unlocked_{id}", 1);
        }

        PlayerPrefs.Save();
    }


    public static bool IsAllCollectiblesCompletedInOneSession()
    {
        return PlayerPrefs.GetInt(AllCollectiblesCompletedKey, 0) == 1;
    }


    public static int GetUnlockedCollectiblesCount()
    {
        if (CurrencyManager.IsAllProgressionPurchased() || IsAllCollectiblesCompletedInOneSession())
        {
            return TotalCollectiblesCount;
        }

        return 0;
    }

    /// <summary>
    /// Level progression pemain saat ini (0 = belum ada, 1..3 sesuai jumlah collectibles).
    /// </summary>
    public static int GetCurrentProgressionLevel()
    {
        return Mathf.Clamp(GetUnlockedCollectiblesCount(), 0, TotalCollectiblesCount);
    }

    /// <summary>
    /// Mengecek apakah level progression tertentu (1, 2, atau 3) sudah terbuka.
    /// </summary>
    public static bool IsProgressionLevelUnlocked(int level)
    {
        return GetUnlockedCollectiblesCount() >= level;
    }

    /// <summary>
    /// Mengecek apakah skin berdasarkan indeks di DroneSkinApplier boleh dipakai.
    /// </summary>
    public static bool IsSkinUnlocked(int skinIndex)
    {
        if (skinIndex == IndustrialSkinIndex)
        {
            return GetUnlockedCollectiblesCount() >= IndustrialRequiredCollectibles;
        }

        // Skin Elektro (index 3) & Informatika (index 4) terbuka jika dibeli dengan Drone Money
        if (CurrencyManager.IsPaidSkin(skinIndex))
        {
            return CurrencyManager.IsPaidSkinOwned(skinIndex);
        }

        return true;
    }



    //  Status Pemasangan Level 2 (Senter) 
    public static bool IsSenterEquipped()
    {
        return IsProgressionLevelUnlocked(2) && PlayerPrefs.GetInt(EquipSenterKey, 0) == 1;
    }

    public static void SetSenterEquipped(bool equipped)
    {
        PlayerPrefs.SetInt(EquipSenterKey, equipped ? 1 : 0);
        PlayerPrefs.Save();
    }

    //  Status Pemasangan Level 3 (Modified Mini M270 MLRS) 
    public static bool IsMLRSEquipped()
    {
        return IsProgressionLevelUnlocked(3) && PlayerPrefs.GetInt(EquipMLRSKey, 0) == 1;
    }

    public static void SetMLRSEquipped(bool equipped)
    {
        PlayerPrefs.SetInt(EquipMLRSKey, equipped ? 1 : 0);
        PlayerPrefs.Save();
    }
}