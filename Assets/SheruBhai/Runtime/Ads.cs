using System;
using SheruBhai.UI;
using UnityEngine;
using UnityEngine.UI;

namespace SheruBhai
{
    /// <summary>
    /// Ads ka ek darwaza. Abhi test mode: ek nakli "AD" screen 2 second dikhti hai aur reward de deti hai.
    /// AdMob judne pe sirf yeh class badlegi, game ka baaki code nahi.
    /// </summary>
    public static class Ads
    {
        public static RectTransform Layer; // popup layer

        /// <summary>Rewarded: player khud dekhta hai, poora dekha toh onReward.</summary>
        public static void ShowRewarded(string placement, Action onReward, Action onFail = null)
        {
            ShowFake("Rewarded ad (test)\n" + placement, 2f, onReward);
        }

        /// <summary>Har 3 boli ke baad. Pehli 3 boli mein kabhi nahi.</summary>
        public static void MaybeInterstitial(Action then)
        {
            var d = GameState.D;
            d.BolisSinceAd++;
            if (d.Wins + d.Losses <= 3 || d.BolisSinceAd < 3) { then?.Invoke(); return; }
            d.BolisSinceAd = 0;
            ShowFake("Interstitial ad (test)", 1.5f, then);
        }

        static void ShowFake(string text, float secs, Action done)
        {
            if (!Layer) { done?.Invoke(); return; }
            var bg = UIKit.Panel(Layer, new Color(0, 0, 0, 0.92f), false, "FakeAd");
            bg.rectTransform.Place(0, 0, 1, 1);
            bg.raycastTarget = true;
            var t = UIKit.Label(bg.transform, text, 56, Color.white);
            t.rectTransform.Place(0, 0, 1, 1, 60, 0, 60, 0);
            Time.timeScale = 0;
            Juice.Delay(secs, () =>
            {
                Time.timeScale = 1;
                if (bg) UnityEngine.Object.Destroy(bg.gameObject);
                done?.Invoke();
            });
        }
    }
}
