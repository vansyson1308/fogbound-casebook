using System;
using System.Threading.Tasks;
using Fogbound.Core;
using UnityEngine;

namespace Fogbound.Runtime
{
    /// <summary>Applies <see cref="Reminders.Plan"/> through <c>INotify</c>: cancels both ids, schedules what the plan says.</summary>
    public static class DailyNotifications
    {
        public static async Task Replan(GameContext ctx)
        {
            try
            {
                var save = ctx.Save.Current;
                var today = ctx.TodayKey;
                var plan = Reminders.Plan(DateTime.Now, save.Notify, DailyStats.Played(save.Daily, today),
                    DailyStats.Summarise(save.Daily, today).Streak);
                foreach (var id in Reminders.Ids) await ctx.Services.Notify.Cancel(id);
                foreach (var r in plan) await ctx.Services.Notify.Schedule(r.Id, r.Local, ctx.Loc.Ui(r.TextKey));
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[notify] could not schedule reminders: {e.Message}");
            }
        }
    }
}
