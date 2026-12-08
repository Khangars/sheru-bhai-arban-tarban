using System.Collections;
using UnityEngine;

namespace SheruBhai.Stage
{
    /// <summary>
    /// The 3D godown street the auction happens in front of. Loads the street and character
    /// models (glTF, imported by glTFast into Resources/Models), sets up night lighting and a
    /// cinematic camera, and plays procedural character reactions until Mixamo clips arrive.
    /// Everything is placed relative to the main shutter, so axis conventions don't matter.
    /// </summary>
    public class Stage3D : MonoBehaviour
    {
        public static Stage3D I { get; private set; }

        const float Sidewalk = 0.15f;
        static readonly Color NightSky = new(0.02f, 0.03f, 0.07f);

        Camera _cam;
        Transform _shutter;
        Vector3 _shutterScale0, _shutterPos0;
        float _shutterTop;
        Vector3 _origin, _fwd, _right;
        Actor _sheru, _rival;
        string _rivalKey;

        // camera rig
        Vector3 _camBase, _lookBase, _camOffset, _lookOffset;
        float _fovBase = 52f, _fovKick;
        Coroutine _camMove;

        public static bool TryCreate(Camera cam)
        {
            if (I) return true;
            var street = Resources.Load<GameObject>("Models/godown_street");
            if (!street) { Debug.LogWarning("[SheruBhai] godown_street model missing, staying 2D"); return false; }
            var go = new GameObject("Stage3D");
            DontDestroyOnLoad(go);
            I = go.AddComponent<Stage3D>();
            I.Build(cam, street);
            return true;
        }

        void Build(Camera cam, GameObject streetPrefab)
        {
            var street = Instantiate(streetPrefab, transform);
            street.name = "Street";

            _shutter = FindDeep(street.transform, "SHUTTER_MAIN");
            var loot = FindDeep(street.transform, "LOOT");
            Vector3 shutterPos = _shutter ? Bounds(_shutter).center : Vector3.zero;
            Vector3 lootPos = loot ? Bounds(loot).center : shutterPos + Vector3.forward;
            _fwd = shutterPos - lootPos; _fwd.y = 0;
            if (_fwd.sqrMagnitude < 1e-4f) _fwd = Vector3.back;
            _fwd.Normalize();
            _right = Vector3.Cross(_fwd, Vector3.up); // screen-right as seen by the camera (which looks along -_fwd)
            _origin = new Vector3(shutterPos.x, Sidewalk, shutterPos.z);
            if (_shutter)
            {
                _shutterScale0 = _shutter.localScale;
                _shutterPos0 = _shutter.position;
                _shutterTop = Bounds(_shutter).max.y;
            }

            Lighting();
            CameraRig(cam);

            _sheru = SpawnActor("sheru", 1.85f, _origin + _fwd * 1.9f - _right * 0.85f, _right * 0.4f + _fwd);
        }

        // ---------- public hooks used by the auction ----------

        public void SetRival(string key)
        {
            if (_rivalKey == key && _rival) return;
            if (_rival) Destroy(_rival.gameObject);
            _rivalKey = key;
            float h = key switch { "bhalu" => 2.0f, "gainda" => 1.95f, "magarmach" => 2.05f, "lomdi" => 1.7f, "billa" => 1.75f, _ => 1.85f };
            _rival = SpawnActor(key, h, _origin + _fwd * 1.9f + _right * 0.85f, -_right * 0.4f + _fwd);
            if (_rival) _rival.Enter(_right);
        }

        public void ResetRound()
        {
            if (_shutter) { _shutter.localScale = _shutterScale0; _shutter.position = _shutterPos0; }
            MoveCamera(Vector3.zero, Vector3.zero, 0f, 0.6f);
        }

        public void OnBid(bool player)
        {
            var a = player ? _sheru : _rival;
            var b = player ? _rival : _sheru;
            if (a) a.Lunge();
            if (b) b.Flinch(0.3f);
            // push toward whoever just bid
            Vector3 side = (player ? -_right : _right) * 0.35f;
            Kick(side + _fwd * -0.35f, side * 0.6f, 3f);
        }

        public void OnArban(bool scared)
        {
            if (_sheru) _sheru.Roar();
            if (_rival) { if (scared) _rival.Cower(); else _rival.Angry(); }
            Kick(-_right * 0.6f + _fwd * -0.9f, -_right * 0.4f + Vector3.up * 0.2f, 9f);
        }

        public void OnRivalLine() { if (_rival) _rival.Talk(); }

