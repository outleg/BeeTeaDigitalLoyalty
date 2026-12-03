using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Android;
using TMPro;
using ZXing;
using Firebase.Firestore;
using Firebase.Extensions;

public class EmployeeController : MonoBehaviour
{
    [Header("Camera Scanner UI")]
    public RawImage cameraFeedDisplay;
    public AspectRatioFitter cameraAspectFitter; // Optional: keeps camera image from stretching
    public TMP_Text scannerStatusText;

    [Header("Action Popup UI")]
    public GameObject actionPopupPanel;
    public TMP_Text customerInfoText;

    private WebCamTexture camTexture;
    private IBarcodeReader barcodeReader;
    private bool isScanning = false;
    private float scanTimer = 0f;

    private string scannedCustomerId;
    private FirebaseFirestore db;

    private void OnEnable()
    {
        db = FirebaseFirestore.DefaultInstance;
        barcodeReader = new BarcodeReader();
        actionPopupPanel.SetActive(false);
        scannerStatusText.text = "Starting camera...";

        StartCoroutine(InitializeCameraRoutine());
    }

    private void OnDisable()
    {
        StopCamera();
    }

    private IEnumerator InitializeCameraRoutine()
    {
        // Request Android runtime camera permission if not granted yet
        if (!Permission.HasUserAuthorizedPermission(Permission.Camera))
        {
            Permission.RequestUserPermission(Permission.Camera);
            yield return new WaitForSeconds(0.5f);
            while (!Permission.HasUserAuthorizedPermission(Permission.Camera))
            {
                scannerStatusText.text = "Camera permission required to scan QR codes.";
                yield return null;
            }
        }

        if (WebCamTexture.devices.Length == 0)
        {
            scannerStatusText.text = "No camera found on this device.";
            yield break;
        }

        // Select the rear-facing camera on Android
        string selectedCam = WebCamTexture.devices[0].name;
        foreach (var device in WebCamTexture.devices)
        {
            if (!device.isFrontFacing)
            {
                selectedCam = device.name;
                break;
            }
        }

        camTexture = new WebCamTexture(selectedCam, 1280, 720);
        cameraFeedDisplay.texture = camTexture;
        camTexture.Play();

        isScanning = true;
        scannerStatusText.text = "Ready! Scan customer QR code.";
    }

    private void Update()
    {
        if (!isScanning || camTexture == null || !camTexture.isPlaying) return;

        // Correct camera orientation on Android phones
        cameraFeedDisplay.rectTransform.localEulerAngles = new Vector3(0, 0, -camTexture.videoRotationAngle);
        if (cameraAspectFitter != null && camTexture.height > 0)
        {
            cameraAspectFitter.aspectRatio = (float)camTexture.width / camTexture.height;
        }

        // Scan every 0.25 seconds to save battery
        scanTimer += Time.deltaTime;
        if (scanTimer >= 0.25f)
        {
            scanTimer = 0f;
            ScanCurrentFrame();
        }
    }

    private void ScanCurrentFrame()
    {
        if (camTexture.width < 100) return; // Camera still warming up

        var result = barcodeReader.Decode(camTexture.GetPixels32(), camTexture.width, camTexture.height);
        if (result != null && !string.IsNullOrEmpty(result.Text))
        {
            isScanning = false;
            camTexture.Pause();
            LookupCustomer(result.Text.Trim());
        }
    }

    private void LookupCustomer(string customerId)
    {
        scannerStatusText.text = "Looking up customer...";

        db.Collection("users").Document(customerId).GetSnapshotAsync().ContinueWithOnMainThread(task =>
        {
            if (!task.IsCompletedSuccessfully || !task.Result.Exists)
            {
                scannerStatusText.text = "Invalid QR code! Customer not found.";
                Invoke(nameof(ResetScanner), 2f);
                return;
            }

            scannedCustomerId = customerId;
            string username = task.Result.GetValue<string>("username");
            int currentStamps = task.Result.GetValue<int>("stamps");

            customerInfoText.text = $"Customer: {username}\nCurrent Stamps: {currentStamps}";
            scannerStatusText.text = "";
            actionPopupPanel.SetActive(true);
        });
    }

    // Hook to "+1 Stamp" (amount = 1) and "+2 Stamps" (amount = 2) buttons
    public void AddStamps(int amount)
    {
        if (string.IsNullOrEmpty(scannedCustomerId)) return;

        actionPopupPanel.SetActive(false);
        scannerStatusText.text = $"Adding +{amount} stamp(s)...";

        DocumentReference docRef = db.Collection("users").Document(scannedCustomerId);
        // FieldValue.Increment safely adds stamps without race conditions
        docRef.UpdateAsync("stamps", FieldValue.Increment(amount)).ContinueWithOnMainThread(task =>
        {
            if (task.IsCompletedSuccessfully)
            {
                scannerStatusText.text = $"Success! Added +{amount} stamp(s).";
            }
            else
            {
                scannerStatusText.text = "Error updating stamps. Try again.";
            }
            Invoke(nameof(ResetScanner), 1.5f);
        });
    }

    // Hook to "Remove All Stamps" (Redeem) button
    public void RemoveAllStamps()
    {
        if (string.IsNullOrEmpty(scannedCustomerId)) return;

        actionPopupPanel.SetActive(false);
        scannerStatusText.text = "Resetting stamps...";

        DocumentReference docRef = db.Collection("users").Document(scannedCustomerId);
        docRef.UpdateAsync("stamps", 0).ContinueWithOnMainThread(task =>
        {
            if (task.IsCompletedSuccessfully)
            {
                scannerStatusText.text = "All stamps removed (Redeemed)!";
            }
            else
            {
                scannerStatusText.text = "Error resetting stamps. Try again.";
            }
            Invoke(nameof(ResetScanner), 1.5f);
        });
    }

    // Hook to "Cancel" button
    public void ResetScanner()
    {
        scannedCustomerId = null;
        actionPopupPanel.SetActive(false);
        scannerStatusText.text = "Ready! Scan customer QR code.";
        if (camTexture != null) camTexture.Play();
        isScanning = true;
    }

    private void StopCamera()
    {
        isScanning = false;
        if (camTexture != null)
        {
            camTexture.Stop();
            camTexture = null;
        }
    }
}
