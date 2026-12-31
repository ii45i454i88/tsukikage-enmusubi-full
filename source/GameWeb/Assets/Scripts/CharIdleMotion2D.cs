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
        private string _action = "";
        private float _actionT, _actionDur = 0.6f;
        private string _moodName = "normal";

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
            _moodName = emo ?? "normal";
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

        /// <summary>V5：每句话按情绪/台词触发的短动作（弹跳、惊讶跳、摇头、点头、跺脚、歪头等）。</summary>
        public void PlayAction(string act)
        {
            _action = string.IsNullOrEmpty(act) ? "" : act;
            _actionT = 0f;
            switch (_action)
            {
                case "jump": _actionDur = 0.5f; break;
                case "bounce": _actionDur = 0.62f; break;
                case "shake": _actionDur = 0.55f; break;
                case "nod": _actionDur = 0.5f; break;
                case "stomp": _actionDur = 0.5f; break;
                case "tilt": _actionDur = 0.8f; break;
                case "shiver": _actionDur = 0.9f; break;
                default: _actionDur = 0.45f; break;
            }
        }

        public static string InferAction(string text, string mood)
        {
            string t = text ?? "";
            if (t.Contains("笑") || t.Contains("哈哈") || t.Contains("嘻嘻") || t.Contains("太好了") || t.Contains("开心")) return "bounce";
            if (t.Contains("！") || t.Contains("诶") || t.Contains("居然") || t.Contains("竟然") || t.Contains("真的吗")) return mood == "angry" ? "stomp" : "jump";
            if (t.Contains("摇头") || t.Contains("不是") || t.Contains("不要") || t.Contains("不行")) return "shake";
            if (t.Contains("点头") || t.Contains("嗯") || t.Contains("好")) return "nod";
            if (t.Contains("脸红") || t.Contains("害羞") || t.Contains("别开")) return "tilt";
            if (t.Contains("对不起") || t.Contains("呜") || t.Contains("眼泪") || t.Contains("哭")) return "shiver";
            switch (mood)
            {
                case "shy": return "tilt";
                case "sad": return "shiver";
                case "angry": return "stomp";
                case "surprise": return "jump";
                case "smile": return "bounce";
                default: return "nod";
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
            float rot = sway * 0.55f * _amplitude;
            float scale = 1f + breathe * 0.004f * _amplitude + (Speaking ? 0.006f : 0f);
            // V5：情绪基础姿态（害羞歪头、难过低头、生气轻颤）
            if (_moodName == "shy") { rot -= 3.2f; scale *= 0.985f; }
            else if (_moodName == "sad") { bob -= 5f; rot += 1.5f; }
            else if (_moodName == "angry") { drift += Mathf.Sin(t * 26f) * 1.2f; }
            else if (_moodName == "surprise") { scale *= 1.03f; }
            // V5：逐句触发的短动作
            if (!string.IsNullOrEmpty(_action))
            {
                _actionT += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(_actionT / _actionDur);
                if (k >= 1f) { _action = ""; }
                else
                {
                    float e = Mathf.Sin(k * Mathf.PI);
                    switch (_action)
                    {
                        case "jump": bob += Mathf.Sin(k * Mathf.PI) * 26f; scale += e * 0.04f; break;
                        case "bounce": bob -= Mathf.Abs(Mathf.Sin(k * Mathf.PI * 2f)) * 9f; break;
                        case "shake": drift += Mathf.Sin(k * Mathf.PI * 6f) * 9f * (1f - k); rot += Mathf.Sin(k * Mathf.PI * 6f) * 1.8f * (1f - k); break;
                        case "nod": bob -= Mathf.Sin(k * Mathf.PI * 2f) * 5f; break;
                        case "stomp": bob += Mathf.Sin(k * Mathf.PI * 4f) * 4f; scale += e * 0.03f; break;
                        case "tilt": rot += Mathf.Sin(k * Mathf.PI) * 6f; drift += e * 4f; break;
                        case "shiver": drift += Mathf.Sin(k * Mathf.PI * 18f) * 2.2f * e; bob += e * 3f; break;
                        default: bob += e * 4f; break;
                    }
                }
            }
            _rt.anchoredPosition = _basePos + new Vector2(drift, bob);
            _rt.localScale = new Vector3(scale, scale, 1f);
            _rt.localRotation = Quaternion.Euler(0f, 0f, rot);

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