        /// <summary>SOLD: winner celebrates, loser slumps, shutter rolls up, camera dollies to the loot.</summary>
        public void OnSold(bool playerWon)
        {
            (playerWon ? _sheru : _rival)?.Celebrate();
            (playerWon ? _rival : _sheru)?.Slump();
            StartCoroutine(RevealRoutine());
        }

        // ---------- build helpers ----------

        void Lighting()
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.16f, 0.17f, 0.27f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.045f;
            RenderSettings.fogColor = new Color(0.05f, 0.06f, 0.12f);
            QualitySettings.pixelLightCount = 6;
            QualitySettings.shadows = ShadowQuality.HardOnly;
            QualitySettings.shadowDistance = 18f;

            var moon = NewLight("Moon", LightType.Directional, new Color(0.55f, 0.65f, 1f), 0.35f);
            moon.transform.rotation = Quaternion.LookRotation(-_fwd * 0.6f + _right * 0.4f + Vector3.down * 0.9f);
            moon.shadows = LightShadows.None;

            // warm lamp above each of the three bays (bays are 3.7 apart)
            for (int i = -1; i <= 1; i++)
            {
                var lamp = NewLight("Lamp" + i, LightType.Spot, new Color(1f, 0.62f, 0.3f), i == 0 ? 3.2f : 2.2f);
                lamp.transform.position = _origin + _right * (3.7f * i) + _fwd * 0.8f + Vector3.up * 3.1f;
                lamp.transform.rotation = Quaternion.LookRotation(Vector3.down + _fwd * 0.55f);
                lamp.range = 9f; lamp.spotAngle = 105f;
                if (i == 0) lamp.shadows = LightShadows.Hard;
            }
            var inner = NewLight("GodownGlow", LightType.Point, new Color(1f, 0.8f, 0.45f), 2.4f);
            inner.transform.position = _origin - _fwd * 1.3f + Vector3.up * 1.4f;
            inner.range = 4.5f;
            // neon spill: pink in the middle, cyan left, amber right
            var neon = new[] { new Color(0.1f, 0.9f, 1f), new Color(1f, 0.25f, 0.65f), new Color(1f, 0.75f, 0.15f) };
            for (int i = -1; i <= 1; i++)
            {
                var n = NewLight("Neon" + i, LightType.Point, neon[i + 1], 1.4f);
                n.transform.position = _origin + _right * (3.7f * i) + _fwd * 1.0f + Vector3.up * 2.9f;
                n.range = 4f;
            }
            // cool rim from the street side so characters pop from the dark
            var rim = NewLight("Rim", LightType.Directional, new Color(0.45f, 0.55f, 1f), 0.5f);
            rim.transform.rotation = Quaternion.LookRotation(-_fwd + Vector3.down * 0.3f + _right * 0.5f);
            rim.shadows = LightShadows.None;
        }

        Light NewLight(string n, LightType t, Color c, float intensity)
        {
            var go = new GameObject(n);
            go.transform.SetParent(transform, false);
            var l = go.AddComponent<Light>();
            l.type = t; l.color = c; l.intensity = intensity;
            l.renderMode = LightRenderMode.ForcePixel;
            return l;
        }

        void CameraRig(Camera cam)
        {
            _cam = cam;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = NightSky;
            cam.nearClipPlane = 0.1f; cam.farClipPlane = 60f;
            // portrait framing: low camera looking slightly up, characters in the upper-middle band
            _camBase = _origin + _fwd * 7.6f + Vector3.up * 1.0f;
            _lookBase = _origin + _fwd * 1.4f + Vector3.up * 0.15f;
            cam.fieldOfView = _fovBase;
            ApplyCam();
        }

        void LateUpdate()
        {
            if (!_cam) return;
            // slow breathing drift so the shot never feels frozen
            float t = Time.time;
            _drift = _right * Mathf.Sin(t * 0.21f) * 0.25f + Vector3.up * Mathf.Sin(t * 0.33f) * 0.06f;
            _fovKick = Mathf.Lerp(_fovKick, 0f, Time.deltaTime * 4f);
            _kickPos = Vector3.Lerp(_kickPos, Vector3.zero, Time.deltaTime * 3f);
            _kickLook = Vector3.Lerp(_kickLook, Vector3.zero, Time.deltaTime * 3f);
            ApplyCam();
        }

        Vector3 _drift, _kickPos, _kickLook;

        void ApplyCam()
        {
            _cam.transform.position = _camBase + _camOffset + _drift + _kickPos;
            _cam.transform.rotation = Quaternion.LookRotation(_lookBase + _lookOffset + _kickLook - _cam.transform.position);
            _cam.fieldOfView = _fovBase - _fovKick;
        }

