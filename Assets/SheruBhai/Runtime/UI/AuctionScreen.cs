using UnityEngine;
using UnityEngine.UI;

namespace SheruBhai.UI
{
    /// <summary>
    /// Boli ki screen. Sheru vs rival, beech mein boli ka bada number, neeche boli ke buttons aur "Arban Tarban!".
    /// Saara tension yahin hai: timer, "Ek baar / Do baar", rival ka paseena, dil ki dhadkan.
    /// </summary>
    public class AuctionScreen : MonoBehaviour
    {
        public System.Action<Auction> OnFinished;

        Auction _a;
        Text _title, _sub, _bid, _leader, _phase, _rivalName, _rivalSays, _sweatTxt, _cash, _hint;
        Image _timerFill, _sweatFill, _rivalFace, _sheruFace, _bidPanel;
        PortraitView _sheruView, _rivalView;
        RectTransform _root, _bubble, _sheruRt, _rivalRt;
        GameButton _small, _big, _arban;
        bool _ended;

        /// <summary>With the 3D stage on, the 3D characters stand where the 2D portraits were; fade the portraits out.</summary>
        public void UseStage(bool on)
        {
            foreach (var rt in new[] { _sheruRt, _rivalRt })
            {
                if (!rt) continue;
                var g = rt.GetComponent<CanvasGroup>();
                if (!g) g = rt.gameObject.AddComponent<CanvasGroup>();
                g.alpha = on ? 0f : 1f;
                g.blocksRaycasts = !on;
            }
        }

        public static AuctionScreen Build(Transform parent)
        {
            var rt = UIKit.Node("AuctionScreen", parent).Place(0, 0, 1, 1);
            var s = rt.gameObject.AddComponent<AuctionScreen>();
            s._root = rt;
            s.Layout(rt);
            return s;
        }

