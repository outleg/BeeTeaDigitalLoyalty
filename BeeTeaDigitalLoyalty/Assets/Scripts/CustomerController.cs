using UnityEngine;
using UnityEngine.UI;
using TMPro;
using ZXing;
using ZXing.QrCode;
using Firebase.Auth;
using Firebase.Firestore;
using Firebase.Extensions;

public class CustomerController : MonoBehaviour
{
    [Header("QR Code UI")]
    public RawImage qrCodeDisplay;

    [Header("Stamp Card UI")]
    public TMP_Text welcomeText;
    public TMP_Text stampCountText;
    public Image[] stampIcons; 
    public Sprite emptyStampSprite;  
    public Sprite earnedStampSprite;

    public GameObject discount50;
    public GameObject discount100;

    public GameObject deleteConfirmPanel;
    public AuthorizationManager authorManager;

    public GameObject birthday;


    private ListenerRegistration stampListener;

    private void OnEnable()
    {
        FirebaseUser user = FirebaseAuth.DefaultInstance.CurrentUser;
        if (user == null) return;

        Screen.brightness = 1.0f;
        qrCodeDisplay.texture = GenerateQRTexture(user.UserId, 256, 256);

        DocumentReference docRef = FirebaseFirestore.DefaultInstance.Collection("users").Document(user.UserId);
        stampListener = docRef.Listen(snapshot =>
        {
            if (snapshot.Exists)
            {
                string username = snapshot.GetValue<string>("username");
                int stamps = (int)snapshot.GetValue<long>("stamps");

                bool is50Redeemed = snapshot.ContainsField("discount50Redeemed") && snapshot.GetValue<bool>("discount50Redeemed");

                string birthdate = snapshot.ContainsField("birthdate") ? snapshot.GetValue<string>("birthdate") : "";
                int lastBdayYear = snapshot.ContainsField("lastBirthdayReedemedYear") ? (int)snapshot.GetValue<long>("lastBirthdayRedeemedYear") : 0;
                bool hasBirthdayReward = BirthdayDiscount.IsBirthdayActive(birthdate, lastBdayYear,out _);

                welcomeText.text = $"Hello BeeTeaful, {username}!";
                UpdateStampVisuals(stamps, is50Redeemed, hasBirthdayReward); 
            }
        });
    }

    
    public void OnClickOpenDeletePopup()
    {
        if (deleteConfirmPanel != null)
            deleteConfirmPanel.SetActive(true);

    }

    public void onClickCancelDelete()
    {
    if (deleteConfirmPanel !=null)
            deleteConfirmPanel.SetActive(false);
    }


    public void OnClickConfirmDeleteAccount()
    {
        FirebaseUser user = FirebaseAuth.DefaultInstance.CurrentUser;
        if (user == null) return;

        stampCountText.text = "Deleting account";
        if (deleteConfirmPanel !=null) deleteConfirmPanel.SetActive(false);

        if(stampListener !=null)
        {
            stampListener.Stop();
            stampListener = null;

        }


        string userId = user.UserId;
        DocumentReference docRef = FirebaseFirestore.DefaultInstance.Collection("users").Document(userId);


        docRef.DeleteAsync().ContinueWithOnMainThread(dbTask =>
            {
                if (!dbTask.IsCompletedSuccessfully)
                {
                    stampCountText.text = "Error deleting acc";
                    return;


                }

                user.DeleteAsync().ContinueWithOnMainThread(authTask =>
                {
                    if (authTask.IsCompletedSuccessfully)
                    {
                        if (authorManager != null)

                        {
                            authorManager.OnLogoutClicked();
                            authorManager.statusText.text = "Your account deleted";

                        }

                    }
                    else

                    {
                        stampCountText.text = "for security lof out and log in";
                    }
                });
            });

    }


    private void OnDisable()
    {
        if (stampListener != null)
        {
            stampListener.Stop();
            stampListener = null;
        }
        Screen.brightness = -1.0f; 
    }

    private void UpdateStampVisuals(int currentStamps, bool is50Redeemed, bool hasBirthdayReward)
    {
        for (int i = 0; i < stampIcons.Length; i++)
        {
            // Swap the sprite based on whether this slot is earned or empty
            stampIcons[i].sprite = (i < currentStamps) ? earnedStampSprite : emptyStampSprite;
            stampIcons[i].color = Color.white; // Keep full color so your artwork isn't tinted gray
        }

        bool show50 = (currentStamps >= 5) && !is50Redeemed;
        if (discount50 != null) discount50.SetActive(show50);

        bool show100 = (currentStamps >= 10);
        if (discount100 != null) discount100.SetActive(show100);

        if (birthday != null) birthday.SetActive(hasBirthdayReward);

        if (show100)
        {
            stampCountText.text = "You have free drink! Show this to the employee at the counter";

        }
        else if (show50)
        {

            stampCountText.text = $"{currentStamps}/10 stamps - 50% discount available";
          

        }
        else if (hasBirthdayReward)
        {
            stampCountText.text = $"{currentStamps}/10stamps - Birthday discount";

        }

        else

        {
            stampCountText.text = $"{currentStamps}/10 stamps";


        }


       
    }



    private Texture2D GenerateQRTexture(string text, int width, int height)
    {
        var writer = new BarcodeWriter
        {
            Format = BarcodeFormat.QR_CODE,
            Options = new QrCodeEncodingOptions
            {
                Height = height,
                Width = width,
                Margin = 2
            }
        };

        Color32[] pixels = writer.Write(text);
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);

        // Flip rows vertically (ZXing is top-to-bottom, Unity is bottom-to-top)
        Color32[] flipped = new Color32[pixels.Length];
        for (int y = 0; y < height; y++)
        {
            System.Array.Copy(pixels, y * width, flipped, (height - 1 - y) * width, width);
        }

        tex.SetPixels32(flipped);
        tex.Apply();
        return tex;
    }
}
