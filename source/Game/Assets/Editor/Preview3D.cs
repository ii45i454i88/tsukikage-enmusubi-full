using System.IO;
using UnityEditor;
using UnityEngine;

namespace Tsukikage.EditorTools
{
    /// <summary>离线预览内置 3D 模型：确认加载后的实际包围盒与画面位置（不参与打包）。</summary>
    public static class Preview3D
    {
        public static void Run()
        {
            var camGo = new GameObject("PreviewCam");
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.08f, 0.09f, 0.12f, 1f);
            cam.fieldOfView = 28f;
            camGo.transform.position = new Vector3(0f, 0.85f, -3.95f);
            camGo.transform.LookAt(new Vector3(0f, 0.85f, 0f));

            var keyGo = new GameObject("PreviewLight");
            var key = keyGo.AddComponent<Light>();
            key.type = LightType.Directional;
            key.intensity = 1.05f;
            key.color = new Color(1f, 0.97f, 0.93f);
            keyGo.transform.rotation = Quaternion.Euler(18f, -28f, 0f);

            var fillGo = new GameObject("PreviewFill");
            var fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.intensity = 0.55f;
            fill.color = new Color(0.72f, 0.80f, 1f);
            fillGo.transform.rotation = Quaternion.Euler(25f, 145f, 0f);

            var frontGo = new GameObject("PreviewFront");
            var front = frontGo.AddComponent<Light>();
            front.type = LightType.Directional;
            front.intensity = 0.22f;
            front.color = new Color(1f, 0.95f, 0.92f);
            frontGo.transform.rotation = Quaternion.Euler(6f, 0f, 0f);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.57f, 0.62f);

            var rt = new RenderTexture(1400, 1200, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;

            foreach (string who in new[] { "sui", "shio" })
            {
                string err;
                var m = ModelLoader3D.LoadBuiltin(who, null, out err);
                if (m == null || m.root == null)
                {
                    Debug.LogError("[PREVIEW] " + who + " failed: " + err);
                    continue;
                }
                var smr = m.root.GetComponentInChildren<SkinnedMeshRenderer>();
                if (smr != null)
                {
                    Debug.Log("[PREVIEW] " + who
                        + " root=" + m.root.transform.position.ToString("F3")
                        + " boundsCenter=" + smr.bounds.center.ToString("F3")
                        + " boundsSize=" + smr.bounds.size.ToString("F3"));
                }
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                tex.Apply();
                File.WriteAllBytes(@"D:\galagame\_art\preview3d_" + who + ".png", tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                RenderTexture.active = null;
                Object.DestroyImmediate(m.root);
            }

            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            Debug.Log("[PREVIEW] done");
        }
    }
}
