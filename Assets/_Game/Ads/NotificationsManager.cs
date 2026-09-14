using System;
using System.Collections;

using UnityEngine;

#if UNITY_ANDROID
using Unity.Notifications.Android;
#endif

#if UNITY_IOS
using Unity.Notifications.iOS;
#endif

public class NotificationsManager : MonoBehaviour
{
    [Header("Notification Components")]
    [SerializeField]
    private AndroidNotifications androidNotifications;

    [SerializeField]
    private iOSNotifications iOSNotifications;


    // =========================================================
    // Settings
    // =========================================================

    private const int ScheduleDays = 7;

    private const int MorningHour = 11;
    private const int EveningHour = 20;

    private const int MorningMinute = 0;
    private const int EveningMinute = 0;


    // =========================================================
    // PlayerPrefs
    // =========================================================

    private const string NotificationScheduleUntilKey =
        "notifications_schedule_until_v3";


    // =========================================================
    // Notification Data
    // Tricky Minds: Brainy Puzzle
    // =========================================================

    private readonly string[] notiDataBuilder =
    {
    "⚔️ Army Awaits! |Count your troops and conquer!",

    "👑 Be a Hero! |Build your army and win!",

    "🔥 Time to Conquer! |Grow your army and attack!",

    "💪 Get Stronger! |Power up your hero now!",

    "🏆 Victory Awaits! |Build your army and win!",

    "⚡ Power Up! |Make your hero stronger!",

    "🛡️ Army Needs You! |Lead your troops to victory!",

    "🚀 Ready to Battle? |Count, grow, and conquer!",

    "💥 Hero Power! |Build your strongest army!",

    "👑 Rule the Battlefield! |Conquer every challenge!"
};


    // =========================================================
    // Unity
    // =========================================================

    private void OnValidate()
    {
        FindNotificationComponents();
    }


    protected void Awake()
    {
        DontDestroyOnLoad(gameObject);

        FindNotificationComponents();
    }


    private void Start()
    {
        StartNotificationSystem();
    }


    // =========================================================
    // Find Components
    // =========================================================

    private void FindNotificationComponents()
    {
        if (androidNotifications == null)
        {
            if (TryGetComponent(
                    out AndroidNotifications notifications))
            {
                androidNotifications = notifications;
            }
        }


        if (iOSNotifications == null)
        {
            if (TryGetComponent(
                    out iOSNotifications notifications))
            {
                iOSNotifications = notifications;
            }
        }
    }


    // =========================================================
    // Main Notification System
    // =========================================================

    private void StartNotificationSystem()
    {
        DateTime now = DateTime.Now;

        DateTime scheduleUntil =
            GetNotificationScheduleUntil();


        // -----------------------------------------------------
        // Schedule hiện tại vẫn còn notification trong tương lai
        // -----------------------------------------------------

        if (scheduleUntil > now)
        {
            Debug.Log(
                $"NotificationsManager: Existing schedule is valid until {scheduleUntil:yyyy-MM-dd HH:mm}");

            return;
        }


        // -----------------------------------------------------
        // Schedule đã hết hoặc chưa từng schedule
        // -----------------------------------------------------

        Debug.Log(
            "NotificationsManager: Creating new notification schedule.");


#if UNITY_ANDROID

        InitializeAndroidNotifications();

#elif UNITY_IOS

        InitializeIOSNotifications();

#endif
    }


    // =========================================================
    // Android
    // =========================================================

#if UNITY_ANDROID

    private void InitializeAndroidNotifications()
    {
        if (androidNotifications == null)
        {
            Debug.LogWarning(
                "NotificationsManager: AndroidNotifications is missing.");

            return;
        }


        try
        {
            // -------------------------------------------------
            // Request permission
            // -------------------------------------------------

            androidNotifications.RequestAuthorization();


            // -------------------------------------------------
            // Register notification channel
            // -------------------------------------------------

            androidNotifications.RegisterNotificationChannel();


            // -------------------------------------------------
            // Schedule notifications
            // -------------------------------------------------

            DateTime lastScheduledTime =
                ScheduleAndroidNotifications();


            // -------------------------------------------------
            // Save expiration time
            // -------------------------------------------------

            if (lastScheduledTime > DateTime.Now)
            {
                SaveNotificationScheduleUntil(
                    lastScheduledTime);
            }


            Debug.Log(
                $"NotificationsManager: Android notifications scheduled until {lastScheduledTime:yyyy-MM-dd HH:mm}");
        }
        catch (Exception e)
        {
            Debug.LogError(
                $"NotificationsManager: Android initialization failed.\n{e}");
        }
    }


