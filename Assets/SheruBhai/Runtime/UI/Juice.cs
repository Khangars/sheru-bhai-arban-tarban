using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SheruBhai.UI
{
    /// <summary>
    /// Game ka "feel": uchhalna, hilna, number ginti, udta hua paisa, notes ki baarish.
    /// Sab unscaled time pe chalta hai, taaki slow-motion mein bhi UI chale.
    /// </summary>
    public class Juice : MonoBehaviour
    {
        static Juice _i;
        static readonly Dictionary<int, Coroutine> _scaleCo = new();
        static readonly Dictionary<int, Coroutine> _shakeCo = new();

        public static RectTransform FxLayer; // sabse upar wali layer (floating text, notes)

        static Juice I
        {
            get
            {
                if (_i == null)
                {
                    var go = new GameObject("Juice");
                    DontDestroyOnLoad(go);
                    _i = go.AddComponent<Juice>();
                }
                return _i;
            }
        }

        static float EaseOutBack(float t)
        {
            const float c1 = 1.9f, c3 = c1 + 1;
            return 1 + c3 * Mathf.Pow(t - 1, 3) + c1 * Mathf.Pow(t - 1, 2);
        }

        static float EaseOutCubic(float t) => 1 - Mathf.Pow(1 - t, 3);

        static void Run(Dictionary<int, Coroutine> map, Transform t, IEnumerator co)
        {
            int id = t.GetInstanceID();
            if (map.TryGetValue(id, out var old) && old != null) I.StopCoroutine(old);
            map[id] = I.StartCoroutine(co);
        }

        public static void ScaleTo(Transform t, float target, float dur) => Run(_scaleCo, t, ScaleCo(t, target, dur));

        static IEnumerator ScaleCo(Transform t, float target, float dur)
        {
            Vector3 from = t.localScale, to = Vector3.one * target;
            for (float e = 0; e < dur; e += Time.unscaledDeltaTime)
            {
                if (!t) yield break;
                t.localScale = Vector3.Lerp(from, to, EaseOutCubic(e / dur));
                yield return null;
            }
            if (t) t.localScale = to;
        }

        /// <summary>Ek dum se bada ho ke wapas (button, number).</summary>
        public static void Punch(Transform t, float amount, float dur) => Run(_scaleCo, t, PunchCo(t, amount, dur));

        static IEnumerator PunchCo(Transform t, float amount, float dur)
        {
            for (float e = 0; e < dur; e += Time.unscaledDeltaTime)
            {
                if (!t) yield break;
                float k = e / dur;
                float s = 1 + amount * Mathf.Sin(k * Mathf.PI * 2.5f) * (1 - k);
                t.localScale = Vector3.one * s;
                yield return null;
            }
            if (t) t.localScale = Vector3.one;
        }

        /// <summary>0 se uchhal ke aana (popup, card).</summary>
        public static void PopIn(Transform t, float dur = 0.35f, float delay = 0) => Run(_scaleCo, t, PopCo(t, dur, delay));

        static IEnumerator PopCo(Transform t, float dur, float delay)
        {
            t.localScale = Vector3.zero;
            for (float d = 0; d < delay; d += Time.unscaledDeltaTime) yield return null;
            for (float e = 0; e < dur; e += Time.unscaledDeltaTime)
            {
                if (!t) yield break;
                t.localScale = Vector3.one * EaseOutBack(e / dur);
                yield return null;
            }
            if (t) t.localScale = Vector3.one;
        }

        public static void Shake(RectTransform rt, float strength, float dur) => Run(_shakeCo, rt, ShakeCo(rt, strength, dur));

        static IEnumerator ShakeCo(RectTransform rt, float strength, float dur)
        {
            Vector2 basePos = rt.anchoredPosition;
            for (float e = 0; e < dur; e += Time.unscaledDeltaTime)
            {
                if (!rt) yield break;
                float k = 1 - e / dur;
                rt.anchoredPosition = basePos + UnityEngine.Random.insideUnitCircle * strength * k;
                yield return null;
            }
            if (rt) rt.anchoredPosition = basePos;
        }

        /// <summary>Number ko tezi se ginti karte hue badhana (slot machine jaisa).</summary>
        public static Coroutine Count(Text t, double from, double to, float dur, Func<double, string> fmt)
        {
            return I.StartCoroutine(CountCo(t, from, to, dur, fmt));
        }

        static IEnumerator CountCo(Text t, double from, double to, float dur, Func<double, string> fmt)
        {
            for (float e = 0; e < dur; e += Time.unscaledDeltaTime)
            {
                if (!t) yield break;
                t.text = fmt(from + (to - from) * EaseOutCubic(e / dur));
                yield return null;
            }
            if (t) t.text = fmt(to);
        }

        /// <summary>"+₹500" jaisa text jo upar udta aur gayab hota hai.</summary>
        public static void FloatText(Vector2 screenPos, string text, Color c, int size = 64)
        {
            if (!FxLayer) return;
            var lbl = UIKit.Label(FxLayer, text, size, c).Shadowed(4);
            var rt = lbl.rectTransform;
            rt.sizeDelta = new Vector2(900, 120);
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(FxLayer, screenPos, null, out var local);
            rt.anchoredPosition = local + FxLayer.rect.size * 0.5f;
            I.StartCoroutine(FloatCo(lbl));
        }

        static IEnumerator FloatCo(Text lbl)
        {
            var rt = lbl.rectTransform;
            Vector2 start = rt.anchoredPosition;
            Color c = lbl.color;
            const float dur = 1.1f;
            for (float e = 0; e < dur; e += Time.unscaledDeltaTime)
            {
                if (!lbl) yield break;
                float k = e / dur;
                rt.anchoredPosition = start + new Vector2(0, 220 * EaseOutCubic(k));
                rt.localScale = Vector3.one * (k < 0.15f ? EaseOutBack(k / 0.15f) : 1);
                lbl.color = new Color(c.r, c.g, c.b, k < 0.6f ? 1 : 1 - (k - 0.6f) / 0.4f);
                yield return null;
            }
            if (lbl) Destroy(lbl.gameObject);
        }

        /// <summary>Jeet pe upar se notes ki baarish.</summary>
        public static void NoteRain(int count, float duration = 2.2f)
        {
            if (!FxLayer) return;
            for (int i = 0; i < count; i++) I.StartCoroutine(NoteCo(UnityEngine.Random.Range(0f, duration * 0.5f), duration));
        }

        static IEnumerator NoteCo(float delay, float dur)
        {
            for (float d = 0; d < delay; d += Time.unscaledDeltaTime) yield return null;
            var note = UIKit.Panel(FxLayer, Theme.Hex(UnityEngine.Random.value < 0.5f ? "7BD389" : "A6E3A1"), true, "Note");
            var rt = note.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.sizeDelta = new Vector2(110, 56);
            var sym = UIKit.Label(rt, "₹", 40, Theme.GreenDark);
            sym.rectTransform.Place(0, 0, 1, 1);
            float w = FxLayer.rect.width, h = FxLayer.rect.height;
            Vector2 p = new Vector2(UnityEngine.Random.Range(0, w), 80);
            float vx = UnityEngine.Random.Range(-80f, 80f), vy = UnityEngine.Random.Range(-900f, -600f);
            float spin = UnityEngine.Random.Range(-400f, 400f), wob = UnityEngine.Random.Range(2f, 5f);
            for (float e = 0; e < dur; e += Time.unscaledDeltaTime)
            {
                if (!rt) yield break;
                p += new Vector2(vx + Mathf.Sin(e * wob) * 160, vy) * Time.unscaledDeltaTime;
                rt.anchoredPosition = p;
                rt.localRotation = Quaternion.Euler(0, 0, spin * e);
                rt.localScale = new Vector3(Mathf.Cos(e * wob * 1.3f), 1, 1);
                if (-p.y > h + 100) break;
                yield return null;
            }
            if (rt) Destroy(rt.gameObject);
        }

        /// <summary>Thodi der ke liye slow-motion (jeet ka pal).</summary>
        public static void SlowMo(float scale, float realSeconds) => I.StartCoroutine(SlowCo(scale, realSeconds));

        static IEnumerator SlowCo(float scale, float secs)
        {
            Time.timeScale = scale;
            yield return new WaitForSecondsRealtime(secs);
            Time.timeScale = 1;
        }

        public static void Delay(float secs, Action a) => I.StartCoroutine(DelayCo(secs, a));

        static IEnumerator DelayCo(float secs, Action a)
        {
            yield return new WaitForSecondsRealtime(secs);
            a?.Invoke();
        }

        /// <summary>Full screen rang ki chamak (jeet = sunehri, haar = laal).</summary>
        public static void Flash(Color c, float dur = 0.35f)
        {
            if (!FxLayer) return;
            var img = UIKit.Panel(FxLayer, c, false, "Flash");
            img.rectTransform.Place(0, 0, 1, 1);
            I.StartCoroutine(FlashCo(img, c, dur));
        }

        static IEnumerator FlashCo(Image img, Color c, float dur)
        {
            for (float e = 0; e < dur; e += Time.unscaledDeltaTime)
            {
                if (!img) yield break;
                img.color = new Color(c.r, c.g, c.b, c.a * (1 - e / dur));
                yield return null;
            }
            if (img) Destroy(img.gameObject);
        }
    }

    /// <summary>Chhota vibration. Android pe VibrationEffect, baaki jagah kuch nahi.</summary>
    public static class Haptics
    {
        public static bool Enabled = true;

        // Kabhi call nahi hota. Iske hone se Unity manifest mein VIBRATE permission jod deta hai.
        public static void KeepVibratePermission() { if (Time.frameCount < 0) Handheld.Vibrate(); }
#if UNITY_ANDROID && !UNITY_EDITOR
        static AndroidJavaObject _vib;
        static bool _tried;
#endif
        public static void Tap(long ms = 20, int amplitude = 120)
        {
            if (!Enabled) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                if (!_tried)
                {
                    _tried = true;
                    using var up = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                    var act = up.GetStatic<AndroidJavaObject>("currentActivity");
                    _vib = act.Call<AndroidJavaObject>("getSystemService", "vibrator");
                }
                if (_vib == null) return;
                using var fx = new AndroidJavaClass("android.os.VibrationEffect");
                var effect = fx.CallStatic<AndroidJavaObject>("createOneShot", ms, amplitude);
                _vib.Call("vibrate", effect);
            }
            catch (Exception) { _vib = null; }
#endif
        }
    }

    /// <summary>Resources/Sfx se awaazein. File na ho toh chup chaap kuch nahi.</summary>
    public static class Sfx
    {
        static AudioSource _src, _music, _loop;
        static readonly Dictionary<string, AudioClip> _cache = new();
        public static bool Muted;

        static void Ensure()
        {
            if (_src) return;
            var go = new GameObject("Audio");
            UnityEngine.Object.DontDestroyOnLoad(go);
            _src = go.AddComponent<AudioSource>();
            _music = go.AddComponent<AudioSource>();
            _music.loop = true;
            _music.volume = 0.35f;
            _loop = go.AddComponent<AudioSource>();
            _loop.loop = true;
        }

        static AudioClip Get(string name)
        {
            if (!_cache.TryGetValue(name, out var c))
            {
                c = Resources.Load<AudioClip>("Sfx/" + name);
                _cache[name] = c;
            }
            return c;
        }

        public static void Play(string name, float vol = 1, float pitch = 1)
        {
            if (Muted) return;
            Ensure();
            var c = Get(name);
            if (!c) return;
            _src.pitch = pitch;
            _src.PlayOneShot(c, vol);
        }

        public static void Music(string name)
        {
            Ensure();
            var c = Get(name);
            if (!c || _music.clip == c) return;
            _music.clip = c;
            if (!Muted) _music.Play();
        }

        /// <summary>Dil ki dhadkan jaisi lagataar awaaz (boli ke aakhri pal). null = band.</summary>
        public static void Loop(string name, float vol = 0.8f)
        {
            Ensure();
            var c = name == null ? null : Get(name);
            if (_loop.clip == c && (_loop.isPlaying || c == null)) return;
            _loop.Stop();
            _loop.clip = c;
            _loop.volume = vol;
            if (c && !Muted) _loop.Play();
        }

        public static void SetMuted(bool m)
        {
            Muted = m;
            Ensure();
            if (m) { _music.Pause(); _loop.Stop(); }
            else if (_music.clip) _music.Play();
        }
    }
}
