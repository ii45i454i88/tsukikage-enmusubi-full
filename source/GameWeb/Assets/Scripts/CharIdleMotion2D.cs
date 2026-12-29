using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Tsukikage
{
    /// <summary>
    /// 2D 立绘的程序化待机动作：呼吸浮动、轻微摇摆/缩放、说话时微微前倾，以及眨眼。
    /// 由 GameScreen 挂在左/中/右三个立绘 Image 上，3D 舞台开启时这些 Image 本身不可见。
    /// </summary>
    public class CharIdleMotion2D : MonoBehaviour
    {
        public float Phase;
        public bool Speaking;

        private RectTransform _rt;
        private Image _image;
        private Vector2 _basePos;
        private float _amplitude = 1f;
        private float _speed = 1f;
        private bool _ready;

        private Sprite _normal;
        private Sprite _blink;
        private float _nextBlink;
        private bool _blinking;

        // 剧本里偶尔会写 emo = "blink"。那是“眨一下眼”的意思，
        // 但立绘只有一个静态闭眼图，直接切过去就会一直闭到下一句台词。
        // 这里统一处理成一次性眨眼：显示闭眼 0.14 秒后自动回到常态图。
        private const float BlinkHold = 0.14f;
        private const float BlinkMinGap = 20f;
        private const float BlinkMaxGap = 30f;

        private void Awake()
        {
            _image = GetComponent<Image>();
        }

        public void Bind()
        {
            if (_ready) return;
            _rt = (RectTransform)transform;
            if (_image == null) _image = GetComponent<Image>();
            _basePos = _rt.anchoredPosition;
            Phase = Random.value * 6.283f;
            // 首次眨眼稍早，让玩家很快看到立绘是“活的”；之后按 20–30 秒的自然间隔。
            _nextBlink = Time.unscaledTime + Random.Range(6f, 10f);
            _ready = true;
        }

        /// <summary>切换立绘时更新眨眼用的开/闭眼图；没有 blink 图时传 null 即可。</summary>
        public void SetSprites(Sprite normal, Sprite blink)
        {
            _normal = normal;
            _blink = blink;
            if (_image == null) _image = GetComponent<Image>();
            // 换图时如果正卡在闭眼帧，立刻恢复，避免新立绘一上来就是闭眼。
            if (!_blinking && _normal != null && _image != null && _image.sprite != _normal
                && (_blink == null || _image.sprite == _blink))
                _image.sprite = _normal;
        }

        /// <summary>立刻眨一次眼（用于剧本里的 blink 表情）。没有闭眼图时静默跳过。</summary>
        public void PlayBlinkOnce()
        {
            if (!_ready || _blinking) return;
            if (_blink == null || _normal == null || _image == null) return;
            StartCoroutine(BlinkRoutine(true));
        }

        public void SetMood(string emo)
        {
            switch (emo)
            {
                case "smile":
                case "happy": _amplitude = 1.35f; _speed = 1.15f; break;
                case "shy": _amplitude = 0.75f; _speed = 0.85f; break;
                case "sad": _amplitude = 0.6f; _speed = 0.72f; break;
                case "surprise": _amplitude = 1.5f; _speed = 1.3f; break;
                default: _amplitude = 1f; _speed = 1f; break;
            }
        }

        private void LateUpdate()
        {
            if (!_ready || _rt == null) return;
            float t = Time.unscaledTime * _speed + Phase;
            float breathe = Mathf.Sin(t * 1.55f);
            float sway = Mathf.Sin(t * 0.55f + 0.9f);
            float bob = breathe * 4.6f * _amplitude;
            float drift = sway * 1.6f * _amplitude;
            // 说话时加一点轻微的点头律动，静止时完全不动。
            if (Speaking) bob += Mathf.Sin(t * 5.6f) * 1.6f;
            _rt.anchoredPosition = _basePos + new Vector2(drift, bob);
            float scale = 1f + breathe * 0.004f * _amplitude + (Speaking ? 0.006f : 0f);
            _rt.localScale = new Vector3(scale, scale, 1f);
            _rt.localRotation = Quaternion.Euler(0f, 0f, sway * 0.55f * _amplitude);

            // 自然眨眼：20–30 秒一次，只在有闭眼图、且没在播眨眼时触发。
            if (!_blinking && _blink != null && _normal != null && Time.unscaledTime >= _nextBlink)
            {
                StartCoroutine(BlinkRoutine(false));
            }
        }

        private IEnumerator BlinkRoutine(bool forced)
        {
            _blinking = true;
            if (!forced) _nextBlink = Time.unscaledTime + Random.Range(BlinkMinGap, BlinkMaxGap);
            if (_image == null || _blink == null || _normal == null || _image.sprite != _normal)
            {
                _blinking = false;
                yield break;
            }
            _image.sprite = _blink;
            yield return new WaitForSecondsRealtime(BlinkHold);
            if (_image.sprite == _blink) _image.sprite = _normal;
            _blinking = false;
        }
    }
}
