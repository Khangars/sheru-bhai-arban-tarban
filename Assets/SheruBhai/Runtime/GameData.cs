using System;
using UnityEngine;

namespace SheruBhai
{
    /// <summary>Boli pe aane wali ek cheez.</summary>
    public class ItemDef
    {
        public int Index;
        public string Name;
        public string Line;     // Sheru ka chhota dialogue jab woh jeetta hai
        public double Price;    // andaazan keemat (rival ka budget isi ke aas paas hota hai)
        public double Income;   // per second kamai (level 1)
        public bool IsBoss;     // har 5th cheez pe boss rival
    }

    /// <summary>Rival seth. Har ek ka boli lagane ka apna style hai.</summary>
    public class RivalDef
    {
        public string Name;
        public string Key;      // art file ka naam: Resources/Characters/<Key>_<pose>.png
        public string Animal;
        public Color Color;
        public float BudgetMul;    // kitna paisa le ke aata hai
        public float Aggression;   // 0..1, kitni jaldi jawab deta hai
        public bool Sniper;        // aakhri second tak rukta hai
        public float ScareResist;  // "Arban Tarban!" se kitna kam darta hai (0..0.3)
        public string[] Taunts;
        public string[] Scared;
        public string[] Angry;
    }

    public static class GameData
    {
        // Balance ke knobs. Sim (Tools/sim_economy.py) se tune kiye hain.
        public const double StartCash = 650;
        public const double FirstPrice = 500;
        public const double PriceGrowth = 3.2;
        public const double PaybackBase = 15;     // seconds, pehli cheez apni keemat kitni der mein wapas deti hai
        public const double PaybackGrowth = 1.25;
        public const int MaxLevel = 10;
        public const double LevelIncomeMul = 0.5; // har level +50% kamai (base ka)
        public const double UpgradeCostBase = 0.45;
        public const double UpgradeCostGrowth = 1.55;
        public const double OfflineCapHours = 4;

        static readonly (string name, string line)[] ItemList =
        {
            ("Chai ki Tapri", "Ek cutting meri taraf se!"),
            ("Paan ki Dukaan", "Ab sheher mera, paan mera."),
            ("Samosa Thela", "Garam samose, garam Sheru."),
            ("Purani Cycle", "Ghanti bajegi, sheher hilega."),
            ("Auto Rickshaw", "Meter nahi, Sheru chalega!"),
            ("Kirana Store", "Udhaar band, Sheru shuru."),
            ("Dhaba", "Dal makhani aur Sheru ka swag."),
            ("Bullet Bike", "Dug dug dug... sab side ho jao!"),
            ("Mobile Shop", "Recharge karwa lo, Sheru se."),
            ("Gym", "Body bhi meri, gym bhi meri."),
            ("Shaadi Hall", "Baaraat ab Sheru ke hall mein."),
            ("Cinema Hall", "Picture abhi baaki hai, mere dost."),
            ("Petrol Pump", "Full tank, full swag."),
            ("Five Star Hotel", "Room service? Sheru service!"),
            ("Shopping Mall", "Sale nahi, poora mall mera."),
            ("Luxury Car", "Chaabi do, Sheru aa gaya."),
            ("Cricket Team", "Captain bhi main, owner bhi main."),
            ("Private Jet", "Traffic? Kaunsa traffic?"),
            ("Film Studio", "Hero bhi Sheru, villain bhi Sheru."),
            ("Cruise Ship", "Samundar bhi salaam karta hai."),
            ("Cricket Stadium", "Har chhakka Sheru ke naam."),
            ("Island", "Sheru Island. Entry free nahi hai."),
            ("Airline", "Sheru Airways mein aapka swagat hai."),
            ("Train", "Agla station: Sheru Nagar."),
            ("Football Club", "Goal bhi mera, club bhi mera."),
            ("Space Rocket", "Ab upar ki boli lagegi."),
            ("Mars ka Plot", "Laal grah, laal carpet."),
            ("Chaand", "Chaand pe bhi Sheru ka jhanda."),
            ("Suraj ki Dhoop", "Aaj se dhoop bhi meri marzi se."),
            ("Poori Galaxy", "Arban tarban sharban... sab mera!"),
        };

