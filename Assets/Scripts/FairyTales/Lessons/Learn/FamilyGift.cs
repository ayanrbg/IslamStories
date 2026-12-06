using System;
using UnityEngine;

namespace FairyTales.Lessons.Learn
{
    /// <summary>
    /// «Подарок для семьи» (plan §2.11): a real discount on the year, offered once in the parents'
    /// zone after two refusals (the limit's «Нет, спасибо», the paywall's «Не сейчас») or from the
    /// third day. A placeholder: the discounted store product is not set up yet, so it leads to
    /// the usual payment screen.
    /// </summary>
    public static class FamilyGift
    {
        /// <summary>The share of the price that is taken off (shown on the gift card).</summary>
        public const decimal Discount = 0.5m;

        private const string RefusalsKey = "nooria_gift_refusals";
        private const string ShownKey = "nooria_gift_shown";

        public static bool Due(bool subscribed, DateTime now, DateTime firstDay, int refusals, bool shown)
            => !subscribed && !shown && (refusals >= 2 || (now.Date - firstDay.Date).Days >= 2);

        /// <summary>Whether «Для родителей» should open with the gift now.</summary>
        public static bool DueNow()
        {
            var now = DateTime.Now;
            bool subscribed = IAP.IAPManager.Instance != null && IAP.IAPManager.Instance.IsSubscribed;
            return Due(subscribed, now, DailyLimit.FirstDay(now), Refusals, Shown);
        }

        public static int Refusals => PlayerPrefs.GetInt(RefusalsKey, 0);
        public static bool Shown => PlayerPrefs.HasKey(ShownKey);

        public static void CountRefusal()
        {
            PlayerPrefs.SetInt(RefusalsKey, Refusals + 1);
            PlayerPrefs.Save();
        }

        public static void MarkShown()
        {
            PlayerPrefs.SetString(ShownKey, DateTime.Now.ToString("yyyyMMdd"));
            PlayerPrefs.Save();
        }

        /// <summary>Forgets the refusals and the showing (tests, the demo).</summary>
        public static void Reset()
        {
            PlayerPrefs.DeleteKey(RefusalsKey);
            PlayerPrefs.DeleteKey(ShownKey);
        }
    }
}
