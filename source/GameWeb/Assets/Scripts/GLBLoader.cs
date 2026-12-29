using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace Tsukikage
{
    /// <summary>
    /// 轻量 GLB/VRM 读取器：支持常见 glTF 2.0 静态网格与内嵌贴图。
    /// 对带蒙皮的 VRM 先按绑定姿势显示，再由 CharacterRig 做整体呼吸/摆动。
    /// </summary>
    public static class GLBLoader
    {
        [Serializable]
        private class Root
        {
            public Scene[] scenes;
            public Node[] nodes;
            public MeshDef[] meshes;
            public Accessor[] accessors;
            public BufferView[] bufferViews;
            public BufferDef[] buffers;
            public MaterialDef[] materials;
            public TextureDef[] textures;
            public ImageDef[] images;
            public SkinDef[] skins;
            public int scene;
        }

        [Serializable] private class Scene { public int[] nodes; public string name; }
        [Serializable] private class Node
        {
            public string name; public int mesh = -1; public int skin = -1; public int[] children;
            public float[] translation; public float[] rotation; public float[] scale; public float[] matrix;
        }
        [Serializable] private class MeshDef { public Primitive[] primitives; public string name; }
        [Serializable] private class Primitive
        {
            public Attributes attributes; public int indices = -1; public int material = -1; public int mode = 4;
            public Target[] targets;
        }
        [Serializable] private class Target { public int POSITION = -1; }
        [Serializable] private class Attributes
        {
            public int POSITION = -1; public int NORMAL = -1; public int TEXCOORD_0 = -1;
            public int JOINTS_0 = -1; public int WEIGHTS_0 = -1;
        }
        [Serializable] private class SkinDef
        {
            public string name; public int[] joints; public int inverseBindMatrices = -1; public int skeleton = -1;
        }
        [Serializable] private class Accessor
        {
            public int bufferView = -1; public int byteOffset; public int componentType; public int count;
            public string type; public bool normalized; public float[] min; public float[] max;
        }
        [Serializable] private class BufferView
        {
            public int buffer; public int byteOffset; public int byteLength; public int byteStride;
        }
        [Serializable] private class BufferDef { public int byteLength; public string uri; }
        [Serializable] private class MaterialDef
        {
            public string name; public Pbr pbrMetallicRoughness; public string alphaMode; public float alphaCutoff = 0.5f;
            public bool doubleSided;
        }
        [Serializable] private class Pbr
        {
            public float[] baseColorFactor; public TextureRef baseColorTexture; public float metallicFactor;
            public float roughnessFactor;
        }
        [Serializable] private class TextureRef { public int index; public int texCoord; }
        [Serializable] private class TextureDef { public int source = -1; public int sampler = -1; }
        [Serializable] private class ImageDef { public string uri; public string mimeType; public int bufferView = -1; }

        public static ModelInstance3D Build(byte[] bytes, Transform anchor, string modelDir)
        {
            var result = new ModelInstance3D();
            try
            {
                byte[] jsonBytes = null;
                byte[] bin = null;
                if (bytes.Length < 12 || BitConverter.ToInt32(bytes, 0) != 0x46546C67)
                {
                    result.error = "不是 GLB 文件";
                    return result;
                }
                int version = BitConverter.ToInt32(bytes, 4);
                if (version != 2) { result.error = "仅支持 glTF 2.0 GLB"; return result; }
                int total = BitConverter.ToInt32(bytes, 8);
                int offset = 12;
                while (offset + 8 <= bytes.Length && offset < total)
                {
                    int len = BitConverter.ToInt32(bytes, offset);
                    int type = BitConverter.ToInt32(bytes, offset + 4);
                    offset += 8;
                    if (len < 0 || offset + len > bytes.Length) break;
                    if (type == 0x4E4F534A) jsonBytes = Slice(bytes, offset, len);
                    else if (type == 0x004E4942) bin = Slice(bytes, offset, len);
                    offset += len;
                }
                if (jsonBytes == null) { result.error = "GLB 缺少 JSON 段"; return result; }
                var root = JsonUtility.FromJson<Root>(Encoding.UTF8.GetString(jsonBytes));
                if (root == null || root.nodes == null) { result.error = "GLB JSON 解析失败"; return result; }

                var rootGo = new GameObject("GLB_" + (string.IsNullOrEmpty(modelDir) ? "Model" : Path.GetFileName(modelDir)));
                rootGo.transform.SetParent(anchor, false);
                var nodeObjects = new GameObject[root.nodes.Length];
                var roots = new List<int>();
                if (root.scenes != null && root.scene >= 0 && root.scene < root.scenes.Length && root.scenes[root.scene].nodes != null)
                    roots.AddRange(root.scenes[root.scene].nodes);
                else
                {
                    var child = new HashSet<int>();
                    foreach (var n in root.nodes) if (n.children != null) foreach (int c in n.children) child.Add(c);
                    for (int i = 0; i < root.nodes.Length; i++) if (!child.Contains(i)) roots.Add(i);
                }

                foreach (int i in roots) BuildNodeTree(root, i, rootGo.transform, nodeObjects);
                var meshRoots = new List<GameObject>();
                var jointSet = new HashSet<int>();
                if (root.skins != null)
                    foreach (var sk in root.skins)
                        if (sk.joints != null) foreach (int j in sk.joints) if (j >= 0 && j < root.nodes.Length) jointSet.Add(j);
                var parentIndex = BuildParentMap(root);

                for (int i = 0; i < root.nodes.Length; i++)
                {
                    if (root.nodes[i].mesh >= 0) BuildMesh(root, i, nodeObjects, parentIndex, bin, modelDir, meshRoots);
                }
                if (meshRoots.Count == 0) { UnityEngine.Object.Destroy(rootGo); result.error = "GLB 没有可显示网格"; return result; }

                Fit(rootGo, meshRoots);

                var boneTransforms = new List<Transform>();
                var boneMeta = new List<PMXBone>();
                foreach (int j in jointSet)
                {
                    if (nodeObjects[j] == null) continue;
                    boneTransforms.Add(nodeObjects[j].transform);
                    boneMeta.Add(new PMXBone { name = root.nodes[j].name });
                }

                var rig = rootGo.AddComponent<CharacterRig>();
                rig.Initialize(boneTransforms.ToArray(), boneMeta, rootGo.transform, null, null);
                result.root = rootGo;
                result.rig = rig;
                result.skinned = jointSet.Count > 0;
                result.skinBoneCount = jointSet.Count;
                result.vertexCount = CountVertices(meshRoots);
                result.materialCount = root.materials != null ? root.materials.Length : 0;
                result.detail = "skins=" + (root.skins != null ? root.skins.Length : 0)
                    + " joints=" + jointSet.Count
                    + " meshes=" + (root.meshes != null ? root.meshes.Length : 0)
                    + " materials=" + result.materialCount
                    + " textures=" + (root.textures != null ? root.textures.Length : 0)
                    + " images=" + (root.images != null ? root.images.Length : 0);
                Debug.Log("[3D][GLB] " + result.detail + " verts=" + result.vertexCount
                    + " skinned=" + result.skinned
                    + " rig=" + rig.Diagnostic);
                return result;
            }
            catch (Exception e)
            {
                result.error = "GLB 加载失败：" + e.Message;
                Debug.LogWarning("[3D] " + result.error + "\n" + e);
                return result;
            }
        }

        private static void BuildNodeTree(Root root, int nodeIndex, Transform parent, GameObject[] nodeObjects)
        {
            if (nodeIndex < 0 || nodeIndex >= root.nodes.Length) return;
            var nd = root.nodes[nodeIndex];
            var go = new GameObject(string.IsNullOrEmpty(nd.name) ? "node_" + nodeIndex : nd.name);
            go.transform.SetParent(parent, false);
            ApplyNodeTransform(go.transform, nd);
            nodeObjects[nodeIndex] = go;
            if (nd.children != null)
                foreach (int c in nd.children) BuildNodeTree(root, c, go.transform, nodeObjects);
        }

        private static void ApplyNodeTransform(Transform t, Node nd)
        {
            if (nd.matrix != null && nd.matrix.Length == 16)
            {
                var m = new Matrix4x4();
                for (int c = 0; c < 4; c++) for (int r = 0; r < 4; r++) m[r, c] = nd.matrix[c * 4 + r];
                Vector3 p = m.GetColumn(3);
                Vector3 sx = m.GetColumn(0);
                Vector3 sy = m.GetColumn(1);
                Vector3 sz = m.GetColumn(2);
                Vector3 s = new Vector3(sx.magnitude, sy.magnitude, sz.magnitude);
                Quaternion q = Quaternion.LookRotation(sz.normalized, sy.normalized);
                t.localPosition = p;
                t.localRotation = q;
                t.localScale = s;
            }
            else
            {
                if (nd.translation != null && nd.translation.Length >= 3) t.localPosition = new Vector3(nd.translation[0], nd.translation[1], nd.translation[2]);
                if (nd.rotation != null && nd.rotation.Length >= 4) t.localRotation = new Quaternion(nd.rotation[0], nd.rotation[1], nd.rotation[2], nd.rotation[3]);
                if (nd.scale != null && nd.scale.Length >= 3) t.localScale = new Vector3(nd.scale[0], nd.scale[1], nd.scale[2]);
            }
        }

        private static int[] BuildParentMap(Root root)
        {
            var parents = new int[root.nodes.Length];
            for (int i = 0; i < parents.Length; i++) parents[i] = -1;
            for (int i = 0; i < root.nodes.Length; i++)
                if (root.nodes[i].children != null)
                    foreach (int c in root.nodes[i].children)
                        if (c >= 0 && c < parents.Length) parents[c] = i;
            return parents;
        }

        private static void BuildMesh(Root root, int nodeIndex, GameObject[] nodeObjects, int[] parentIndex, byte[] bin, string modelDir, List<GameObject> meshRoots)
        {
            var nd = root.nodes[nodeIndex];
            if (nd.mesh < 0 || nd.mesh >= root.meshes.Length) return;
            var md = root.meshes[nd.mesh];
            if (md.primitives == null) return;
            var parent = nodeObjects[nodeIndex].transform;
            int skinIndex = nd.skin;
            bool hasSkin = skinIndex >= 0 && root.skins != null && skinIndex < root.skins.Length
                && root.skins[skinIndex].joints != null && root.skins[skinIndex].joints.Length > 0;
            foreach (var pr in md.primitives)
            {
                if (pr.attributes == null || pr.attributes.POSITION < 0) continue;
                var verts = ReadVector3(root.accessors[pr.attributes.POSITION], root, bin);
                if (verts == null || verts.Length == 0) continue;
                var normals = pr.attributes.NORMAL >= 0 ? ReadVector3(root.accessors[pr.attributes.NORMAL], root, bin) : null;
                var uvs = pr.attributes.TEXCOORD_0 >= 0 ? ReadVector2(root.accessors[pr.attributes.TEXCOORD_0], root, bin) : null;
                var indices = pr.indices >= 0 ? ReadIndices(root.accessors[pr.indices], root, bin) : null;
                var mesh = new Mesh();
                mesh.name = md.name ?? "mesh";
                mesh.vertices = verts;
                if (normals != null && normals.Length == verts.Length) mesh.normals = normals;
                if (uvs != null && uvs.Length == verts.Length) mesh.uv = uvs;
                if (indices != null) mesh.SetTriangles(indices, 0);
                else
                {
                    int[] tris = new int[verts.Length];
                    for (int i = 0; i < tris.Length; i++) tris[i] = i;
                    mesh.SetTriangles(tris, 0);
                }
                mesh.RecalculateBounds();
                if (normals == null) mesh.RecalculateNormals();

                var child = new GameObject("mesh_" + nodeIndex);
                child.transform.SetParent(parent, false);
                Material mat = MakeMaterial(root, pr.material, bin, modelDir);

                if (hasSkin && pr.attributes.JOINTS_0 >= 0 && pr.attributes.WEIGHTS_0 >= 0)
                {
                    BuildSkinnedRenderer(root, root.skins[skinIndex], child, mesh, pr, nodeObjects, parentIndex, mat, bin);
                }
                else
                {
                    var mf = child.AddComponent<MeshFilter>();
                    mf.sharedMesh = mesh;
                    var mr = child.AddComponent<MeshRenderer>();
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    mr.receiveShadows = false;
                    mr.sharedMaterial = mat;
                }
                meshRoots.Add(child);
            }
        }

        private static void BuildSkinnedRenderer(Root root, SkinDef skin, GameObject child, Mesh mesh,
            Primitive pr, GameObject[] nodeObjects, int[] parentIndex, Material mat, byte[] bin)
        {
            var joints = skin.joints;
            int[] jRaw = ReadInts(root.accessors[pr.attributes.JOINTS_0], root, bin);
            float[] wRaw = ReadAccessor(root.accessors[pr.attributes.WEIGHTS_0], root, bin);
            int count = mesh.vertexCount;

            // Unity 的 SkinnedMeshRenderer 常规上限为 256 骨。GLB/VRM 常带 600+ 辅助骨，
            // 这里按实际权重选出影响最大的 256 根，未入选的权重沿父骨链并入最近保留祖先。
            int maxBones = 256;
            int[] selectedLocal = null;
            int[] localToNew = null;
            int[] nodeToNew = new int[nodeObjects.Length];
            for (int i = 0; i < nodeToNew.Length; i++) nodeToNew[i] = -1;
            var boneTransforms = new List<Transform>();
            if (joints.Length <= maxBones)
            {
                selectedLocal = new int[joints.Length];
                localToNew = new int[joints.Length];
                for (int i = 0; i < joints.Length; i++)
                {
                    selectedLocal[i] = i;
                    localToNew[i] = -1;
                    if (joints[i] >= 0 && joints[i] < nodeObjects.Length && nodeObjects[joints[i]] != null)
                    {
                        localToNew[i] = boneTransforms.Count;
                        nodeToNew[joints[i]] = localToNew[i];
                        boneTransforms.Add(nodeObjects[joints[i]].transform);
                    }
                }
            }
            else
            {
                var influence = new float[joints.Length];
                for (int v = 0; v < count; v++)
                    for (int k = 0; k < 4; k++)
                    {
                        int src = v * 4 + k;
                        int ji = (jRaw != null && src < jRaw.Length) ? jRaw[src] : 0;
                        float w = (wRaw != null && src < wRaw.Length) ? wRaw[src] : 0f;
                        if (ji >= 0 && ji < influence.Length && w > 0.0001f) influence[ji] += w;
                    }
                var order = new List<int>();
                for (int i = 0; i < joints.Length; i++) if (influence[i] > 0.0001f) order.Add(i);
                order.Sort((a, b) => influence[b].CompareTo(influence[a]));
                if (order.Count > maxBones) order.RemoveRange(maxBones, order.Count - maxBones);
                localToNew = new int[joints.Length];
                for (int i = 0; i < localToNew.Length; i++) localToNew[i] = -1;
                for (int n = 0; n < order.Count; n++)
                {
                    int i = order[n];
                    if (joints[i] < 0 || joints[i] >= nodeObjects.Length || nodeObjects[joints[i]] == null) continue;
                    localToNew[i] = boneTransforms.Count;
                    nodeToNew[joints[i]] = localToNew[i];
                    boneTransforms.Add(nodeObjects[joints[i]].transform);
                }
                selectedLocal = order.ToArray();
                Debug.Log("[3D][GLB][Skin] 骨骼 " + joints.Length + " 压缩为 " + boneTransforms.Count);
            }

            var weights = new BoneWeight[count];
            for (int v = 0; v < count; v++)
            {
                int[] b = new int[4] { 0, 0, 0, 0 };
                float[] w = new float[4];
                int n = 0;
                for (int k = 0; k < 4; k++)
                {
                    int src = v * 4 + k;
                    int ji = (jRaw != null && src < jRaw.Length) ? jRaw[src] : 0;
                    float jw = (wRaw != null && src < wRaw.Length) ? wRaw[src] : 0f;
                    if (jw <= 0.0001f || ji < 0 || ji >= joints.Length) continue;
                    int target = localToNew != null ? localToNew[ji] : -1;
                    if (target < 0)
                    {
                        // 未入选骨骼：沿节点父链寻找最近的、仍在蒙皮集合中的祖先。
                        int node = joints[ji];
                        for (int up = 0; up < 96 && node >= 0 && node < parentIndex.Length; up++)
                        {
                            int p = parentIndex[node];
                            if (p < 0) break;
                            if (nodeToNew[p] >= 0) { target = nodeToNew[p]; break; }
                            node = p;
                        }
                    }
                    if (target < 0) target = 0;
                    bool merged = false;
                    for (int j = 0; j < n; j++)
                        if (b[j] == target) { w[j] += jw; merged = true; break; }
                    if (merged) continue;
                    if (n < 4) { b[n] = target; w[n] = jw; n++; }
                }
                if (n == 0) { b[0] = 0; w[0] = 1f; n = 1; }
                float total = 0f;
                for (int k = 0; k < n; k++) total += w[k];
                if (total <= 0.0001f) { b[0] = 0; w[0] = 1f; total = 1f; n = 1; }
                for (int k = 0; k < n; k++) w[k] /= total;
                var bw = new BoneWeight();
                bw.boneIndex0 = b[0]; bw.weight0 = w[0];
                bw.boneIndex1 = n > 1 ? b[1] : b[0]; bw.weight1 = n > 1 ? w[1] : 0f;
                bw.boneIndex2 = n > 2 ? b[2] : b[0]; bw.weight2 = n > 2 ? w[2] : 0f;
                bw.boneIndex3 = n > 3 ? b[3] : b[0]; bw.weight3 = n > 3 ? w[3] : 0f;
                weights[v] = bw;
            }
            mesh.boneWeights = weights;

            // Unity 的 bindpose 是「骨骼世界逆 × 网格世界」，即 inverse(boneWorld) * meshWorld。
            var bindposes = new Matrix4x4[boneTransforms.Count];
            Matrix4x4 meshWorld = child.transform.localToWorldMatrix;
            for (int i = 0; i < boneTransforms.Count; i++)
            {
                bindposes[i] = boneTransforms[i] != null
                    ? boneTransforms[i].worldToLocalMatrix * meshWorld
                    : Matrix4x4.identity;
            }
            mesh.bindposes = bindposes;

            var smr = child.AddComponent<SkinnedMeshRenderer>();
            smr.sharedMesh = mesh;
            smr.bones = boneTransforms.ToArray();
            if (skin.skeleton >= 0 && skin.skeleton < nodeObjects.Length && nodeObjects[skin.skeleton] != null)
                smr.rootBone = nodeObjects[skin.skeleton].transform;
            else if (boneTransforms.Count > 0)
                smr.rootBone = boneTransforms[0];
            smr.sharedMaterial = mat;
            smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            smr.receiveShadows = false;
            smr.updateWhenOffscreen = true;
            smr.localBounds = mesh.bounds;
            Debug.Log("[3D][GLB][Skin] joints=" + joints.Length + " selected=" + boneTransforms.Count
                + " verts=" + count + " bindposes=" + bindposes.Length
                + " root=" + (smr.rootBone != null ? smr.rootBone.name : "null"));
        }

        private static int[] ReadInts(Accessor a, Root root, byte[] bin)
        {
            var raw = ReadAccessor(a, root, bin);
            if (raw == null) return null;
            var v = new int[a.count * 4];
            for (int i = 0; i < v.Length; i++) v[i] = Mathf.RoundToInt(raw[i]);
            return v;
        }

        private static Material MakeMaterial(Root root, int index, byte[] bin, string modelDir)
        {
            Shader shader = ModelShaderUtil.CharacterShader();
            if (shader == null) shader = Shader.Find("Unlit/Texture");
            var mat = new Material(shader);
            Color color = Color.white;
            Texture2D tex = null;
            if (index >= 0 && root.materials != null && index < root.materials.Length)
            {
                var md = root.materials[index];
                mat.name = md.name ?? "glb_mat";
                if (md.pbrMetallicRoughness != null)
                {
                    if (md.pbrMetallicRoughness.baseColorFactor != null && md.pbrMetallicRoughness.baseColorFactor.Length >= 4)
                    {
                        var f = md.pbrMetallicRoughness.baseColorFactor;
                        color = new Color(f[0], f[1], f[2], f[3]);
                    }
                    if (md.pbrMetallicRoughness.baseColorTexture != null)
                    {
                        int ti = md.pbrMetallicRoughness.baseColorTexture.index;
                        if (ti >= 0 && root.textures != null && ti < root.textures.Length)
                        {
                            int ii = root.textures[ti].source;
                            if (ii >= 0 && root.images != null && ii < root.images.Length)
                            {
                                tex = LoadImage(root.images[ii], root, bin, modelDir);
                                if (tex != null) mat.mainTexture = tex;
                            }
                        }
                    }
                }
                if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", md.doubleSided ? 0f : 2f);
                if (md.alphaMode == "MASK" && mat.HasProperty("_Mode"))
                {
                    mat.SetFloat("_Mode", 1f);
                    mat.EnableKeyword("_ALPHATEST_ON");
                    mat.renderQueue = 2450;
                    if (mat.HasProperty("_Cutoff")) mat.SetFloat("_Cutoff", md.alphaCutoff);
                }
            }
            if (color.a <= 0.01f) color.a = 1f;
            mat.color = color;
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.05f);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
            return mat;
        }

        private static Texture2D LoadImage(ImageDef img, Root root, byte[] bin, string modelDir)
        {
            byte[] bytes = null;
            if (img.bufferView >= 0 && img.bufferView < root.bufferViews.Length)
            {
                var bv = root.bufferViews[img.bufferView];
                if (bin != null && bv.byteOffset >= 0 && bv.byteOffset + bv.byteLength <= bin.Length)
                    bytes = Slice(bin, bv.byteOffset, bv.byteLength);
            }
            else if (!string.IsNullOrEmpty(img.uri))
            {
                string path = Path.Combine(modelDir ?? "", Uri.UnescapeDataString(img.uri));
                if (File.Exists(path)) bytes = File.ReadAllBytes(path);
            }
            if (bytes == null) return null;
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, true);
            if (!tex.LoadImage(bytes)) { UnityEngine.Object.Destroy(tex); return null; }
            tex.wrapMode = TextureWrapMode.Clamp;
            return tex;
        }

        private static float[] ReadAccessor(Accessor a, Root root, byte[] bin)
        {
            if (a == null || a.bufferView < 0 || a.bufferView >= root.bufferViews.Length || bin == null) return null;
            var bv = root.bufferViews[a.bufferView];
            int comps = Components(a.type);
            if (comps <= 0) return null;
            int stride = bv.byteStride > 0 ? bv.byteStride : comps * ComponentSize(a.componentType);
            int start = bv.byteOffset + a.byteOffset;
            int total = a.count * comps;
            var result = new float[total];
            for (int i = 0; i < a.count; i++)
            {
                int p = start + i * stride;
                for (int c = 0; c < comps; c++)
                    result[i * comps + c] = ReadComponent(bin, p + c * ComponentSize(a.componentType), a.componentType, a.normalized);
            }
            return result;
        }

        private static Vector3[] ReadVector3(Accessor a, Root root, byte[] bin)
        {
            var raw = ReadAccessor(a, root, bin);
            if (raw == null || raw.Length < a.count * 3) return null;
            var v = new Vector3[a.count];
            for (int i = 0; i < a.count; i++) v[i] = new Vector3(raw[i * 3], raw[i * 3 + 1], raw[i * 3 + 2]);
            return v;
        }

        private static Vector2[] ReadVector2(Accessor a, Root root, byte[] bin)
        {
            var raw = ReadAccessor(a, root, bin);
            if (raw == null || raw.Length < a.count * 2) return null;
            var v = new Vector2[a.count];
            for (int i = 0; i < a.count; i++) v[i] = new Vector2(raw[i * 2], raw[i * 2 + 1]);
            return v;
        }

        private static int[] ReadIndices(Accessor a, Root root, byte[] bin)
        {
            var raw = ReadAccessor(a, root, bin);
            if (raw == null) return null;
            var v = new int[a.count];
            for (int i = 0; i < a.count; i++) v[i] = Mathf.RoundToInt(raw[i]);
            return v;
        }

        private static int Components(string type)
        {
            switch (type)
            {
                case "SCALAR": return 1;
                case "VEC2": return 2;
                case "VEC3": return 3;
                case "VEC4": return 4;
                case "MAT4": return 16;
                default: return 0;
            }
        }

        private static int ComponentSize(int type)
        {
            switch (type)
            {
                case 5120: case 5121: return 1;
                case 5122: case 5123: return 2;
                case 5125: case 5126: return 4;
                default: return 0;
            }
        }

        private static float ReadComponent(byte[] bytes, int pos, int type, bool normalized)
        {
            switch (type)
            {
                case 5126: return BitConverter.ToSingle(bytes, pos);
                case 5125: return BitConverter.ToUInt32(bytes, pos);
                case 5123: { float v = BitConverter.ToUInt16(bytes, pos); return normalized ? v / 65535f : v; }
                case 5122: { float v = BitConverter.ToInt16(bytes, pos); return normalized ? Mathf.Max(v / 32767f, -1f) : v; }
                case 5121: { float v = bytes[pos]; return normalized ? v / 255f : v; }
                case 5120: { float v = (sbyte)bytes[pos]; return normalized ? Mathf.Max(v / 127f, -1f) : v; }
                default: return 0f;
            }
        }

        private static byte[] Slice(byte[] source, int offset, int length)
        {
            var b = new byte[length];
            Array.Copy(source, offset, b, 0, length);
            return b;
        }

        private static int CountVertices(List<GameObject> roots)
        {
            int n = 0;
            foreach (var go in roots)
            {
                var smr = go.GetComponent<SkinnedMeshRenderer>();
                if (smr != null && smr.sharedMesh != null) { n += smr.sharedMesh.vertexCount; continue; }
                var mf = go.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null) n += mf.sharedMesh.vertexCount;
            }
            return n;
        }

        private static void Fit(GameObject root, List<GameObject> renderers)
        {
            Bounds b = new Bounds();
            bool has = false;
            foreach (var go in renderers)
            {
                var r = go.GetComponent<Renderer>();
                if (r == null) continue;
                if (!has) { b = r.bounds; has = true; }
                else b.Encapsulate(r.bounds);
            }
            if (!has) return;
            float h = Mathf.Max(0.01f, b.size.y);
            float scale = 1.66f / h;
            var center = b.center;
            root.transform.localScale = Vector3.one * scale;
            root.transform.localPosition = new Vector3(-center.x * scale, (-center.y + b.size.y * 0.5f) * scale, -center.z * scale);
            // glTF/VRM 的人形正面通常朝 +Z，而本作的舞台相机位于 -Z；转 180° 让自定义模型面对镜头。
            root.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            Debug.Log("[3D][GLB][Size] rawHeight=" + h.ToString("0.000")
                + " finalHeight=" + (h * scale).ToString("0.000")
                + " fitScale=" + scale.ToString("0.0000")
                + " bounds=" + b);
        }
    }
}
