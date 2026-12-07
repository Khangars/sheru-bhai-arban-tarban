using System;

namespace SheruBhai
{
    public enum Bidder { None, Player, Rival }

    /// <summary>
    /// Ek boli ka poora logic, bina UI ke. Screen isko har frame Tick() karti hai aur events sunti hai.
    /// "Ek baar... Do baar... Teen baar, SOLD!" wala timer har nayi boli pe reset hota hai.
    /// </summary>
    public class Auction
    {
        public const float TimerMax = 4.2f;
        public const float SmallStep = 0.10f;
        public const float BigStep = 0.30f;

        public readonly ItemDef Item;
        public readonly RivalDef Rival;
        public double CurrentBid { get; private set; }
        public Bidder Leader { get; private set; }
        public float Timer { get; private set; }
        public bool Finished { get; private set; }
        public bool PlayerWon { get; private set; }
        public bool ArbanUsed { get; private set; }
        public bool RivalQuit { get; private set; }
        public int BidCount { get; private set; }

        /// <summary>0 = boli chalu, 1 = ek baar, 2 = do baar, 3 = sold.</summary>
        public int Phase { get; private set; }

        public event Action<Bidder, double> OnBid;
        public event Action<string> OnRivalLine;   // rival ka dialogue
        public event Action<int> OnPhase;
        public event Action<bool, double> OnSold;   // (player jeeta?, final keemat)
        public event Action<bool> OnArban;          // (rival dara?)

        double _budget;
        float _aggression;
        float _rivalCountdown = -1;
        bool _angry;
        readonly Random _rng;

        /// <summary>Rival kitna pareshan hai: 0 = aaram se, 1+ = budget khatam. UI mein paseena/chehra dikhata hai.</summary>
        public float Sweat => (float)(CurrentBid / _budget);

        public Auction(ItemDef item, RivalDef rival, int seed)
        {
            Item = item;
            Rival = rival;
            _rng = new Random(seed);
            _budget = item.Price * rival.BudgetMul * Lerp(0.8, 1.25, _rng.NextDouble());
            _aggression = rival.Aggression;
            // Pehli boli seekhne ke liye hai: rival jaldi haar maan leta hai.
            if (item.Index == 0) { _budget = item.Price * 0.9; _aggression = 0.3f; }
        }

        public void Begin()
        {
            CurrentBid = Round(Item.Price * 0.35);
            Leader = Bidder.Rival;
            Timer = TimerMax;
            Phase = 0;
            OnBid?.Invoke(Bidder.Rival, CurrentBid);
            OnRivalLine?.Invoke(Pick(Rival.Taunts));
        }

        public double NextBid(bool big) => Round(CurrentBid * (1 + (big ? BigStep : SmallStep)));

        public bool PlayerBid(bool big, double cash)
        {
            if (Finished || Leader == Bidder.Player) return false;
            double amount = NextBid(big);
            if (amount > cash) return false;
            Place(Bidder.Player, amount);
            ScheduleRival();
            return true;
        }

        /// <summary>
        /// "Arban Tarban!" sirf ek baar, aur jab Sheru aage ho. Rival ka budget kareeb ho toh woh darr ke hat jaata hai,
        /// warna gussa ho ke budget badha leta hai aur turant boli lagata hai.
        /// </summary>
        public bool UseArban()
        {
            if (Finished || ArbanUsed || Leader != Bidder.Player || RivalQuit) return false;
            ArbanUsed = true;
            bool scared = CurrentBid >= _budget * (0.78 + Rival.ScareResist);
            if (scared)
            {
                RivalQuit = true;
                _rivalCountdown = -1;
                OnArban?.Invoke(true);
                OnRivalLine?.Invoke(Pick(Rival.Scared));
            }
            else
            {
                _angry = true;
                _budget *= 1.12;
                _aggression = Math.Min(1f, _aggression + 0.3f);
                OnArban?.Invoke(false);
                OnRivalLine?.Invoke(Pick(Rival.Angry));
                _rivalCountdown = 0.6f;
            }
            return true;
        }

        public void Tick(float dt)
        {
            if (Finished) return;

            if (_rivalCountdown >= 0)
            {
                _rivalCountdown -= dt;
                if (_rivalCountdown < 0) RivalAct();
            }

            Timer -= dt;
            int phase = Timer > TimerMax * 0.62f ? 0 : Timer > TimerMax * 0.3f ? 1 : Timer > 0 ? 2 : 3;
            if (phase != Phase)
            {
                Phase = phase;
                OnPhase?.Invoke(phase);
            }
            if (Timer <= 0) Finish();
        }

        void ScheduleRival()
        {
            if (RivalQuit) return;
            if (NextRivalAmount() <= 0)
            {
                // Budget khatam. Kuch nahi bolega, bas paseena.
                _rivalCountdown = -1;
                return;
            }
            if (Rival.Sniper && !_angry)
            {
                // Aakhri pal tak rukta hai.
                float left = (float)Lerp(0.35, 1.0, _rng.NextDouble());
                _rivalCountdown = Math.Max(0.4f, TimerMax - left);
            }
            else
            {
                double fast = Lerp(0.45, 1.1, _rng.NextDouble());
                double slow = Lerp(1.2, 2.6, _rng.NextDouble());
                _rivalCountdown = (float)Lerp(slow, fast, _aggression);
            }
        }

        double NextRivalAmount()
        {
            double step = Lerp(0.08, 0.22, _rng.NextDouble()) * (1 + _aggression * 0.3);
            double want = Round(CurrentBid * (1 + step));
            if (want > _budget) want = Round(_budget);
            if (want <= CurrentBid * 1.03) return 0;
            return want;
        }

        void RivalAct()
        {
            if (Finished || Leader == Bidder.Rival || RivalQuit) return;
            double amount = NextRivalAmount();
            if (amount <= 0) return;
            Place(Bidder.Rival, amount);
            if (_rng.NextDouble() < 0.45) OnRivalLine?.Invoke(Pick(Rival.Taunts));
        }

        void Place(Bidder who, double amount)
        {
            CurrentBid = amount;
            Leader = who;
            BidCount++;
            Timer = TimerMax;
            if (Phase != 0) { Phase = 0; OnPhase?.Invoke(0); }
            OnBid?.Invoke(who, amount);
        }

        void Finish()
        {
            Finished = true;
            PlayerWon = Leader == Bidder.Player;
            OnSold?.Invoke(PlayerWon, CurrentBid);
        }

        string Pick(string[] arr) => arr[_rng.Next(arr.Length)];

        static double Lerp(double a, double b, double t) => a + (b - a) * t;

        /// <summary>Boli ko 2 significant digits pe gol karo, taaki number saaf dikhe (1,23,456 nahi, 1,20,000).</summary>
        public static double Round(double v)
        {
            if (v < 100) return Math.Ceiling(v);
            double mag = Math.Pow(10, Math.Floor(Math.Log10(v)) - 1);
            return Math.Ceiling(v / mag) * mag;
        }
    }
}
