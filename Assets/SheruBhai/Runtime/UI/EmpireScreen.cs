using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SheruBhai.UI
{
    /// <summary>Ghar wali screen: paisa, Sheru, agli boli ka button aur empire ki list (upgrade ke saath).</summary>
    public class EmpireScreen : MonoBehaviour
    {
        public System.Action<int> OnStartAuction;

        Text _cash, _income, _rank, _nextName, _nextPrice, _boostTxt;
        GameButton _nextBtn, _boostBtn;
        RectTransform _list, _cashRt;
        readonly List<Row> _rows = new();
        double _shownCash;
        float _refresh, _pulse;

        class Row
        {
            public int Index;
            public Text Info, Level;
            public GameButton Upgrade;
        }

        static readonly string[] Ranks =
        {
            "Naya Sher", "Tapri ka Maalik", "Gali ka Don", "Mohalle ka Raja", "Sheher ka Seth",
            "Crorepati Sher", "Arabpati Sher", "Desh ka Badshah", "Duniya ka Malik", "Galaxy ka Bhaukaal"
        };

        public static EmpireScreen Build(Transform parent)
        {
            var rt = UIKit.Node("EmpireScreen", parent).Place(0, 0, 1, 1);
            var s = rt.gameObject.AddComponent<EmpireScreen>();
            s.Layout(rt);
            return s;
        }

        void Layout(RectTransform root)
        {
            // Upar: paisa
            var top = UIKit.Panel(root, Theme.Card, true, "Top");
            top.rectTransform.Place(0, 1, 1, 1, 30, -250, 30, 30);
            _cash = UIKit.Label(top.transform, "", 92, Theme.Gold).Shadowed(5);
            _cash.rectTransform.Place(0, 0.38f, 1, 1, 30, 0, 140, 0);
            _cash.alignment = TextAnchor.MiddleLeft;
            _cashRt = _cash.rectTransform;
            _income = UIKit.Label(top.transform, "", 44, Theme.Green, TextAnchor.MiddleLeft, false);
            _income.rectTransform.Place(0, 0, 1, 0.42f, 34, 14, 140, 0);

            var mute = UIKit.Button(top.transform, GameState.D.Muted ? "x" : "♪", Theme.CardLight, Theme.Bg, 56, null);
            ((RectTransform)mute.transform).Size(1, 0.5f, 110, 110, -80, 0);
            mute.SetOnClick(() =>
            {
                GameState.D.Muted = !GameState.D.Muted;
                Sfx.SetMuted(GameState.D.Muted);
                mute.Text.text = GameState.D.Muted ? "x" : "♪";
                GameState.Save();
            });

            // Sheru ka card
            var hero = UIKit.Panel(root, Theme.CardLight, true, "Hero");
            hero.rectTransform.Place(0, 0.62f, 1, 1, 30, 0, 30, 300);
            var portrait = UIKit.Panel(hero.transform, Theme.Gold, true, "Portrait");
            portrait.sprite = UIKit.Circle;
            portrait.rectTransform.Place(0, 0.5f, 0, 0.5f).Size(0, 0.5f, 300, 300, 190, 0);
            var pl = UIKit.Label(portrait.transform, "SHERU\nBHAI", 64, Theme.Ink);
            pl.rectTransform.Place(0, 0, 1, 1);
            Breathe(portrait.transform);
            var sheruArt = Portraits.Get("sheru", Pose.Happy);
            if (sheruArt)
            {
                portrait.enabled = false;
                pl.enabled = false;
                var art = UIKit.Panel(portrait.transform, Color.white, false, "Art");
                art.sprite = sheruArt;
                art.preserveAspect = true;
                art.rectTransform.Place(0, 0, 1, 1, -40, -20, -40, -60);
            }

            var name = UIKit.Label(hero.transform, "Sheru Bhai", 72, Color.white, TextAnchor.LowerLeft).Shadowed();
            name.rectTransform.Place(0, 0.5f, 1, 1, 380, 0, 30, 40);
            _rank = UIKit.Label(hero.transform, "", 46, Theme.Gold, TextAnchor.UpperLeft, false);
            _rank.rectTransform.Place(0, 0, 1, 0.5f, 380, 30, 30, 0);

            // Agli boli
            _nextBtn = UIKit.Button(root, "", Theme.Red, Theme.RedDark, 60, () =>
            {
                int idx = GameState.NextItemIndex();
                if (idx >= 0) OnStartAuction?.Invoke(idx);
            });
            ((RectTransform)_nextBtn.transform).Place(0, 0.5f, 1, 0.61f, 40, 0, 40, 0);
            _nextName = _nextBtn.Text;
            _nextName.alignment = TextAnchor.UpperCenter;
            _nextName.rectTransform.Place(0, 0, 1, 1, 20, 0, 20, 18);
            _nextPrice = UIKit.Label(_nextName.transform.parent, "", 40, Theme.Cream, TextAnchor.LowerCenter, false);
            _nextPrice.rectTransform.Place(0, 0, 1, 1, 20, 22, 20, 0);

            // 2x boost (rewarded ad)
            _boostBtn = UIKit.Button(root, "2x Kamai  (Ad dekho)", Theme.Green, Theme.GreenDark, 44, () =>
            {
                Ads.ShowRewarded("2x kamai, 3 minute", () =>
                {
                    GameState.D.BoostSecondsLeft += 180;
                    Sfx.Play("cash");
                    Juice.Flash(new Color(0.2f, 1f, 0.4f, 0.35f));
                });
            });
            ((RectTransform)_boostBtn.transform).Place(0, 0.43f, 1, 0.49f, 120, 0, 120, 0);
            _boostTxt = _boostBtn.Text;

            // Empire ki list
            var listBg = UIKit.Panel(root, Theme.Card, true, "ListBg");
            listBg.rectTransform.Place(0, 0, 1, 0.42f, 30, 30, 30, 0);
            var head = UIKit.Label(listBg.transform, "Sheru ka Empire", 48, Theme.Gold, TextAnchor.MiddleLeft);
            head.rectTransform.Place(0, 1, 1, 1, 34, -90, 30, 10);

            var view = UIKit.Node("Viewport", listBg.transform).Place(0, 0, 1, 1, 16, 16, 16, 96);
            view.gameObject.AddComponent<RectMask2D>();
            var vimg = view.gameObject.AddComponent<Image>();
            vimg.color = new Color(0, 0, 0, 0);
            _list = UIKit.Node("Content", view);
            _list.anchorMin = new Vector2(0, 1);
            _list.anchorMax = new Vector2(1, 1);
            _list.pivot = new Vector2(0.5f, 1);
            _list.sizeDelta = new Vector2(0, 0);
            var vlg = _list.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 14;
            vlg.childForceExpandHeight = false;
            vlg.childControlHeight = true;
            vlg.childControlWidth = true;
            _list.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var sr = view.gameObject.AddComponent<ScrollRect>();
            sr.viewport = view;
            sr.content = _list;
            sr.horizontal = false;
            sr.movementType = ScrollRect.MovementType.Elastic;
            sr.scrollSensitivity = 30;

            GameState.OnChanged += Rebuild;
            Rebuild();
            _shownCash = GameState.D.Cash;
        }

        void OnDestroy() => GameState.OnChanged -= Rebuild;

        static void Breathe(Transform t) => t.gameObject.AddComponent<Breather>();

        void Rebuild()
        {
            foreach (Transform c in _list) Destroy(c.gameObject);
            _rows.Clear();
            var lv = GameState.D.Levels;
            for (int i = lv.Length - 1; i >= 0; i--)
            {
                if (lv[i] <= 0) continue;
                _rows.Add(MakeRow(i));
            }
            if (_rows.Count == 0)
            {
                var empty = UIKit.Label(_list, "Abhi kuch nahi hai. Pehli boli lagao!", 44, Theme.Muted, TextAnchor.MiddleCenter, false);
                empty.gameObject.AddComponent<LayoutElement>().preferredHeight = 160;
            }
            RefreshTexts();
        }

        Row MakeRow(int idx)
        {
            var item = GameData.Items[idx];
            var bg = UIKit.Panel(_list, Theme.CardLight, true, "Row");
            bg.gameObject.AddComponent<LayoutElement>().preferredHeight = 170;
            var title = UIKit.Label(bg.transform, item.Name, 50, Color.white, TextAnchor.UpperLeft);
            title.rectTransform.Place(0, 0, 0.62f, 1, 30, 0, 0, 16);
            var info = UIKit.Label(bg.transform, "", 38, Theme.Green, TextAnchor.LowerLeft, false);
            info.rectTransform.Place(0, 0, 0.62f, 1, 30, 22, 0, 0);
            var lvl = UIKit.Label(bg.transform, "", 34, Theme.Gold, TextAnchor.UpperRight, false);
            lvl.rectTransform.Place(0, 0, 0.62f, 1, 0, 0, 10, 20);

            var row = new Row { Index = idx, Info = info, Level = lvl };
            row.Upgrade = UIKit.Button(bg.transform, "", Theme.Gold, Theme.GoldDark, 36, () =>
            {
                if (GameState.TryUpgrade(idx))
                {
                    Sfx.Play("cash", 0.8f, 1.1f);
                    Haptics.Tap(25, 180);
                    Juice.FloatText(RectTransformUtility.WorldToScreenPoint(null, bg.transform.position), "Upgrade!", Theme.Gold, 56);
                }
            });
            ((RectTransform)row.Upgrade.transform).Place(0.64f, 0, 1, 1, 0, 16, 16, 16);
            row.Upgrade.Text.color = Theme.Ink;
            return row;
        }

        void RefreshTexts()
        {
            var d = GameState.D;
            double inc = GameState.IncomePerSec();
            _income.text = Money.Format(inc) + " / second" + (d.BoostSecondsLeft > 0 ? "  (2x!)" : "");
            _rank.text = Ranks[Mathf.Min(Ranks.Length - 1, GameState.OwnedCount() / 3)] + "  •  " + GameState.OwnedCount() + "/" + GameData.Items.Length;

            int next = GameState.NextItemIndex();
            if (next < 0)
            {
                _nextName.text = "Sab kuch Sheru ka hai!";
                _nextPrice.text = "Arban tarban sharban... sab mera";
                _nextBtn.SetInteractable(false);
            }
            else
            {
                var it = GameData.Items[next];
                _nextName.text = (it.IsBoss ? "BOSS BOLI: " : "AGLI BOLI: ") + it.Name;
                _nextPrice.text = "Andaazan keemat " + Money.Format(it.Price) + "   •   Jeb mein " + Money.Format(d.Cash);
                bool ready = d.Cash >= it.Price * 0.6;
                _nextBtn.SetInteractable(ready);
            }

            _boostTxt.text = d.BoostSecondsLeft > 0
                ? "2x Kamai chalu: " + Mathf.CeilToInt(d.BoostSecondsLeft) + "s  (aur lo)"
                : "2x Kamai, 3 min  (Ad dekho)";

            foreach (var r in _rows)
            {
                var item = GameData.Items[r.Index];
                int l = d.Levels[r.Index];
                r.Level.text = "Lvl " + l;
                r.Info.text = Money.Format(GameData.IncomeAt(item, l)) + "/sec";
                if (l >= GameData.MaxLevel)
                {
                    r.Upgrade.Text.text = "MAX";
                    r.Upgrade.SetInteractable(false);
                }
                else
                {
                    double cost = GameData.UpgradeCost(item, l);
                    r.Upgrade.Text.text = "Upgrade\n" + Money.Format(cost);
                    r.Upgrade.SetInteractable(d.Cash >= cost);
                }
            }
        }

        void Update()
        {
            // Paisa ka number smooth badhta hai, aur bade jump pe uchhalta hai.
            double target = GameState.D.Cash;
            double diff = target - _shownCash;
            _shownCash += diff * Mathf.Clamp01(Time.unscaledDeltaTime * 8);
            if (System.Math.Abs(diff) < 1) _shownCash = target;
            _cash.text = Money.Format(_shownCash);

            _refresh -= Time.unscaledDeltaTime;
            if (_refresh <= 0)
            {
                _refresh = 0.25f;
                RefreshTexts();
            }
            _pulse -= Time.unscaledDeltaTime;
            if (_pulse <= 0)
            {
                _pulse = 1.4f;
                if (_nextBtn.Interactable) Juice.Punch(_nextBtn.transform, 0.05f, 0.5f);
            }
        }

        public void PunchCash() => Juice.Punch(_cashRt, 0.2f, 0.4f);
    }

    /// <summary>Halka saans lene jaisa scale (idle zinda dikhe).</summary>
    public class Breather : MonoBehaviour
    {
        public float Amount = 0.03f, Speed = 2.2f;
        float _t;
        void Update()
        {
            _t += Time.unscaledDeltaTime;
            transform.localScale = new Vector3(1 + Mathf.Sin(_t * Speed) * Amount * 0.5f, 1 + Mathf.Sin(_t * Speed) * Amount, 1);
        }
    }
}
