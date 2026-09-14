
using System;
using UnityEngine;

#if UNITY_ANDROID
using Unity.Notifications.Android;
using UnityEngine.Android;
#endif

public class AndroidNotifications : MonoBehaviour
{
#if UNITY_ANDROID

    private const string NotificationPermission =
        "android.permission.POST_NOTIFICATIONS";

    private const string NotificationChannelId =
        "default_channel";

    public void RequestAuthorization()
    {
        try
        {
            if (!Permission.HasUserAuthorizedPermission(NotificationPermission))
            {
                Permission.RequestUserPermission(NotificationPermission);
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning(
                $"AndroidNotifications: Failed to request notification permission. {e}");
        }
    }

    public void RegisterNotificationChannel()
    {
        try
        {
            var channel = new AndroidNotificationChannel
            {
                Id = NotificationChannelId,
                Name = "Default Channel",
                Importance = Importance.Default,
                Description = "Full Lives"
            };

            AndroidNotificationCenter.RegisterNotificationChannel(channel);
        }
        catch (Exception e)
        {
            Debug.LogWarning(
                $"AndroidNotifications: Failed to register notification channel. {e}");
        }
    }

    public void SendNotification(
        string title,
        string text,
        DateTime fireTime)
    {
        try
        {
            var notification = new AndroidNotification
            {
                Title = title,
                Text = text,
                FireTime = fireTime,

                LargeIcon = "icon_0",
                SmallIcon = "icon_1",

                // Notification lặp lại mỗi 7 ngày.
                RepeatInterval = TimeSpan.FromDays(7)
            };

            AndroidNotificationCenter.SendNotification(
                notification,
                NotificationChannelId);
        }
        catch (Exception e)
        {
            Debug.LogWarning(
                $"AndroidNotifications: Failed to schedule notification. {e}");
        }
    }

#endif
}