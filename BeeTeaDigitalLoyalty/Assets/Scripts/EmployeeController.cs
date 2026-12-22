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
    public Button redeem50Button;
    public Button redeem100Button;
    public Button redeemBirthdayButton;
    public Button redeemWheel30Button;
    public Button redeemWheel50Button;

    private WebCamTexture camTexture;
    private IBarcodeReader barcodeReader;
    private bool isScanning = false;
    private float scanTimer = 0f;

    private string scannedCustomerId;
    private string scannedCustomerName;
    private int scannedCustomerStamps;
    public bool scanned50Redeemed;
    private bool scannedHasBirthday;
    private bool scannedWheel30;
    private bool scannedWheel50;
    private int scannedActiveBirthdayYear;
    private string scannedCustomerBirthdate;
    private string scannedCustomerGender;
    private FirebaseFirestore db;



    private void OnEnable()
    {
        db = FirebaseFirestore.DefaultInstance;
        barcodeReader = new BarcodeReader();
        actionPopupPanel.SetActive(false);
        scannerStatusText.text = "Starting camera...";

        StartCoroutine(InitializeCameraRoutine());
        Screen.brightness = 0.7f;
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
            try
            {
                var doc = task.Result;
                scannedCustomerId = customerId;
                scannedCustomerName = task.Result.GetValue<string>("username");
                scannedCustomerGender = task.Result.ContainsField("gender") ? task.Result.GetValue<string>("gender") : "Not set";
                scannedCustomerBirthdate = task.Result.ContainsField("birthdate") ? task.Result.GetValue<string>("birthdate") : "Not set";

                scannedCustomerStamps = (int)task.Result.GetValue<long>("stamps");
                scanned50Redeemed = task.Result.ContainsField("discount50Redeemed") && task.Result.GetValue<bool>("discount50Redeemed");
                
                
                scannedWheel30 = doc.ContainsField("wheelDiscount30") && doc.GetValue<bool>("wheelDiscount30");
                scannedWheel50 = doc.ContainsField("wheelDiscount50") && doc.GetValue<bool>("wheelDiscount50");

                string birthdate = task.Result.ContainsField("birthdate") ? task.Result.GetValue<string>("birthdate") : "";
                int lastBdayYear = task.Result.ContainsField("lastBirthdayRedeemedYear") ? (int)task.Result.GetValue<long>("lastBirthdayRedeemedYear") : 0;
                scannedHasBirthday = BirthdayDiscount.IsBirthdayActive(birthdate, lastBdayYear, out scannedActiveBirthdayYear);

                RefreshPopupUI("Select an action:");
                scannerStatusText.text = "";
                actionPopupPanel.SetActive(true);
            }
            catch (System.Exception ex)
            {
                Debug.LogError("Lookupcustomer error" + ex);
                scannerStatusText.text = "Read error" + ex.Message;

            }
        });
    }

    private void RefreshPopupUI(string feedbackMessage)
    {
        bool canRedeem50 = (scannedCustomerStamps >= 5) && !scanned50Redeemed;
        bool canRedeem100 = (scannedCustomerStamps >= 10);

        if (redeem50Button != null) redeem50Button.interactable = canRedeem50;
        if (redeem100Button != null) redeem100Button.interactable = canRedeem100;
        if (redeemBirthdayButton != null) redeemBirthdayButton.interactable = scannedHasBirthday;
        if (redeemWheel30Button != null) redeemWheel30Button.interactable = scannedWheel30;
        if (redeemWheel50Button != null) redeemWheel50Button.interactable = scannedWheel50;


        string alerts = "";
        if (canRedeem100) alerts += "\n[100% discount available]";
        if (canRedeem50) alerts += "\n [50% discount available]";
        if (scannedWheel30) alerts += "\n [wheel 30 available]";
        if (scannedWheel50) alerts += "\n [wheel 50 available]";

        else if (scannedHasBirthday) alerts += "\n [Birthday discount available]";

        customerInfoText.text =
        $"Customer: {scannedCustomerName}\n" +
        $"Gender: {scannedCustomerGender}\n" +
        $"Birthdate: {scannedCustomerBirthdate}\n" +
        $"Current Stamps: {scannedCustomerStamps}{alerts}\n\n{feedbackMessage}\n";


    }

    // Hook to "+1 Stamp" (amount = 1) and "+2 Stamps" (amount = 2) buttons
    public void AddStamps(int amount)
    {
        if (string.IsNullOrEmpty(scannedCustomerId)) return;

        RefreshPopupUI($"Adding +{amount} stamp(s)...");

        DocumentReference docRef = db.Collection("users").Document(scannedCustomerId);
        Dictionary<string, object> updates = new Dictionary<string, object>
        {
            { "stamps",FieldValue.Increment(amount) },
            { "spinsAvailable",FieldValue.Increment(amount)}

        };

        docRef.UpdateAsync(updates).ContinueWithOnMainThread(task =>
        {
            if (task.IsCompletedSuccessfully)
            {
                scannedCustomerStamps += amount;
                RefreshPopupUI($"Added +{amount} stamp(s) and {amount} wheel spins");
            }
            else
            {
                RefreshPopupUI("Error updating stamps. Try again.");
            }
            // Notice: We do NOT call ResetScanner() here anymore!
        });
    }


    public void Redeem100dis()
    {
        if (string.IsNullOrEmpty(scannedCustomerId)) return;

        RefreshPopupUI("Redemeeding all stamps");

        DocumentReference docRef = db.Collection("users").Document(scannedCustomerId);
        Dictionary<string, object> updates = new Dictionary<string, object>
        {
            { "stamps",0},
            { "discount50Redeemed", false}

        };



        docRef.UpdateAsync(updates).ContinueWithOnMainThread(task =>
        {
            if (task.IsCompletedSuccessfully)
            {
                scannedCustomerStamps = 0;
                scanned50Redeemed = false;
                RefreshPopupUI("All stamps removed (Redeemed)!");
            }
            else
            {
                RefreshPopupUI("Error resetting stamps. Try again.");
            }

        });
    }

    // Hook to your "Done / Scan Next Customer" button
    public void ResetScanner()
    {
        scannedCustomerId = null;
        scannedCustomerName = null;
        scannedCustomerBirthdate = null;
        scannedCustomerGender = null;
        scannedCustomerStamps = 0;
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


    public void Redeem50dis()
    {
        if (string.IsNullOrEmpty(scannedCustomerId)) return;
        RefreshPopupUI("Redeemeing 50 discount");

        DocumentReference docRef = db.Collection("users").Document(scannedCustomerId);
        docRef.UpdateAsync("discount50Redeemed", true).ContinueWithOnMainThread(task =>
        {
            if (task.IsCompletedSuccessfully)
            {
                scanned50Redeemed = true;
                RefreshPopupUI("50% discount redeemed, stamps kept");


            }
            else
            {

                RefreshPopupUI("Eror redeeming");
            }


        });

    }


    public void RedeemBirthdayDiscount()
    {
        if (string.IsNullOrEmpty(scannedCustomerId) || !scannedHasBirthday) return;
        RefreshPopupUI("redeeming birthday discount");

        DocumentReference docRef = db.Collection("users").Document(scannedCustomerId);
        docRef.UpdateAsync("lastBirthdayRedemeedYear", scannedActiveBirthdayYear).ContinueWithOnMainThread(task =>
        {
            if (task.IsCompletedSuccessfully)

            {
                scannedHasBirthday = false;
                RefreshPopupUI("birthday discount redeemed");


            }

            else
            {
                RefreshPopupUI("Error");

            }
        });



    }

    public void RedeemWheel30()

    {
        if (string.IsNullOrEmpty(scannedCustomerId) || !scannedWheel30) return;
        RefreshPopupUI("redeeming 30");

        DocumentReference docRef = db.Collection("users").Document(scannedCustomerId);
        docRef.UpdateAsync("wheelDiscount30", false).ContinueWithOnMainThread(task =>
        {

            if (task.IsCompletedSuccessfully)
            {
                scannedWheel30 = false;
                RefreshPopupUI("wheel30 redeemed");
            }
            else
            {
                RefreshPopupUI("Error");
            }
        });

    }
    public void RedeemWheel50()

    {
        if (string.IsNullOrEmpty(scannedCustomerId) || !scannedWheel50) return;
        RefreshPopupUI("redeeming 50");

        DocumentReference docRef = db.Collection("users").Document(scannedCustomerId);
        docRef.UpdateAsync("wheelDiscount50", false).ContinueWithOnMainThread(task =>
        {

            if (task.IsCompletedSuccessfully)
            {
                scannedWheel50 = false;
                RefreshPopupUI("wheel50 redeemed");
            }
            else
            {
                RefreshPopupUI("Error");
            }
        });

    }
}

