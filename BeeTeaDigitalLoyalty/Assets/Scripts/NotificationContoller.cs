

using UnityEngine;

#if UNITY_ANDROID
using Unity.Notifications.Android;
using UnityEngine.Android;
#endif 

#if UNITY_IOS
using Unity.Notifications.iOS;
#endif

public class NotificationContoller : MonoBehaviour
{
    [SerializeField] AndroidNotif androidNotifications;
    [SerializeField] iOSNotif iosNotifications;
    private void Start()
    {
#if UNITY_ANDROID
        androidNotifications.RequestAuthorization();
        androidNotifications.RegisterNotificationChannel();
#endif
#if UNITY_IOS

        StartCoroutine(iosNotifications.RequestAuthorization());
#endif

    }

    private void OnApplicationFocus(bool focus)
    {
        if (focus==false)
        {
#if UNITY_ANDROID
            AndroidNotificationCenter.CancelAllNotifications();
            androidNotifications.SendNotification("BeeTea","BeeTeaful person treat yourself with boba this week", 1);
#endif
#if UNITY_IOS
            iOSNotificationCenter.RemoveAllScheduledNotifications();
            iosNotifications.SendNotification("BeeTea", "BeeTeaful person treat yourself with boba this week", "Get a treat", 1);
#endif


        }
    }

}
