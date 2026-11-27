using TMPro;
using UnityEngine;

[RequireComponent(typeof(TextMeshProUGUI))]
public class DroneMoneyDisplay : MonoBehaviour
{
    private TextMeshProUGUI balanceText;

    private void Awake()
    {
        balanceText = GetComponent<TextMeshProUGUI>();
    }

    private void OnEnable()
    {
        CurrencyManager.OnBalanceChanged += RefreshBalance;
        RefreshBalance(CurrencyManager.GetBalance());
    }

    private void OnDisable()
    {
        CurrencyManager.OnBalanceChanged -= RefreshBalance;
    }

    private void RefreshBalance(int amount)
    {
        if (balanceText != null)
        {
            balanceText.text = $" CURRENT DRONE MONEY : {amount} ";
        }
    }
}