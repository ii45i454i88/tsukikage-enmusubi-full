using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tsukikage
{
    /// <summary>
    /// 程序化人形骨骼表演：按剧情情绪、台词动作和说话人驱动头、颈、脊柱、肩、臂、手、腿。
    /// 所有骨骼旋转都在模型空间计算后再转回局部空间，因此兼容 PMX/MMD、VRM、Mixamo 等常见人形骨架。
    /// </summary>
    public class CharacterRig : MonoBehaviour
    {
        private class BoneState
        {
            public Transform bone;
            public Quaternion restRootRot;
            public Vector3 modelPos;
            public string name;
            public int index;
            public int mapScore;
            public bool assigned;
            public bool helper;
            public Quaternion restLocalRot;
            public Quaternion restWorldRot;
            public Vector3 axX;
            public Vector3 axY;
            public Vector3 axZ;
        }

        private readonly List<BoneState> _bones = new List<BoneState>();
        private readonly List<BoneState> _hair = new List<BoneState>();
        private readonly List<BoneState> _skirt = new List<BoneState>();
        private BoneState _center, _hips, _spine, _chest, _neck, _head, _jaw;
        private BoneState _shoulderL, _shoulderR, _armL, _armR, _foreL, _foreR, _handL, _handR;
        private BoneState _thighL, _thighR, _kneeL, _kneeR, _footL, _footR, _toeL, _toeR;
        private readonly List<BoneState> _fingersL = new List<BoneState>();
        private readonly List<BoneState> _fingersR = new List<BoneState>();
        private BoneState _eyeL, _eyeR;
        private Transform _root;
        private Vector3 _rootBasePos;
        private Quaternion _rootBaseRot;
        private string _mood = "normal";
        private string _action = "idle";
        private float _actionStart;
        private float _actionDuration = 2f;
        private bool _speaker = true;
        private string _text = "";
        private float _phase;
        private float _armDownL, _armDownR;
        // 长发外张角（度）：绕前后轴把马尾/侧发推开，越大约远离身体。
        // 6.5° 在 10 单位长的马尾上约让发梢外移 1.1 单位（≈9cm），刚好避开上臂。
        private const float HairSpread = 3.5f;
        private const float HairBack = 4f;        private bool _ready;
        private bool _safeOnly;
        private string _compat = "";

        // —— 表情（MMD 顶点变形 → BlendShape）——
        private SkinnedMeshRenderer _smr;
        private readonly List<string> _morphNames = new List<string>();
        private int _mBlink = -1, _mBlink2 = -1, _mSmile = -1, _mAngry = -1, _mSad = -1, _mCry = -1;
        private int _mSurprise = -1, _mShy = -1, _mMouthA = -1, _mMouthI = -1, _mMouthU = -1, _mMouthE = -1, _mMouthO = -1;
        private int _mBrow = -1, _mHeart = -1;
        private float _blinkTimer = 8f;
        private float _blinkT = -1f;
        private float _blinkRepeat;
        private float[] _morphWeights = new float[0];
        private float[] _morphTargets = new float[0];
        private float _mouthPhase;
        private float _speakStart;
        private string _faceMood = "normal";
        public bool FreezeFace;

        public bool HasBones { get { return !_safeOnly && (_head != null || _armL != null || _armR != null || _spine != null); } }
        public bool SafeOnly { get { return _safeOnly; } }
        public string Compatibility { get { return _compat; } }
        public string Mood { get { return _mood; } }
        public string Action { get { return _action; } }

        public string Diagnostic
        {
            get
            {
                return "bones=" + _bones.Count
                    + " head=" + Name(_head) + " neck=" + Name(_neck) + " spine=" + Name(_spine) + " chest=" + Name(_chest)
                    + " armL=" + Name(_armL) + " armR=" + Name(_armR)
                    + " foreL=" + Name(_foreL) + " foreR=" + Name(_foreR)
                    + " handL=" + Name(_handL) + " handR=" + Name(_handR)
                    + " thighL=" + Name(_thighL) + " thighR=" + Name(_thighR)
                    + " footL=" + Name(_footL) + " footR=" + Name(_footR)
                    + " fingers=" + (_fingersL.Count + _fingersR.Count)
                    + " morphs=" + _morphNames.Count + "(blink=" + MorphName(_mBlink) + ",mouth=" + MorphName(_mMouthA) + ")"
                    + " hair=" + _hair.Count + " skirt=" + _skirt.Count
                    + " armDown=" + _armDownL.ToString("0") + "/" + _armDownR.ToString("0")
                    + " safe=" + _safeOnly
                    + " compat=" + _compat;
            }
        }

        public void Initialize(Transform[] allBones, List<PMXBone> meta, Transform root,
            SkinnedMeshRenderer smr, List<string> morphNames)
        {
            _root = root;
            _rootBasePos = root.localPosition;
            _rootBaseRot = root.localRotation;
            _phase = UnityEngine.Random.value * 6.28f;
            _ready = true;
            _smr = smr;
            if (morphNames != null) _morphNames.AddRange(morphNames);
            MapMorphs();

            int count = Mathf.Min(allBones.Length, meta != null ? meta.Count : 0);
            for (int i = 0; i < allBones.Length; i++)
            {
                if (allBones[i] == null) continue;
                var st = new BoneState();
                st.bone = allBones[i];
                st.restRootRot = Quaternion.Inverse(root.rotation) * allBones[i].rotation;
                st.restLocalRot = allBones[i].localRotation;
                st.restWorldRot = allBones[i].rotation;
                // 把“模型空间轴”换算成该骨骼自己的局部轴：这样抬手/屈肘/屈膝都绕人体
                // 的左右轴转，不会再因为各家绑定的局部轴朝向不同而把胳膊拧到侧面去。
                Quaternion invWorld = Quaternion.Inverse(allBones[i].rotation);
                st.axX = invWorld * (root.rotation * Vector3.right);
                st.axY = invWorld * (root.rotation * Vector3.up);
                st.axZ = invWorld * (root.rotation * Vector3.forward);
                st.modelPos = root.InverseTransformPoint(allBones[i].position);
                st.name = (meta != null && i < meta.Count && !string.IsNullOrEmpty(meta[i].name)) ? meta[i].name : allBones[i].name;
                st.index = i;
                st.helper = IsHelperBone(st.name);
                _bones.Add(st);
                MapBone(st);

                string lower = st.name.ToLowerInvariant();
                // 不同作者对头发骨的命名差异很大：英文 hair、日文 髪、中文 发，
                // 以及国内 MMD 模型常见的拼音缩写（hdj 后发/mawei 马尾/qianfa 前发/cefa 侧发/maoer 猫耳）。
                // 少了这些别名时，角色只有身体在动、头发完全僵硬。
                if (!st.helper && (lower.Contains("hair") || st.name.Contains("髪") || st.name.Contains("发")
                    || lower.Contains("hdj") || lower.Contains("mawei") || lower.Contains("qianfa")
                    || lower.Contains("cefa") || lower.Contains("maoer"))) _hair.Add(st);
                if (!st.helper && (lower.Contains("skirt") || st.name.Contains("スカート") || st.name.Contains("裙"))) _skirt.Add(st);
                if (!st.helper && IsFinger(st.name))
                {
                    if (IsLeft(Norm(st.name))) _fingersL.Add(st);
                    else if (IsRight(Norm(st.name))) _fingersR.Add(st);
                }
            }

            if (_head == null || _armL == null || _armR == null) FallbackMap();
            EvaluateCompatibility();
            _armDownL = DownAngle(_armL, _armR, _shoulderL, _shoulderR, true);
            _armDownR = DownAngle(_armR, _armL, _shoulderR, _shoulderL, false);
            Debug.Log("[3D][RigMap] " + Diagnostic);
        }

        /// <summary>刘海、脸前头发阴影和猫耳不能被外张推开，否则会露出额头或把耳朵扯歪。</summary>
        private static bool IsFrontHair(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return false;
            string n = raw.ToLowerInvariant();
            return n.Contains("前发") || raw.Contains("前髪") || raw.Contains("刘海") || raw.Contains("瀏海")
                || n.Contains("qianfa") || n.Contains("bang") || raw.Contains("まえがみ")
                || raw.Contains("阴影") || n.Contains("shadow")
                || raw.Contains("猫") || raw.Contains("耳") || n.Contains("maoer") || n.Contains("ear");
        }

        private static bool IsFinger(string raw)        {
            string n = Norm(raw);
            return n.Contains("指") || n.Contains("finger") || n.Contains("thumb") || n.Contains("index")
                || n.Contains("middle") || n.Contains("ring") || n.Contains("pinky") || n.Contains("little");
        }

        /// <summary>
        /// 在 PMX 表情里挑出眨眼、口型、喜怒哀乐对应的通道。名字来自各作者的不同写法，
        /// 这里统一按关键词归类，找不到就退回骨骼表演，不影响模型显示。
        /// </summary>
        private void MapMorphs()
        {
            _morphWeights = new float[_morphNames.Count];
            _morphTargets = new float[_morphNames.Count];
            for (int i = 0; i < _morphNames.Count; i++)
            {
                string n = (_morphNames[i] ?? "").Trim();
                string low = n.ToLowerInvariant();
                if (_mBlink < 0 && (n == "まばたき" || n == "瞬き" || low == "blink" || n.Contains("まばたき") || n.Contains("瞬き"))) { _mBlink = i; continue; }
                if (_mBlink2 < 0 && (n.Contains("ウィンク") || n.Contains("ウインク") || low.Contains("wink"))) { _mBlink2 = i; continue; }
                if (_mSmile < 0 && (n.Contains("にっこり") || n.Contains("笑") || low.Contains("smile") || low.Contains("joy"))) { _mSmile = i; continue; }
                if (_mAngry < 0 && (n.Contains("怒") || low.Contains("angry") || n.Contains("むく") || n.Contains("じと"))) { _mAngry = i; continue; }
                if (_mSad < 0 && (n.Contains("悲") || n.Contains("困") || n.Contains("しょんぼり") || low.Contains("sad"))) { _mSad = i; continue; }
                if (_mCry < 0 && (n.Contains("泣") || n.Contains("涙") || low.Contains("cry"))) { _mCry = i; continue; }
                if (_mSurprise < 0 && (n.Contains("びっくり") || n.Contains("驚") || n.Contains("おどろ") || low.Contains("surprise"))) { _mSurprise = i; continue; }
                if (_mShy < 0 && (n.Contains("照") || n.Contains("てれ") || n.Contains("赤面") || low.Contains("blush") || n.Contains("羞"))) { _mShy = i; continue; }
                if (_mMouthA < 0 && (n == "あ" || low == "a")) { _mMouthA = i; continue; }
                if (_mMouthI < 0 && (n == "い" || low == "i")) { _mMouthI = i; continue; }
                if (_mMouthU < 0 && (n == "う" || low == "u")) { _mMouthU = i; continue; }
                if (_mMouthE < 0 && (n == "え" || low == "e")) { _mMouthE = i; continue; }
                if (_mMouthO < 0 && (n == "お" || low == "o")) { _mMouthO = i; continue; }
                if (_mBrow < 0 && (n.Contains("眉") || low.Contains("brow") || n.Contains("まゆ"))) { _mBrow = i; continue; }
                if (_mHeart < 0 && (n.Contains("ハート") || low.Contains("heart") || n.Contains("星"))) { _mHeart = i; continue; }
            }
            Debug.Log("[3D][MorphMap] total=" + _morphNames.Count + " blink=" + MorphName(_mBlink) + " smile=" + MorphName(_mSmile)
                + " angry=" + MorphName(_mAngry) + " sad=" + MorphName(_mSad) + " cry=" + MorphName(_mCry)
                + " shy=" + MorphName(_mShy) + " surprise=" + MorphName(_mSurprise)
                + " mouth=" + MorphName(_mMouthA) + "/" + MorphName(_mMouthI) + "/" + MorphName(_mMouthU));
        }

        private string MorphName(int idx)
        {
            return idx >= 0 && idx < _morphNames.Count ? _morphNames[idx] : "-";
        }

        private static string Name(BoneState b) { return b != null ? b.name : "-"; }

        private void MapBone(BoneState st)
        {
            if (st.helper || st.assigned) return;
            string raw = st.name ?? "";
            string n = Norm(raw);
            bool left = IsLeft(n);
            bool right = IsRight(n);

            if (IsHead(n)) { Offer(ref _head, st, 100); return; }
            if (IsNeck(n)) { Offer(ref _neck, st, 85); return; }
            if (IsJaw(n)) { Offer(ref _jaw, st, 60); }
            if (IsChest(n)) { Offer(ref _chest, st, 90); return; }
            if (IsSpine(n)) { Offer(ref _spine, st, 90); return; }
            if (IsHips(n)) { Offer(ref _hips, st, 95); return; }
            if (IsCenter(n)) { Offer(ref _center, st, 70); return; }

            if (IsShoulder(n))
            {
                if (left) { Offer(ref _shoulderL, st, 70); return; }
                if (right) { Offer(ref _shoulderR, st, 70); return; }
            }
            if (IsUpperArm(n))
            {
                if (left) { Offer(ref _armL, st, 95); return; }
                if (right) { Offer(ref _armR, st, 95); return; }
            }
            if (IsForearm(n))
            {
                if (left) { Offer(ref _foreL, st, 85); return; }
                if (right) { Offer(ref _foreR, st, 85); return; }
            }
            if (IsHand(n))
            {
                if (left) { Offer(ref _handL, st, 80); return; }
                if (right) { Offer(ref _handR, st, 80); return; }
            }
            if (IsThigh(n))
            {
                if (left) { Offer(ref _thighL, st, 100); return; }
                if (right) { Offer(ref _thighR, st, 100); return; }
            }
            if (IsKnee(n))
            {
                if (left) { Offer(ref _kneeL, st, 90); return; }
                if (right) { Offer(ref _kneeR, st, 90); return; }
            }
            if (IsFoot(n))
            {
                if (left) { Offer(ref _footL, st, 80); return; }
                if (right) { Offer(ref _footR, st, 80); return; }
            }
            if (IsToe(n))
            {
                if (left) { Offer(ref _toeL, st, 60); return; }
                if (right) { Offer(ref _toeR, st, 60); return; }
            }
            if (IsEye(n))
            {
                if (left) { Offer(ref _eyeL, st, 55); return; }
                if (right) { Offer(ref _eyeR, st, 55); return; }
            }
        }

        private static bool IsEye(string s)
        {
            if (s.Contains("eyebrow") || s.Contains("まゆ") || s.Contains("眉")) return false;
            // 両目 是控制双眼的父骨，旋转它会带动整张脸，交给表情通道处理。
            if (s == "両目" || s.Contains("両目")) return false;
            return s.Contains("目") || s == "eye" || s.Contains("eyeball") || s.Contains("eye ");
        }

        private static bool IsToe(string s)
        {
            return s.Contains("toe") || s.Contains("つま先") || s.Contains("爪先");
        }

        /// <summary>
        /// 同一语义槽位只保留“最像标准人形骨”的那根：优先精确标准名、左右后缀清晰、
        /// 排除 _dummy/_shadow/補助/捩/IK 等辅助骨。这样 GLB/VRM 中常见的重复辅助骨
        /// 不会抢走头、腕、ひざ、足等真正驱动骨骼。
        /// </summary>
        private void Offer(ref BoneState slot, BoneState st, int baseScore)
        {
            int score = MapScore(st.name, baseScore);
            if (slot == null || score > slot.mapScore)
            {
                slot = st;
                st.mapScore = score;
                st.assigned = true;
            }
        }

        private static int MapScore(string raw, int baseScore)
        {
            string lower = (raw ?? "").ToLowerInvariant();
            string n = Norm(raw);
            int score = baseScore;
            if (lower.Contains("dummy") || lower.Contains("shadow") || lower.Contains("補助")
                || lower.Contains("辅助") || lower.Contains("捩") || lower.Contains("twist")
                || lower.Contains("target") || lower.Contains("follower") || lower.Contains("操作中心")
                || lower.Contains("表示") || lower.Contains("物理") || lower.Contains("ik"))
                score -= 1000;
            if (raw.StartsWith("_")) score -= 40;
            if (IsLeft(n) || IsRight(n)) score += 15;
            // 足2 / 腕2 / ひざD 等复制骨优先级低于标准骨；上半身2 是胸骨，不在此列。
            if (n.Contains("2") && !IsChest(n)) score -= 25;
            if (lower.Contains("d") && !IsHead(n) && !IsNeck(n) && !IsHips(n)) score -= 12;

            if (n == "頭" || n == "头" || n == "head") score += 180;
            else if (n == "首" || n == "neck") score += 150;
            else if (n == "上半身2" || n == "chest" || n == "upperchest") score += 130;
            else if (n == "上半身" || n == "spine" || n == "waist") score += 120;
            else if (n == "下半身" || n == "hips" || n == "pelvis") score += 120;
            else if (n == "センター" || n == "center") score += 80;
            else if (n.Contains("upperarm") || n.Contains("上臂")) score += 80;
            else if (n == "腕" || n.Contains("腕 ") || n.Contains(" arm")) score += 70;
            else if (n.Contains("forearm") || n.Contains("lowerarm") || n.Contains("ひじ") || n.Contains("肘")) score += 60;
            else if (n.Contains("手首") || n.Contains("hand") || n.Contains("wrist")) score += 50;
            else if (n == "足" || n.Contains("upleg") || n.Contains("thigh") || n.Contains("大腿")) score += 90;
            else if (n.Contains("ひざ") || n.Contains("膝") || n.Contains("knee")) score += 80;
            else if (n.Contains("足首") || n.Contains("ankle")) score += 60;
            return score;
        }

        private static bool IsHelperBone(string raw)
        {
            string lower = (raw ?? "").ToLowerInvariant();
            return lower.Contains("dummy") || lower.Contains("shadow") || lower.Contains("補助")
                || lower.Contains("辅助") || lower.Contains("捩") || lower.Contains("twist")
                || lower.Contains("target") || lower.Contains("follower") || lower.Contains("操作中心")
                || lower.Contains("表示") || lower.Contains("物理") || lower.Contains("ik");
        }

        private void EvaluateCompatibility()
        {
            int core = 0;
            var missing = new System.Text.StringBuilder();
            Check(ref core, missing, _head, "head");
            Check(ref core, missing, _neck, "neck");
            Check(ref core, missing, _spine, "spine");
            Check(ref core, missing, _chest, "chest");
            Check(ref core, missing, _hips, "hips");
            Check(ref core, missing, _armL, "armL");
            Check(ref core, missing, _armR, "armR");
            Check(ref core, missing, _foreL, "foreL");
            Check(ref core, missing, _foreR, "foreR");
            Check(ref core, missing, _thighL, "thighL");
            Check(ref core, missing, _thighR, "thighR");
            Check(ref core, missing, _kneeL, "kneeL");
            Check(ref core, missing, _kneeR, "kneeR");
            Check(ref core, missing, _footL, "footL");
            Check(ref core, missing, _footR, "footR");

            // 缺少头、躯干、髋或任一侧上臂时，不能安全推断“人形表演”，
            // 只保留轻微的根节点呼吸/摆动，避免把机器人、道具或残缺骨架扭成奇怪形状。
            _safeOnly = _head == null || (_spine == null && _chest == null)
                || _hips == null || _armL == null || _armR == null;
            _compat = core + "/15" + (missing.Length > 0 ? " missing=" + missing.ToString().Trim() : "") + " safe=" + _safeOnly;
            if (_safeOnly) Debug.LogWarning("[3D][Compat] 骨架不完整，已切换为安全静态呼吸动作：" + _compat);
            else Debug.Log("[3D][Compat] 人形骨架检查通过：" + _compat);
        }

        private static void Check(ref int count, System.Text.StringBuilder missing, BoneState b, string name)
        {
            if (b != null) count++;
            else if (missing.Length < 80) missing.Append(name).Append(' ');
        }

        private void FallbackMap()
        {
            // 名称不标准时，用模型空间高度和左右位置做一次保守兜底。
            // 骨骼太少（道具、单链骨架、机器人）直接放弃，避免凭高度乱认头/手。
            if (_bones.Count < 6) return;
            float minY = float.MaxValue, maxY = float.MinValue;
            for (int i = 0; i < _bones.Count; i++)
            {
                minY = Mathf.Min(minY, _bones[i].modelPos.y);
                maxY = Mathf.Max(maxY, _bones[i].modelPos.y);
            }
            float h = Mathf.Max(0.01f, maxY - minY);
            if (_head == null)
            {
                for (int i = 0; i < _bones.Count; i++)
                {
                    var b = _bones[i];
                    if (b.helper) continue;
                    if (b.name.ToLowerInvariant().Contains("hair") || b.name.Contains("髪")) continue;
                    if (b.modelPos.y > minY + h * 0.82f) { _head = b; b.assigned = true; break; }
                }
            }
            if (_armL == null || _armR == null)
            {
                for (int i = 0; i < _bones.Count; i++)
                {
                    var b = _bones[i];
                    if (b.helper) continue;
                    if (b.modelPos.y < minY + h * 0.55f || b.modelPos.y > minY + h * 0.88f) continue;
                    string lower = b.name.ToLowerInvariant();
                    if (lower.Contains("hair") || lower.Contains("skirt") || lower.Contains("breast")) continue;
                    float x = b.modelPos.x;
                    if (Mathf.Abs(x) < h * 0.08f) continue;
                    if (x > 0f && _armL == null && !IsForearm(Norm(b.name))) { _armL = b; b.assigned = true; }
                    if (x < 0f && _armR == null && !IsForearm(Norm(b.name))) { _armR = b; b.assigned = true; }
                }
            }
            Debug.LogWarning("[3D][RigMap] fallback mapping used: " + Diagnostic);
        }

        private float DownAngle(BoneState arm, BoneState otherArm, BoneState shoulder, BoneState otherShoulder, bool left)
        {
            if (arm == null) return left ? -62f : 62f;
            BoneState pivot = shoulder != null ? shoulder : (_chest != null ? _chest : (_spine != null ? _spine : _hips));
            Vector3 p = arm.modelPos;
            Vector3 q = pivot != null ? pivot.modelPos : Vector3.zero;
            Vector3 d = p - q;
            if (d.sqrMagnitude < 0.000001f) return left ? -62f : 62f;
            // 把上臂从当前方向转到竖直向下。
            // V4.2.4c：原来放松 78%、最多到 ±78°，手臂几乎垂直贴着身体，
            // 手正好落在 A 字裙里面，正面完全看不到手（像背在身后）。
            // 收到 60%、上限 ±55°，变成自然的 A-pose，手能从裙子两侧露出来。
            float angle = Mathf.Atan2(-d.x, -d.y) * Mathf.Rad2Deg;
            if (left)
            {
                if (angle > 0f) angle -= 180f;
                angle = Mathf.Clamp(angle * 0.435f, -40f, -6f);
            }
            else
            {
                if (angle < 0f) angle += 180f;
                angle = Mathf.Clamp(angle * 0.435f, 6f, 40f);
            }
            return angle;
        }

        public void SetPerformance(bool speaker, string emo, string text, string forcedAction = null)
        {
            _speaker = speaker;
            _text = text ?? "";
            _mood = NormalizeMood(emo);
            _faceMood = _mood;
            string action = string.IsNullOrEmpty(forcedAction) ? InferAction(_text, _mood) : forcedAction;
            if (!speaker && !IsSharedAction(action)) action = "listen";
            _action = action;
            _actionStart = Time.unscaledTime;
            _speakStart = Time.unscaledTime;
            // 单句表演不超过 5 秒：长动作会在下一句之前就收住，避免角色一直做夸张手势。
            _actionDuration = Mathf.Min(DurationOf(action), 5f);
        }

        /// <summary>调试用：把动作直接锁到位，跳过插值。批量截图/穿模检测时使用。</summary>
        public bool DebugSnap;

        /// <summary>
        /// 调试用：立刻切到指定动作，并伪造已经播放了 ageSeconds 秒。
        /// 把 duration 拉长到 8 秒，保证 env（缓入缓出包络）处于满值，姿势是动作中段而不是收尾。
        /// </summary>
        public void DebugSetAction(string action, float ageSeconds)
        {
            if (string.IsNullOrEmpty(action)) return;
            _action = action;
            _actionDuration = 8f;
            _actionStart = Time.unscaledTime - Mathf.Max(0f, ageSeconds);
            _speakStart = _actionStart;
            DebugSnap = true;
        }

        /// <summary>调试用：输出当前动作与几个关键骨骼的局部欧拉角，确认骨架是否真的在动。</summary>
        public string DebugPose()
        {
            string s = "action=" + _action + " safeOnly=" + _safeOnly + " ready=" + _ready;
            if (_armL != null) s += " armL=" + _armL.bone.localRotation.eulerAngles.ToString("F0");
            if (_armR != null) s += " armR=" + _armR.bone.localRotation.eulerAngles.ToString("F0");
            if (_thighL != null) s += " thighL=" + _thighL.bone.localRotation.eulerAngles.ToString("F0");
            if (_head != null) s += " head=" + _head.bone.localRotation.eulerAngles.ToString("F0");
            return s;
        }

        public void SetMood(string mood)
        {
            SetPerformance(true, mood, "");
        }

        private static string NormalizeMood(string mood)
        {
            string m = (mood ?? "normal").Trim().ToLowerInvariant();
            switch (m)
            {
                case "happy": case "笑": return "smile";
                case "blush": case "害羞": return "shy";
                case "surprised": case "惊讶": return "surprise";
                case "cry": case "哭": return "sad";
                case "难过": return "sad";
                case "生气": return "angry";
                case "动作": case "pose": return "pose";
                default: return m;
            }
        }

        private static float DurationOf(string action)
        {
            switch (action)
            {
                case "nod": return 1.5f;
                case "shake": return 1.7f;
                case "wave": return 2.4f;
                case "bow": return 2.6f;
                case "hug": return 3.6f;
                case "kiss": return 3.2f;
                case "handhold": return 3.2f;
                case "cry": return 3.8f;
                case "tremble": return 2.4f;
                case "surprise": return 1.8f;
                case "think": return 2.8f;
                case "reach": return 2.2f;
                case "turn": return 2.4f;
                case "run": return 2.2f;
                case "walk": return 2.8f;
                case "sit": case "stand": case "lie": return 3.2f;
                case "cover": return 2.2f;
                case "chest": return 2.6f;
                case "behind": return 2.4f;
                case "headpat": return 3.0f;
                case "hair": return 2.4f;
                case "fist": return 2.0f;
                case "pray": return 3.0f;
                case "crossarm": return 2.6f;
                case "lap": return 2.4f;
                case "tiptoe": return 2.2f;
                case "kick": return 1.8f;
                case "stomp": return 1.6f;
                case "kneel": return 3.4f;
                case "shoulder": return 3.4f;
                case "stroke": return 3.0f;
                case "point": return 2.0f;
                case "shrug": return 1.8f;
                case "clap": return 2.4f;
                default: return 2.6f;
            }
        }

        private static bool IsSharedAction(string action)
        {
            return action == "hug" || action == "handhold" || action == "kiss"
                || action == "lean" || action == "touch" || action == "grab"
                || action == "shoulder" || action == "stroke" || action == "clap";
        }

        private static string InferAction(string text, string mood)
        {
            string t = text ?? "";
            // 手部细节优先级最高：同一句里既有“抱住”又有“手放在胸口”时，以更具体的动作为准。
            if (Contains(t, "捂住嘴") || Contains(t, "掩住嘴") || Contains(t, "掩口") || Contains(t, "捂住唇") || Contains(t, "捂着嘴")) return "cover";
            if (Contains(t, "放在胸口") || Contains(t, "按着胸口") || Contains(t, "抚着胸口") || Contains(t, "捂着胸口")) return "chest";
            if (Contains(t, "背在身后") || Contains(t, "背着手") || Contains(t, "手背在")) return "behind";
            if (Contains(t, "摸头") || Contains(t, "摸了摸她") || Contains(t, "揉了揉她") || Contains(t, "拍拍她的头") || Contains(t, "抚过她的发顶")) return "headpat";
            if (Contains(t, "别到耳后") || Contains(t, "拢到耳后") || Contains(t, "理了理头发") || Contains(t, "撩起") || Contains(t, "拨开碎发")) return "hair";
            if (Contains(t, "握紧拳") || Contains(t, "攥紧拳") || Contains(t, "捏紧拳") || Contains(t, "拳头")) return "fist";
            if (Contains(t, "双手合十") || Contains(t, "合掌") || Contains(t, "祈祷")) return "pray";
            if (Contains(t, "抱着胳膊") || Contains(t, "抱臂") || Contains(t, "环抱双臂") || Contains(t, "交叉着双臂")) return "crossarm";
            if (Contains(t, "放在膝上") || Contains(t, "搭在膝盖") || Contains(t, "膝盖上")) return "lap";
            if (Contains(t, "踮起脚") || Contains(t, "踮脚") || Contains(t, "踮了踮")) return "tiptoe";
            if (Contains(t, "踢")) return "kick";
            if (Contains(t, "跺脚") || Contains(t, "跺了跺")) return "stomp";
            if (Contains(t, "跪下") || Contains(t, "跪坐") || Contains(t, "跪在") || Contains(t, "蹲下")) return "kneel";
            if (Contains(t, "靠在她肩") || Contains(t, "枕在") || Contains(t, "靠在肩") || Contains(t, "肩膀")) return "shoulder";
            if (Contains(t, "捧着她的脸") || Contains(t, "抚上她的脸") || Contains(t, "描摹") || Contains(t, "指尖划过她的脸")) return "stroke";
            if (Contains(t, "指着") || Contains(t, "指向")) return "point";
            if (Contains(t, "耸肩") || Contains(t, "摊手")) return "shrug";
            if (Contains(t, "拍手") || Contains(t, "鼓掌") || Contains(t, "击掌")) return "clap";
            if (Contains(t, "拥抱") || Contains(t, "抱住") || Contains(t, "抱紧") || Contains(t, "怀里")) return "hug";
            if (Contains(t, "亲吻") || Contains(t, "吻")) return "kiss";
            if (Contains(t, "牵手") || Contains(t, "牵住") || Contains(t, "十指") || Contains(t, "握住她的手")) return "handhold";
            if (Contains(t, "哭") || Contains(t, "泪") || Contains(t, "抽泣") || Contains(t, "哽咽")) return "cry";
            if (Contains(t, "颤抖") || Contains(t, "发抖") || Contains(t, "哆嗦")) return "tremble";
            if (Contains(t, "点头")) return "nod";
            if (Contains(t, "摇头")) return "shake";
            if (Contains(t, "挥手") || Contains(t, "招手") || Contains(t, "挥了挥") || Contains(t, "摆手")) return "wave";
            if (Contains(t, "鞠躬") || Contains(t, "弯腰") || Contains(t, "躬身")) return "bow";
            if (Contains(t, "转身") || Contains(t, "背过身") || Contains(t, "别过脸")) return "turn";
            if (Contains(t, "靠近") || Contains(t, "凑近") || Contains(t, "贴近") || Contains(t, "依偎") || Contains(t, "靠在她")) return "lean";
            if (Contains(t, "后退") || Contains(t, "退后") || Contains(t, "缩了缩")) return "recoil";
            if (Contains(t, "惊讶") || Contains(t, "吃惊") || Contains(t, "愣住") || Contains(t, "怔住")) return "surprise";
            if (Contains(t, "生气") || Contains(t, "怒") || Contains(t, "皱眉") || Contains(t, "咬牙")) return "angry";
            if (Contains(t, "害羞") || Contains(t, "脸红") || Contains(t, "低下头") || Contains(t, "垂下眼")) return "shy";
            if (Contains(t, "笑") || Contains(t, "弯起眼") || Contains(t, "嘴角")) return "smile";
            if (Contains(t, "叹气") || Contains(t, "叹息")) return "sigh";
            if (Contains(t, "思考") || Contains(t, "想了想") || Contains(t, "沉吟")) return "think";
            if (Contains(t, "伸手") || Contains(t, "伸出手") || Contains(t, "递")) return "reach";
            if (Contains(t, "抚摸") || Contains(t, "摸了摸") || Contains(t, "轻触")) return "touch";
            if (Contains(t, "抓住") || Contains(t, "攥住") || Contains(t, "扣住") || Contains(t, "掐")) return "grab";
            if (Contains(t, "跑") || Contains(t, "奔")) return "run";
            if (Contains(t, "走") || Contains(t, "脚步")) return "walk";
            if (Contains(t, "坐下") || Contains(t, "坐着")) return "sit";
            if (Contains(t, "站起") || Contains(t, "起身")) return "stand";
            if (Contains(t, "躺") || Contains(t, "睡")) return "lie";
            if (Contains(t, "看") || Contains(t, "望") || Contains(t, "凝视")) return "look";

            switch (mood)
            {
                case "smile": return "smile";
                case "shy": return "shy";
                case "sad": return "sad";
                case "surprise": return "surprise";
                case "angry": return "angry";
                case "pose": return "pose";
                default: return "idle";
            }
        }

        private static bool Contains(string text, string key)
        {
            return text != null && text.IndexOf(key, StringComparison.Ordinal) >= 0;
        }

        private void LateUpdate()
        {
            if (!_ready || _root == null) return;
            float dt = Mathf.Clamp(Time.unscaledDeltaTime, 0.001f, 0.05f);
            float t = Time.unscaledTime + _phase;
            UpdateFace(dt, t);
            // 骨架不完整时不猜测人形动作；由 CharacterAnimator3D 只做根节点呼吸/摆动。
            if (_safeOnly) return;
            float smooth = DebugSnap ? 1f : 1f - Mathf.Exp(-10.5f * dt);

            float age = Time.unscaledTime - _actionStart;
            float env = 1f;
            if (age < 0.28f) env = Mathf.SmoothStep(0f, 1f, age / 0.28f);
            else if (age > _actionDuration - 0.45f) env = Mathf.SmoothStep(0f, 1f, (_actionDuration - age) / 0.45f);
            env = Mathf.Clamp01(env);

            // 基础呼吸与重心摆动
            float breath = Mathf.Sin(t * 1.25f);
            float sway = Mathf.Sin(t * 0.52f);
            float micro = Mathf.Sin(t * 2.1f);

            float rootYaw = sway * 1.4f;
            float rootRoll = sway * 0.7f;
            float rootPitch = breath * 0.35f;
            float rootZ = 0f;
            float rootY = breath * 0.006f;

            float headPitch = 1.2f + breath * 1.0f;
            float headYaw = sway * 1.5f;
            float headRoll = micro * 0.6f;
            float neckPitch = headPitch * 0.22f;
            float neckYaw = headYaw * 0.22f;
            float chestPitch = breath * 0.8f;
            float chestRoll = sway * 0.8f;
            float spinePitch = breath * 0.7f;
            float spineYaw = sway * 0.6f;
            float hipsPitch = 0f;

            float armLX = 0f, armLY = 0f, armLZ = _armDownL;
            float armRX = 0f, armRY = 0f, armRZ = _armDownR;
            float foreLX = -4f, foreLY = 0f, foreLZ = 0f;
            float foreRX = -4f, foreRY = 0f, foreRZ = 0f;
            float handLX = 0f, handRX = 0f;
            float handLY = 0f, handLZ = 0f, handRY = 0f, handRZ = 0f;
            float footLX = 0f, footRX = 0f, toeLX = 0f, toeRX = 0f;
            float fingerL = 0f, fingerR = 0f;
            float shoulderLZ = 2f, shoulderRZ = -2f;
            float thighLX = 0f, thighRX = 0f;
            float kneeLX = 0f, kneeRX = 0f;

            ApplyMood(ref headPitch, ref headYaw, ref headRoll, ref neckPitch, ref neckYaw,
                ref chestPitch, ref chestRoll, ref spinePitch, ref spineYaw, ref hipsPitch,
                ref armLX, ref armLY, ref armLZ, ref armRX, ref armRY, ref armRZ,
                ref foreLX, ref foreRX, ref shoulderLZ, ref shoulderRZ, ref thighLX, ref thighRX, ref kneeLX, ref kneeRX);

            // V4.2.5：动作过渡平滑。
            // 动作表里有大量“绝对赋值”（例如 wave 的 armRX = -50），它们不吃 env，
            // 切动作时会在 0.1 秒内把手臂从当前姿势硬拉到目标，动作结束时又硬掉回待机，
            // 观感就是手臂“啪”地弹一下。这里在叠加动作前记下基线，动作算完再按 env 混回去，
            // 让所有绝对赋值都跟着缓入缓出包络走，动作之间自然接得上。
            float bArmLX = armLX, bArmRX = armRX, bArmLZ = armLZ, bArmRZ = armRZ;
            float bForeLX = foreLX, bForeRX = foreRX, bForeLZ = foreLZ, bForeRZ = foreRZ;
            float bHandLX = handLX, bHandRX = handRX, bHandLZ = handLZ, bHandRZ = handRZ;
            float bThighLX = thighLX, bThighRX = thighRX, bKneeLX = kneeLX, bKneeRX = kneeRX;
            float bShoulderLZ = shoulderLZ, bShoulderRZ = shoulderRZ;
            float bToeLX = toeLX, bToeRX = toeRX;

            // 动作层：只叠加，不替换情绪层，避免动作结束时跳变。
            float beat = Mathf.Sin(t * 1.8f);
            if (env > 0.001f)
            {
                switch (_action)
                {
                    case "nod":
                        headPitch += 10f * Mathf.Sin(age * 6.2f) * env;
                        neckPitch += 3f * Mathf.Sin(age * 6.2f) * env;
                        break;
                    case "shake":
                        headYaw += 9f * Mathf.Sin(age * 7f) * env;
                        neckYaw += 3f * Mathf.Sin(age * 7f) * env;
                        break;
                    case "wave":
                        // V4.2.5：原来 -50/-42 会把整条手臂甩成水平，肩部权重被拉成长条。
                        // 改成小幅抬手 + 前臂左右摆，才像自然的挥手。
                        armRX = -20f; armRZ = -14f; foreRX = -6f; foreRZ = 10f;
                        foreRZ += Mathf.Sin(t * 7.5f) * 10f;
                        headRoll += 3f;
                        break;
                    case "bow":
                        spinePitch += 22f * env;
                        chestPitch += 10f * env;
                        headPitch += 8f * env;
                        rootZ = -0.01f * env;
                        break;
                    case "hug":
                        armLX = 42f; armRX = 42f;
                        armLZ = -14f; armRZ = 14f;
                        foreLX = 26f; foreRX = 26f;
                        handLX = 6f; handRX = 6f;
                        rootZ = -0.04f * env;
                        spinePitch += 4f * env;
                        headPitch += 5f * env;
                        headRoll += 2f * env;
                        break;
                    case "kiss":
                        rootZ = -0.03f * env;
                        spinePitch += 5f * env;
                        headPitch += 7f * env;
                        headRoll += 6f * env;
                        headYaw += 3f * env;
                        armLX = 20f; armRX = 20f;
                        break;
                    case "handhold":
                        armLX = 26f; armRX = 26f;
                        armLZ = -30f; armRZ = 30f;
                        foreLX = 22f; foreRX = 22f;
                        handLX = 6f; handRX = 6f;
                        headPitch += 3f * env;
                        break;
                    case "cry":
                        headPitch += 13f * env;
                        spinePitch += 5f * env;
                        armLX = 42f; armRX = 42f;
                        foreLX = 50f; foreRX = 50f;
                        armLZ = -12f; armRZ = 12f;
                        rootZ = -0.01f * env;
                        headRoll += Mathf.Sin(t * 3.2f) * 1.2f;
                        break;
                    case "tremble":
                        rootYaw += Mathf.Sin(t * 12f) * 1.1f * env;
                        headRoll += Mathf.Sin(t * 10f) * 2.2f * env;
                        armLX += Mathf.Sin(t * 9f) * 3f * env;
                        armRX -= Mathf.Sin(t * 9f) * 3f * env;
                        break;
                    case "surprise":
                        headPitch -= 9f * env;
                        chestPitch -= 3f * env;
                        armLX -= 6f * env; armRX -= 6f * env;
                        rootY += -0.012f * env;
                        break;
                    case "angry":
                        headPitch -= 3f * env;
                        chestPitch += 2f * env;
                        armLX = 14f; armRX = 14f;
                        foreLX = 38f; foreRX = 38f;
                        shoulderLZ = 5f; shoulderRZ = -5f;
                        break;
                    case "shy":
                        headPitch += 8f * env;
                        headRoll -= 5f * env;
                        armLX = 30f; armRX = 30f;
                        armLZ = -18f; armRZ = 18f;
                        foreLX = 42f; foreRX = 42f;
                        handLX = 8f; handRX = 8f;
                        break;
                    case "smile":
                        headPitch -= 2f * env;
                        headRoll += 3f * env;
                        chestPitch -= 1f * env;
                        break;
                    case "sad":
                        headPitch += 10f * env;
                        headRoll += 2f * env;
                        spinePitch += 4f * env;
                        armLX = 8f; armRX = 8f;
                        foreLX = 14f; foreRX = 14f;
                        break;
                    case "sigh":
                        chestPitch += 5f * env;
                        headPitch += 5f * env;
                        break;
                    case "think":
                        headPitch += 4f * env;
                        headRoll -= 6f * env;
                        armRX = 52f; armRZ = -26f; foreRX = 64f; foreRZ = -20f;
                        break;
                    case "look":
                        headYaw += 10f * env;
                        neckYaw += 4f * env;
                        break;
                    case "turn":
                        rootYaw += 16f * env;
                        spineYaw += 9f * env;
                        headYaw += 6f * env;
                        break;
                    case "lean":
                        rootZ = -0.04f * env;
                        spinePitch += 4f * env;
                        headPitch += 4f * env;
                        headRoll += 3f * env;
                        armLX = 16f; armRX = 16f;
                        break;
                    case "recoil":
                        rootZ = 0.045f * env;
                        spinePitch -= 5f * env;
                        headPitch -= 4f * env;
                        armLX -= 8f * env; armRX -= 8f * env;
                        break;
                    case "reach":
                        armRX = 56f; armRZ = -26f; foreRX = 22f;
                        handRX = 5f;
                        headPitch -= 2f * env;
                        break;
                    case "touch":
                        armRX = 38f; armRZ = -32f; foreRX = 46f; foreRZ = -18f;
                        headPitch += 3f * env;
                        break;
                    case "grab":
                        armLX = 50f; armRX = 50f;
                        armLZ = -26f; armRZ = 26f;
                        foreLX = 42f; foreRX = 42f;
                        rootZ = -0.03f * env;
                        headPitch += 4f * env;
                        headRoll -= 3f * env;
                        break;
                    case "run":
                        thighLX = Mathf.Sin(t * 8.5f) * 24f * env;
                        thighRX = -thighLX;
                        kneeLX = Mathf.Max(0f, -Mathf.Sin(t * 8.5f)) * 24f * env;
                        kneeRX = Mathf.Max(0f, Mathf.Sin(t * 8.5f)) * 24f * env;
                        rootY += Mathf.Abs(Mathf.Sin(t * 8.5f)) * 0.02f * env;
                        spinePitch += 5f * env;
                        break;
                    case "walk":
                        thighLX = Mathf.Sin(t * 4.2f) * 12f * env;
                        thighRX = -thighLX;
                        kneeLX = Mathf.Max(0f, -Mathf.Sin(t * 4.2f)) * 12f * env;
                        kneeRX = Mathf.Max(0f, Mathf.Sin(t * 4.2f)) * 12f * env;
                        rootY += Mathf.Abs(Mathf.Sin(t * 4.2f)) * 0.008f * env;
                        break;
                    case "sit":
                        thighLX = 52f * env; thighRX = 52f * env;
                        kneeLX = -82f * env; kneeRX = -82f * env;
                        rootY -= 0.10f * env;
                        spinePitch += 4f * env;
                        break;
                    case "stand":
                        rootY += 0.01f * env;
                        spinePitch -= 2f * env;
                        break;
                    case "lie":
                        rootPitch += 12f * env;
                        rootY -= 0.06f * env;
                        headPitch -= 4f * env;
                        break;
                    case "cover":
                        armRX = 54f; armRZ = -6f; foreRX = 72f; foreRZ = -8f; handRX = 6f;
                        headPitch += 3f * env; headRoll -= 3f * env;
                        break;
                    case "chest":
                        armLX = 36f; armLZ = -7f; foreLX = 60f; foreLZ = -8f;
                        handLX = 6f; handLZ = -5f;
                        spinePitch += 2f * env; headPitch += 4f * env;
                        break;
                    case "behind":
                        // V4.2.4 起用户明确要求默认动作手放在身侧、不要放在背后，
                        // 这里只保留一点点后收，避免又变成“手藏起来”。
                        armLX = -5f; armRX = -5f; armLZ = -6f; armRZ = 6f;
                        foreLX = 8f; foreRX = 8f;
                        headPitch -= 1f * env; chestPitch -= 2f * env;
                        break;
                    case "headpat":
                        armRX = 62f; armRZ = -10f; foreRX = 54f; foreRZ = -14f; handRX = 10f;
                        headPitch += 4f * env; headRoll += 4f * env;
                        break;
                    case "hair":
                        armLX = 56f; armLZ = -8f; foreLX = 70f; foreLZ = -10f; handLX = 5f;
                        headRoll -= 4f * env; headPitch += 2f * env;
                        break;
                    case "fist":
                        armLX = 22f; armRX = 22f; armLZ = -10f; armRZ = 10f;
                        foreLX = 54f; foreRX = 54f; fingerL = 1f; fingerR = 1f;
                        shoulderLZ += 4f * env; shoulderRZ -= 4f * env;
                        break;
                    case "pray":
                        armLX = 32f; armRX = 32f; armLZ = -14f; armRZ = 14f;
                        foreLX = 64f; foreRX = 64f; handLX = 4f; handRX = 4f;
                        fingerL = 0.28f; fingerR = 0.28f; headPitch += 5f * env;
                        break;
                    case "crossarm":
                        armLX = 30f; armRX = 30f; armLZ = -22f; armRZ = 22f;
                        foreLX = 72f; foreRX = 72f; handLX = 5f; handRX = 5f;
                        chestPitch += 1.5f * env;
                        break;
                    case "lap":
                        armLX = 18f; armRX = 18f; armLZ = -16f; armRZ = 16f;
                        foreLX = 44f; foreRX = 44f; handLX = -5f; handRX = -5f;
                        thighLX = 6f * env; thighRX = 6f * env; kneeLX = -4f * env; kneeRX = -4f * env;
                        break;
                    case "tiptoe":
                        toeLX = -26f * env; toeRX = -26f * env;
                        kneeLX = 4f * env; kneeRX = 4f * env;
                        rootY += 0.022f * env; spinePitch -= 1f * env;
                        break;
                    case "kick":
                    {
                        float swing = Mathf.Sin(Mathf.Clamp01(age / 0.9f) * Mathf.PI);
                        thighRX = 26f * swing * env;
                        kneeRX = -14f * (1f - swing) * env;
                        rootZ = -0.02f * env;
                        break;
                    }
                    case "stomp":
                        thighLX = 18f * env; kneeLX = -34f * env; footLX = 10f * env;
                        rootY -= 0.01f * Mathf.Abs(Mathf.Sin(age * 9f)) * env;
                        break;
                    case "kneel":
                        thighLX = 74f * env; thighRX = 46f * env;
                        kneeLX = -104f * env; kneeRX = -86f * env;
                        toeLX = 34f * env; toeRX = 30f * env;
                        rootY -= 0.26f * env; rootZ = -0.02f * env;
                        spinePitch += 6f * env; headPitch += 6f * env;
                        break;
                    case "shoulder":
                        headRoll += 12f * env; headPitch += 7f * env;
                        spineYaw += 5f * env; chestRoll += 4f * env;
                        rootZ = -0.035f * env;
                        break;
                    case "stroke":
                        armRX = 60f; armRZ = -20f; foreRX = 56f; foreRZ = -18f;
                        handRX = 8f; handRY = 5f;
                        headPitch += 5f * env; headRoll += 3f * env;
                        break;
                    case "point":
                        // 前臂留一点弯，避免整条手臂像根杆子横着戳出去（肩部权重会被拉长）。
                        armRX = 58f; armRZ = -14f; foreRX = 26f; handRX = 4f;
                        headYaw += 6f * env;
                        break;
                    case "shrug":
                        shoulderLZ += 12f * env; shoulderRZ -= 12f * env;
                        armLZ -= 6f * env; armRZ += 6f * env;
                        headPitch -= 3f * env;
                        break;
                    case "clap":
                        armLX = 40f; armRX = 40f; armLZ = -26f; armRZ = 26f;
                        foreLX = 56f; foreRX = 56f;
                        handLZ = Mathf.Sin(age * 12f) * 8f * env;
                        handRZ = -handLZ;
                        headPitch += 2f * env;
                        break;
                    case "listen":
                        headPitch += Mathf.Sin(t * 1.4f) * 1.2f * env;
                        headRoll += 1.2f * env;
                        break;
                    case "pose":
                        headRoll += 7f * env;
                        armLX = -4f; armRX = 2f;
                        foreLX = 12f; foreRX = 4f;
                        break;
                }
            }

            // 动作叠加完成后，把“绝对赋值”过的通道按 env 混回基线，保证出场/收尾都平滑。
            if (env < 0.999f)
            {
                armLX = Mathf.Lerp(bArmLX, armLX, env);
                armRX = Mathf.Lerp(bArmRX, armRX, env);
                armLZ = Mathf.LerpAngle(bArmLZ, armLZ, env);
                armRZ = Mathf.LerpAngle(bArmRZ, armRZ, env);
                foreLX = Mathf.Lerp(bForeLX, foreLX, env);
                foreRX = Mathf.Lerp(bForeRX, foreRX, env);
                foreLZ = Mathf.LerpAngle(bForeLZ, foreLZ, env);
                foreRZ = Mathf.LerpAngle(bForeRZ, foreRZ, env);
                handLX = Mathf.Lerp(bHandLX, handLX, env);
                handRX = Mathf.Lerp(bHandRX, handRX, env);
                handLZ = Mathf.Lerp(bHandLZ, handLZ, env);
                handRZ = Mathf.Lerp(bHandRZ, handRZ, env);
                thighLX = Mathf.Lerp(bThighLX, thighLX, env);
                thighRX = Mathf.Lerp(bThighRX, thighRX, env);
                kneeLX = Mathf.Lerp(bKneeLX, kneeLX, env);
                kneeRX = Mathf.Lerp(bKneeRX, kneeRX, env);
                shoulderLZ = Mathf.Lerp(bShoulderLZ, shoulderLZ, env);
                shoulderRZ = Mathf.Lerp(bShoulderRZ, shoulderRZ, env);
                toeLX = Mathf.Lerp(bToeLX, toeLX, env);
                toeRX = Mathf.Lerp(bToeRX, toeRX, env);
            }

            // V4.2.5：抬臂/屈肘幅度限幅。
            // 轴向标定结论（见 _art/axis/）：这套骨架的上臂「垂直抬高」是由 armZ 通道控制的，
            // armX 只负责前后摆。之前动作表里大量写 armRZ = -14 ~ -42，等于把整条上臂
            // 从下垂（约 +34）一路抬到水平以上，肩部蒙皮被拉成长条，看着就是手臂穿出身体。
            // 这里把 armZ 的下限锁在待机角度附近，动作最多比待机多抬 4°，彻底压住抬臂穿模。
            float loArmL = Mathf.Min(_armDownL - 4f, 16f);
            float loArmR = Mathf.Min(_armDownR - 4f, 16f);
            armLX = Mathf.Clamp(armLX, -14f, 14f);
            armRX = Mathf.Clamp(armRX, -14f, 14f);
            armLZ = Mathf.Clamp(armLZ, loArmL, 46f);
            armRZ = Mathf.Clamp(armRZ, loArmR, 46f);
            foreLX = Mathf.Clamp(foreLX, -30f, 46f);
            foreRX = Mathf.Clamp(foreRX, -30f, 46f);
            foreLZ = Mathf.Clamp(foreLZ, -14f, 14f);
            foreRZ = Mathf.Clamp(foreRZ, -14f, 14f);
            handLX = Mathf.Clamp(handLX, -12f, 12f);
            handRX = Mathf.Clamp(handRX, -12f, 12f);

            // 发梢与裙摆的延迟摆动。
            // 长发（马尾/侧发/发丝）在待机和抬臂时会被手臂、肩膀穿过去，表现为“头发扎进袖子”。
            // 这里按骨骼相对头部中心的左右位置，把发束绕前后轴向外张开，并略微往后摆，
            // 让发束始终挂在手臂外侧；刘海和脸前的那层头发阴影不动，免得额头露出来。
            float headX = _head != null ? _head.modelPos.x : 0f;
            for (int i = 0; i < _hair.Count; i++)
            {
                var h = _hair[i];
                float k = Mathf.Sin(t * 1.8f + i * 0.45f) * (0.7f + (i % 4) * 0.22f);
                float spread = 0f, back = 0f;
                if (!IsFrontHair(h.name))
                {
                    float dx = h.modelPos.x - headX;
                    float side = Mathf.Abs(dx) < 0.05f ? 0f : Mathf.Sign(dx);
                    spread = side * HairSpread;
                    back = -HairBack;
                }
                Rotate(h, back + k * 0.35f, 0f, k + spread, smooth);
            }
            for (int i = 0; i < _skirt.Count; i++)
            {
                var s = _skirt[i];
                float k = Mathf.Sin(t * 1.2f + i * 0.55f) * 1.4f;
                Rotate(s, k * 0.4f, 0f, k, smooth);
            }

            // 口型：只在说话角色且存在下颚骨时轻微开合。
            if (_jaw != null && _speaker)
            {
                float jaw = Mathf.Abs(Mathf.Sin(t * 7.8f)) * 3.2f;
                Rotate(_jaw, jaw, 0f, 0f, smooth);
            }

            // 骨骼应用：模型空间的 XYZ 旋转，再转回骨骼局部空间。
            Apply(headPitch, headYaw, headRoll, _head, smooth);
            Apply(neckPitch, neckYaw, 0f, _neck, smooth);
            Apply(chestPitch, 0f, chestRoll, _chest, smooth);
            Apply(spinePitch, spineYaw, 0f, _spine, smooth);
            Apply(hipsPitch, 0f, 0f, _hips, smooth);
            Apply(0f, 0f, shoulderLZ, _shoulderL, smooth);
            Apply(0f, 0f, shoulderRZ, _shoulderR, smooth);
            Apply(armLX, armLY, armLZ, _armL, smooth);
            Apply(armRX, armRY, armRZ, _armR, smooth);
            Apply(foreLX, foreLY, foreLZ, _foreL, smooth);
            Apply(foreRX, foreRY, foreRZ, _foreR, smooth);
            Apply(handLX, handLY, handLZ, _handL, smooth);
            Apply(handRX, handRY, handRZ, _handR, smooth);
            Apply(thighLX, 0f, 0f, _thighL, smooth);
            Apply(thighRX, 0f, 0f, _thighR, smooth);
            Apply(kneeLX, 0f, 0f, _kneeL, smooth);
            Apply(kneeRX, 0f, 0f, _kneeR, smooth);
            Apply(footLX, 0f, 0f, _footL, smooth);
            Apply(footRX, 0f, 0f, _footR, smooth);
            Apply(toeLX, 0f, 0f, _toeL, smooth);
            Apply(toeRX, 0f, 0f, _toeR, smooth);

            // 手指：握拳/合掌时逐节内收，让手部不再是一块僵硬的板子。
            if (fingerL > 0.01f || fingerR > 0.01f)
            {
                for (int i = 0; i < _fingersL.Count; i++)
                    Rotate(_fingersL[i], fingerL * 30f, 0f, 0f, smooth);
                for (int i = 0; i < _fingersR.Count; i++)
                    Rotate(_fingersR[i], fingerR * 30f, 0f, 0f, smooth);
            }
            else
            {
                for (int i = 0; i < _fingersL.Count; i++)
                    Rotate(_fingersL[i], 0f, 0f, 0f, smooth);
                for (int i = 0; i < _fingersR.Count; i++)
                    Rotate(_fingersR[i], 0f, 0f, 0f, smooth);
            }

            // 根节点连续位移与倾身：保证动作流畅，不做瞬时跳变。
            Vector3 targetPos = _rootBasePos + new Vector3(sway * 0.006f, rootY, rootZ);
            Quaternion targetRot = _rootBaseRot * Quaternion.Euler(rootPitch, rootYaw, rootRoll);
            _root.localPosition = Vector3.Lerp(_root.localPosition, targetPos, smooth);
            _root.localRotation = Quaternion.Slerp(_root.localRotation, targetRot, smooth);
        }

        private void AddTarget(int idx, float weight)
        {
            if (idx < 0 || idx >= _morphTargets.Length || weight <= 0f) return;
            if (weight > _morphTargets[idx]) _morphTargets[idx] = weight;
        }

        private static void FaceWeights(string mood, out float smile, out float angry, out float sad,
            out float cry, out float shy, out float surprise)
        {
            smile = angry = sad = cry = shy = surprise = 0f;
            switch (mood)
            {
                case "smile": smile = 28f; shy = 4f; break;
                case "shy": shy = 42f; smile = 10f; break;
                case "sad": sad = 32f; cry = 6f; break;
                case "cry": sad = 28f; cry = 44f; break;
                case "angry": angry = 34f; break;
                case "surprise": surprise = 38f; break;
                case "pose": smile = 12f; break;
                default: break;
            }
        }

        /// <summary>
        /// 表情通道驱动：眨眼按自然节奏循环，情绪表情跟随台词情绪平滑过渡，
        /// 说话角色带口型、聆听者闭嘴。模型没有对应表情时自动跳过。
        /// </summary>
        private void UpdateFace(float dt, float t)
        {
            if (_smr == null || _morphTargets.Length == 0) return;
            for (int i = 0; i < _morphTargets.Length; i++) _morphTargets[i] = 0f;

            // V4.2.4：按需求关闭眨眼。模型眨眼时要牵动整圈眼周顶点，
            // 在卡通着色下会露出一圈灰边，显得抽搐，这里直接让眼睛常开。
            if (_mBlink >= 0) _morphTargets[_mBlink] = 0f;
            else if (_mBlink2 >= 0) _morphTargets[_mBlink2] = 0f;

            float smile, angry, sad, cry, shy, surprise;
            FaceWeights(_faceMood, out smile, out angry, out sad, out cry, out shy, out surprise);
            AddTarget(_mSmile, smile);
            AddTarget(_mAngry, angry);
            AddTarget(_mSad, sad);
            AddTarget(_mCry, cry);
            AddTarget(_mShy, shy);
            AddTarget(_mSurprise, surprise);

            // V4.2.4c：按需求取消说话时的嘴部动作。口型形变会把嘴角与脸颊一起拉动，
            // 在卡通着色下嘴形会变得很夸张（像一直张着嘴），这里直接保持闭合表情。
            bool speakActive = false;
            if (speakActive)
            {
                _mouthPhase += dt * 9.4f;
                float env = 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(_mouthPhase * 0.37f));
                float open = (0.30f + 0.70f * Mathf.Abs(Mathf.Sin(_mouthPhase))) * 18f * env;
                int vowel = ((int)(_mouthPhase * 0.5f)) % 3;
                if (vowel < 0) vowel += 3;
                if (vowel == 0) AddTarget(_mMouthA, open);
                else if (vowel == 1) AddTarget(_mMouthI, open * 0.72f);
                else AddTarget(_mMouthU, open * 0.68f);
                if (_mMouthA < 0 && _mMouthI < 0 && _mMouthU < 0) AddTarget(_mMouthO, open * 0.8f);
            }

            float k = 1f - Mathf.Exp(-14f * dt);
            for (int i = 0; i < _morphWeights.Length; i++)
            {
                float target = _morphTargets[i];
                float cur = _morphWeights[i];
                if (Mathf.Abs(target - cur) < 0.04f) continue;
                float v = Mathf.Lerp(cur, target, k);
                _morphWeights[i] = v;
                _smr.SetBlendShapeWeight(i, v);
            }
        }

        private void ApplyMood(ref float headPitch, ref float headYaw, ref float headRoll,
            ref float neckPitch, ref float neckYaw, ref float chestPitch, ref float chestRoll,
            ref float spinePitch, ref float spineYaw, ref float hipsPitch,
            ref float armLX, ref float armLY, ref float armLZ,
            ref float armRX, ref float armRY, ref float armRZ,
            ref float foreLX, ref float foreRX,
            ref float shoulderLZ, ref float shoulderRZ,
            ref float thighLX, ref float thighRX, ref float kneeLX, ref float kneeRX)
        {
            switch (_mood)
            {
                case "smile":
                    headPitch -= 2.2f; headRoll += 3.5f; chestPitch -= 0.8f;
                    armLX -= 2f; armRX += 2f;
                    break;
                case "shy":
                    headPitch += 8f; headRoll -= 5f; spinePitch += 2f;
                    armLX = 24f; armRX = 24f; armLZ -= 6f; armRZ += 6f;
                    foreLX = 30f; foreRX = 30f; shoulderLZ += 3f; shoulderRZ -= 3f;
                    break;
                case "surprise":
                    headPitch -= 8f; headRoll += 1f; chestPitch -= 3f;
                    armLX -= 8f; armRX -= 8f;
                    break;
                case "sad":
                    headPitch += 12f; headRoll += 2f; spinePitch += 5f;
                    armLX = 8f; armRX = 8f; foreLX = 16f; foreRX = 16f;
                    break;
                case "angry":
                    headPitch -= 3f; headRoll -= 3f; spinePitch -= 1f;
                    armLX = 10f; armRX = 10f; foreLX = 40f; foreRX = 40f;
                    shoulderLZ += 5f; shoulderRZ -= 5f;
                    break;
                case "pose":
                    headRoll += 7f; spineYaw += 4f;
                    armLX -= 3f; armRX += 2f;
                    break;
                default:
                    break;
            }
        }

        private void Rotate(BoneState st, float x, float y, float z, float smooth)
        {
            if (st == null || st.bone == null || _root == null) return;
            Apply(x, y, z, st, smooth);
        }

        private void Apply(float x, float y, float z, BoneState st, float smooth)
        {
            if (st == null || st.bone == null || _root == null) return;
            // 绕“模型空间的三根身体轴”旋转，但作用在骨骼局部、叠加在父骨骼当前姿态之上：
            // 抬上臂会带动前臂，屈肘是相对上臂弯，而不是把前臂强行摆到世界某个角度。
            Quaternion delta = Quaternion.AngleAxis(z, st.axZ)
                             * Quaternion.AngleAxis(y, st.axY)
                             * Quaternion.AngleAxis(x, st.axX);
            Quaternion targetLocal = st.restLocalRot * delta;
            st.bone.localRotation = Quaternion.Slerp(st.bone.localRotation, targetLocal, smooth);
        }

        private static string Norm(string raw)
        {
            string s = (raw ?? "").Trim().ToLowerInvariant();
            int colon = s.LastIndexOf(':');
            if (colon >= 0) s = s.Substring(colon + 1);
            s = s.Replace("j_bip_c_", "").Replace("j_bip_l_", "left ").Replace("j_bip_r_", "right ");
            s = s.Replace("j_bip_", "").Replace("mixamorig", "").Replace("bip001", "").Replace("bip01", "");
            s = s.Replace("_", " ").Replace(".", " ").Replace("-", " ");
            while (s.Contains("  ")) s = s.Replace("  ", " ");
            return s.Trim();
        }

        private static bool HasToken(string s, string token)
        {
            if (s == null) return false;
            foreach (var p in s.Split(' '))
                if (p == token) return true;
            return false;
        }

        private static bool IsLeft(string s) { return s.Contains("左") || s.Contains("left") || HasToken(s, "l"); }
        private static bool IsRight(string s) { return s.Contains("右") || s.Contains("right") || HasToken(s, "r"); }

        private static bool IsHead(string s)
        {
            if (s == "頭" || s == "头" || s == "head") return true;
            if (s.Contains("head") && !s.Contains("headgear") && !s.Contains("forehead")) return true;
            return false;
        }

        private static bool IsNeck(string s)
        {
            if (s == "首" || s == "neck") return true;
            return s.Contains("neck") && !s.Contains("necklace");
        }

        private static bool IsJaw(string s)
        {
            return s == "口" || s == "jaw" || s == "mouth" || s.Contains("jaw");
        }

        private static bool IsChest(string s)
        {
            if (s == "上半身2" || s == "上半身3" || s == "chest" || s == "upperchest") return true;
            if (s.Contains("spine2") || s.Contains("spine3")) return true;
            return s.Contains("chest") && !s.Contains("chestnut");
        }

        private static bool IsSpine(string s)
        {
            if (s == "上半身" || s == "spine" || s == "waist") return true;
            return s.Contains("spine") && !s.Contains("spine1") && !s.Contains("spine2") && !s.Contains("spine3");
        }

        private static bool IsHips(string s)
        {
            if (s == "下半身" || s == "hips" || s == "hip" || s == "pelvis") return true;
            return s.Contains("hips") || s.Contains("pelvis");
        }

        private static bool IsCenter(string s)
        {
            return s == "センター" || s == "center" || s == "root";
        }

        private static bool IsShoulder(string s) { return s.Contains("shoulder") || s.Contains("肩") || s.Contains("clavicle"); }

        private static bool IsUpperArm(string s)
        {
            if (s.Contains("forearm") || s.Contains("lowerarm") || s.Contains("lower arm") || s.Contains("腕捩")) return false;
            if (s.Contains("upperarm") || s.Contains("upper arm") || s.Contains("上臂")) return true;
            if (s == "腕" || s.Contains("腕")) return true;
            if (s.Contains("arm")) return true;
            return false;
        }

        private static bool IsForearm(string s)
        {
            if (s.Contains("forearm") || s.Contains("lowerarm") || s.Contains("lower arm") || s.Contains("elbow")) return true;
            return s.Contains("ひじ") || s.Contains("肘");
        }

        private static bool IsHand(string s)
        {
            if (s.Contains("finger") || s.Contains("thumb") || s.Contains("index") || s.Contains("pinky")) return false;
            if (s == "手首" || s.Contains("手首")) return true;
            if (s.Contains("hand") || s.Contains("wrist")) return true;
            return false;
        }

        private static bool IsThigh(string s)
        {
            // 足IK/足IK親是 IK 目标骨，不是大腿；旋转它会把整条腿甩飞。
            if (s.Contains("ik") || s.Contains("ＩＫ") || s.Contains("ｉｋ") || s.Contains("ik親")) return false;
            if (s.Contains("upleg") || s.Contains("thigh") || s.Contains("大腿")) return true;
            if (s == "足" || s == "leg") return true;
            if (s.Contains("足") && !s.Contains("足首") && !s.Contains("ひざ") && !s.Contains("膝")) return true;
            return false;
        }

        private static bool IsKnee(string s)
        {
            if (s.Contains("knee") || s.Contains("calf") || s.Contains("shin") || s.Contains("lowerleg")) return true;
            if (s.Contains("ひざ") || s.Contains("膝")) return true;
            if (s.Contains("leg") && !s.Contains("upleg") && !s.Contains("thigh")) return true;
            return false;
        }

        private static bool IsFoot(string s)
        {
            if (s.Contains("toe") || s.Contains("つま先")) return false;
            if (s.Contains("foot") || s.Contains("ankle")) return true;
            if (s.Contains("足首")) return true;
            return false;
        }
    }
}


