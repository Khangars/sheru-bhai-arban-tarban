using System;
using UnityEngine;
using UnityEngine.UI;

namespace SheruBhai.UI
{
    /// <summary>Beech mein aane wala card (jeet, haar, offline kamai). Peeche andhera, card uchhal ke aata hai.</summary>
    public class Popup : MonoBehaviour
    {
        public static RectTransform Layer;

        RectTransform _card;

        public static Popup Show(string title, Color titleColor, string body, params (string label, Color face, Color edge, Action act)[] buttons)
        {
            var dim = UIKit.Panel(Layer, new Color(0, 0, 0, 0.7f), false, "Popup");
            dim.rectTransform.Place(0, 0, 1, 1);
            dim.raycastTarget = true; // peeche ke buttons band
            var p = dim.gameObject.AddComponent<Popup>();

            var card = UIKit.Panel(dim.transform, Theme.Card, true, "Card");
            p._card = card.rectTransform;
            float h = 620 + buttons.Length * 170;
            p._card.Size(0.5f, 0.5f, 940, h);

            var glow = UIKit.Panel(card.transform, new Color(titleColor.r, titleColor.g, titleColor.b, 0.25f), true, "Glow");
            glow.rectTransform.Place(0, 1, 1, 1, 0, -200, 0, 0);

            var t = UIKit.Label(card.transform, title, 110, titleColor).Shadowed(6);
            t.rectTransform.Place(0, 1, 1, 1, 20, -200, 20, 10);
            Juice.PopIn(t.transform, 0.45f, 0.15f);

            var b = UIKit.Label(card.transform, body, 46, Theme.Cream, TextAnchor.UpperCenter, false);
            b.rectTransform.Place(0, 1, 1, 1, 50, -(200 + 400), 50, 220);

            for (int i = 0; i < buttons.Length; i++)
            {
                var spec = buttons[i];
                var btn = UIKit.Button(card.transform, spec.label, spec.face, spec.edge, 54, () =>
                {
                    p.Close();
                    spec.act?.Invoke();
                });
                float y = 40 + (buttons.Length - 1 - i) * 170;
                ((RectTransform)btn.transform).Place(0, 0, 1, 0, 60, y, 60, 0).sizeDelta = new Vector2(-120, 150);
                ((RectTransform)btn.transform).anchoredPosition = new Vector2(0, y + 75);
                Juice.PopIn(btn.transform, 0.35f, 0.3f + i * 0.08f);
            }

            Juice.PopIn(p._card, 0.4f);
            return p;
        }

        public void Close()
        {
            Destroy(gameObject);
        }
    }
}
