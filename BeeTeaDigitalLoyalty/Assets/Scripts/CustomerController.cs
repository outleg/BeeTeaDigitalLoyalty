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
    public Image[] stampIcons; // Your 10 UI Image slots
    public Sprite emptyStampSprite;  // Image shown when there is NO stamp
    public Sprite earnedStampSprite; // Image shown when there IS a stamp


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

                welcomeText.text = $"Hello BeeTeaful, {username}!";
                UpdateStampVisuals(stamps); // Now handles both the icons AND the text!
            }
        });
    }


    private void OnDisable()
    {
        // Stop listening and restore normal screen brightness when logging out
        if (stampListener != null)
        {
            stampListener.Stop();
            stampListener = null;
        }
        Screen.brightness = -1.0f; // -1 restores system auto-brightness on Android
    }

    private void UpdateStampVisuals(int currentStamps)
    {
        for (int i = 0; i < stampIcons.Length; i++)
        {
            // Swap the sprite based on whether this slot is earned or empty
            stampIcons[i].sprite = (i < currentStamps) ? earnedStampSprite : emptyStampSprite;
            stampIcons[i].color = Color.white; // Keep full color so your artwork isn't tinted gray
        }

        if (currentStamps >= stampIcons.Length)
        {
            stampCountText.text = "FREE DRINK READY! Show staff to redeem.";
            stampCountText.color = Color.green;
        }
        else
        {
            stampCountText.text = $"{currentStamps} / {stampIcons.Length} Stamps";
            stampCountText.color = Color.white;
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
