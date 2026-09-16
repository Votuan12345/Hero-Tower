
using System;
using System.Collections;
using UnityEngine;

#if UNITY_IOS
using Unity.Notifications.iOS;
#endif

public class iOSNotifications : MonoBehaviour
{
#if UNITY_IOS

    public IEnumerator RequestAuthorization()
    {
        AuthorizationRequest request = null;

        try
        {
            request = new AuthorizationRequest(
                AuthorizationOption.Alert |
                AuthorizationOption.Badge,
                true);
        }
        catch (Exception e)
        {
            Debug.LogWarning(
                $"iOSNotifications: Failed to create authorization request. {e}");

            yield break;
        }

        // Không đặt yield trong try/catch.
        while (!request.IsFinished)
        {
            yield return null;
        }

        if (!request.Granted)
        {
            Debug.LogWarning(
                "iOSNotifications: Notification permission was not granted.");
        }
    }

    public void SendNotifications(
        string identifier,
        string title,
        string body,
        DateTime fireTime,
        string subtitle = "")
    {
        try
        {
            if (string.IsNullOrEmpty(identifier))
            {
                Debug.LogWarning(
                    "iOSNotifications: Notification identifier is empty.");

                return;
            }

            var calendarTrigger =
                new iOSNotificationCalendarTrigger
                {
                    Second = fireTime.Second,
                    Minute = fireTime.Minute,
                    Hour = fireTime.Hour,
                    Day = fireTime.Day,

                    Repeats = true
                };

            var notification = new iOSNotification
            {
                Identifier = identifier,

                Title = title,
                Body = body,
                Subtitle = subtitle,

                ShowInForeground = true,

                ForegroundPresentationOption =
                    PresentationOption.Alert |
                    PresentationOption.Badge,

                CategoryIdentifier = "default_category",

                ThreadIdentifier = "thread1",

                Trigger = calendarTrigger
            };

            iOSNotificationCenter.ScheduleNotification(
                notification);
        }
        catch (Exception e)
        {
            Debug.LogWarning(
                $"iOSNotifications: Failed to schedule notification. {e}");
        }
    }

#endif
}