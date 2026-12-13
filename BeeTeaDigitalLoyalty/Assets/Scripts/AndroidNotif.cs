using UnityEngine;
#if UNITY_ANDROID
using Unity.Notifications.Android;
using UnityEngine.Android;
#endif
public class AndroidNotif : MonoBehaviour
{
#if UNITY_ANDROID
    public void RequestAuthorization()
    {

        if (!Permission.HasUserAuthorizedPermission("android.permission.POST_NOTIFICATIONS"))
        {
            Permission.RequestUserPermission("android.permission.POST_NOTIFICATIONS");
        }
    }
    public void RegisterNotificationChannel()
    {
        var channel = new AndroidNotificationChannel
        {
            Id = "default_channel",
            Name = "Default Channel",
            Importance = Importance.Default,
            Description = "BeeTeaful person treat yourself with boba this week"

        };


        AndroidNotificationCenter.RegisterNotificationChannel(channel);


    }

    public void SendNotification(string title, string text, int fireTimeinHours)
    {
        var notification = new AndroidNotification { };
        notification.Title = title;
        notification.Text = text;
        notification.FireTime = System.DateTime.Now.AddHours(fireTimeinHours);
        notification.SmallIcon = "icon_0";
        notification.LargeIcon = "icon_1";

        AndroidNotificationCenter.SendNotification(notification, "default_channel");
    
    
    }
#endif

}
