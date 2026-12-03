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
    public Image[] stampIcons; // Drag your 10 bubble tea cup UI Images here in order
    public Color earnedColor = Color.white;
    public Color emptyColor = new Color(1f, 1f, 1f, 0.25f); // Faded empty cup

    private ListenerRegistration stampListener;

    private void OnEnable()
    {
        FirebaseUser user = FirebaseAuth.DefaultInstance.CurrentUser;
        if (user == null) return;

        // 1. Boost screen brightness so cafe scanners read the QR effortlessly
        Screen.brightness = 1.0f;

        // 2. Generate permanent QR code tied to the user's unique ID
        qrCodeDisplay.texture = GenerateQRTexture(user.UserId, 256, 256);

        // 3. Listen for live stamp updates from Firestore
        DocumentReference docRef = FirebaseFirestore.DefaultInstance.Collection("users").Document(user.UserId);
        stampListener = docRef.Listen(snapshot =>
        {
            if (snapshot.Exists)
            {
                string username = snapshot.GetValue<string>("username");
                int stamps = snapshot.GetValue<int>("stamps");

                welcomeText.text = $"Hello, {username}!";
                stampCountText.text = $"{stamps} / {stampIcons.Length} Stamps";
                UpdateStampVisuals(stamps);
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
            stampIcons[i].color = (i < currentStamps) ? earnedColor : emptyColor;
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