        void Kick(Vector3 pos, Vector3 look, float fov)
        {
            _kickPos += pos; _kickLook += look; _fovKick += fov;
        }

        void MoveCamera(Vector3 offset, Vector3 lookOffset, float fovDelta, float dur)
        {
            if (_camMove != null) StopCoroutine(_camMove);
            _camMove = StartCoroutine(CamRoutine(offset, lookOffset, fovDelta, dur));
        }

        IEnumerator CamRoutine(Vector3 offset, Vector3 lookOffset, float fovDelta, float dur)
        {
            Vector3 o0 = _camOffset, l0 = _lookOffset;
            float f0 = _fovBase, f1 = 52f - fovDelta;
            for (float t = 0; t < dur; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0, 1, t / dur);
                _camOffset = Vector3.Lerp(o0, offset, k);
                _lookOffset = Vector3.Lerp(l0, lookOffset, k);
                _fovBase = Mathf.Lerp(f0, f1, k);
                yield return null;
            }
            _camOffset = offset; _lookOffset = lookOffset; _fovBase = f1;
        }

        IEnumerator RevealRoutine()
        {
            yield return new WaitForSeconds(0.5f);
            // dolly in toward the shutter
            MoveCamera(-_fwd * 3.6f + Vector3.up * 0.25f, -_fwd * 0.6f + Vector3.up * 0.45f, 6f, 1.6f);
            yield return new WaitForSeconds(0.4f);
            if (!_shutter) yield break;
            // roll the shutter up: shrink it while keeping its top edge fixed, with a rattle
            Vector3 s0 = _shutter.localScale;
            for (float t = 0; t < 1.1f; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0, 1, t / 1.1f);
                // scale whichever local axis is vertical (the model's up may have come in as Z)
                _shutter.localScale = VerticalScaled(s0, Mathf.Lerp(1f, 0.08f, k));
                var b = Bounds(_shutter);
                _shutter.position += Vector3.up * (_shutterTop - b.max.y) + _right * (Mathf.Sin(t * 70f) * 0.004f);
                yield return null;
            }
        }

        Vector3 VerticalScaled(Vector3 s0, float k)
        {
            // find which local axis points most along world up
            Vector3 up = _shutter.InverseTransformDirection(Vector3.up);
            up = new Vector3(Mathf.Abs(up.x), Mathf.Abs(up.y), Mathf.Abs(up.z));
            var s = s0;
            if (up.y >= up.x && up.y >= up.z) s.y *= k;
            else if (up.z >= up.x) s.z *= k;
            else s.x *= k;
            return s;
        }

        Actor SpawnActor(string key, float height, Vector3 pos, Vector3 faceDir)
        {
            var prefab = Resources.Load<GameObject>("Models/" + key + "_anim") ?? Resources.Load<GameObject>("Models/" + key);
            if (!prefab) { Debug.LogWarning("[SheruBhai] model missing: " + key); return null; }
            var holder = new GameObject("Actor_" + key);
            holder.transform.SetParent(transform, false);
            var model = Instantiate(prefab, holder.transform);
            // models are exported 1 unit tall, feet at 0, facing the street side (same convention as the street)
            var b = Bounds(model.transform);
            float s = b.size.y > 0.01f ? height / b.size.y : height;
            model.transform.localScale *= s;
            b = Bounds(model.transform);
            model.transform.position += new Vector3(holder.transform.position.x - b.center.x, -b.min.y, holder.transform.position.z - b.center.z);
            holder.transform.position = pos;
            faceDir.y = 0;
            // rigged FBX characters may come in with a different forward axis: read it from the feet
            Vector3 modelFwd = _fwd;
            var foot = FindDeep(model.transform, "DEF-foot.L"); var toe = FindDeep(model.transform, "DEF-toe.L");
            if (foot && toe)
            {
                var f = toe.position - foot.position; f.y = 0;
                if (f.sqrMagnitude > 1e-6f) modelFwd = f.normalized;
            }
            holder.transform.rotation = Quaternion.AngleAxis(Vector3.SignedAngle(modelFwd, faceDir.normalized, Vector3.up), Vector3.up);
            var actor = holder.AddComponent<Actor>();
            actor.Init(model.transform, faceDir.normalized);
            return actor;
        }

        static Transform FindDeep(Transform t, string name)
        {
            if (t.name == name || t.name.StartsWith(name)) return t;
            foreach (Transform c in t) { var r = FindDeep(c, name); if (r) return r; }
            return null;
        }

        static Bounds Bounds(Transform t)
        {
            var rs = t.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(t.position, Vector3.zero);
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }
    }
}