        void Layout(RectTransform root)
        {
            // Item ka banner
            var banner = UIKit.Panel(root, Theme.Gold, true, "Banner");
            banner.rectTransform.Place(0, 1, 1, 1, 40, -230, 40, 40);
            _title = UIKit.Label(banner.transform, "", 66, Theme.Ink);
            _title.rectTransform.Place(0, 0.4f, 1, 1, 20, 0, 20, 6);
            _sub = UIKit.Label(banner.transform, "", 38, Theme.Ink, TextAnchor.MiddleCenter, false);
            _sub.rectTransform.Place(0, 0, 1, 0.45f, 20, 10, 20, 0);

            _cash = UIKit.Label(root, "", 42, Theme.Green, TextAnchor.MiddleCenter, false);
            _cash.rectTransform.Place(0, 1, 1, 1, 0, -300, 0, 236);

            // Sheru (left) vs Rival (right)
            _sheruFace = Portrait(root, "SHERU\nBHAI", Theme.Gold, 0.25f, out _sheruRt, out _sheruView);
            var sheruName = UIKit.Label(root, "Sheru Bhai", 48, Theme.Gold).Shadowed();
            sheruName.rectTransform.Place(0, 0.585f, 0.5f, 0.62f);

            _rivalFace = Portrait(root, "", Theme.CardLight, 0.75f, out _rivalRt, out _rivalView);
            _rivalName = UIKit.Label(root, "", 48, Color.white).Shadowed();
            _rivalName.rectTransform.Place(0.5f, 0.585f, 1, 0.62f);

            var vs = UIKit.Label(root, "VS", 90, Theme.Red).Shadowed(6);
            vs.rectTransform.Place(0.4f, 0.66f, 0.6f, 0.76f);

            // Rival ka paseena (kitna pareshan hai)
            var sweatBg = UIKit.Panel(root, Theme.Card, true, "SweatBg");
            sweatBg.rectTransform.Place(0.56f, 0.55f, 0.94f, 0.58f);
            _sweatFill = UIKit.Panel(sweatBg.transform, Theme.Hex("5FC8FF"), true, "SweatFill");
            _sweatFill.rectTransform.Place(0, 0, 0, 1, 4, 4, 0, 4);
            _sweatTxt = UIKit.Label(root, "Paseena", 32, Theme.Muted, TextAnchor.MiddleCenter, false);
            _sweatTxt.rectTransform.Place(0.56f, 0.515f, 0.94f, 0.55f);

            // Rival ka dialogue bubble
            var bubble = UIKit.Panel(root, Theme.Cream, true, "Bubble");
            _bubble = bubble.rectTransform;
            _bubble.Place(0.36f, 0.79f, 0.98f, 0.86f);
            _rivalSays = UIKit.Label(bubble.transform, "", 38, Theme.Ink, TextAnchor.MiddleCenter, false);
            _rivalSays.rectTransform.Place(0, 0, 1, 1, 16, 4, 16, 4);

            // Boli ka number
            _bidPanel = UIKit.Panel(root, Theme.Card, true, "BidPanel");
            _bidPanel.rectTransform.Place(0, 0.36f, 1, 0.5f, 40, 0, 40, 0);
            _bid = UIKit.Label(_bidPanel.transform, "", 110, Color.white).Shadowed(6);
            _bid.rectTransform.Place(0, 0.32f, 1, 1, 10, 0, 10, 0);
            _leader = UIKit.Label(_bidPanel.transform, "", 42, Theme.Muted, TextAnchor.MiddleCenter, false);
            _leader.rectTransform.Place(0, 0, 1, 0.36f, 10, 14, 10, 0);

            // Timer
            var tBg = UIKit.Panel(root, Theme.Card, true, "TimerBg");
            tBg.rectTransform.Place(0, 0.335f, 1, 0.352f, 60, 0, 60, 0);
            _timerFill = UIKit.Panel(tBg.transform, Theme.Gold, true, "TimerFill");
            _timerFill.rectTransform.Place(0, 0, 1, 1);

            _phase = UIKit.Label(root, "", 96, Theme.Pink).Shadowed(6);
            _phase.rectTransform.Place(0, 0.66f, 1, 0.8f);

            // Buttons
            _small = UIKit.Button(root, "", Theme.Green, Theme.GreenDark, 46, () => Bid(false));
            ((RectTransform)_small.transform).Place(0, 0.19f, 0.5f, 0.32f, 40, 0, 15, 0);
            _big = UIKit.Button(root, "", Theme.Hex("2F8FE0"), Theme.Hex("1D5FA0"), 46, () => Bid(true));
            ((RectTransform)_big.transform).Place(0.5f, 0.19f, 1, 0.32f, 15, 0, 40, 0);
            _small.OnDisabledClick = _big.OnDisabledClick = () => Say(_a.Leader == Bidder.Player ? "Aap already aage ho!" : "Itna paisa jeb mein nahi hai!", true);

            _arban = UIKit.Button(root, "ARBAN TARBAN!", Theme.Red, Theme.RedDark, 64, Arban);
            ((RectTransform)_arban.transform).Place(0, 0.05f, 1, 0.17f, 40, 0, 40, 0);
            _arban.OnDisabledClick = () =>
            {
                if (_a.ArbanUsed) Say("Ek boli mein sirf ek baar!", true);
                else Say("Pehle Sheru ko aage aane do!", true);
            };

            _hint = UIKit.Label(root, "", 38, Theme.Cream, TextAnchor.MiddleCenter, false);
            _hint.rectTransform.Place(0, 0.0f, 1, 0.05f, 30, 0, 30, 0);
        }

        static Image Portrait(RectTransform root, string text, Color c, float x, out RectTransform rt, out PortraitView view)
        {
            var img = UIKit.Panel(root, c, true, "Portrait");
            img.sprite = UIKit.Circle;
            rt = img.rectTransform;
            rt.Size(x, 0.71f, 330, 330);
            var lbl = UIKit.Label(rt, text, 56, Theme.Ink);
            lbl.rectTransform.Place(0, 0, 1, 1);
            lbl.gameObject.AddComponent<Breather>(); // portrait khud tween hota hai, isliye saans andar wale pe

            // Asli art (agar Resources/Characters mein ho): gole se bada, neeche se khada
            var art = UIKit.Panel(rt, Color.white, false, "Art");
            art.preserveAspect = true;
            art.rectTransform.anchorMin = art.rectTransform.anchorMax = new Vector2(0.5f, 0);
            art.rectTransform.pivot = new Vector2(0.5f, 0);
            art.rectTransform.sizeDelta = new Vector2(470, 560);
            art.rectTransform.anchoredPosition = new Vector2(0, -60);
            art.gameObject.AddComponent<Breather>();
            art.gameObject.SetActive(false);

            view = rt.gameObject.AddComponent<PortraitView>();
            view.Circle = img;
            view.Art = art;
            view.Label = lbl;
            return img;
        }

