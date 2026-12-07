using SheruBhai.Stage;
using SheruBhai.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SheruBhai
{
    /// <summary>
    /// Game ka entry point. Scene khaali hai; yeh sab kuch (camera, canvas, screens) code se banata hai
    /// aur Empire aur Boli screens ke beech switch karta hai.
    /// </summary>
    public class Game : MonoBehaviour
    {
        EmpireScreen _empire;
        AuctionScreen _auctionScreen;
        RectTransform _screens;
        GameObject _bg2d;
        bool _stage;
        float _saveTimer;
        readonly System.Random _rng = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindAnyObjectByType<Game>()) return;
            var go = new GameObject("Game");
            DontDestroyOnLoad(go);
            go.AddComponent<Game>();
        }

        void Awake()
        {
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            QualitySettings.vSyncCount = 0;
            Input.multiTouchEnabled = false;

            GameState.Load();
            Sfx.SetMuted(GameState.D.Muted);

            BuildWorld();
            Sfx.Music("music");

            double offline = GameState.PendingOffline();
            GameState.Save(); // LastSeen abhi ka, taaki yeh kamai dobara na mile
            if (offline > 0) ShowOffline(offline);
            else if (GameState.D.Wins + GameState.D.Losses == 0) ShowWelcome();
        }

        void BuildWorld()
        {
            var cam = Camera.main;
            if (!cam)
            {
                var cgo = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = cgo.AddComponent<Camera>();
                cgo.AddComponent<AudioListener>();
            }
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Theme.Bg;

            if (!FindAnyObjectByType<EventSystem>())
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<StandaloneInputModule>();
                DontDestroyOnLoad(es);
            }

            var cgo2 = new GameObject("Canvas");
            DontDestroyOnLoad(cgo2);
            cgo2.layer = 5;
            var canvas = cgo2.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = cgo2.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;
            cgo2.AddComponent<GraphicRaycaster>();
            var root = (RectTransform)cgo2.transform;

            // Background: upar se neeche jamuni gradient + beech mein spotlight
            var bg = UIKit.Node("Background", root).Place(0, 0, 1, 1);
            _bg2d = bg.gameObject;
            var raw = bg.gameObject.AddComponent<RawImage>();
            raw.texture = Gradient(Theme.BgTop, Theme.Bg);
            raw.raycastTarget = false;
            var spot = UIKit.Panel(bg, new Color(1, 0.85f, 0.5f, 0.07f), true, "Spot");
            spot.sprite = UIKit.Circle;
            spot.rectTransform.Size(0.5f, 0.68f, 1500, 1500);

            // Safe area (notch wale phones)
            var safe = UIKit.Node("Safe", root).Place(0, 0, 1, 1);
            safe.gameObject.AddComponent<SafeArea>();

            _screens = UIKit.Node("Screens", safe).Place(0, 0, 1, 1);
            _empire = EmpireScreen.Build(_screens);
            _empire.OnStartAuction = StartAuction;
            _auctionScreen = AuctionScreen.Build(_screens);
            _auctionScreen.gameObject.SetActive(false);
            _auctionScreen.OnFinished = EndAuction;

            // 3D godown street behind the auction (falls back to the 2D look if models are missing)
            _stage = Stage3D.TryCreate(cam);
            _auctionScreen.UseStage(_stage);

            var popups = UIKit.Node("Popups", root).Place(0, 0, 1, 1);
            Popup.Layer = popups;
            Ads.Layer = popups;
            var fx = UIKit.Node("Fx", root).Place(0, 0, 1, 1);
            Juice.FxLayer = fx;
        }

        static Texture2D Gradient(Color top, Color bottom)
        {
            var t = new Texture2D(1, 64) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 64; y++) t.SetPixel(0, y, Color.Lerp(bottom, top, y / 63f));
            t.Apply();
            return t;
        }

        void StartAuction(int idx)
        {
            var item = GameData.Items[idx];
            var rival = GameData.RivalFor(item, _rng);
            var a = new Auction(item, rival, _rng.Next());
            if (_stage)
            {
                var st = Stage3D.I;
                _bg2d.SetActive(false);
                st.ResetRound();
                st.SetRival(rival.Key);
                a.OnBid += (who, _) => st.OnBid(who == Bidder.Player);
                a.OnArban += scared => st.OnArban(scared);
                a.OnRivalLine += _ => st.OnRivalLine();
                a.OnSold += (won, _) => st.OnSold(won);
            }
            _empire.gameObject.SetActive(false);
            _auctionScreen.gameObject.SetActive(true);
            Juice.Flash(new Color(0, 0, 0, 0.8f), 0.3f);
            if (item.IsBoss) Sfx.Play("boss", 1f);
            _auctionScreen.Begin(a);
        }

        void EndAuction(Auction a)
        {
            var item = a.Item;
            if (a.PlayerWon)
            {
                GameState.WinItem(item.Index, a.CurrentBid);
                if (a.ArbanUsed && a.RivalQuit) GameState.D.ArbanScares++;
                string saved = a.CurrentBid < item.Price ? "\nSasta pada! Andaazan se " + Money.Format(item.Price - a.CurrentBid) + " kam." : "";
                Popup.Show("SOLD!", Theme.Gold,
                    item.Name + " ab Sheru Bhai ka!\n\"" + item.Line + "\"\n\nKamai: +" + Money.Format(GameData.IncomeAt(item, 1)) + "/sec" + saved,
                    ("Aage badho", Theme.Green, Theme.GreenDark, (System.Action)(() => BackToEmpire(true))));
            }
            else
            {
                GameState.LoseItem();
                Popup.Show("HAAR GAYE!", Theme.Red,
                    a.Rival.Name + " le gaya " + Money.Format(a.CurrentBid) + " mein.\n\nTip: rival ka paseena laal ho tab ARBAN TARBAN dabao. Kam paseene pe dabaya toh woh gussa ho jaata hai!",
                    ("Phir se boli lagao", Theme.Red, Theme.RedDark, (System.Action)(() => Ads.MaybeInterstitial(() => StartAuction(item.Index)))),
                    ("Wapas", Theme.CardLight, Theme.Bg, (System.Action)(() => BackToEmpire(false))));
            }
        }

        void BackToEmpire(bool won)
        {
            Ads.MaybeInterstitial(() =>
            {
                _auctionScreen.gameObject.SetActive(false);
                if (_bg2d) _bg2d.SetActive(true);
                _empire.gameObject.SetActive(true);
                Juice.PopIn(_empire.transform, 0.3f);
                if (won) _empire.PunchCash();
            });
        }

        void ShowWelcome()
        {
            Popup.Show("SHERU BHAI", Theme.Gold,
                "Sheher ka naya sher aa gaya hai!\nBoli lagao, sab kuch khareedo, aur ban jao Arban Tarban ka maalik.",
                ("Chalo shuru karein!", Theme.Red, Theme.RedDark, (System.Action)(() => Sfx.Play("arban"))));
        }

        void ShowOffline(double amount)
        {
            Popup.Show("WELCOME BACK!", Theme.Gold,
                "Aap gaye the, par Sheru ka empire kamata raha:\n" + Money.Format(amount),
                ("2x lo  (Ad dekho)", Theme.Green, Theme.GreenDark, (System.Action)(() =>
                    Ads.ShowRewarded("offline 2x", () => Collect(amount * 2), () => Collect(amount)))),
                ("Le lo", Theme.CardLight, Theme.Bg, (System.Action)(() => Collect(amount))));
        }

        void Collect(double amount)
        {
            GameState.AddCash(amount);
            GameState.Save();
            Sfx.Play("cash");
            Juice.NoteRain(25);
            _empire.PunchCash();
        }

        void Update()
        {
            GameState.Tick(Mathf.Min(Time.unscaledDeltaTime, 0.25f)); // app wapas aane pe bada jump nahi (woh offline popup deta hai)
            _saveTimer += Time.unscaledDeltaTime;
            if (_saveTimer > 10) { _saveTimer = 0; GameState.Save(); }
        }

        void OnApplicationPause(bool paused)
        {
            if (paused) GameState.Save();
            else if (GameState.D != null)
            {
                double off = GameState.PendingOffline();
                GameState.Save();
                if (off > 0) ShowOffline(off);
            }
        }

        void OnApplicationQuit() => GameState.Save();
    }

    /// <summary>UI ko phone ke notch/round corners se bachata hai.</summary>
    public class SafeArea : MonoBehaviour
    {
        Rect _last;
        void Update()
        {
            var sa = Screen.safeArea;
            if (sa == _last || Screen.width == 0) return;
            _last = sa;
            var rt = (RectTransform)transform;
            rt.anchorMin = new Vector2(sa.xMin / Screen.width, sa.yMin / Screen.height);
            rt.anchorMax = new Vector2(sa.xMax / Screen.width, sa.yMax / Screen.height);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