    private DateTime ScheduleAndroidNotifications()
    {
        if (androidNotifications == null)
        {
            return DateTime.Now;
        }


        DateTime now = DateTime.Now;

        DateTime lastScheduledTime = now;


        // -----------------------------------------------------
        // Schedule 7 ngày
        // -----------------------------------------------------

        for (int day = 0; day < ScheduleDays; day++)
        {
            DateTime currentDate =
                now.Date.AddDays(day);


            // -------------------------------------------------
            // 11:00
            // -------------------------------------------------

            DateTime morningTime =
                new DateTime(
                    currentDate.Year,
                    currentDate.Month,
                    currentDate.Day,
                    MorningHour,
                    MorningMinute,
                    0);


            if (morningTime > now)
            {
                ScheduleAndroidNotification(
                    morningTime);

                if (morningTime > lastScheduledTime)
                {
                    lastScheduledTime = morningTime;
                }
            }


            // -------------------------------------------------
            // 20:00
            // -------------------------------------------------

            DateTime eveningTime =
                new DateTime(
                    currentDate.Year,
                    currentDate.Month,
                    currentDate.Day,
                    EveningHour,
                    EveningMinute,
                    0);


            if (eveningTime > now)
            {
                ScheduleAndroidNotification(
                    eveningTime);

                if (eveningTime > lastScheduledTime)
                {
                    lastScheduledTime = eveningTime;
                }
            }
        }


        return lastScheduledTime;
    }


    private void ScheduleAndroidNotification(
        DateTime fireTime)
    {
        int dataIndex =
            GetNotificationDataIndex(fireTime);


        string[] data =
            notiDataBuilder[dataIndex].Split('|');


        if (data.Length < 2)
        {
            Debug.LogWarning(
                $"NotificationsManager: Invalid notification data at index {dataIndex}");

            return;
        }


        string title = data[0];
        string content = data[1];


        androidNotifications.SendNotification(
            title,
            content,
            fireTime);


        Debug.Log(
            $"NotificationsManager: Android scheduled -> {fireTime:yyyy-MM-dd HH:mm} | {title}");
    }

#endif


    // =========================================================
    // iOS
    // =========================================================

#if UNITY_IOS

    private void InitializeIOSNotifications()
    {
        if (iOSNotifications == null)
        {
            Debug.LogWarning(
                "NotificationsManager: iOSNotifications is missing.");

            return;
        }


        StartCoroutine(
            InitializeIOSNotificationsCoroutine());
    }


    private IEnumerator
        InitializeIOSNotificationsCoroutine()
    {
        // -----------------------------------------------------
        // Request authorization
        // -----------------------------------------------------

        yield return StartCoroutine(
            iOSNotifications.RequestAuthorization());


        // -----------------------------------------------------
        // Schedule notifications
        // -----------------------------------------------------

        DateTime lastScheduledTime =
            ScheduleIOSNotifications();


        // -----------------------------------------------------
        // Save expiration time
        // -----------------------------------------------------

        if (lastScheduledTime > DateTime.Now)
        {
            SaveNotificationScheduleUntil(
                lastScheduledTime);
        }


        Debug.Log(
            $"NotificationsManager: iOS notifications scheduled until {lastScheduledTime:yyyy-MM-dd HH:mm}");
    }


