using System.Collections;
using UnityEngine;

namespace Tsukikage
{
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager I;
        private AudioSource _a;
        private AudioSource _b;
        private AudioSource _se;
        private bool _useA = true;
        private string _current = "";
        private Settings _settings;
        private float _bgmScale = 1f;
        private Coroutine _fade;

        public string CurrentId { get { return _current; } }

        public static void Init(Transform parent)
        {
            var go = new GameObject("Audio");
            go.transform.SetParent(parent, false);
            I = go.AddComponent<AudioManager>();
            I._a = go.AddComponent<AudioSource>();
            I._b = go.AddComponent<AudioSource>();
            I._se = go.AddComponent<AudioSource>();
            I._a.loop = true; I._b.loop = true;
            I._a.playOnAwake = false; I._b.playOnAwake = false;
            I._settings = SaveSystem.LoadSettings();
        }

        public void ApplySettings(Settings s)
        {
            _settings = s;
            if (_a != null) _a.volume = s.bgmVolume * _bgmScale;
            if (_b != null) _b.volume = s.bgmVolume * _bgmScale;
        }

        public void PlayBGM(string id, float fade = 1.0f)
        {
            if (string.IsNullOrEmpty(id)) { StopBGM(fade); return; }
            // 少量剧本别名：缺失的配乐自动落到最接近的曲目
            if (id == "shrine") id = "sakura";
            else if (id == "ending") id = "sakura";
            if (_current == id) return;
            _current = id;
            var clip = Resources.Load<AudioClip>("Audio/" + id);
            if (clip == null)
            {
                // 缺失素材时安静跳过
                if (_fade != null) StopCoroutine(_fade);
                _a.Stop(); _b.Stop();
                return;
            }
            var next = _useA ? _b : _a;
            var prev = _useA ? _a : _b;
            _useA = !_useA;
            next.clip = clip;
            next.volume = 0f;
            next.Play();
            if (_fade != null) StopCoroutine(_fade);
            _fade = StartCoroutine(Fade(prev, next, fade));
        }

        private IEnumerator Fade(AudioSource prev, AudioSource next, float dur)
        {
            float t = 0;
            float pv = prev != null ? prev.volume : 0f;
            float target = _settings.bgmVolume * _bgmScale;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / dur);
                if (prev != null) prev.volume = Mathf.Lerp(pv, 0f, k);
                if (next != null) next.volume = Mathf.Lerp(0f, target, k);
                yield return null;
            }
            if (prev != null) prev.Stop();
            if (next != null) next.volume = target;
        }

        public void StopBGM(float fade = 0.6f)
        {
            _current = "";
            if (_fade != null) StopCoroutine(_fade);
            _fade = StartCoroutine(FadeAll(fade));
        }

        private IEnumerator FadeAll(float dur)
        {
            float t = 0;
            float va = _a.volume, vb = _b.volume;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / dur);
                _a.volume = Mathf.Lerp(va, 0, k);
                _b.volume = Mathf.Lerp(vb, 0, k);
                yield return null;
            }
            _a.Stop(); _b.Stop();
        }

        public void DuckBGM(float scale, float dur = 0.4f)
        {
            _bgmScale = scale;
            if (_a != null) _a.volume = _settings.bgmVolume * scale;
            if (_b != null) _b.volume = _settings.bgmVolume * scale;
        }

        public void PlaySE(string id, float vol = 1f)
        {
            var clip = Resources.Load<AudioClip>("Audio/" + id);
            if (clip == null) return;
            _se.PlayOneShot(clip, _settings.seVolume * vol);
        }
    }
}
