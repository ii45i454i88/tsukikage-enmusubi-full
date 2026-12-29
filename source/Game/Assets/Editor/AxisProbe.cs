using System.IO;
using UnityEngine;

namespace Tsukikage.EditorTools
{
    /// <summary>轴向标定：单独给右腕/右ひじ施加 X/Y/Z 旋转，渲一组对照图，确定哪根轴控制抬臂。</summary>
    public static class AxisProbe
    {
        public static void Run()
        {
            string outDir = @"D:\galagame\_art\axis";
            Directory.CreateDirectory(outDir);

            var camGo = new GameObject("AxisCam");
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.80f, 0.88f, 0.96f, 1f);
            cam.fieldOfView = 27f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 60f;
            cam.transform.position = new Vector3(0f, 0.98f, -4.6f);
            cam.transform.LookAt(new Vector3(0f, 0.86f, 0f));

            var keyGo = new GameObject("AxisKey");
            var key = keyGo.AddComponent<Light>();
            key.type = LightType.Directional;
            key.transform.rotation = Quaternion.Euler(34f, 152f, 0f);
            key.intensity = 0.95f;
            var fillGo = new GameObject("AxisFill");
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

            var anchor = new GameObject("AxisAnchor");
            string err;
            var inst = ModelLoader3D.LoadBuiltin("shio", anchor.transform, out err);
            if (inst == null || inst.root == null) { Debug.Log("[AX] LOAD FAIL " + err); return; }
            inst.root.transform.position = Vector3.zero;
            inst.root.transform.rotation = Quaternion.identity;

            var smr = inst.root.GetComponentInChildren<SkinnedMeshRenderer>(true);
            var bakeGo = new GameObject("AxisBake");
            var mf = bakeGo.AddComponent<MeshFilter>();
            var mr = bakeGo.AddComponent<MeshRenderer>();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.sharedMaterials = smr.sharedMaterials;
            bakeGo.transform.SetPositionAndRotation(smr.transform.position, smr.transform.rotation);
            bakeGo.transform.localScale = smr.transform.lossyScale;
            smr.enabled = false;

            Transform armR = null, foreR = null;
            foreach (var t in inst.root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.EndsWith("_右腕")) armR = t;
                else if (t.name.EndsWith("_右ひじ")) foreR = t;
            }
            if (armR == null) { Debug.Log("[AX] arm not found"); return; }
            var bindArm = armR.localRotation;
            var bindFore = foreR != null ? foreR.localRotation : Quaternion.identity;
            Debug.Log("[AX] bindArm=" + bindArm.eulerAngles.ToString("F1") + " bindFore=" + bindFore.eulerAngles.ToString("F1"));

            string[] labels = { "bind", "x+30", "x-30", "y+30", "y-30", "z+30", "z-30" };
            for (int i = 0; i < labels.Length; i++)
            {
                armR.localRotation = bindArm;
                if (foreR != null) foreR.localRotation = bindFore;
                switch (labels[i])
                {
                    case "x+30": armR.localRotation = bindArm * Quaternion.Euler(30, 0, 0); break;
                    case "x-30": armR.localRotation = bindArm * Quaternion.Euler(-30, 0, 0); break;
                    case "y+30": armR.localRotation = bindArm * Quaternion.Euler(0, 30, 0); break;
                    case "y-30": armR.localRotation = bindArm * Quaternion.Euler(0, -30, 0); break;
                    case "z+30": armR.localRotation = bindArm * Quaternion.Euler(0, 0, 30); break;
                    case "z-30": armR.localRotation = bindArm * Quaternion.Euler(0, 0, -30); break;
                }
                Physics.SyncTransforms();
                var baked = new Mesh();
                smr.BakeMesh(baked);
                mf.sharedMesh = baked;
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
                tex.Apply();
                RenderTexture.active = null;
                File.WriteAllBytes(Path.Combine(outDir, "axis_" + labels[i].Replace("+", "p").Replace("-", "m") + ".png"), tex.EncodeToPNG());
                mf.sharedMesh = null;
                Object.DestroyImmediate(baked);
            }
            Debug.Log("[AX] done");
        }
    }
}