    private DateTime ScheduleIOSNotifications()
    {
        if (iOSNotifications == null)
        {
            return DateTime.Now;
        }


        DateTime now = DateTime.Now;

        DateTime lastScheduledTime = now;


        // -----------------------------------------------------
        // Schedule 7 ngày
        // -----------------------------------------------------

        for (int day = 0; day < ScheduleDays; day++)
        {
            DateTime currentDate =
                now.Date.AddDays(day);


            // -------------------------------------------------
            // 11:00
            // -------------------------------------------------

            DateTime morningTime =
                new DateTime(
                    currentDate.Year,
                    currentDate.Month,
                    currentDate.Day,
                    MorningHour,
                    MorningMinute,
                    0);


            if (morningTime > now)
            {
                ScheduleIOSNotification(
                    morningTime);

                if (morningTime > lastScheduledTime)
                {
                    lastScheduledTime = morningTime;
                }
            }


            // -------------------------------------------------
            // 20:00
            // -------------------------------------------------

            DateTime eveningTime =
                new DateTime(
                    currentDate.Year,
                    currentDate.Month,
                    currentDate.Day,
                    EveningHour,
                    EveningMinute,
                    0);


            if (eveningTime > now)
            {
                ScheduleIOSNotification(
                    eveningTime);

                if (eveningTime > lastScheduledTime)
                {
                    lastScheduledTime = eveningTime;
                }
            }
        }


        return lastScheduledTime;
    }


    private void ScheduleIOSNotification(
        DateTime fireTime)
    {
        int dataIndex =
            GetNotificationDataIndex(fireTime);


        string[] data =
            notiDataBuilder[dataIndex].Split('|');


        if (data.Length < 2)
        {
            Debug.LogWarning(
                $"NotificationsManager: Invalid notification data at index {dataIndex}");

            return;
        }


        string title = data[0];
        string content = data[1];


        // -----------------------------------------------------
        // Unique identifier theo ngày + giờ
        // -----------------------------------------------------

        string identifier =
            $"tricky_minds_{fireTime:yyyyMMdd_HHmm}";


        iOSNotifications.SendNotifications(
            identifier,
            title,
            content,
            fireTime);


        Debug.Log(
            $"NotificationsManager: iOS scheduled -> {fireTime:yyyy-MM-dd HH:mm} | {title}");
    }

#endif


    // =========================================================
    // Notification Data
    // =========================================================

    private int GetNotificationDataIndex(
        DateTime fireTime)
    {
        if (notiDataBuilder == null ||
            notiDataBuilder.Length == 0)
        {
            return 0;
        }


        // Dùng ngày trong năm + giờ để phân phối
        // notification đều qua 10 nội dung.

        int dayNumber =
            fireTime.DayOfYear;


        int timeIndex =
            fireTime.Hour == MorningHour
                ? 0
                : 1;


        int index =
            (dayNumber * 2 + timeIndex)
            % notiDataBuilder.Length;


        return index;
    }


    // =========================================================
    // PlayerPrefs
    // =========================================================

    private DateTime GetNotificationScheduleUntil()
    {
        string value =
            PlayerPrefs.GetString(
                NotificationScheduleUntilKey,
                string.Empty);


        if (string.IsNullOrEmpty(value))
        {
            return DateTime.MinValue;
        }


        if (DateTime.TryParse(
                value,
                out DateTime result))
        {
            return result;
        }


        return DateTime.MinValue;
    }


    private void SaveNotificationScheduleUntil(
        DateTime scheduleUntil)
    {
        PlayerPrefs.SetString(
            NotificationScheduleUntilKey,
            scheduleUntil.ToString("O"));


        PlayerPrefs.Save();
    }


    // =========================================================
    // Public Reset
    // =========================================================

    /// <summary>
    /// Xóa trạng thái schedule.
    ///
    /// Lần mở game tiếp theo sẽ schedule lại.
    ///
    /// Không gọi hàm này từ OnApplicationFocus.
    /// </summary>
    public void ResetNotificationSchedule()
    {
        PlayerPrefs.DeleteKey(
            NotificationScheduleUntilKey);

        PlayerPrefs.Save();


        Debug.Log(
            "NotificationsManager: Notification schedule reset.");
    }
}