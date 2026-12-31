using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Tsukikage
{
    /// <summary>标题画面。</summary>
    public class TitleScreen
    {
        private GameObject _root;
        private CanvasGroup _cg;
        private List<RectTransform> _petals = new List<RectTransform>();
        private List<float> _petalSpeed = new List<float>();
        private List<float> _petalSway = new List<float>();
        private RectTransform _menu;
        private GameObject _miniBtn;
        private GameObject _miniHint;

        public TitleScreen(RectTransform parent)
        {
            _root = new GameObject("Title");
            var rt = (RectTransform)_root.AddComponent(typeof(RectTransform));
            rt.SetParent(parent, false);
            UIUtil.Stretch(rt);
            _cg = _root.AddComponent<CanvasGroup>();

            // 背景
            var bgSprite = LoadBg("title");
            if (bgSprite == null) bgSprite = LoadBg("gate");
            var bg = UIUtil.Img(rt, bgSprite, Color.white, "bg");
            UIUtil.Stretch((RectTransform)bg.transform);
            bg.preserveAspect = false;

            // 暗色滤镜（左侧更深，便于放标题）
            var veil = UIUtil.Img(rt, UIUtil.Gradient(new Color(0.02f, 0.03f, 0.06f, 0.25f), new Color(0.02f, 0.03f, 0.06f, 0.65f)), Color.white, "veil");
            UIUtil.Stretch((RectTransform)veil.transform);
            var left = UIUtil.Img(rt, UIUtil.GradientH(new Color(0.02f, 0.03f, 0.06f, 0.78f), new Color(0.02f, 0.03f, 0.06f, 0f)), Color.white, "left");
            var lrt = (RectTransform)left.transform;
            lrt.anchorMin = new Vector2(0, 0);
            lrt.anchorMax = new Vector2(0.68f, 1);
            lrt.offsetMin = Vector2.zero;
            lrt.offsetMax = Vector2.zero;

            // 樱花
            var petalSprite = UIUtil.Heart(new Color(1f, 0.82f, 0.88f, 0.85f));
            for (int i = 0; i < 26; i++)
            {
                var p = UIUtil.Img(rt, petalSprite, new Color(1, 1, 1, Random.Range(0.25f, 0.7f)), "petal");
                var prt = (RectTransform)p.transform;
                float size = Random.Range(8f, 18f);
                prt.sizeDelta = new Vector2(size, size);
                prt.anchorMin = prt.anchorMax = new Vector2(Random.value, Random.value);
                prt.anchoredPosition = Vector2.zero;
                prt.localRotation = Quaternion.Euler(0, 0, Random.Range(0, 360));
                _petals.Add(prt);
                _petalSpeed.Add(Random.Range(18f, 46f));
                _petalSway.Add(Random.Range(0.4f, 1.4f));
            }

            // 标题
            var titleRt = UIUtil.Rect(rt, "titlebox");
            UIUtil.Place(titleRt, new Vector2(0.05f, 0.70f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(760, 260));
            var t1 = UIUtil.Label(titleRt, "月影缘结", 108, new Color(1f, 0.97f, 0.94f), TextAnchor.UpperLeft, true);
            UIUtil.Place((RectTransform)t1.transform, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(800, 140));
            var t2 = UIUtil.Label(titleRt, "つきかげ えんむすび", 30, new Color(0.95f, 0.82f, 0.6f), TextAnchor.UpperLeft, false);
            UIUtil.Place((RectTransform)t2.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(6, -140), new Vector2(800, 44));
            var t3 = UIUtil.Label(titleRt, "—— 在樱花与潮声之间，系起一段不会被忘记的缘 ——", 24,
                new Color(1f, 1f, 1f, 0.78f), TextAnchor.UpperLeft, false);
            UIUtil.Place((RectTransform)t3.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(8, -190), new Vector2(900, 40));

            // 菜单
            var menuRt = UIUtil.Rect(rt, "menu");
            _menu = menuRt;
            UIUtil.Place(menuRt, new Vector2(0.06f, 0.27f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(430, 560));
            var vlg = menuRt.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 12;
            vlg.childAlignment = TextAnchor.UpperLeft;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = false;
            vlg.childForceExpandHeight = false;

            MakeBtn(rt, "DLC · 白夜花", new Color(0.62f, 0.32f, 0.52f, 0.98f), () => GameApp.I.StartDlc(), 64, 620);
            MakeBtn(rt, "开始游戏 · 原篇", new Color(0.86f, 0.42f, 0.52f, 0.96f), () => GameApp.I.StartNewGame(), 60, 548);
            MakeBtn(rt, "继续游戏", new Color(0.10f, 0.12f, 0.18f, 0.72f), () => GameApp.I.ContinueGame(), 60, 480);
            MakeBtn(rt, "读取存档", new Color(0.10f, 0.12f, 0.18f, 0.72f), () => Menus.OpenSaveLoad(false), 60, 412);
            MakeBtn(rt, "角色自定义", new Color(0.38f, 0.24f, 0.32f, 0.82f), () => Menus.OpenCustomize(), 60, 344);
            MakeBtn(rt, "结局图鉴", new Color(0.10f, 0.12f, 0.18f, 0.72f), () => Menus.OpenGallery(), 60, 276);
            MakeBtn(rt, "设置", new Color(0.10f, 0.12f, 0.18f, 0.72f), () => Menus.OpenSettings(), 60, 208);
            MakeBtn(rt, "退出", new Color(0.10f, 0.12f, 0.18f, 0.72f), () => QuitGame(), 60, 140);

            // 底部信息
            var foot = UIUtil.Label(rt, "Ver " + Application.version + "  ·  原篇 / DLC《白夜花》/ 独立故事线  ·  小游戏  ·  2D 立绘 / 3D 角色 / 多端语音", 19,
                new Color(1, 1, 1, 0.55f), TextAnchor.LowerRight);
            UIUtil.Place((RectTransform)foot.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-40, 24), new Vector2(1250, 30));
        }

        private void MakeBtn(RectTransform parent, string text, Color color, System.Action act, float h, float yTop)
        {
            var btn = UIUtil.Btn(parent, text, new Vector2(360, h), color, Color.white, 32, act);
            UIUtil.Place((RectTransform)btn.transform, new Vector2(0, 0), new Vector2(0, 1), new Vector2(115, yTop), new Vector2(360, h));
            var le = btn.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = 360;
            le.preferredHeight = h;
        }

        private Sprite LoadBg(string id)
        {
            var tex = Resources.Load<Texture2D>("BG/" + id);
            if (tex == null) return null;
            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        }

        private void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#elif UNITY_WEBGL
            // 网页版无法用脚本关闭标签页（浏览器安全限制），给出明确提示而不是点了没反应。
            if (GameApp.I != null) GameApp.I.Toast("网页版：直接关闭浏览器标签页即可退出游戏");
#else
            Application.Quit();
#endif
        }

        /// <summary>V5.0.0：完成任意一个结局后，标题界面出现「小游戏」入口。</summary>
        private void RefreshMiniButton()
        {
            bool on = MiniGames.IsUnlocked;
            if (on && _miniBtn == null)
            {
                var rt = (RectTransform)_root.transform;
                var btn = UIUtil.Btn(rt, "小游戏 · 和她们一起玩", new Vector2(380, 60), new Color(0.22f, 0.44f, 0.46f, 0.96f), Color.white, 28, () => MiniGames.Open(), "miniBtn");
                UIUtil.Place((RectTransform)btn.transform, new Vector2(0, 0), new Vector2(0, 1), new Vector2(520, 620), new Vector2(380, 60));
                _miniBtn = btn.gameObject;
                var hint = UIUtil.Label(rt, "已达成结局 · 写作业 / 翻牌 / 猜拳 / 接面包", 19, new Color(1, 1, 1, 0.62f), TextAnchor.MiddleLeft, false, "miniHint");
                UIUtil.Place((RectTransform)hint.transform, new Vector2(0, 0), new Vector2(0, 1), new Vector2(526, 590), new Vector2(520, 26));
                _miniHint = hint.gameObject;
            }
            else if (!on && _miniBtn != null)
            {
                UnityEngine.Object.Destroy(_miniBtn); _miniBtn = null;
                if (_miniHint != null) { UnityEngine.Object.Destroy(_miniHint); _miniHint = null; }
            }
        }

        public void Show()
        {
            RefreshMiniButton();
            _root.SetActive(true);
            GameApp.I.StartCoroutine(FadeIn());
            GameApp.I.StartCoroutine(Petals());
            GameApp.I.StartCoroutine(InputGuard());
            AudioManager.I.PlayBGM("title", 1.2f);
        }

        /// <summary>启动瞬间吃掉一次误触，避免窗口获得焦点时的点击直接进入游戏。</summary>
        private IEnumerator InputGuard()
        {
            var guard = UIUtil.Rect(_root.transform, "inputGuard");
            UIUtil.Stretch(guard);
            var img = guard.gameObject.AddComponent<Image>();
            img.color = new Color(0, 0, 0, 0);
            img.raycastTarget = true;
            guard.SetAsLastSibling();
            yield return new WaitForSecondsRealtime(0.55f);
            if (guard != null) UnityEngine.Object.Destroy(guard.gameObject);
        }

        public void Hide()
        {
            _root.SetActive(false);
        }

        private IEnumerator FadeIn()
        {
            float t = 0;
            while (t < 0.8f)
            {
                t += Time.unscaledDeltaTime;
                _cg.alpha = Mathf.Clamp01(t / 0.8f);
                yield return null;
            }
            _cg.alpha = 1;
        }

        private IEnumerator Petals()
        {
            while (_root != null && _root.activeInHierarchy)
            {
                float dt = Time.unscaledDeltaTime;
                for (int i = 0; i < _petals.Count; i++)
                {
                    var p = _petals[i];
                    if (p == null) continue;
                    p.anchoredPosition += new Vector2(Mathf.Sin(Time.time * _petalSway[i] + i) * 12f * dt, -_petalSpeed[i] * dt);
                    p.Rotate(0, 0, 20f * dt * (i % 2 == 0 ? 1 : -1));
                    var ap = p.anchorMin;
                    if (ap.y < -0.08f) { p.anchorMin = p.anchorMax = new Vector2(Random.value, 1.06f); p.anchoredPosition = Vector2.zero; }
                    else { p.anchorMin = p.anchorMax = new Vector2(ap.x, ap.y - _petalSpeed[i] * dt / 1080f); }
                }
                yield return null;
            }
        }
    }
}

