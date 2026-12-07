using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SheruBhai.UI
{
    /// <summary>Theme ke rang. Ek jagah, taaki poora game ek jaisa dikhe.</summary>
    public static class Theme
    {
        public static readonly Color Bg = Hex("1B1033");          // gehra jamuni (auction hall)
        public static readonly Color BgTop = Hex("3A1C5C");
        public static readonly Color Gold = Hex("FFC83D");
        public static readonly Color GoldDark = Hex("C8901A");
        public static readonly Color Cream = Hex("FFF4DC");
        public static readonly Color Ink = Hex("2A1A0F");
        public static readonly Color Green = Hex("2FBF71");
        public static readonly Color GreenDark = Hex("1E8C52");
        public static readonly Color Red = Hex("E8463A");
        public static readonly Color RedDark = Hex("A92E25");
        public static readonly Color Card = Hex("2C1A4D");
        public static readonly Color CardLight = Hex("40286B");
        public static readonly Color Muted = Hex("B9A8D9");
        public static readonly Color Pink = Hex("FF5FA2");

        public static Color Hex(string h)
        {
            ColorUtility.TryParseHtmlString("#" + h, out var c);
            return c;
        }
    }

    /// <summary>uGUI cheezein code se banane ke helpers (Canvas, panel, text, button).</summary>
    public static class UIKit
    {
        static Font _bold, _semi;
        static Sprite _round, _circle;

        public static Font Bold => _bold ??= Resources.Load<Font>("Fonts/Baloo2-ExtraBold") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        public static Font Semi => _semi ??= Resources.Load<Font>("Fonts/Baloo2-SemiBold") ?? Bold;

        /// <summary>Gol kono wala 9-slice sprite (UI panels aur buttons ke liye).</summary>
        public static Sprite Round => _round ??= MakeRound(64, 24);
        public static Sprite Circle => _circle ??= MakeRound(128, 64);

        static Sprite MakeRound(int size, int radius)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float cx = Mathf.Clamp(x + 0.5f, radius, size - radius);
                float cy = Mathf.Clamp(y + 0.5f, radius, size - radius);
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                float a = Mathf.Clamp01(radius - d + 0.5f);
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
            tex.SetPixels32(px);
            tex.Apply();
            var border = new Vector4(radius, radius, radius, radius);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect, border);
        }

        public static RectTransform Node(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        /// <summary>Anchors 0..1 mein, offsets pixels mein (1080x1920 reference).</summary>
        public static RectTransform Place(this RectTransform rt, float xMin, float yMin, float xMax, float yMax,
            float l = 0, float b = 0, float r = 0, float t = 0)
        {
            rt.anchorMin = new Vector2(xMin, yMin);
            rt.anchorMax = new Vector2(xMax, yMax);
            rt.offsetMin = new Vector2(l, b);
            rt.offsetMax = new Vector2(-r, -t);
            return rt;
        }

        /// <summary>Center pe fixed size.</summary>
        public static RectTransform Size(this RectTransform rt, float ax, float ay, float w, float h, float x = 0, float y = 0)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(ax, ay);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(x, y);
            return rt;
        }

        public static Image Panel(Transform parent, Color c, bool round = true, string name = "Panel")
        {
            var rt = Node(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = c;
            if (round) { img.sprite = Round; img.type = Image.Type.Sliced; }
            img.raycastTarget = false;
            return img;
        }

        public static Text Label(Transform parent, string text, int size, Color c, TextAnchor align = TextAnchor.MiddleCenter, bool bold = true)
        {
            var rt = Node("Text", parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = bold ? Bold : Semi;
            t.text = text;
            t.fontSize = size;
            t.color = c;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            t.lineSpacing = 0.9f;
            return t;
        }

        /// <summary>Text ke peeche halka shadow, taaki rangeen background pe padha jaaye.</summary>
        public static Text Shadowed(this Text t, float dist = 4)
        {
            var s = t.gameObject.AddComponent<Shadow>();
            s.effectColor = new Color(0, 0, 0, 0.45f);
            s.effectDistance = new Vector2(0, -dist);
            return t;
        }

        /// <summary>Mota, dabne wala game button: neeche gehra rang (3D jaisa), upar label.</summary>
        public static GameButton Button(Transform parent, string label, Color face, Color edge, int fontSize, Action onClick)
        {
            var root = Node("Button", parent);
            var hit = root.gameObject.AddComponent<Image>();
            hit.color = new Color(0, 0, 0, 0); // poora area tap-able

            var edgeImg = Panel(root, edge, true, "Edge");
            edgeImg.rectTransform.Place(0, 0, 1, 1);
            var faceImg = Panel(root, face, true, "Face");
            faceImg.rectTransform.Place(0, 0, 1, 1, 0, 12, 0, 0);
            var shine = Panel(faceImg.transform, new Color(1, 1, 1, 0.18f), true, "Shine");
            shine.rectTransform.Place(0, 0.55f, 1, 1, 10, 0, 10, 6);

            var txt = Label(faceImg.transform, label, fontSize, Color.white);
            txt.rectTransform.Place(0, 0, 1, 1, 12, 4, 12, 0);
            txt.Shadowed(3);

            var gb = root.gameObject.AddComponent<GameButton>();
            gb.Init(faceImg, edgeImg, txt, face, edge, onClick);
            return gb;
        }
    }

    /// <summary>
    /// Button jo dabne pe neeche jaata hai, chhodne pe uchhalta hai, aur halka vibrate karta hai.
    /// Disabled ho toh grey ho jaata hai aur "nahi" wala hilna karta hai.
    /// </summary>
    public class GameButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler, IPointerExitHandler
    {
        public Text Text { get; private set; }
        public bool Interactable { get; private set; } = true;
        public Action OnDisabledClick;

        Image _face, _edge;
        Color _faceC, _edgeC;
        Action _onClick;
        bool _down;

        public void Init(Image face, Image edge, Text text, Color faceC, Color edgeC, Action onClick)
        {
            _face = face; _edge = edge; Text = text; _faceC = faceC; _edgeC = edgeC; _onClick = onClick;
        }

        public void SetOnClick(Action a) => _onClick = a;

        public void SetColors(Color face, Color edge)
        {
            _faceC = face; _edgeC = edge;
            Refresh();
        }

        public void SetInteractable(bool on)
        {
            if (Interactable == on) return;
            Interactable = on;
            Refresh();
        }

        void Refresh()
        {
            var g = new Color(0.45f, 0.42f, 0.5f);
            _face.color = Interactable ? _faceC : g;
            _edge.color = Interactable ? _edgeC : g * 0.7f;
            Text.color = Interactable ? Color.white : new Color(1, 1, 1, 0.6f);
        }

        public void OnPointerDown(PointerEventData e)
        {
            _down = true;
            _face.rectTransform.offsetMin = new Vector2(0, 2);
            _face.rectTransform.offsetMax = new Vector2(0, -10);
            Juice.ScaleTo(transform, 0.95f, 0.06f);
        }

        public void OnPointerUp(PointerEventData e) => Release();
        public void OnPointerExit(PointerEventData e) { if (_down) Release(); }

        void Release()
        {
            _down = false;
            _face.rectTransform.offsetMin = new Vector2(0, 12);
            _face.rectTransform.offsetMax = Vector2.zero;
            Juice.ScaleTo(transform, 1f, 0.08f);
        }

        public void OnPointerClick(PointerEventData e)
        {
            if (!Interactable)
            {
                Juice.Shake((RectTransform)transform, 12, 0.25f);
                Sfx.Play("nope", 0.6f);
                OnDisabledClick?.Invoke();
                return;
            }
            Juice.Punch(transform, 0.12f, 0.25f);
            Haptics.Tap(15);
            Sfx.Play("tap", 0.7f, UnityEngine.Random.Range(0.95f, 1.08f));
            _onClick?.Invoke();
        }
    }
}
