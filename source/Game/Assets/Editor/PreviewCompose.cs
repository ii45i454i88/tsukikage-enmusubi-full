using System.IO;
using UnityEditor;
using UnityEngine;

namespace Tsukikage.EditorTools
{
    /// <summary>
    /// 模拟游戏里的 3D 舞台合成：角色先渲到透明 RT（开 MSAA），再用 StageUI 着色器叠到背景色上。
    /// 用来验证「角色外轮廓黑描边」是否真的消失，同时把手臂摆到待机角度核对手的位置。
    /// </summary>
    public static class PreviewCompose
    {
        public static void Run()
        {
            var camGo = new GameObject("ComposeCam");
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            cam.fieldOfView = 28f;
            camGo.transform.position = new Vector3(0f, 0.85f, -3.95f);
            camGo.transform.LookAt(new Vector3(0f, 0.85f, 0f));

            var keyGo = new GameObject("ComposeKey");
            var key = keyGo.AddComponent<Light>();
            key.type = LightType.Directional;
            key.intensity = 1.05f;
            key.color = new Color(1f, 0.97f, 0.93f);
            keyGo.transform.rotation = Quaternion.Euler(18f, -28f, 0f);

            var fillGo = new GameObject("ComposeFill");
            var fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.intensity = 0.55f;
            fill.color = new Color(0.72f, 0.80f, 1f);
            fillGo.transform.rotation = Quaternion.Euler(25f, 145f, 0f);

            var frontGo = new GameObject("ComposeFront");
            var front = frontGo.AddComponent<Light>();
            front.type = LightType.Directional;
            front.intensity = 0.22f;
            front.color = new Color(1f, 0.95f, 0.92f);
            frontGo.transform.rotation = Quaternion.Euler(6f, 0f, 0f);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.57f, 0.62f);

            var rt = new RenderTexture(1400, 1200, 24, RenderTextureFormat.ARGB32);
            rt.antiAliasing = 2;
            rt.Create();
            cam.targetTexture = rt;

            var uiShader = Resources.Load<Shader>("Shaders/StageUI");
            Material compose = uiShader != null ? new Material(uiShader) : null;
            Debug.Log("[COMPOSE] stage ui shader=" + (uiShader != null ? uiShader.name : "NULL"));

            string err;
            var m = ModelLoader3D.LoadBuiltin("shio", null, out err);
            if (m != null && m.root != null)
            {
                PoseArm(m.root.transform, "左腕", -40f);
                PoseArm(m.root.transform, "右腕", 40f);
                cam.Render();
                Compose(rt, compose, "shio_idle40");
                Object.DestroyImmediate(m.root);
            }
            else Debug.LogError("[COMPOSE] shio load failed: " + err);

            m = ModelLoader3D.LoadBuiltin("shio", null, out err);
            if (m != null && m.root != null)
            {
                PoseArm(m.root.transform, "左腕", -34f);
                PoseArm(m.root.transform, "右腕", 34f);
                cam.Render();
                Compose(rt, compose, "shio_idle34");
                Object.DestroyImmediate(m.root);
            }

            m = ModelLoader3D.LoadBuiltin("sui", null, out err);
            if (m != null && m.root != null)
            {
                cam.Render();
                Compose(rt, compose, "sui_tpose");
                Object.DestroyImmediate(m.root);
            }

            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(camGo);
            Object.DestroyImmediate(keyGo);
            Object.DestroyImmediate(fillGo);
            Object.DestroyImmediate(frontGo);
            Debug.Log("[COMPOSE] done");
        }

        private static void PoseArm(Transform root, string boneKey, float degZ)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>())
            {
                if (t.name.Contains(boneKey))
                {
                    t.localRotation = Quaternion.Euler(0f, 0f, degZ);
                    Debug.Log("[COMPOSE] pose " + t.name + " z=" + degZ);
                    return;
                }
            }
            Debug.LogWarning("[COMPOSE] bone not found: " + boneKey);
        }

        private static void Compose(RenderTexture src, Material mat, string name)
        {
            var dst = new RenderTexture(src.width, src.height, 0, RenderTextureFormat.ARGB32);
            dst.Create();
            var old = RenderTexture.active;
            Graphics.SetRenderTarget(dst);
            GL.Clear(true, true, new Color(0.52f, 0.70f, 0.86f, 1f));
            if (mat != null) Graphics.Blit(src, dst, mat);
            else Graphics.Blit(src, dst);

            RenderTexture.active = dst;
            var tex = new Texture2D(src.width, src.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, src.width, src.height), 0, 0);
            tex.Apply();
            File.WriteAllBytes(@"D:\galagame\_art\compose_" + name + ".png", tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            RenderTexture.active = old;
            dst.Release();
            Object.DestroyImmediate(dst);
            Debug.Log("[COMPOSE] saved compose_" + name + ".png");
        }
    }
}


