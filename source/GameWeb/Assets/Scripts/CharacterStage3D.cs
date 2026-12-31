using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Tsukikage
{
    /// <summary>
    /// 独立的 3D 角色舞台：专用正交相机渲染到 RenderTexture，再由 UI RawImage 叠在背景上。
    /// 角色支持内置 PMX、自定义 PMX/GLB/VRM/OBJ，动作由 CharacterRig 每帧连续驱动。
    /// </summary>
    public class CharacterStage3D : MonoBehaviour
    {
        private const int Layer = 0; // TEMP DEBUG：验证层掩码
        private RawImage _image;
        private Camera _camera;
        private RenderTexture _rt;
        private GameObject _world;
        private Transform _anchorL, _anchorR, _anchorC;
        private ModelInstance3D _modelA, _modelB;
        private string _who = "";
        private string _pos = "c";
        private string _emo = "normal";
        private string _speaker = "";
        private string _text = "";
        private bool _visible = true;
        private bool _built;

        public string LastDiagnostics { get; private set; }

        public bool Available { get { return _modelA != null || _modelB != null; } }

        public void Initialize(RawImage image)
        {
            _image = image;
            _image.raycastTarget = false;
            _image.color = Color.white;
            // 独立 Canvas 负责“背景之上、对话框之下”的层级：背景 Canvas 为 -10/-9，
            // 3D 舞台为 5，主 UI Canvas 为 10。这样角色不会盖住对话框文字。
            var canvas = _image.gameObject.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = 5;
            var cr = _image.GetComponent<CanvasRenderer>();
            if (cr != null) { cr.cullTransparentMesh = false; cr.SetAlpha(1f); }
            var uiShader = Resources.Load<Shader>("Shaders/StageUI");
            if (uiShader != null) _image.material = new Material(uiShader);
            Debug.Log("[3D] stage ui shader=" + (uiShader != null ? uiShader.name : "NULL"));
            BuildWorld();
            _built = true;
        }

        private void BuildWorld()
        {
            _world = new GameObject("3D_Stage_World");
            _world.layer = Layer;
            _world.transform.position = Vector3.zero;

            var camGo = new GameObject("3D_Stage_Camera");
            camGo.transform.SetParent(_world.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 0.92f, -3.2f);
            camGo.transform.localRotation = Quaternion.identity;
            _camera = camGo.AddComponent<Camera>();
            _camera.orthographic = true;
            _camera.orthographicSize = 1.06f;
            _camera.nearClipPlane = 0.05f;
            _camera.farClipPlane = 20f;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = new Color(0f, 0f, 0f, 0f);
            _camera.cullingMask = -1; // TEMP DEBUG：验证层掩码
            _camera.allowHDR = false;
            _camera.allowMSAA = true;
            _camera.useOcclusionCulling = false;
            _camera.depth = -50;

            // V5：桌面端 1920×1080、移动端 1600×900，抗锯齿读取设置（默认 4x）。
            int rtW = Application.isMobilePlatform ? 1600 : 1920;
            int rtH = Application.isMobilePlatform ? 900 : 1080;
            _rt = new RenderTexture(rtW, rtH, 24, RenderTextureFormat.ARGB32);
            _rt.name = "3D_CharacterRT";
            _rt.antiAliasing = CurrentAntiAlias();
            _rt.filterMode = FilterMode.Bilinear;
            _rt.Create();
            _camera.targetTexture = _rt;
            if (_image != null) { _image.texture = _rt; _image.rectTransform.localScale = Vector3.one; }
            Debug.Log("[3D] raw rect=" + (_image != null ? _image.rectTransform.rect.ToString() : "null")
                + " color=" + (_image != null ? _image.color.ToString() : "null")
                + " enabled=" + (_image != null && _image.enabled)
                + " tex=" + (_image != null && _image.texture != null ? _image.texture.GetType().Name : "null")
                + " mat=" + (_image != null && _image.material != null && _image.material.shader != null ? _image.material.shader.name : "null"));

            var keyGo = new GameObject("3D_KeyLight");
            keyGo.transform.SetParent(_world.transform, false);
            var key = keyGo.AddComponent<Light>();
            key.type = LightType.Directional;
            key.color = new Color(1f, 0.97f, 0.93f);
            key.intensity = 1.05f;
            keyGo.transform.rotation = Quaternion.Euler(18f, -28f, 0f);

            var fillGo = new GameObject("3D_FillLight");
            fillGo.transform.SetParent(_world.transform, false);
            var fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.color = new Color(0.72f, 0.80f, 1f);
            fill.intensity = 0.55f;
            fillGo.transform.rotation = Quaternion.Euler(25f, 145f, 0f);

            // 正面补光：从镜头方向轻打，保证脸部即使在暗背景里也不会灰掉。
            var frontGo = new GameObject("3D_FrontLight");
            frontGo.transform.SetParent(_world.transform, false);
            var front = frontGo.AddComponent<Light>();
            front.type = LightType.Directional;
            front.color = new Color(1f, 0.95f, 0.92f);
            front.intensity = 0.22f;
            frontGo.transform.rotation = Quaternion.Euler(6f, 0f, 0f);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.57f, 0.62f);

            Debug.Log("[3D] stageSibling=" + (_image != null ? _image.transform.GetSiblingIndex() : -1) + " rootChildren=" + (_image != null ? _image.transform.parent.childCount : -1));
            Debug.Log("[3D] BuildWorld cam=" + (_camera != null) + " enabled=" + (_camera != null && _camera.enabled)
                + " rt=" + (_rt != null && _rt.IsCreated()) + " worldLayer=" + _world.layer + " cull=" + (_camera != null ? _camera.cullingMask : 0));
            _anchorL = NewAnchor("Anchor_L", new Vector3(-0.58f, 0f, 0f));
            _anchorR = NewAnchor("Anchor_R", new Vector3(0.58f, 0f, 0f));
            _anchorC = NewAnchor("Anchor_C", Vector3.zero);
        }

        private void LateUpdate()
        {
            if (_camera != null && _camera.targetTexture != null && _world != null && _world.activeInHierarchy)
            {
                _camera.Render();
                if (Time.frameCount % 300 == 0)
                {
                    Debug.Log("[3D] frame raw=" + (_image != null && _image.enabled) + " tex=" + (_image != null && _image.texture != null)
                        + " cam=" + _camera.enabled + " world=" + _world.activeSelf + " models=" + (_modelA != null) + "/" + (_modelB != null)
                        + " actionA=" + (_modelA != null && _modelA.rig != null ? _modelA.rig.Action : "-")
                        + " actionB=" + (_modelB != null && _modelB.rig != null ? _modelB.rig.Action : "-"));
                }
            }
        }

        private Transform NewAnchor(string name, Vector3 pos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_world.transform, false);
            go.transform.localPosition = pos;
            go.layer = Layer;
            return go.transform;
        }

        public void ShowChars(string who, string pos, string emo)
        {
            ShowChars(who, pos, emo, "", "");
        }

        public void ShowChars(string who, string pos, string emo, string speaker, string text)
        {
            _who = who ?? "";
            _pos = string.IsNullOrEmpty(pos) ? "c" : pos;
            _emo = string.IsNullOrEmpty(emo) ? "normal" : emo;
            _speaker = speaker ?? "";
            _text = text ?? "";
            if (!_built) return;
            if (string.IsNullOrEmpty(_who)) { Clear(); return; }

            var targets = _who.Split(',');
            bool showA = false, showB = false;
            foreach (var raw in targets)
            {
                string w = raw.Trim();
                if (w == "sui") showA = true;
                else if (w == "shio") showB = true;
            }
            // 剧情里出现无法映射的角色时，不让 3D 舞台吞掉画面。
            if (!showA && !showB) { Clear(); return; }

            bool both = showA && showB;
            float oneX = _pos == "l" || _pos == "lc" ? -0.58f : _pos == "r" || _pos == "rc" ? 0.58f : 0f;
            _anchorL.localPosition = new Vector3(both ? -0.58f : oneX, 0f, 0f);
            _anchorR.localPosition = new Vector3(both ? 0.58f : oneX, 0f, 0f);

            if (showA)
            {
                var m = EnsureModel("sui");
                if (m != null)
                {
                    m.root.SetActive(true);
                    ApplyPerformance(m, "sui");
                }
            }
            if (_modelA != null) _modelA.root.SetActive(showA);
            if (_modelB != null) _modelB.root.SetActive(showB);
            LogModelState("A", _modelA); LogModelState("B", _modelB);

            if (showB)
            {
                var m = EnsureModel("shio");
                if (m != null)
                {
                    m.root.SetActive(true);
                    ApplyPerformance(m, "shio");
                }
            }
            if (_modelB != null) _modelB.root.SetActive(showB);
            UpdateInteractionAnchors(both);
        }

        /// <summary>
        /// 双人同屏时，拥抱/牵手/比心/靠近/鼓掌这类互动动作会让两人自然靠近；
        /// 普通对话保持原来的社交距离，避免模型互相穿插。
        /// </summary>
        private void UpdateInteractionAnchors(bool both)
        {
            if (!both) return;
            bool close = IsCloseAction(_modelA) || IsCloseAction(_modelB);
            float x = close ? 0.42f : 0.58f;
            if (_anchorL != null) _anchorL.localPosition = new Vector3(-x, 0f, 0f);
            if (_anchorR != null) _anchorR.localPosition = new Vector3(x, 0f, 0f);
        }

        private static bool IsCloseAction(ModelInstance3D m)
        {
            if (m == null || m.root == null || !m.root.activeSelf || m.rig == null) return false;
            string a = m.rig.Action;
            return a == "hug" || a == "handhold" || a == "kiss" || a == "lean"
                || a == "clap" || a == "grab" || a == "touch" || a == "shoulder";
        }

        /// <summary>
        /// 剧情中很多对白行没有重复写 chara 字段。这里在每一句文本上刷新说话人、
        /// 情绪和动作，避免角色停留在上一句的姿势，也让倾听/说话状态及时切换。
        /// </summary>
        public void ReactToLine(string speaker, string emo, string text)
        {
            if (!_built || string.IsNullOrEmpty(text)) return;
            _speaker = speaker ?? "";
            if (!string.IsNullOrEmpty(emo)) _emo = emo;
            _text = text;
            if (_modelA != null && _modelA.root != null && _modelA.root.activeSelf) ApplyPerformance(_modelA, "sui");
            if (_modelB != null && _modelB.root != null && _modelB.root.activeSelf) ApplyPerformance(_modelB, "shio");
            UpdateInteractionAnchors(_modelA != null && _modelA.root != null && _modelA.root.activeSelf
                && _modelB != null && _modelB.root != null && _modelB.root.activeSelf);
        }

        private void ApplyPerformance(ModelInstance3D m, string who)
        {
            string mapped = SpeakerChar(_speaker);
            bool speaker;
            if (string.IsNullOrEmpty(_speaker)) speaker = true;
            else if (mapped.Length == 0) speaker = false; // 旁白/主角说话时，两位女主都处于倾听状态
            else speaker = mapped == who;
            if (m.rig != null)
            {
                m.rig.SetPerformance(speaker, _emo, _text);
                if (m.animator != null) m.animator.enabled = !m.rig.HasBones;
            }
            else if (m.animator != null)
            {
                m.animator.SetMood(_emo);
            }
            LastDiagnostics = (m.rig != null ? m.rig.Diagnostic : "no rig")
                + " action=" + (m.rig != null ? m.rig.Action : "-")
                + " speaker=" + speaker + " mood=" + _emo;
        }

        /// <summary>
        /// 剧情里的说话人使用中文显示名，而舞台内部角色 id 是 sui/shio。
        /// 这里统一映射；旁白/主角“悠”不归属任何一位女主。
        /// </summary>
        private static string SpeakerChar(string speaker)
        {
            string s = (speaker ?? "").Trim();
            if (s.Length == 0) return "";
            if (s == "旁白" || s == "悠" || s == "主人公" || s == "我") return "";
            if (s == "sui" || s == "shio") return s;
            if (s.Contains("小穗") || s.Contains("挽昼") || s.Contains("新月冰冰") || s.Contains("穗")) return "sui";
            if (s.Contains("小汐") || s.Contains("安魂曲") || s.Contains("泠鸢") || s.Contains("汐")) return "shio";
            return "";
        }

        private void LogModelState(string tag, ModelInstance3D m)
        {
            if (m == null || m.root == null) { Debug.Log("[3D] " + tag + " null"); return; }
            var smr = m.root.GetComponentInChildren<SkinnedMeshRenderer>();
            var mr = m.root.GetComponentInChildren<MeshRenderer>();
            var mf = m.root.GetComponentInChildren<MeshFilter>();
            Debug.Log("[3D] " + tag + " active=" + m.root.activeInHierarchy + " layer=" + m.root.layer
                + " skinned=" + (smr != null)
                + (smr != null && smr.sharedMesh != null ? " verts=" + smr.sharedMesh.vertexCount + " bones=" + smr.bones.Length + " bounds=" + smr.bounds : "")
                + " mr=" + (mr != null) + (mr != null ? " mrBounds=" + mr.bounds + " mrEnabled=" + mr.enabled : "")
                + " mf=" + (mf != null) + (mf != null && mf.sharedMesh != null ? " verts=" + mf.sharedMesh.vertexCount : "")
                + " action=" + (m.rig != null ? m.rig.Action : "-")
                + " rig=" + (m.rig != null ? m.rig.Diagnostic : "none"));
        }

        private ModelInstance3D EnsureModel(string who)
        {
            ModelInstance3D existing = who == "sui" ? _modelA : _modelB;
            if (existing != null) return existing;

            string customPath = Custom.ModelPath(who);
            ModelInstance3D model = null;
            string error = null;
            if (!string.IsNullOrEmpty(customPath) && System.IO.File.Exists(customPath))
            {
                Transform anchor = who == "sui" ? _anchorL : _anchorR;
                model = ModelLoader3D.LoadCustom(who, customPath, anchor, out error);
                if (model == null || model.root == null)
                {
                    if (GameApp.I != null) GameApp.I.Toast("自定义 3D 模型载入失败，已回退内置模型");
                    Debug.LogWarning("[3D] custom " + who + " failed: " + error);
                }
            }
            if (model == null || model.root == null)
            {
                Transform anchor = who == "sui" ? _anchorL : _anchorR;
                model = ModelLoader3D.LoadBuiltin(who, anchor, out error);
            }
            if (model == null || model.root == null)
            {
                Debug.LogError("[3D] builtin model failed " + who + ": " + error);
                return null;
            }

            model.root.transform.SetParent(who == "sui" ? _anchorL : _anchorR, false);
            model.root.layer = Layer;
            SetLayerRecursively(model.root.transform, Layer);
            if (model.rig == null || !model.rig.HasBones)
            {
                if (model.animator == null)
                {
                    model.animator = model.root.AddComponent<CharacterAnimator3D>();
                    model.animator.Initialize(model.root.transform);
                }
            }
            else if (model.animator != null)
            {
                // PMX/人形骨架由 CharacterRig 驱动；避免根节点被两个控制器同时缩放。
                model.animator.enabled = false;
            }
            model.root.SetActive(false);
            if (who == "sui") _modelA = model;
            else _modelB = model;
            Debug.Log("[3D] loaded " + who + " from " + (string.IsNullOrEmpty(customPath) ? "builtin" : customPath)
                + " active=" + model.root.activeSelf + " pos=" + model.root.transform.position
                + " scale=" + model.root.transform.lossyScale + " cam=" + (_camera != null && _camera.enabled)
                + " rt=" + (_rt != null ? _rt.IsCreated().ToString() : "null")
                + " world=" + (_world != null && _world.activeSelf));
            return model;
        }

        public void Clear()
        {
            if (_modelA != null) _modelA.root.SetActive(false);
            if (_modelB != null) _modelB.root.SetActive(false);
        }

        public void SetVisible(bool visible)
        {
            _visible = visible;
            if (_image != null) _image.enabled = visible;
            if (_camera != null) _camera.enabled = visible;
            if (_world != null) _world.SetActive(visible);
            if (visible) ShowChars(_who, _pos, _emo, _speaker, _text);
        }

        public void ReloadModels()
        {
            if (!_built) return;
            if (_modelA != null) Destroy(_modelA.root);
            if (_modelB != null) Destroy(_modelB.root);
            _modelA = null; _modelB = null;
            ShowChars(_who, _pos, _emo, _speaker, _text);
        }

        private static void SetLayerRecursively(Transform t, int layer)
        {
            t.gameObject.layer = layer;
            for (int i = 0; i < t.childCount; i++) SetLayerRecursively(t.GetChild(i), layer);
        }

        private void OnDestroy()
        {
            if (_rt != null)
            {
                if (_camera != null) _camera.targetTexture = null;
                _rt.Release();
                Destroy(_rt);
            }
            if (_world != null) Destroy(_world);
        }
        private static int CurrentAntiAlias()
        {
            int aa = 4;
            try { if (Tsukikage.GameApp.I != null && Tsukikage.GameApp.I.Set != null) aa = Tsukikage.GameApp.I.Set.antiAlias; } catch { }
            return Mathf.Max(1, Mathf.Clamp(aa, 0, 8));
        }

        /// <summary>V5：运行时切换 3D 舞台抗锯齿（重建 RenderTexture，保留相机与已加载模型）。</summary>
        public void SetAntiAlias(int aa)
        {
            int want = Mathf.Max(1, Mathf.Clamp(aa, 0, 8));
            if (_rt != null && _rt.antiAliasing == want) return;
            try
            {
                if (_camera != null) _camera.targetTexture = null;
                if (_rt != null) { _rt.Release(); UnityEngine.Object.Destroy(_rt); }
                int rtW = Application.isMobilePlatform ? 1600 : 1920;
                int rtH = Application.isMobilePlatform ? 900 : 1080;
                _rt = new RenderTexture(rtW, rtH, 24, RenderTextureFormat.ARGB32);
                _rt.name = "3D_CharacterRT";
                _rt.antiAliasing = want;
                _rt.filterMode = FilterMode.Bilinear;
                _rt.Create();
                if (_camera != null) _camera.targetTexture = _rt;
                if (_image != null) _image.texture = _rt;
                Debug.Log("[3D] antiAliasing=" + want + " rt=" + rtW + "x" + rtH);
            }
            catch (System.Exception e) { Debug.LogWarning("[3D] SetAntiAlias failed: " + e.Message); }
        }

    }
}
