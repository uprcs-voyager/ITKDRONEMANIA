using System;
using UnityEngine;

public static class CurrencyManager
{
    private const string BalanceKey = "DroneMoney_Balance";
    private const string AllProgressionKey = "Progression_PurchasedAll";

    // Event otomatis untuk memperbarui teks "#jumlah DRONE MONEY" di semua UI
    public static event Action<int> OnBalanceChanged;

    // Indeks skin berbayar sesuai urutan di DroneSkinApplier (3 = Elektro, 4 = informatika)
    public const int ElektroSkinIndex = 3;
    public const int InformatikaSkinIndex = 4;

    // Daftar Harga
    public const int PaidSkinPrice = 25;
    public const int UnlockAllProgressionPrice = 50;

    public static int GetBalance()
    {
        return PlayerPrefs.GetInt(BalanceKey, 0);
    }

    public static void AddMoney(int amount)
    {
        if (amount <= 0) return;

        int updated = GetBalance() + amount;
        PlayerPrefs.SetInt(BalanceKey, updated);
        PlayerPrefs.Save();
        OnBalanceChanged?.Invoke(updated);
    }

    public static bool TrySpendMoney(int cost)
    {
        if (cost <= 0) return false;

        int current = GetBalance();
        if (current < cost) return false;

        int updated = current - cost;
        PlayerPrefs.SetInt(BalanceKey, updated);
        PlayerPrefs.Save();
        OnBalanceChanged?.Invoke(updated);
        return true;
    }

    // --- Skin Berbayar (Elektro & Informatika: 25 DM) ---
    public static bool IsPaidSkin(int skinIndex)
    {
        return skinIndex == ElektroSkinIndex || skinIndex == InformatikaSkinIndex;
    }

    public static bool IsPaidSkinOwned(int skinIndex)
    {
        return PlayerPrefs.GetInt($"Skin_Owned_{skinIndex}", 0) == 1;
    }

    public static int GetSkinPrice(int skinIndex)
    {
        return IsPaidSkin(skinIndex) ? PaidSkinPrice : 0;
    }

    public static bool TryBuyPaidSkin(int skinIndex)
    {
        if (!IsPaidSkin(skinIndex) || IsPaidSkinOwned(skinIndex)) return false;

        int price = GetSkinPrice(skinIndex);
        if (!TrySpendMoney(price)) return false;

        PlayerPrefs.SetInt($"Skin_Owned_{skinIndex}", 1);
        PlayerPrefs.Save();
        return true;
    }

    // --- Unlock All Progression (50 DM) ---
    public static bool IsAllProgressionPurchased()
    {
        return PlayerPrefs.GetInt(AllProgressionKey, 0) == 1;
    }

    public static bool TryBuyUnlockAllProgression()
    {
        if (IsAllProgressionPurchased()) return false;
        if (!TrySpendMoney(UnlockAllProgressionPrice)) return false;

        PlayerPrefs.SetInt(AllProgressionKey, 1);
        PlayerPrefs.Save();
        return true;
    }
}