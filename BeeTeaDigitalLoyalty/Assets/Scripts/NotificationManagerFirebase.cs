using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Android;
using Firebase;
using Firebase.Messaging;
using Firebase.Extensions;

public class NotificationManagerFirebase : MonoBehaviour
{
    public Toggle myToggle;
    public bool IsNotificationsEnabled => PlayerPrefs.GetInt("NotificationEnabled", 1) == 1;
     void Start()
    {
#if UNITY_ANDROID
        if (myToggle!=null)
        {
            myToggle.SetIsOnWithoutNotify(IsNotificationsEnabled);
        }
        if (IsNotificationsEnabled && !Permission.HasUserAuthorizedPermission("android.permission.POST_NOTIFICATIONS"))
        {
            Permission.RequestUserPermission("android.permission.POST_NOTIFICATIONS");
        }
#endif
        Firebase.FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(task =>


        {
            var dependencyStatus = task.Result;
            if (dependencyStatus == Firebase.DependencyStatus.Available)
            {
                Firebase.FirebaseApp app = Firebase.FirebaseApp.DefaultInstance;
                FirebaseMessaging.TokenReceived += OnTokenReceived;
                FirebaseMessaging.MessageReceived += OnMessageReceived;
                GetToken();

                if (IsNotificationsEnabled) FirebaseMessaging.SubscribeAsync("all");
                else FirebaseMessaging.UnsubscribeAsync("all");
            }
            else
            {
                UnityEngine.Debug.LogError(System.String.Format(
                    "Could not resolve all firebase dependencies:{0}", dependencyStatus));
            }


        });
        
    }
    public void OnTokenReceived(object sender,Firebase.Messaging.TokenReceivedEventArgs token)
    {
        if (!IsNotificationsEnabled) return;
        UnityEngine.Debug.Log("Received Registration Token:" + token.Token);

    }

    public void OnMessageReceived (object sender, Firebase.Messaging.MessageReceivedEventArgs e)
    {
        
        UnityEngine.Debug.Log("Received a new message from:" + e.Message.From);
        if (e.Message.Data !=null && e.Message.Data.Count>0)
        {
            Debug.Log ("Message data"+ e.Message.Data.ToString());
        }
    }

    public async void GetToken()
    {
        string currentToken = await FirebaseMessaging.GetTokenAsync();
        UnityEngine.Debug.Log("Current FCM Token:" + currentToken);
    }

    public void ToggleNotifications(bool isOn)
    {
        PlayerPrefs.SetInt("NotificationsEnabled", isOn ? 1 : 0);
        PlayerPrefs.Save();
        if (isOn)
        {
#if UNITY_ANDROID
            if (!Permission.HasUserAuthorizedPermission("android.permission.POST_NOTIFICATIONS"))
            {
                Permission.RequestUserPermission("android.permission.POST_NOTIFICATIONS");
            }
#endif
            FirebaseMessaging.SubscribeAsync("all");
        }
        else
        {
            FirebaseMessaging.UnsubscribeAsync("all");
        }
        
    }    
}