        public static readonly RivalDef[] Rivals =
        {
            new RivalDef {
                Name = "Gainda Seth", Key = "gainda", Animal = "Gainda", Color = new Color(0.55f, 0.55f, 0.6f),
                BudgetMul = 1.15f, Aggression = 0.35f, Sniper = false, ScareResist = 0.1f,
                Taunts = new[] { "Dheere dheere, par pakka.", "Seth ki jeb gehri hai.", "Itna hi dum hai?" },
                Scared = new[] { "Arre baap re... rakh lo!", "Yeh toh zyada ho gaya." },
                Angry = new[] { "Gainda ko gussa mat dilao!", "Ab dekh, seth kya karta hai." }
            },
            new RivalDef {
                Name = "Lomdi Lala", Key = "lomdi", Animal = "Lomdi", Color = new Color(0.9f, 0.5f, 0.2f),
                BudgetMul = 0.95f, Aggression = 0.55f, Sniper = true, ScareResist = 0.0f,
                Taunts = new[] { "Aakhri second mera hai.", "Hehe, dekhte hain.", "Chaalaki se jeet-te hain." },
                Scared = new[] { "Chalo, aaj tumhari baari.", "Lala peeche hat gaya." },
                Angry = new[] { "Mujhe darata hai?", "Lala ki chaal dekh ab!" }
            },
            new RivalDef {
                Name = "Bhalu Don", Key = "bhalu", Animal = "Bhalu", Color = new Color(0.4f, 0.27f, 0.18f),
                BudgetMul = 1.0f, Aggression = 0.85f, Sniper = false, ScareResist = 0.2f,
                Taunts = new[] { "Don se panga?", "Boli badha, warna ghar ja.", "Hahaha!" },
                Scared = new[] { "Theek hai... is baar tu.", "Don ka mood off ho gaya." },
                Angry = new[] { "Bhalu ko chheda?!", "Ab toh pakka jeetunga!" }
            },
            new RivalDef {
                Name = "Billa Boss", Key = "billa", Animal = "Billa", Color = new Color(0.2f, 0.2f, 0.22f),
                BudgetMul = 1.05f, Aggression = 0.6f, Sniper = false, ScareResist = 0.15f,
                Taunts = new[] { "Billa kabhi nahi haarta.", "Meow... matlab boli badha.", "Sheru? Kaun Sheru?" },
                Scared = new[] { "Billa bhaag gaya!", "Aaj nahi, kal." },
                Angry = new[] { "Billa ke panje dekh!", "Grrr..." }
            },
        };

        public static readonly RivalDef[] Bosses =
        {
            new RivalDef {
                Name = "Magarmach Maharaj", Key = "magarmach", Animal = "Magarmach", Color = new Color(0.25f, 0.45f, 0.25f),
                BudgetMul = 1.35f, Aggression = 0.7f, Sniper = true, ScareResist = 0.25f,
                Taunts = new[] { "Paani mein magarmach se bair?", "Main sab nigal jaata hoon.", "Tera paisa bhi mera hoga." },
                Scared = new[] { "Maharaj ne haar maan li!", "Aansu... asli wale." },
                Angry = new[] { "Ab main poora nigal jaunga!", "Maharaj ka gussa!" }
            },
        };

        public static readonly ItemDef[] Items = BuildItems();

        static ItemDef[] BuildItems()
        {
            var arr = new ItemDef[ItemList.Length];
            for (int i = 0; i < arr.Length; i++)
            {
                double price = FirstPrice * Math.Pow(PriceGrowth, i);
                double payback = PaybackBase * Math.Pow(PaybackGrowth, i);
                arr[i] = new ItemDef
                {
                    Index = i,
                    Name = ItemList[i].name,
                    Line = ItemList[i].line,
                    Price = price,
                    Income = price / payback,
                    IsBoss = (i + 1) % 5 == 0,
                };
            }
            return arr;
        }

        public static double IncomeAt(ItemDef item, int level) =>
            level <= 0 ? 0 : item.Income * (1 + LevelIncomeMul * (level - 1));

        public static double UpgradeCost(ItemDef item, int level) =>
            item.Price * UpgradeCostBase * Math.Pow(UpgradeCostGrowth, level - 1);

        public static RivalDef RivalFor(ItemDef item, System.Random rng)
        {
            if (item.IsBoss) return Bosses[0];
            return Rivals[rng.Next(Rivals.Length)];
        }
    }
}
