using System;
using System.Collections;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

public class MidtransPaymentMenu : MonoBehaviour
{
    [Header("Konfigurasi Midtrans Sandbox")]
    [Tooltip("Masukkan Server Key Sandbox dari Dashboard Midtrans (SB-Mid-server-...)")]
    [SerializeField] private string sandboxServerKey = "";
    [SerializeField] private int packageDroneMoney = 50;
    [SerializeField] private int packagePriceIdr = 20000;

    [Header("Referensi UI (dronemoneycontainer)")]
    [SerializeField] private Button buyActionButton;
    [SerializeField] private TextMeshProUGUI buyButtonText;
    [Tooltip("Teks status transaksi (opsional, buat TextMeshPro baru di bawah kotak putih)")]
    [SerializeField] private TextMeshProUGUI statusText;

    private const string SnapSandboxUrl = "https://app.sandbox.midtrans.com/snap/v1/transactions";
    private const string StatusSandboxUrlFormat = "https://api.sandbox.midtrans.com/v2/{0}/status";

    private string activeOrderId = "";
    private bool isAwaitingPaymentCheck = false;
    private bool isRequestRunning = false;

    [Serializable]
    private class SnapRequest
    {
        public TransactionDetails transaction_details;
        public ItemDetail[] item_details;
    }

    [Serializable]
    private class TransactionDetails
    {
        public string order_id;
        public int gross_amount;
    }

    [Serializable]
    private class ItemDetail
    {
        public string id;
        public int price;
        public int quantity;
        public string name;
    }

    [Serializable]
    private class SnapResponse
    {
        public string token;
        public string redirect_url;
    }

    [Serializable]
    private class StatusResponse
    {
        public string status_code;
        public string transaction_status;
        public string status_message;
    }

    private void OnEnable()
    {
        isRequestRunning = false;
        RefreshButtonState();
    }

    // Hubungkan ke OnClick() milik buybutton di dronemoneycontainer
    public void OnBuyOrCheckButtonClicked()
    {
        if (isRequestRunning) return;

        if (string.IsNullOrWhiteSpace(sandboxServerKey))
        {
            SetStatus("<color=#FF4444>Server Key Midtrans Sandbox belum diisi di Inspector!</color>");
            return;
        }

        if (!isAwaitingPaymentCheck)
        {
            StartCoroutine(CreateSnapTransactionRoutine());
        }
        else
        {
            StartCoroutine(CheckTransactionStatusRoutine());
        }
    }

    private IEnumerator CreateSnapTransactionRoutine()
    {
        isRequestRunning = true;
        if (buyActionButton != null) buyActionButton.interactable = false;
        SetStatus("Menghubungkan ke Midtrans Sandbox...");

        string newOrderId = $"ITKDM-{DateTime.Now:yyyyMMddHHmmss}-{UnityEngine.Random.Range(100, 999)}";

        SnapRequest payload = new SnapRequest
        {
            transaction_details = new TransactionDetails
            {
                order_id = newOrderId,
                gross_amount = packagePriceIdr
            },
            item_details = new ItemDetail[]
            {
                new ItemDetail
                {
                    id = $"DM_{packageDroneMoney}",
                    price = packagePriceIdr,
                    quantity = 1,
                    name = $"{packageDroneMoney} Drone Money"
                }
            }
        };

        string jsonBody = JsonUtility.ToJson(payload);
        byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonBody);

        using (UnityWebRequest request = new UnityWebRequest(SnapSandboxUrl, "POST"))
        {
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("Accept", "application/json");
            request.SetRequestHeader("Authorization", BuildBasicAuthHeader());

            yield return request.SendWebRequest();

            isRequestRunning = false;
            if (buyActionButton != null) buyActionButton.interactable = true;

            if (request.result != UnityWebRequest.Result.Success)
            {
                SetStatus($"<color=#FF4444>Gagal membuat transaksi ({request.responseCode}): {request.error}</color>");
                yield break;
            }

            SnapResponse response = JsonUtility.FromJson<SnapResponse>(request.downloadHandler.text);
            if (response != null && !string.IsNullOrEmpty(response.redirect_url))
            {
                activeOrderId = newOrderId;
                isAwaitingPaymentCheck = true;
                RefreshButtonState();

                SetStatus($"Order <b>{activeOrderId}</b> dibuat. Selesaikan pembayaran di browser, lalu klik <b>CHECK STATUS</b>.");
                Application.OpenURL(response.redirect_url);
            }
            else
            {
                SetStatus("<color=#FF4444>Respons Midtrans tidak valid.</color>");
            }
        }
    }

    private IEnumerator CheckTransactionStatusRoutine()
    {
        if (string.IsNullOrEmpty(activeOrderId))
        {
            isAwaitingPaymentCheck = false;
            RefreshButtonState();
            yield break;
        }

        isRequestRunning = true;
        if (buyActionButton != null) buyActionButton.interactable = false;
        SetStatus($"Mengecek status Order {activeOrderId}...");

        string url = string.Format(StatusSandboxUrlFormat, activeOrderId);

        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            request.SetRequestHeader("Accept", "application/json");
            request.SetRequestHeader("Authorization", BuildBasicAuthHeader());

            yield return request.SendWebRequest();

            isRequestRunning = false;
            if (buyActionButton != null) buyActionButton.interactable = true;

            if (request.result != UnityWebRequest.Result.Success)
            {
                SetStatus($"<color=#FF4444>Gagal cek status ({request.responseCode}). Pastikan transaksi sudah diproses di browser.</color>");
                yield break;
            }

            StatusResponse statusRes = JsonUtility.FromJson<StatusResponse>(request.downloadHandler.text);
            string txStatus = statusRes != null ? statusRes.transaction_status : "";

            if (txStatus == "settlement" || txStatus == "capture")
            {
                CurrencyManager.AddMoney(packageDroneMoney);
                SetStatus($"<color=#00FF66>Pembayaran Sukses ({activeOrderId})! +{packageDroneMoney} DRONE MONEY ditambahkan.</color>");

                // Reset agar order yang sama tidak bisa diklaim dua kali & siap untuk pembelian berikutnya
                activeOrderId = "";
                isAwaitingPaymentCheck = false;
                RefreshButtonState();
            }
            else if (txStatus == "pending")
            {
                SetStatus($"<color=#FFCC00>Status masih PENDING ({activeOrderId}). Selesaikan pembayaran di browser lalu klik CHECK STATUS lagi.</color>");
            }
            else if (txStatus == "deny" || txStatus == "cancel" || txStatus == "expire")
            {
                SetStatus($"<color=#FF4444>Transaksi {txStatus.ToUpper()} ({activeOrderId}). Silakan klik BUY untuk membuat transaksi baru.</color>");
                activeOrderId = "";
                isAwaitingPaymentCheck = false;
                RefreshButtonState();
            }
            else
            {
                SetStatus($"<color=#FFCC00>Status transaksi: {txStatus} (Kode: {statusRes?.status_code})</color>");
            }
        }
    }

    private string BuildBasicAuthHeader()
    {
        string raw = sandboxServerKey.Trim() + ":";
        return "Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes(raw));
    }

    private void RefreshButtonState()
    {
        if (buyButtonText != null)
        {
            buyButtonText.text = isAwaitingPaymentCheck ? "CHECK STATUS" : "BUY";
        }
    }

    private void SetStatus(string message)
    {
        if (statusText != null)
        {
            statusText.text = message;
        }
    }
}