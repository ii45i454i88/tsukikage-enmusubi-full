using System.IO;
using UnityEngine;

namespace Tsukikage.EditorTools
{
    /// <summary>最小验证：只加载 shio、只摆 wave 姿势、渲一张，顺带打印 SkinnedMeshRenderer 骨骼信息。</summary>
    public static class QuickPose
    {
        public static void Run()
        {
            string outDir = @"D:\galagame\_art\actions";
            Directory.CreateDirectory(outDir);

            var camGo = new GameObject("QCam");
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.80f, 0.88f, 0.96f, 1f);
            cam.fieldOfView = 27f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 60f;
            cam.transform.position = new Vector3(0f, 0.98f, -4.6f);
            cam.transform.LookAt(new Vector3(0f, 0.86f, 0f));

            var keyGo = new GameObject("QKey");
            var key = keyGo.AddComponent<Light>();
            key.type = LightType.Directional;
            key.transform.rotation = Quaternion.Euler(34f, 152f, 0f);
            key.intensity = 0.95f;
            var fillGo = new GameObject("QFill");
            var fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.transform.rotation = Quaternion.Euler(10f, 28f, 0f);
            fill.intensity = 0.42f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.58f, 0.60f, 0.64f);

            const int W = 760, H = 940;
            var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
            rt.antiAliasing = 2;
            cam.targetTexture = rt;
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);

            var anchor = new GameObject("QAnchor");
            string err;
            var inst = ModelLoader3D.LoadBuiltin("shio", anchor.transform, out err);
            if (inst == null || inst.root == null) { Debug.Log("[QP] LOAD FAIL " + err); return; }
            inst.root.transform.position = Vector3.zero;
            inst.root.transform.rotation = Quaternion.identity;

            var smrs = inst.root.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            Debug.Log("[QP] smrCount=" + smrs.Length);
            foreach (var s in smrs)
            {
                s.updateWhenOffscreen = true;
                Debug.Log("[QP] smr " + s.name + " bones=" + (s.bones != null ? s.bones.Length : 0)
                    + " rootBone=" + (s.rootBone != null ? s.rootBone.name : "null")
                    + " sharedMesh=" + (s.sharedMesh != null ? s.sharedMesh.name : "null"));
                if (s.bones != null)
                {
                    foreach (var b in s.bones)
                    {
                        if (b == null) continue;
                        if (b.name.Contains("左腕") || b.name.Contains("右腕"))
                            Debug.Log("[QP]   bone " + b.name + " rot=" + b.localRotation.eulerAngles.ToString("F1")
                                + " pos=" + b.position.ToString("F2")
                                + " parent=" + (b.parent != null ? b.parent.name : "null"));
                    }
                }
            }

            // 直接手工转右腕 90 度，看渲染是否跟着变
            Transform armR = null;
            foreach (var t in inst.root.GetComponentsInChildren<Transform>(true))
                if (t.name == "B_0_右腕" || t.name.EndsWith("_右腕")) { armR = t; break; }
            Debug.Log("[QP] manual armR=" + (armR != null ? armR.name + " before=" + armR.localRotation.eulerAngles.ToString("F1") : "NOT FOUND"));

            inst.rig.DebugSetAction("wave", 1.2f);
            inst.rig.SendMessage("LateUpdate", SendMessageOptions.DontRequireReceiver);
            inst.rig.SendMessage("LateUpdate", SendMessageOptions.DontRequireReceiver);
            Physics.SyncTransforms();
            Debug.Log("[QP] after rig: " + inst.rig.DebugPose());
            if (armR != null)
                Debug.Log("[QP] armR now=" + armR.localRotation.eulerAngles.ToString("F1"));

            cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(outDir, "quick_wave.png"), tex.EncodeToPNG());

            // 再试：手动把右腕转 90°，强制重烘焙网格
            if (armR != null)
            {
                armR.localRotation = Quaternion.Euler(0f, 0f, 90f) * armR.localRotation;
                Physics.SyncTransforms();
                var skin = inst.root.GetComponentInChildren<SkinnedMeshRenderer>(true);
                if (skin != null && skin.sharedMesh != null)
                {
                    var baked = new Mesh();
                    skin.BakeMesh(baked);
                    Debug.Log("[QP] baked verts=" + baked.vertexCount + " bounds=" + baked.bounds.size.ToString("F2"));
                }
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
                tex.Apply();
                RenderTexture.active = null;
                File.WriteAllBytes(Path.Combine(outDir, "quick_wave2.png"), tex.EncodeToPNG());
            }
        }
    }
}
