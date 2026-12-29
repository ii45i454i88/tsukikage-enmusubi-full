using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

namespace Tsukikage.EditorTools
{
    /// <summary>
    /// V4.2.5 动作穿模检测：把 CharacterRig 的每个动作锁到中段姿势，
    /// 量骨骼间距（手-躯干 / 手-骨盆 / 手-头 / 手腕-同侧大腿），
    /// 并把姿势 BakeMesh 成静态网格渲染，供人工复核穿模与比例。
    /// </summary>
    public static class ActionCheck
    {
        static readonly string[] Actions =
        {
            "angry", "behind", "blush", "bow", "chest", "clap", "cover", "crossarm", "cry", "fist",
            "grab", "hair", "handhold", "happy", "headpat", "hug", "kick", "kiss", "kneel", "lap",
            "lean", "lie", "listen", "look", "nod", "point", "pose", "pray", "reach", "recoil",
            "run", "sad", "shake", "shoulder", "shrug", "shy", "sigh", "sit", "smile", "stand",
            "stomp", "stroke", "surprise", "surprised", "think", "tiptoe", "touch", "tremble",
            "turn", "walk", "wave"
        };

        const float BodyRadius = 0.095f;
        const float HeadRadius = 0.105f;
        const float ThighRadius = 0.065f;

        public static void Run()
        {
            string outDir = @"D:\galagame\_art\actions";
            Directory.CreateDirectory(outDir);

            var camGo = new GameObject("ActionCam");
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.80f, 0.88f, 0.96f, 1f);
            cam.fieldOfView = 27f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 60f;
            // 模型正面朝 -Z，相机必须放在 -Z 侧，否则拍到的全是后脑勺。
            cam.transform.position = new Vector3(0f, 0.98f, -4.6f);
            cam.transform.LookAt(new Vector3(0f, 0.86f, 0f));

            var keyGo = new GameObject("ActionKey");
            var key = keyGo.AddComponent<Light>();
            key.type = LightType.Directional;
            key.transform.rotation = Quaternion.Euler(34f, 152f, 0f);
            key.intensity = 0.95f;
            var fillGo = new GameObject("ActionFill");
            var fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.transform.rotation = Quaternion.Euler(10f, 28f, 0f);
            fill.intensity = 0.42f;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.58f, 0.60f, 0.64f);

