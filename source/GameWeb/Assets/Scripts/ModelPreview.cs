using System.Collections;
using System.IO;
using UnityEngine;

namespace Tsukikage
{
    /// <summary>
    /// 单模型预览模式：给美术/QA 用来逐个检查上传模型的骨架、贴图、眼部与表情是否正常。
    /// 用法：月影缘结.exe -preview=D:\path\model.pmx -previewmood=smile -previewaction=wave
    ///      -previewview=face（大头照，检查眼睛）/ full（全身）
    ///      -shot=D:\out.png -shotdelay=2
    /// </summary>
    public static class ModelPreview
    {
        public static IEnumerator Run(string path, string mood, string action, string view)
        {
            var app = GameApp.I;
            if (app != null && app.Canvas != null) app.Canvas.enabled = false;
            if (app != null && app.UIRoot != null) app.UIRoot.gameObject.SetActive(false);

            var camGo = new GameObject("PreviewCamera");
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.79f, 0.84f, 0.89f, 1f);
            float autoFov = view == "face" ? 26f : 30f;
            cam.fieldOfView = app != null && app.PreviewFov > 1f ? app.PreviewFov : autoFov;
            cam.nearClipPlane = 0.02f;
            cam.farClipPlane = 50f;
            float lookY = view == "face" ? 1.50f : 0.86f;
            float dist = view == "face" ? 1.15f : 3.1f;
            if (app != null && app.PreviewY > 0.05f) lookY = app.PreviewY;
            if (app != null && app.PreviewDist > 0.1f) dist = app.PreviewDist;
            cam.transform.position = new Vector3(0f, lookY, -dist);
            cam.transform.LookAt(new Vector3(0f, lookY, 0f));

            var keyGo = new GameObject("PreviewKey");
            var key = keyGo.AddComponent<Light>();
            key.type = LightType.Directional;
            key.color = new Color(1f, 0.97f, 0.92f);
            key.intensity = 0.85f;
            keyGo.transform.rotation = Quaternion.Euler(22f, 156f, 0f);

            var fillGo = new GameObject("PreviewFill");
            var fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.color = new Color(0.72f, 0.80f, 1f);
            fill.intensity = 0.32f;
            fillGo.transform.rotation = Quaternion.Euler(8f, -52f, 0f);

            var rimGo = new GameObject("PreviewRim");
            var rim = rimGo.AddComponent<Light>();
            rim.type = LightType.Directional;
            rim.color = new Color(1f, 0.86f, 0.9f);
            rim.intensity = 0.22f;
            rimGo.transform.rotation = Quaternion.Euler(14f, 20f, 0f);

            var anchor = new GameObject("PreviewAnchor").transform;

            Debug.Log("[PREVIEW] file=" + path + " view=" + view + " mood=" + mood + " action=" + action);
            if (!File.Exists(path))
            {
                Debug.LogError("[PREVIEW] 文件不存在：" + path);
                yield break;
            }

            byte[] bytes = File.ReadAllBytes(path);
            string error;
            var data = PMXLoader.Load(bytes, out error);
            if (data == null)
            {
                Debug.LogError("[PREVIEW] 读取失败：" + error);
                yield break;
            }
            Debug.Log("[PREVIEW] parsed verts=" + data.vertices.Count + " bones=" + data.bones.Count
                + " mats=" + data.materials.Count + " tex=" + data.textures.Count
                + " morphs=" + data.morphs.Count + " height=" + data.height.ToString("0.000")
                + " addUv=" + data.additionalUvs);

            var inst = PMXModelBuilder.Build(data, anchor, Path.GetDirectoryName(path), null, false);
            if (inst.root == null)
            {
                Debug.LogError("[PREVIEW] 构建失败：" + inst.error);
                yield break;
            }
            Debug.Log("[PREVIEW] built " + inst.detail + " skins=" + inst.skinned);

            if (inst.rig != null)
            {
                inst.rig.FreezeFace = true;
                inst.rig.SetPerformance(true, string.IsNullOrEmpty(mood) ? "normal" : mood, "",
                    string.IsNullOrEmpty(action) ? null : action);
            }

            if (app != null && !string.IsNullOrEmpty(app.PreviewHide))
            {
                var tokens = app.PreviewHide.Split(',');
                int hidden = 0;
                foreach (var r in inst.root.GetComponentsInChildren<Renderer>(true))
                {
                    foreach (var m in r.materials)
                    {
                        if (m == null) continue;
                        foreach (var tk in tokens)
                        {
                            if (tk.Length > 0 && m.name.IndexOf(tk, System.StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                m.SetFloat("_Cutoff", 2f);
                                hidden++;
                                break;
                            }
                        }
                    }
                }
                Debug.Log("[PREVIEW] hidden materials=" + hidden + " by=" + app.PreviewHide);
            }

            yield return new WaitForSecondsRealtime(1.1f);

            // 张嘴/眨眼需要一点时间过渡，再等一拍截图。
            yield return new WaitForSecondsRealtime(0.35f);
            if (inst.rig != null) Debug.Log("[PREVIEW][Pose] " + inst.rig.DebugPose());
            string shot = app != null ? app.ShotPath : null;
            if (!string.IsNullOrEmpty(shot))
            {
                ScreenCapture.CaptureScreenshot(shot);
                Debug.Log("[PREVIEW] shot=" + shot);
            }
            yield return new WaitForSecondsRealtime(0.6f);
            Debug.Log("[PREVIEW] done " + Path.GetFileName(path));
            Application.Quit();
        }
    }
}
