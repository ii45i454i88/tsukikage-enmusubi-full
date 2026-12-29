using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace Tsukikage
{
    /// <summary>简单 OBJ 读取器：支持 v / vt / vn / f，可读取同目录 MTL 的漫反射色。</summary>
    public static class OBJLoader
    {
        public static ModelInstance3D Build(string path, Transform anchor)
        {
            var result = new ModelInstance3D();
            try
            {
                if (!File.Exists(path)) { result.error = "OBJ 文件不存在"; return result; }
                var positions = new List<Vector3>();
                var texcoords = new List<Vector2>();
                var normals = new List<Vector3>();
                var faces = new List<int[]>();
                var vertexKeys = new Dictionary<string, int>();
                var outPos = new List<Vector3>();
                var outUv = new List<Vector2>();
                var outNor = new List<Vector3>();
                var tris = new List<int>();
                Color color = Color.white;

                using (var reader = new StreamReader(path, Encoding.UTF8))
                {
                    string line;
                    while ((line = reader.ReadLine()) != null)
                    {
                        line = line.Trim();
                        if (line.Length == 0 || line[0] == '#') continue;
                        string[] parts = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                        if (parts.Length == 0) continue;
                        if (parts[0] == "v" && parts.Length >= 4)
                            positions.Add(new Vector3(Parse(parts[1]), Parse(parts[2]), Parse(parts[3])));
                        else if (parts[0] == "vt" && parts.Length >= 3)
                            texcoords.Add(new Vector2(Parse(parts[1]), Parse(parts[2])));
                        else if (parts[0] == "vn" && parts.Length >= 4)
                            normals.Add(new Vector3(Parse(parts[1]), Parse(parts[2]), Parse(parts[3])));
                        else if (parts[0] == "f" && parts.Length >= 4)
                        {
                            var poly = new int[parts.Length - 1];
                            for (int i = 1; i < parts.Length; i++)
                            {
                                string key = parts[i];
                                if (!vertexKeys.ContainsKey(key))
                                {
                                    int vi = 0, ti = 0, ni = 0;
                                    string[] seg = key.Split('/');
                                    if (seg.Length > 0) vi = int.Parse(seg[0]) - 1;
                                    if (seg.Length > 1 && seg[1].Length > 0) ti = int.Parse(seg[1]) - 1;
                                    if (seg.Length > 2 && seg[2].Length > 0) ni = int.Parse(seg[2]) - 1;
                                    int idx = outPos.Count;
                                    outPos.Add(vi >= 0 && vi < positions.Count ? positions[vi] : Vector3.zero);
                                    outUv.Add(ti >= 0 && ti < texcoords.Count ? texcoords[ti] : Vector2.zero);
                                    outNor.Add(ni >= 0 && ni < normals.Count ? normals[ni] : Vector3.zero);
                                    vertexKeys[key] = idx;
                                }
                                poly[i - 1] = vertexKeys[key];
                            }
                            for (int i = 1; i + 1 < poly.Length; i++)
                            {
                                tris.Add(poly[0]); tris.Add(poly[i]); tris.Add(poly[i + 1]);
                            }
                        }
                        else if (parts[0] == "mtllib" && parts.Length >= 2)
                        {
                            color = ReadMtlColor(Path.Combine(Path.GetDirectoryName(path) ?? "", parts[1]));
                        }
                    }
                }
                if (outPos.Count == 0 || tris.Count == 0) { result.error = "OBJ 没有可显示网格"; return result; }

                var mesh = new Mesh();
                mesh.name = Path.GetFileNameWithoutExtension(path);
                mesh.vertices = outPos.ToArray();
                mesh.uv = outUv.ToArray();
                if (HasNormals(outNor)) mesh.normals = outNor.ToArray();
                mesh.SetTriangles(tris.ToArray(), 0);
                mesh.RecalculateBounds();
                if (!HasNormals(outNor)) mesh.RecalculateNormals();

                var root = new GameObject("OBJ_" + mesh.name);
                root.transform.SetParent(anchor, false);
                var child = new GameObject("mesh");
                child.transform.SetParent(root.transform, false);
                var mf = child.AddComponent<MeshFilter>();
                mf.sharedMesh = mesh;
                var mr = child.AddComponent<MeshRenderer>();
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
                Shader shader = ModelShaderUtil.CharacterShader();
                if (shader == null) shader = Shader.Find("Unlit/Color");
                var mat = new Material(shader);
                mat.color = color;
                if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.05f);
                if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
                mr.sharedMaterial = mat;

                Fit(root, mr);
                var rig = root.AddComponent<CharacterRig>();
                rig.Initialize(new Transform[0], new List<PMXBone>(), root.transform, null, null);
                result.root = root;
                result.rig = rig;
                return result;
            }
            catch (Exception e)
            {
                result.error = "OBJ 加载失败：" + e.Message;
                Debug.LogWarning("[3D] " + result.error + "\n" + e);
                return result;
            }
        }

        private static bool HasNormals(List<Vector3> n)
        {
            if (n.Count == 0) return false;
            foreach (var v in n) if (v.sqrMagnitude > 0.0001f) return true;
            return false;
        }

        private static float Parse(string s)
        {
            float v;
            return float.TryParse(s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v) ? v : 0f;
        }

        private static Color ReadMtlColor(string path)
        {
            if (!File.Exists(path)) return Color.white;
            try
            {
                foreach (string line in File.ReadAllLines(path))
                {
                    string[] p = line.Trim().Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                    if (p.Length >= 4 && p[0] == "Kd")
                        return new Color(Parse(p[1]), Parse(p[2]), Parse(p[3]), 1f);
                }
            }
            catch { }
            return Color.white;
        }

        private static void Fit(GameObject root, Renderer r)
        {
            Bounds b = r.bounds;
            float h = Mathf.Max(0.01f, b.size.y);
            float scale = 1.66f / h;
            var center = b.center;
            root.transform.localScale = Vector3.one * scale;
            root.transform.localPosition = new Vector3(-center.x * scale, (-center.y + b.size.y * 0.5f) * scale, -center.z * scale);
        }
    }
}
