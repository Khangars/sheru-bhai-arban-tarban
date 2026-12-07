using System;
using UnityEngine;

namespace SheruBhai
{
    [Serializable]
    public class SaveData
    {
        public double Cash = GameData.StartCash;
        public int[] Levels = new int[GameData.Items.Length]; // 0 = abhi Sheru ka nahi
        public long LastSeenUnix;
        public double TotalEarned;
        public int Wins, Losses, ArbanScares;
        public float BoostSecondsLeft;   // rewarded ad wala 2x boost
        public bool Muted;
        public bool SeenTutorial;
        public int BolisSinceAd;
    }

    /// <summary>Paisa, empire aur save/load. Ek hi jagah taaki sab screens same data dekhein.</summary>
    public static class GameState
    {
        const string Key = "sheru_save_v1";
        public static SaveData D { get; private set; }

        public static event Action OnChanged;

        public static void Load()
        {
            string json = PlayerPrefs.GetString(Key, "");
            D = string.IsNullOrEmpty(json) ? new SaveData() : JsonUtility.FromJson<SaveData>(json) ?? new SaveData();
            if (D.Levels == null || D.Levels.Length != GameData.Items.Length)
            {
                var old = D.Levels ?? new int[0];
                D.Levels = new int[GameData.Items.Length];
                Array.Copy(old, D.Levels, Math.Min(old.Length, D.Levels.Length));
            }
        }

        public static void Save()
        {
            D.LastSeenUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(D));
            PlayerPrefs.Save();
        }

        public static void Reset()
        {
            D = new SaveData();
            Save();
            OnChanged?.Invoke();
        }

        /// <summary>Boost ke bina, per second kamai.</summary>
        public static double BaseIncome()
        {
            double sum = 0;
            for (int i = 0; i < GameData.Items.Length; i++)
                sum += GameData.IncomeAt(GameData.Items[i], D.Levels[i]);
            return sum;
        }

        public static double IncomePerSec() => BaseIncome() * (D.BoostSecondsLeft > 0 ? 2 : 1);

        /// <summary>Agli cheez jo Sheru ke paas nahi hai (boli isi ki lagegi). -1 = sab jeet liya.</summary>
        public static int NextItemIndex()
        {
            for (int i = 0; i < D.Levels.Length; i++)
                if (D.Levels[i] == 0) return i;
            return -1;
        }

        public static int OwnedCount()
        {
            int n = 0;
            foreach (int l in D.Levels) if (l > 0) n++;
            return n;
        }

        public static void Tick(float dt)
        {
            double earn = IncomePerSec() * dt;
            D.Cash += earn;
            D.TotalEarned += earn;
            if (D.BoostSecondsLeft > 0) D.BoostSecondsLeft = Mathf.Max(0, D.BoostSecondsLeft - dt);
        }

        /// <summary>App band thi tab ki kamai (max 4 ghante). Abhi cash mein nahi daalta, popup decide karta hai.</summary>
        public static double PendingOffline()
        {
            if (D.LastSeenUnix <= 0) return 0;
            double secs = DateTimeOffset.UtcNow.ToUnixTimeSeconds() - D.LastSeenUnix;
            if (secs < 60) return 0;
            secs = Math.Min(secs, GameData.OfflineCapHours * 3600);
            return BaseIncome() * secs;
        }

        public static void AddCash(double v)
        {
            D.Cash += v;
            D.TotalEarned += Math.Max(0, v);
            OnChanged?.Invoke();
        }

        public static void WinItem(int idx, double price)
        {
            D.Cash -= price;
            D.Levels[idx] = Math.Max(1, D.Levels[idx]);
            D.Wins++;
            Save();
            OnChanged?.Invoke();
        }

        public static void LoseItem()
        {
            D.Losses++;
            Save();
            OnChanged?.Invoke();
        }

        public static bool TryUpgrade(int idx)
        {
            int lvl = D.Levels[idx];
            if (lvl <= 0 || lvl >= GameData.MaxLevel) return false;
            double cost = GameData.UpgradeCost(GameData.Items[idx], lvl);
            if (D.Cash < cost) return false;
            D.Cash -= cost;
            D.Levels[idx] = lvl + 1;
            Save();
            OnChanged?.Invoke();
            return true;
        }
    }
}