        public void Begin(Auction a)
        {
            _a = a;
            _ended = false;
            var it = a.Item;
            _title.text = (it.IsBoss ? "BOSS BOLI: " : "BOLI: ") + it.Name;
            _sub.text = "Andaazan keemat " + Money.Format(it.Price);
            _rivalName.text = a.Rival.Name;
            _rivalFace.color = a.Rival.Color;
            _rivalFace.GetComponentInChildren<Text>().text = a.Rival.Animal.ToUpper();
            _rivalFace.GetComponentInChildren<Text>().color = Color.white;
            _sheruView.Set("sheru", Pose.Idle);
            _rivalView.Set(a.Rival.Key, Pose.Idle);
            _phase.text = "";
            _bubble.gameObject.SetActive(false);

            a.OnBid += HandleBid;
            a.OnRivalLine += l => Say(l, false);
            a.OnPhase += HandlePhase;
            a.OnArban += HandleArban;
            a.OnSold += HandleSold;

            Juice.PopIn(_rivalRt, 0.4f, 0.1f);
            Juice.PopIn(_sheruRt, 0.4f);
            Sfx.Play("gavel", 0.7f);
            _phase.text = "BOLI CHALU!";
            Juice.PopIn(_phase.transform, 0.35f);
            Juice.Delay(0.6f, () => { if (_a == a && !_ended) a.Begin(); });
        }

        void Bid(bool big)
        {
            if (_a == null || _a.Finished) return;
            if (_a.PlayerBid(big, GameState.D.Cash))
            {
                Haptics.Tap(big ? 35 : 20, big ? 220 : 140);
                Sfx.Play("bid", 0.9f, big ? 0.9f : 1.1f);
                Juice.Punch(_sheruRt, big ? 0.18f : 0.1f, 0.35f);
                _sheruView.SetPose(Pose.Happy);
                _rivalView.SetPose(_a.Sweat > 0.8f ? Pose.Scared : Pose.Idle);
                Juice.FloatText(RectTransformUtility.WorldToScreenPoint(null, _sheruRt.position), big ? "BADI BOLI!" : "Boli!", Theme.Gold, big ? 70 : 56);
                if (big) Juice.Shake(_root, 10, 0.2f);
            }
        }

        void Arban()
        {
            if (_a == null) return;
            if (_a.UseArban())
            {
                Haptics.Tap(60, 255);
                Sfx.Play("arban", 1f);
                Juice.Shake(_root, 28, 0.45f);
                Juice.Flash(new Color(1, 0.8f, 0.2f, 0.5f));
                Juice.Punch(_sheruRt, 0.3f, 0.5f);
                Juice.FloatText(RectTransformUtility.WorldToScreenPoint(null, _sheruRt.position), "ARBAN TARBAN!", Theme.Red, 84);
            }
        }

        void HandleBid(Bidder who, double amount)
        {
            _bid.text = Money.Format(amount);
            Juice.Punch(_bid.transform, who == Bidder.Player ? 0.22f : 0.15f, 0.35f);
            bool sheru = who == Bidder.Player;
            _leader.text = sheru ? "Sheru Bhai aage hai!" : _a.Rival.Name + " aage hai!";
            _leader.color = sheru ? Theme.Gold : Theme.Red;
            _bidPanel.color = sheru ? Theme.Hex("3B2A12") : Theme.Hex("3B1418");
            if (!sheru)
            {
                Sfx.Play("bid_rival", 0.8f);
                _rivalView.SetPose(Pose.Happy);
                _sheruView.SetPose(Pose.Idle);
                Juice.Punch(_rivalRt, 0.15f, 0.35f);
                Juice.Shake(_bidPanel.rectTransform, 8, 0.2f);
            }
            _phase.text = "";
            Sfx.Loop(null);
        }

        void HandlePhase(int p)
        {
            if (p == 1) { _phase.text = "EK BAAR!"; Sfx.Play("phase", 0.8f, 1f); }
            else if (p == 2) { _phase.text = "DO BAAR!!"; Sfx.Play("phase", 0.9f, 1.15f); Sfx.Loop("heartbeat"); Haptics.Tap(30); }
            else if (p == 0) { _phase.text = ""; return; }
            else return;
            _phase.color = _a.Leader == Bidder.Player ? Theme.Gold : Theme.Pink;
            Juice.PopIn(_phase.transform, 0.3f);
        }

        void HandleArban(bool scared)
        {
            if (scared)
            {
                _rivalFace.color = Color.Lerp(_a.Rival.Color, Color.white, 0.4f);
                Juice.Shake(_rivalRt, 30, 0.6f);
                Juice.ScaleTo(_rivalRt, 0.8f, 0.3f);
                _rivalView.SetPose(Pose.Scared);
            }
            else
            {
                _rivalFace.color = Color.Lerp(_a.Rival.Color, Theme.Red, 0.5f);
                Juice.Punch(_rivalRt, 0.35f, 0.5f);
                Sfx.Play("angry", 0.9f);
                _rivalView.SetPose(Pose.Angry);
            }
        }

