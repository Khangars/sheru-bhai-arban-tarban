using System.Collections;
using UnityEngine;

namespace SheruBhai.Stage
{
    /// <summary>
    /// Procedural acting for an unrigged character model: idle breathing plus short reactions
    /// (lunge, flinch, roar, cower, anger shake, celebrate, slump). These are placeholders
    /// until Mixamo clips are in; the call sites stay the same.
    /// </summary>
    public class Actor : MonoBehaviour
    {
        Transform _model;
        Vector3 _face, _leanAxis, _pos0, _scale0;
        Quaternion _rot0;

        // layered offsets, each eased back to zero
        Vector3 _offPos;
        float _lean, _yaw, _squash, _shake;
        float _breathPhase;
        Coroutine _act;
        Animation _anim;   // legacy clips from the auto-rigged FBX (null for static models)
        Coroutine _back;

        public void Init(Transform model, Vector3 face)
        {
            _model = model;
            _face = face;
            _leanAxis = Vector3.Cross(Vector3.up, face).normalized;
            _pos0 = model.localPosition;
            _rot0 = model.localRotation;
            _scale0 = model.localScale;
            _breathPhase = Random.value * 10f;
            _anim = model.GetComponentInChildren<Animation>();
            if (_anim)
            {
                _anim.playAutomatically = false;
                _anim.cullingType = AnimationCullingType.AlwaysAnimate;
                Clip("Idle_Loop", 0f);
            }
        }

        AnimationState Find(string key)
        {
            if (!_anim) return null;
            foreach (AnimationState st in _anim)
                if (st.name == key || st.name.EndsWith("|" + key) || st.name.EndsWith(key)) return st;
            return null;
        }

        /// <summary>Play a named clip; one-shots fall back to idle when done.</summary>
        bool Clip(string key, float fade = 0.15f, string then = "Idle_Loop")
        {
            var st = Find(key);
            if (st == null) return false;
            if (fade <= 0) _anim.Play(st.name); else _anim.CrossFade(st.name, fade);
            if (_back != null) StopCoroutine(_back);
            if (st.wrapMode != WrapMode.Loop && then != null)
                _back = StartCoroutine(BackTo(then, st.length - fade));
            return true;
        }

        IEnumerator BackTo(string key, float after)
        {
            yield return new WaitForSeconds(Mathf.Max(0.1f, after));
            var st = Find(key);
            if (st != null) _anim.CrossFade(st.name, 0.25f);
        }

        void LateUpdate()
        {
            if (!_model) return;
            float t = Time.time + _breathPhase;
            bool animated = _anim;
            float breath = animated ? 0 : Mathf.Sin(t * 2.1f) * 0.012f;
            float sway = animated ? 0 : Mathf.Sin(t * 0.9f) * 1.2f;

            Vector3 shake = _shake > 0 ? Random.insideUnitSphere * _shake * 0.03f : Vector3.zero;
            shake.y = 0;
            _model.localPosition = _pos0 + transform.InverseTransformVector(_offPos + shake);

            Vector3 axisLocal = transform.InverseTransformDirection(_leanAxis);
            _model.localRotation = Quaternion.AngleAxis(_yaw + sway, Vector3.up) * Quaternion.AngleAxis(_lean, axisLocal) * _rot0;

            float sq = animated ? _squash * 0.3f : _squash;
            _model.localScale = new Vector3(_scale0.x * (1 - sq * 0.5f), _scale0.y * (1 + breath + sq), _scale0.z * (1 - sq * 0.5f));

            float k = Time.deltaTime * 5f;
            _offPos = Vector3.Lerp(_offPos, Vector3.zero, k * 0.8f);
            _lean = Mathf.Lerp(_lean, 0, k * 0.8f);
            _yaw = Mathf.Lerp(_yaw, 0, k * 0.5f);
            _squash = Mathf.Lerp(_squash, 0, k);
            _shake = Mathf.Max(0, _shake - Time.deltaTime * 2f);
        }

        void Play(IEnumerator r)
        {
            if (_act != null) StopCoroutine(_act);
            _act = StartCoroutine(r);
        }

        /// <summary>Walk in from the side.</summary>
        public void Enter(Vector3 fromSide) => Play(EnterRoutine(fromSide));

        IEnumerator EnterRoutine(Vector3 fromSide)
        {
            Clip("Walk_Formal_Loop", 0.05f);
            Vector3 end = transform.position, start = end + fromSide * 3.5f;
            for (float t = 0; t < 0.9f; t += Time.deltaTime)
            {
                float k = 1 - Mathf.Pow(1 - t / 0.9f, 3);
                transform.position = Vector3.Lerp(start, end, k);
                _offPos = Vector3.up * Mathf.Abs(Mathf.Sin(t * 14f)) * 0.06f;
                yield return null;
            }
            transform.position = end;
            _squash = -0.08f;
            Clip("Idle_Loop", 0.3f);
        }

        public void Lunge() { _offPos += _face * 0.25f; _lean += 9f; _squash += 0.05f; Clip("Spell_Simple_Shoot", 0.1f); }
        public void Flinch(float amt) { _offPos -= _face * 0.1f * amt; _lean -= 6f * amt; if (amt > 0.5f) Clip("Hit_Chest", 0.1f); }
        public void Talk() { _squash += 0.04f; _yaw += Random.Range(-6f, 6f); Clip("Idle_Talking_Loop", 0.2f); if (_anim) { if (_back != null) StopCoroutine(_back); _back = StartCoroutine(BackTo("Idle_Loop", 2.2f)); } }
        public void Roar() { Clip("Punch_Cross", 0.08f); Play(RoarRoutine()); }
        public void Angry() { _shake = 1f; _lean += 7f; _squash += 0.06f; Clip("Punch_Cross", 0.1f); }
        public void Cower() { Clip("Hit_Head", 0.08f); Play(CowerRoutine()); }
        public void Celebrate() { if (Clip("Dance_Loop", 0.15f)) return; Play(CelebrateRoutine()); }
        public void Slump() { Clip("Death01", 0.2f, null); Play(SlumpRoutine()); }

        IEnumerator RoarRoutine()
        {
            _squash -= 0.06f; _lean -= 5f;
            yield return new WaitForSeconds(0.12f);
            for (float t = 0; t < 0.5f; t += Time.deltaTime)
            {
                _squash = 0.12f; _lean = 14f; _offPos = _face * 0.3f; _shake = 0.6f;
                yield return null;
            }
        }

        IEnumerator CowerRoutine()
        {
            for (float t = 0; t < 1.2f; t += Time.deltaTime)
            {
                _lean = -15f; _squash = -0.12f; _offPos = -_face * 0.35f; _shake = 0.5f;
                yield return null;
            }
        }

        IEnumerator CelebrateRoutine()
        {
            for (int i = 0; i < 3; i++)
            {
                _squash = -0.1f;
                yield return new WaitForSeconds(0.08f);
                for (float t = 0; t < 0.32f; t += Time.deltaTime)
                {
                    float h = Mathf.Sin(t / 0.32f * Mathf.PI);
                    _offPos = Vector3.up * h * 0.35f; _squash = 0.08f * h; _yaw = i == 1 ? 360f * (t / 0.32f) : 0;
                    yield return null;
                }
                _yaw = 0;
            }
        }

        IEnumerator SlumpRoutine()
        {
            for (float t = 0; t < 2.5f; t += Time.deltaTime)
            {
                _lean = 12f; _squash = -0.1f; _yaw = Mathf.Lerp(0, 25f, Mathf.Min(1, t * 2));
                yield return null;
            }
        }
    }
}