            const int W = 760, H = 940;
            var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
            rt.antiAliasing = 2;
            cam.targetTexture = rt;
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);

            var sb = new StringBuilder();
            string[] whos = { "sui", "shio" };
            foreach (var who in whos)
            {
                var anchor = new GameObject("ActionAnchor_" + who);
                string err;
                var inst = ModelLoader3D.LoadBuiltin(who, anchor.transform, out err);
                if (inst == null || inst.root == null || inst.rig == null)
                {
                    sb.AppendLine(who + " LOAD_FAIL " + err);
                    Debug.Log("[ACTION] " + who + " LOAD_FAIL " + err);
                    continue;
                }
                inst.root.transform.position = Vector3.zero;
                inst.root.transform.rotation = Quaternion.identity;
                var b = MapBones(inst.root.transform);
                var smr = inst.root.GetComponentInChildren<SkinnedMeshRenderer>(true);
                sb.AppendLine("=== " + who + " bones=" + b.Count
                    + " smrBones=" + (smr != null && smr.bones != null ? smr.bones.Length : 0)
                    + " " + BoneReport(b));

                // batchmode 下 SkinnedMeshRenderer 的骨骼矩阵会锁在第一次渲染的姿势上，
                // 后续无论怎么改骨骼，画出来都是第一张的样子。所以不直接渲染蒙皮网格，
                // 而是每个动作 BakeMesh 成静态网格再画，拍到的就一定是当前姿势。
                var bakeGo = new GameObject("BakeView_" + who);
                var mf = bakeGo.AddComponent<MeshFilter>();
                var mr = bakeGo.AddComponent<MeshRenderer>();
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                if (smr != null)
                {
                    mr.sharedMaterials = smr.sharedMaterials;
                    bakeGo.transform.SetPositionAndRotation(smr.transform.position, smr.transform.rotation);
                    bakeGo.transform.localScale = smr.transform.lossyScale;
                    smr.enabled = false;
                }

                foreach (var act in Actions)
                {
                    inst.rig.DebugSetAction(act, 1.2f);
                    inst.rig.SendMessage("LateUpdate", SendMessageOptions.DontRequireReceiver);
                    inst.rig.SendMessage("LateUpdate", SendMessageOptions.DontRequireReceiver);
                    Physics.SyncTransforms();

                    float handBody = 9f, handHips = 9f, handHead = 9f, wristThigh = 9f;
                    string worst = "-";
                    if (b.ContainsKey("handL") && b.ContainsKey("handR"))
                    {
                        Vector3 spine = b.ContainsKey("spine") ? b["spine"].position : Vector3.zero;
                        Vector3 chest = b.ContainsKey("chest") ? b["chest"].position : spine;
                        Vector3 hips = b.ContainsKey("hips") ? b["hips"].position : spine;
                        Vector3 head = b.ContainsKey("head") ? b["head"].position : chest;
                        foreach (var hn in new[] { "handL", "handR" })
                        {
                            Vector3 h = b[hn].position;
                            float dBody = Mathf.Min(DistPointSeg(h, spine, chest), DistPointSeg(h, chest, head));
                            float dHips = Vector3.Distance(h, hips);
                            float dHead = Vector3.Distance(h, head);
                            string side = hn == "handL" ? "thighL" : "thighR";
                            string knee = hn == "handL" ? "legL" : "legR";
                            float dThigh = 9f;
                            if (b.ContainsKey(side))
                                dThigh = DistPointSeg(h, b[side].position, b.ContainsKey(knee) ? b[knee].position : b[side].position);
                            if (dBody < handBody) { handBody = dBody; worst = act + "/" + hn; }
                            if (dHips < handHips) handHips = dHips;
                            if (dHead < handHead) handHead = dHead;
                            if (dThigh < wristThigh) wristThigh = dThigh;
                        }
                    }
                    bool bad = handBody < BodyRadius || handHips < BodyRadius * 1.15f
                        || handHead < HeadRadius || wristThigh < ThighRadius;
                    sb.AppendLine(string.Format(
                        "{0,-3} {1,-10} body={2:F3} hips={3:F3} head={4:F3} thigh={5:F3} {6}",
                        bad ? "!!" : "ok", act, handBody, handHips, handHead, wristThigh, worst));

                    RenderPose(smr, mf, cam, rt, tex, Path.Combine(outDir, who + "_" + act + ".png"));
                }

                // 脸部特写：核对眼部大小、血色、接缝与黑点。先回到站姿。
                inst.rig.DebugSetAction("stand", 1.2f);
                inst.rig.SendMessage("LateUpdate", SendMessageOptions.DontRequireReceiver);
                inst.rig.SendMessage("LateUpdate", SendMessageOptions.DontRequireReceiver);
                Physics.SyncTransforms();
                cam.transform.position = new Vector3(0f, 1.44f, -1.15f);
                cam.transform.LookAt(new Vector3(0f, 1.42f, 0f));
                cam.fieldOfView = 26f;
                RenderPose(smr, mf, cam, rt, tex, Path.Combine(outDir, who + "_faceclose.png"));
                cam.transform.position = new Vector3(0f, 0.98f, -4.6f);
                cam.transform.LookAt(new Vector3(0f, 0.86f, 0f));
                cam.fieldOfView = 27f;

                inst.root.SetActive(false);
                UnityEngine.Object.DestroyImmediate(anchor);
            }

            File.WriteAllText(@"D:\galagame\_art\action_check.txt", sb.ToString(), new UTF8Encoding(true));
            Debug.Log("[ACTION] done");
            cam.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(rt);
        }

        static void RenderPose(SkinnedMeshRenderer smr, MeshFilter mf, Camera cam,
            RenderTexture rt, Texture2D tex, string path)
        {
            if (smr != null && mf != null)
            {
                var baked = new Mesh();
                smr.BakeMesh(baked);
                mf.sharedMesh = baked;
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                tex.Apply();
                RenderTexture.active = null;
                File.WriteAllBytes(path, tex.EncodeToPNG());
                mf.sharedMesh = null;
                UnityEngine.Object.DestroyImmediate(baked);
            }
            else
            {
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                tex.Apply();
                RenderTexture.active = null;
                File.WriteAllBytes(path, tex.EncodeToPNG());
            }
        }

        static float DistPointSeg(Vector3 p, Vector3 a, Vector3 b)
        {
            Vector3 ab = b - a;
            float len2 = ab.sqrMagnitude;
            if (len2 < 1e-8f) return Vector3.Distance(p, a);
            float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / len2);
            return Vector3.Distance(p, a + ab * t);
        }

        static Dictionary<string, Transform> MapBones(Transform root)
        {
            var map = new Dictionary<string, Transform>();
            var wanted = new Dictionary<string, string>
            {
                { "頭", "head" }, { "首", "neck" }, { "上半身2", "chest" }, { "上半身", "spine" },
                { "下半身", "hips" }, { "左腕", "armL" }, { "右腕", "armR" },
                { "左ひじ", "foreL" }, { "右ひじ", "foreR" },
                { "左手首", "handL" }, { "右手首", "handR" },
                { "左足", "thighL" }, { "右足", "thighR" }, { "左ひざ", "legL" }, { "右ひざ", "legR" }
            };
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name;
                int cut = n.IndexOf('_');
                cut = cut >= 0 ? n.IndexOf('_', cut + 1) : -1;
                string bare = cut >= 0 ? n.Substring(cut + 1) : n;
                if (wanted.ContainsKey(bare) && !map.ContainsKey(wanted[bare]))
                    map[wanted[bare]] = t;
            }
            return map;
        }

        static string BoneReport(Dictionary<string, Transform> b)
        {
            var sb = new StringBuilder();
            foreach (var kv in b) sb.Append(kv.Key).Append("@").Append(kv.Value.position.ToString("F2")).Append(" ");
            return sb.ToString();
        }
    }
}
