#nullable enable
using System;
using System.Threading.Tasks;
#if UNITY_ANDROID && !UNITY_EDITOR
using Unity.Notifications.Android;
#elif UNITY_IOS && !UNITY_EDITOR
using Unity.Notifications.iOS;
#endif

namespace Fogbound.Services
{
    /// <summary>
    /// Local (on-device) notifications via com.unity.mobile.notifications. Opt-in only: the game calls Schedule after
    /// the player says yes; the OS permission prompt appears on the first schedule. Desktop/Editor: no-op.
    /// </summary>
    public sealed class LocalNotify : INotify
    {
        public const string Channel = "fogbound_daily";

#if UNITY_ANDROID && !UNITY_EDITOR
        private bool _channel;
        private PermissionRequest? _permission;

        public Task Schedule(string id, DateTime local, string text)
        {
            if (!_channel)
            {
                AndroidNotificationCenter.Initialize();
                AndroidNotificationCenter.RegisterNotificationChannel(new AndroidNotificationChannel(Channel, "Morning Edition", "Daily case reminders", Importance.Default));
                _channel = true;
            }
            _permission ??= new PermissionRequest();
            AndroidNotificationCenter.SendNotificationWithExplicitID(new AndroidNotification("Fogbound Casebook", text, local), Channel, NumericId(id));
            return Task.CompletedTask;
        }

        public Task Cancel(string id)
        {
            AndroidNotificationCenter.CancelScheduledNotification(NumericId(id));
            return Task.CompletedTask;
        }
#elif UNITY_IOS && !UNITY_EDITOR
        public Task Schedule(string id, DateTime local, string text)
        {
            iOSNotificationCenter.ScheduleNotification(new iOSNotification
            {
                Identifier = id,
                Title = "Fogbound Casebook",
                Body = text,
                ShowInForeground = false,
                Trigger = new iOSNotificationCalendarTrigger
                {
                    Year = local.Year, Month = local.Month, Day = local.Day, Hour = local.Hour, Minute = local.Minute, Repeats = false,
                },
            });
            return Task.CompletedTask;
        }

        public Task Cancel(string id)
        {
            iOSNotificationCenter.RemoveScheduledNotification(id);
            return Task.CompletedTask;
        }
#else
        public Task Schedule(string id, DateTime local, string text) => Task.CompletedTask;
        public Task Cancel(string id) => Task.CompletedTask;
#endif

        /// <summary>Stable small integer per reminder id (Android wants ints).</summary>
        public static int NumericId(string id)
        {
            unchecked
            {
                var h = 17;
                foreach (var c in id) h = h * 31 + c;
                return Math.Abs(h % 100000) + 1000;
            }
        }
    }
}
