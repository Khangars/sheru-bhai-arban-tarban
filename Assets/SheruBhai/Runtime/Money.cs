using System;

namespace SheruBhai
{
    /// <summary>
    /// Paisa ko Indian units mein dikhata hai: Hazaar, Lakh, Crore, Arab ... phir meme wale Arban, Tarban, Sharban.
    /// </summary>
    public static class Money
    {
        static readonly double[] Values =
        {
            1e3, 1e5, 1e7, 1e9, 1e11, 1e13, 1e15, 1e17,
            1e19, 1e21, 1e23, 1e25, 1e27, 1e29
        };

        static readonly string[] Names =
        {
            "Hazaar", "Lakh", "Crore", "Arab", "Kharab", "Neel", "Padma", "Shankh",
            "Arban", "Tarban", "Sharban", "Karban", "Zarban", "Bhaukaal"
        };

        /// <summary>"₹4.25 Crore" jaisa text.</summary>
        public static string Format(double v)
        {
            if (double.IsNaN(v) || double.IsInfinity(v)) return "₹∞";
            string sign = v < 0 ? "-" : "";
            v = Math.Abs(v);
            if (v < 1000) return sign + "₹" + Math.Floor(v).ToString("0");

            int idx = 0;
            for (int i = Values.Length - 1; i >= 0; i--)
            {
                if (v >= Values[i]) { idx = i; break; }
            }
            double n = v / Values[idx];
            string num = n < 10 ? n.ToString("0.00") : n < 100 ? n.ToString("0.0") : n.ToString("0");
            return sign + "₹" + num + " " + Names[idx];
        }

        /// <summary>Sirf unit ka naam, jaise "Tarban". Badi jeet pe bada text dikhane ke liye.</summary>
        public static string UnitName(double v)
        {
            for (int i = Values.Length - 1; i >= 0; i--)
                if (v >= Values[i]) return Names[i];
            return "";
        }
    }
}
