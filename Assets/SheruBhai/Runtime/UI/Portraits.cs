using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SheruBhai.UI
{
    public enum Pose { Idle, Happy, Angry, Scared }

    /// <summary>
    /// Character art: Resources/Characters/&lt;key&gt;_&lt;pose&gt;.png (jaise sheru_happy.png).
    /// Koi pose na ho toh idle, idle bhi na ho toh purana gol placeholder dikhta hai.
    /// PNG ko runtime pe Sprite banate hain, taaki import settings ki zaroorat na pade.
    /// </summary>
    public static class Portraits
    {
        static readonly Dictionary<string, Sprite> _cache = new();

        public static Sprite Get(string key, Pose pose)
        {
            return Load(key + "_" + pose.ToString().ToLower()) ?? Load(key + "_idle");
        }

        static Sprite Load(string name)
        {
            if (_cache.TryGetValue(name, out var s)) return s;
            var tex = Resources.Load<Texture2D>("Characters/" + name);
            s = tex ? Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0f), 100) : null;
            _cache[name] = s;
            return s;
        }
    }

    /// <summary>Ek character ka chehra: art ho toh art, warna rangeen gola aur naam.</summary>
    public class PortraitView : MonoBehaviour
    {
        public Image Circle, Art;
        public Text Label;
        string _key;

        public void Set(string key, Pose pose)
        {
            _key = key;
            var sp = Portraits.Get(key, pose);
            bool has = sp != null;
            Art.gameObject.SetActive(has);
            if (has) Art.sprite = sp;
            Circle.enabled = !has;
            Label.enabled = !has;
        }

        public void SetPose(Pose pose) { if (_key != null) Set(_key, pose); }
    }
}
