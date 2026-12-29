using System;
using System.IO;
using UnityEngine;

namespace Tsukikage
{
    public static class ModelLoader3D
    {
        public static readonly string[] SupportedExtensions =
        {
            ".pmx", ".glb", ".gltf", ".vrm", ".obj", ".zip"
        };

        public static string BuiltinLabel(string who)
        {
            return who == "sui" ? "内置 3D · 新月冰冰" : who == "shio" ? "内置 3D · 泠鸢" : "内置 3D";
        }

        public static ModelInstance3D LoadCustom(string who, string path, Transform anchor, out string error)
        {
            error = null;
            string ext = Path.GetExtension(path ?? "").ToLowerInvariant();
            try
            {
                if (ext == ".pmx")
                {
                    byte[] bytes = File.ReadAllBytes(path);
                    PMXData data = PMXLoader.Load(bytes, out error);
                    if (data == null) return null;
                    var model = PMXModelBuilder.Build(data, anchor, Path.GetDirectoryName(path), null, false);
                    if (model == null || model.root == null) error = model != null ? model.error : "PMX 组装失败";
                    return model;
                }
                if (ext == ".glb" || ext == ".vrm")
                {
                    byte[] bytes = File.ReadAllBytes(path);
                    var model = GLBLoader.Build(bytes, anchor, Path.GetDirectoryName(path));
                    if (model == null || model.root == null) error = model != null ? model.error : "GLB 组装失败";
                    return model;
                }
                if (ext == ".obj")
                {
                    var model = OBJLoader.Build(path, anchor);
                    if (model == null || model.root == null) error = model != null ? model.error : "OBJ 组装失败";
                    return model;
                }
                if (ext == ".gltf")
                {
                    error = "检测到 .gltf 文本格式。请选择同目录的 .glb，或将模型与贴图一起压缩为 ZIP 后上传。";
                    return null;
                }
                error = "不支持的模型格式：" + ext + "。支持 PMX / GLB / VRM / OBJ / ZIP。";
                return null;
            }
            catch (Exception e)
            {
                error = "模型载入失败：" + e.Message;
                Debug.LogWarning("[3D] " + error + "\n" + e);
                return null;
            }
        }

        public static ModelInstance3D LoadBuiltin(string who, Transform anchor, out string error)
        {
            error = null;
            string asset = who == "sui" ? "Models/heroine_a_pmx" : "Models/heroine_b_pmx";
            string texPrefix = who == "sui" ? "Models/heroine_a_tex" : "Models/heroine_b_tex";
            var ta = Resources.Load<TextAsset>(asset);
            if (ta == null)
            {
                error = "内置 3D 模型资源缺失：" + asset;
                return null;
            }
            PMXData data = PMXLoader.Load(ta.bytes, out error);
            if (data == null) return null;
            var model = PMXModelBuilder.Build(data, anchor, null, texPrefix, true);
            if (model == null || model.root == null) error = model != null ? model.error : "内置模型组装失败";
            return model;
        }

        public static bool Probe(string path, out string error)
        {
            error = null;
            string ext = Path.GetExtension(path ?? "").ToLowerInvariant();
            if (ext == ".pmx")
            {
                byte[] bytes = File.ReadAllBytes(path);
                return PMXLoader.Load(bytes, out error) != null;
            }
            if (ext == ".glb" || ext == ".vrm")
            {
                if (new FileInfo(path).Length < 20) { error = "GLB 文件过小"; return false; }
                return true;
            }
            if (ext == ".obj")
            {
                return new FileInfo(path).Length > 20;
            }
            error = "不支持的文件格式：" + ext;
            return false;
        }
    }
}