        void HandleSold(bool won, double price)
        {
            _ended = true;
            Sfx.Loop(null);
            Sfx.Play("gavel", 1f);
            Haptics.Tap(80, 255);
            Juice.Shake(_root, 36, 0.5f);
            _phase.text = won ? "SOLD!" : "SOLD...";
            _phase.color = won ? Theme.Gold : Theme.Red;
            Juice.PopIn(_phase.transform, 0.3f);
            if (won)
            {
                Juice.Flash(new Color(1, 0.85f, 0.3f, 0.6f));
                Juice.SlowMo(0.3f, 0.6f);
                Juice.NoteRain(40);
                _sheruView.SetPose(Pose.Happy);
                _rivalView.SetPose(Pose.Scared);
                Sfx.Play("cash", 1f);
                Sfx.Play("crowd", 0.8f);
            }
            else
            {
                Juice.Flash(new Color(0.9f, 0.2f, 0.2f, 0.4f));
                _sheruView.SetPose(Pose.Angry);
                _rivalView.SetPose(Pose.Happy);
                Sfx.Play("aww", 0.8f);
            }
            var a = _a;
            Juice.Delay(1.4f, () => OnFinished?.Invoke(a));
        }

        void Say(string line, bool system)
        {
            _bubble.gameObject.SetActive(true);
            _rivalSays.text = system ? line : "\"" + line + "\"";
            _rivalSays.color = system ? Theme.RedDark : Theme.Ink;
            Juice.PopIn(_bubble, 0.25f);
            CancelInvoke(nameof(HideBubble));
            Invoke(nameof(HideBubble), 2.2f);
        }

        void HideBubble() => _bubble.gameObject.SetActive(false);

        void Update()
        {
            if (_a == null) return;
            if (!_ended) _a.Tick(Time.deltaTime);

            var d = GameState.D;
            _cash.text = "Jeb mein: " + Money.Format(d.Cash);
            float k = Mathf.Clamp01(_a.Timer / Auction.TimerMax);
            _timerFill.rectTransform.anchorMax = new Vector2(k, 1);
            _timerFill.color = k > 0.62f ? Theme.Gold : k > 0.3f ? Theme.Hex("FF9B3D") : Theme.Red;

            float sweat = Mathf.Clamp01(_a.Sweat);
            _sweatFill.rectTransform.anchorMax = new Vector2(Mathf.Lerp(_sweatFill.rectTransform.anchorMax.x, sweat, Time.deltaTime * 6), 1);
            _sweatTxt.text = sweat > 0.95f ? "Paseena: Budget khatam!" : sweat > 0.8f ? "Paseena: Bahut ghabraya hai" : sweat > 0.6f ? "Paseena: Thoda tension" : "Paseena: Aaram se hai";
            _sweatFill.color = sweat > 0.8f ? Theme.Red : Theme.Hex("5FC8FF");

            bool canBid = !_a.Finished && _a.Leader != Bidder.Player && _a.Phase != 3 && _ended == false && _a.BidCount > 0;
            double s = _a.NextBid(false), b = _a.NextBid(true);
            _small.Text.text = "+10%\n" + Money.Format(s);
            _big.Text.text = "+30%\n" + Money.Format(b);
            _small.SetInteractable(canBid && d.Cash >= s);
            _big.SetInteractable(canBid && d.Cash >= b);
            _arban.SetInteractable(!_a.Finished && !_a.ArbanUsed && _a.Leader == Bidder.Player && !_a.RivalQuit);
            _arban.Text.text = _a.ArbanUsed ? "ARBAN TARBAN (ho gaya)" : "ARBAN TARBAN!";

            // Pehli boli mein seekhne wale hints
            if (!d.SeenTutorial) Tutorial(d);
            else _hint.text = "";
        }

        void Tutorial(SaveData d)
        {
            if (_a.Leader == Bidder.Rival) _hint.text = "Hara ya neela button dabao, rival se zyada boli lagao!";
            else if (!_a.ArbanUsed) _hint.text = "Rival ka paseena laal ho toh ARBAN TARBAN dabao, woh darr ke bhaag jaayega!";
            else _hint.text = "Ab timer khatam hone do... Teen baar, SOLD!";
            if (_a.Finished) { d.SeenTutorial = true; GameState.Save(); }
        }
    }
}
