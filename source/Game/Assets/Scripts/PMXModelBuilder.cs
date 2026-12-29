using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Tsukikage
{
    public class ModelInstance3D
    {
        public GameObject root;
        public CharacterRig rig;
        public CharacterAnimator3D animator;
        public string source;
        public string error;
        public bool skinned;
        public int skinBoneCount;
        public int vertexCount;
        public int materialCount;
        public int textureCount;
        public int morphCount;
        public string detail;
    }

    /// <summary>
    /// 把 PMX 数据组装成可实时驱动的 SkinnedMeshRenderer。
    /// Unity 单个 SkinnedMeshRenderer 最多 256 根骨骼，因此按权重保留最重要的 256 根，
    /// 其余骨骼仍保留在层级中用于父级变换。
    /// </summary>
    public static class PMXModelBuilder
    {
        // 团结引擎/Unity 的 GPU 蒙皮走矩阵纹理，实测可稳定驱动上千根骨骼（VRM 头像常见 400+）。
        // 之前按 256 根硬裁会把长发、裙摆的骨骼重定向到髋骨，导致发丝被拉成细条盖住整张脸。
        private const int MaxSkinBones = 1024;

        public static ModelInstance3D Build(PMXData data, Transform anchor, string modelDir, string builtinTexturePrefix, bool builtin)
        {
            var result = new ModelInstance3D { source = data.name };
            if (data == null) { result.error = "模型数据为空"; return result; }

            var root = new GameObject("3D_" + (string.IsNullOrEmpty(data.name) ? "Character" : data.name));
            root.transform.SetParent(anchor, false);
            root.transform.localPosition = Vector3.zero;
            root.transform.localRotation = Quaternion.identity;
            root.transform.localScale = Vector3.one;

            // 只统计真正参与渲染的顶点来定身高与站位。
            // MMD 模型的口罩/泪痕/附加表情/arm-hide 等“隐藏层”常被放到离主体很远的位置，
            // 若用全顶点包围盒，身高会被算高、根节点也会被推离锚点（角色偏出舞台）。
            Vector3 visMin = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
            Vector3 visMax = new Vector3(float.MinValue, float.MinValue, float.MinValue);
            bool anyVisible = false;
            {
                int faceCursor = 0;
                for (int m = 0; m < data.materials.Count; m++)
                {
                    var mdef = data.materials[m];
                    int cnt = Mathf.Clamp(mdef.faceCount, 0, data.faces.Length - faceCursor);
                    bool hidden = IsMaskMaterial(mdef.name) || mdef.diffuse.a <= 0.01f;
                    if (!hidden && cnt > 0)
                    {
                        for (int f = 0; f < cnt; f++)
                        {
                            int vi = data.faces[faceCursor + f];
                            if (vi < 0 || vi >= data.vertices.Count) continue;
                            Vector3 p = data.vertices[vi].position;
                            visMin = Vector3.Min(visMin, p);
                            visMax = Vector3.Max(visMax, p);
                            anyVisible = true;
                        }
                    }
                    faceCursor += cnt;
                }
            }
            if (!anyVisible) { visMin = data.boundsMin; visMax = data.boundsMax; }
            float visHeight = Mathf.Max(0.05f, visMax.y - visMin.y);

            // 把身高归一化直接烘焙进网格与骨骼位置：渲染器根节点不再带缩放。
            // 这样无论 Unity 的蒙皮矩阵在局部空间还是世界空间结算，都不会再出现“原始 17 单位”级别的大小爆炸。
            float fitScale = 1.66f / visHeight;

            // 1. 建立完整骨骼层级。即使某根骨骼不参与蒙皮，也保留它以免子骨骼世界位置错误。
            Transform[] allBones = new Transform[data.bones.Count];
            for (int i = 0; i < data.bones.Count; i++)
            {
                var b = data.bones[i];
                var go = new GameObject("B_" + i + "_" + (string.IsNullOrEmpty(b.name) ? "bone" : b.name));
                go.transform.SetParent(root.transform, false);
                go.transform.localPosition = b.position * fitScale;
                go.transform.localRotation = Quaternion.identity;
                go.transform.localScale = Vector3.one;
                allBones[i] = go.transform;
            }
            for (int i = 0; i < data.bones.Count; i++)
            {
                int p = data.bones[i].parent;
                if (p >= 0 && p < allBones.Length && p != i)
                {
                    Vector3 parentPos = data.bones[p].position;
                    allBones[i].SetParent(allBones[p], false);
                    allBones[i].localPosition = (data.bones[i].position - parentPos) * fitScale;
                }
            }

            var dbg = new System.Text.StringBuilder();
            for (int i = 0; i < data.bones.Count && i < 60; i++) { if (i > 0) dbg.Append("|"); dbg.Append(i).Append(":").Append(data.bones[i].name); }
            Debug.Log("[3D] bones " + data.name + " = " + dbg);
            // 2. 统计每根骨骼的实际权重，保留影响最大的 256 根。
            var influence = new Dictionary<int, float>();
            for (int v = 0; v < data.vertices.Count; v++)
            {
                var vert = data.vertices[v];
                for (int k = 0; k < 4; k++)
                {
                    int bi = vert.bones[k];
                    float w = vert.weights[k];
                    if (bi < 0 || bi >= data.bones.Count || w <= 0.0001f) continue;
                    influence[bi] = (influence.ContainsKey(bi) ? influence[bi] : 0f) + w;
                }
            }

            int hips = FindBone(data, new[] { "下半身", "hips", "pelvis", "J_Bip_C_Hips", "mixamorig:Hips" });
            var selected = new List<int>(influence.Keys);
            selected.Sort((a, b) => influence[b].CompareTo(influence[a]));
            if (selected.Count > MaxSkinBones)
            {
                Debug.LogWarning("[3D] " + data.name + " 使用骨骼 " + selected.Count + "，压缩为 " + MaxSkinBones);
                selected.RemoveRange(MaxSkinBones, selected.Count - MaxSkinBones);
            }
            // 髋骨必须留在蒙皮骨里，作为丢失权重的最终安全落点。
            if (hips >= 0 && !selected.Contains(hips))
            {
                if (selected.Count >= MaxSkinBones) selected[selected.Count - 1] = hips;
                else selected.Add(hips);
            }

            var selectedSet = new HashSet<int>(selected);
            var skinBones = new Transform[selected.Count];
            var boneMap = new Dictionary<int, int>();
            for (int i = 0; i < selected.Count; i++)
            {
                boneMap[selected[i]] = i;
                skinBones[i] = allBones[selected[i]];
            }
            int fallbackBone = hips >= 0 && boneMap.ContainsKey(hips) ? boneMap[hips] : 0;
            int redirectedVerts = 0;
            int emptyWeightVerts = 0;

            // 3. 生成蒙皮网格。
            var mesh = new Mesh();
            mesh.name = "PMX_" + data.name;
            int vertexCount = data.vertices.Count;
            var positions = new Vector3[vertexCount];
            var normals = new Vector3[vertexCount];
            var uvs = new Vector2[vertexCount];
            var boneWeights = new BoneWeight[vertexCount];
            // PMX 的 UV 原点在左上，Unity 在左下。原生 MMD 模型（V 落在 0..1）必须翻转 V；
            // 而 VRM/Unity 转出的 PMX 的 V 常落在 -1..0，需要整体 +1 才能落进 Unity 的采样区间，
            // 否则负 V 会被 Repeat 采样到错误区域（表现为脸纯白、袖子消失）。
            bool flipV = false;
            bool hasNegativeV = false;
            for (int i = 0; i < vertexCount; i++)
            {
                float vy = data.vertices[i].uv.y;
                if (vy > 0.5f) flipV = true;
                if (vy < -0.001f) hasNegativeV = true;
            }
            for (int i = 0; i < vertexCount; i++)
            {
                var v = data.vertices[i];
                positions[i] = v.position * fitScale;
                normals[i] = v.normal.sqrMagnitude > 0.0001f ? v.normal.normalized : Vector3.up;
                float vy2 = v.uv.y;
                if (flipV) vy2 = 1f - vy2;
                else if (hasNegativeV) vy2 = vy2 + 1f;
                uvs[i] = new Vector2(v.uv.x, vy2);
                boneWeights[i] = MakeBoneWeight(v, boneMap, selectedSet, data.bones, fallbackBone, ref redirectedVerts, ref emptyWeightVerts);
            }
            Debug.Log("[3D][UV] " + data.name + " flipV=" + flipV + " shiftV=" + (!flipV && hasNegativeV));
            mesh.vertices = positions;
            mesh.normals = normals;
            mesh.uv = uvs;
            mesh.boneWeights = boneWeights;
            Debug.Log("[3D][Skin] " + data.name + " selected=" + selected.Count + "/" + data.bones.Count
                + " redirectedVerts=" + redirectedVerts + " emptyWeightVerts=" + emptyWeightVerts
                + " fallbackBone=" + fallbackBone);

            // 4. 按材质拆分 submesh。
            int materialCount = Mathf.Max(1, data.materials.Count);
            int cursor = 0;
            var triangles = new int[materialCount][];
            for (int m = 0; m < materialCount; m++)
            {
                int count = m < data.materials.Count ? data.materials[m].faceCount : 0;
                count = Mathf.Clamp(count, 0, data.faces.Length - cursor);
                if ((count % 3) != 0) count -= count % 3;
                triangles[m] = new int[count];
                if (count > 0) Array.Copy(data.faces, cursor, triangles[m], 0, count);
                // 新月冰冰这套模型里，「瞳」和「高光」两层贴纸的 UV 落在贴图的空白/皮肤区
                // （「瞳」采到底部白色、「高光」采到脸颊粉色），而网格又贴在眼睛位置，
                // 结果是两颗粉白椭圆把真正的眼睛（「五官」+「睫毛」拼出的那只）整片糊住。
                // 这两层在 MMD 里靠材质动画隐藏，静态运行时必须跳过。
                bool deadEyeLayer = false;
                if (m < data.materials.Count && data.name.Contains("新月冰冰"))
                {
                    string srcName = data.materials[m].name ?? "";
                    deadEyeLayer = srcName.Contains("高光");
                }
                // V4.2.4c：泠鸢这套模型把「张开的嘴」做成了三层独立几何（牙 / 舌 / 口腔），
                // 另外还有一批默认隐藏的表情贴片（附加表情 / 眼表情 / 泪 / 脸黑）。
                // MMD 里这些靠材质动画开关，静态运行会全部显示：嘴一直张着像在说话，
                // 脸上还被盖上一块块深色贴片，远看就是一片脏点和黑块。
                bool deadFaceLayer = false;
                bool isShioModel = !string.IsNullOrEmpty(builtinTexturePrefix) && builtinTexturePrefix.Contains("heroine_b");
                if (m < data.materials.Count && isShioModel)
                {
                    string sn = data.materials[m].name ?? "";
                    deadFaceLayer = sn.Contains("牙") || sn.Contains("舌") || sn.Contains("口腔")
                        || sn.Contains("附加表情") || sn.Contains("眼表情") || sn.Contains("泪");
                }
                if (m < data.materials.Count && (IsMaskMaterial(data.materials[m].name) || data.materials[m].diffuse.a <= 0.01f || deadEyeLayer || deadFaceLayer))                {
                    // 口罩/面具类材质、以及 diffuse alpha=0 的“隐藏层”（arm-hide / body--hide）
                    // 在 MMD 里由表情或材质动画开关，静态渲染会糊住整张脸或身体。
                    Debug.Log("[3D] 跳过隐藏/面具材质：" + data.materials[m].name
                        + " a=" + data.materials[m].diffuse.a.ToString("0.00")
                        + (deadFaceLayer ? " (表情/口腔层)" : ""));
                    triangles[m] = new int[0];
                }
                cursor += count;
            }
            // 4.2 左右袖子/衣摆的 UV 对称修复：
            // 这套模型（新月冰冰）把左右袖子排在贴图的不同位置，左袖那块被画成了白色内衬，
            // 运行时看就是“两只袖子颜色不一样”。用几何镜像把左半边顶点的 UV 换成
            // 右半边对应顶点的 UV，让两侧采到同一块布料。
            if (RepairSymmetricUV(positions, uvs, triangles, materialCount, data) > 0)
                mesh.uv = uvs;
            // 4.1 五官贴片的 V 方向修正：
            // 这套模型的眼/眉/嘴贴纸在贴图上是「眼睛在上、嘴在中、脸颊在下」的排版，
            // 但 UV 的 V 方向与身体相反——直接采样会把眼睛画成粉色脸颊、整张脸只剩两颗粉白椭圆。
            // 只对明确叫「五官」的贴片翻转，避免影响其他模型。
            {
                var flip = new bool[vertexCount];
                for (int m = 0; m < materialCount && m < data.materials.Count; m++)
                {
                    // 只有这套模型的脸部 UV 与通用转换相反，其他模型保持原样。
                    if (!data.name.Contains("新月冰冰")) break;
                    string mn = data.materials[m].name ?? "";
                    bool needFlip = mn.Contains("脸") || mn.Contains("顔") || mn.Contains("瞳")
                        || mn.Contains("睫毛") || mn.Contains("口舌");
                    if (!needFlip) continue;
                    var tri = triangles[m];
                    for (int k = 0; k < tri.Length; k++)
                    {
                        int vi = tri[k];
                        if (vi >= 0 && vi < vertexCount) flip[vi] = true;
                    }
                }
                int flipped = 0;
                for (int i = 0; i < vertexCount; i++)
                {
                    if (!flip[i]) continue;
                    uvs[i].y = 1f - uvs[i].y;
                    flipped++;
                }
                if (flipped > 0) mesh.uv = uvs;
                Debug.Log("[3D][FaceFlip] " + data.name + " flipped=" + flipped);
            }
            // 4.3 眼睛贴片前移：
            // 虹膜（瞳）是贴在眼白上的零厚度贴片，深度和眼白只差不到 1mm，
            // depth test 会判它“在后面”，整片瞳孔直接消失，只剩两颗粉白眼白。
            // 这里按层把贴片沿法线前移：虹膜最多，高光次之，睫毛最少，层次自然分开，
            // 又不会像 ZTest Always 那样穿过刘海浮在头发上。
            {
                var lift = new float[vertexCount];
                for (int m = 0; m < materialCount && m < data.materials.Count; m++)
                {
                    string mn = data.materials[m].name ?? "";
                    string low = mn.ToLowerInvariant();
                    float amount = 0f;
                    if (mn.Contains("睫毛") || low.Contains("lash") || low.Contains("brow")) amount = 0.0022f;
                    else if (mn.Contains("高光") || mn.Contains("ハイライト") || low.Contains("highlight")) amount = 0.0013f;
                    else if (mn.Contains("瞳") || low.Contains("iris") || low.Contains("pupil")) amount = 0.0018f;
                    if (amount <= 0f) continue;
                    var tri = triangles[m];
                    for (int k = 0; k < tri.Length; k++)
                        if (tri[k] >= 0 && tri[k] < vertexCount) lift[tri[k]] = amount;
                }
                bool moved = false;
                for (int i = 0; i < vertexCount; i++)
                {
                    if (lift[i] <= 0f) continue;
                    positions[i] += normals[i] * lift[i];
                    moved = true;
                }
                if (moved) mesh.vertices = positions;
            }
            // 4.35 眼部整体缩小（泠鸢专用）。
            // 用户反馈眼睛在脸上占比过大。只缩「眼白 / 眼 / 高光 / 眼高光 / 睫眉」这五层贴片，
            // 脸皮、鼻子、嘴、头发一律不动；左右眼各自按自己的包围盒中心缩，
            // 避免两眼中心不在同一高度导致缩完一只大一只小。z 保持不变，贴片仍贴着原脸面。
            {
                bool isShioBuild = !string.IsNullOrEmpty(builtinTexturePrefix) && builtinTexturePrefix.Contains("heroine_b");
                if (isShioBuild)
                {
                    int shrunk = ShrinkEyeLayers(positions, triangles, materialCount, data, 0.86f);
                    if (shrunk > 0) mesh.vertices = positions;
                }
            }
            // 4.4 「瞳」层 UV 平面投影（小穗专用）：换上 pupil_a.png 后，
            // 该层必须按眼睛几何重新分配 UV，否则会沿用贴图里那条 92×281px 的白条坐标。
            if (data.name.Contains("新月冰冰"))
            {
                if (ProjectPupilUV(positions, uvs, triangles, materialCount, data) > 0)
                    mesh.uv = uvs;
            }
            if (cursor < data.faces.Length && materialCount > 0)
            {
                int last = materialCount - 1;
                int extra = data.faces.Length - cursor;
                int old = triangles[last].Length;
                var merged = new int[old + extra];
                Array.Copy(triangles[last], 0, merged, 0, old);
                Array.Copy(data.faces, cursor, merged, old, extra);
                triangles[last] = merged;
            }
            mesh.subMeshCount = materialCount;
            for (int m = 0; m < materialCount; m++) mesh.SetTriangles(triangles[m], m);
            Debug.Log("[3D] PMX mesh verts=" + mesh.vertexCount + " tris=" + mesh.triangles.Length + " sub=" + materialCount);
            mesh.RecalculateBounds();

            // 4.5 MMD 表情（顶点变形）转成 BlendShape，供眨眼、口型与情绪表情实时驱动。
            List<string> morphNames = BuildBlendShapes(mesh, data, vertexCount);

            // 5. 材质。优先角色专用着色器（支持 alpha 裁剪与 MMD 球面贴图）。
            var materials = new Material[materialCount];
            var textureCache = new Dictionary<int, Texture2D>();
            var sphereCache = new Dictionary<int, Texture2D>();
            Shader shader = ModelShaderUtil.CharacterShader();
            if (shader == null) shader = Shader.Find("Unlit/Texture");
            bool customShader = shader != null && shader.name == "Tsukikage/Character3D";
            for (int m = 0; m < materialCount; m++)
            {
                var src = m < data.materials.Count ? data.materials[m] : null;
                var mat = new Material(shader);
                mat.name = src != null && !string.IsNullOrEmpty(src.name) ? src.name : "mat_" + m;
                Color color = src != null ? src.diffuse : Color.white;
                // 不再把 alpha=0 强制改成 1：那会让 MMD 里本应隐藏的辅助层整片显示出来。
                mat.color = color;
                if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
                if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.05f);
                if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
                // 双面材质才关剔除。无脑 Cull Off 会把背面用反向法线画出来，
                // 在轮廓处形成一圈发黑的“描边”，脸和头发都会显脏；
                // 尤其是单面建模的脸，背面（口腔内壁）会从眼窝里透出来，变成灰斑。
                // 袖子消失的真因是负 V 的 UV（已在上面修正），与双面标志无关。
                bool doubleSided = src != null && src.doubleSided;
                if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", doubleSided ? 0f : 2f);
                // 面部材质走更平的光照，避免眼窝/鼻影把脸压成灰色；眼部材质提亮，保证瞳孔通透。
                string matKey = (src != null ? src.name : "").ToLowerInvariant();
                bool faceMat = matKey.Contains("face") || matKey.Contains("顔") || matKey.Contains("脸")
                    || matKey.Contains("kao") || matKey.Contains("skin") || matKey.Contains("肌")
                    || matKey.Contains("皮肤");
                bool eyeMat = matKey.Contains("eye") || matKey.Contains("目") || matKey.Contains("瞳")
                    || matKey.Contains("iris") || matKey.Contains("pupil");
                // 五官贴片：眼线、眉毛、嘴、睫毛、高光。这些是贴在脸上的扁平贴纸，
                // 必须按贴图原色平铺，否则会被明暗色阶压成灰片。
                bool detailMat = matKey.Contains("五官") || matKey.Contains("睫毛") || matKey.Contains("高光")
                    || matKey.Contains("ハイライト") || matKey.Contains("白目") || matKey.Contains("虹彩")
                    || matKey.Contains("lash") || matKey.Contains("brow") || matKey.Contains("highlight");
                if (mat.HasProperty("_FaceMode")) mat.SetFloat("_FaceMode", faceMat ? 1f : 0f);
                if (mat.HasProperty("_EyeMode")) mat.SetFloat("_EyeMode", eyeMat ? 1f : 0f);
                if (mat.HasProperty("_FaceDetail")) mat.SetFloat("_FaceDetail", detailMat ? 1f : 0f);
                if (src != null && src.texture >= 0 && src.texture < data.textures.Count)
                {
                    if (!textureCache.ContainsKey(src.texture))
                        textureCache[src.texture] = LoadTexture(data.textures[src.texture], modelDir, builtinTexturePrefix, builtin);
                    var tex = textureCache[src.texture];
                    if (tex != null)
                    {
                        mat.mainTexture = tex;
                        if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
                        if (mat.HasProperty("_MainTex_ST")) mat.SetTextureScale("_MainTex", Vector2.one);
                    }
                    else
                    {
                        // V4.1.1.2：贴图文件缺失时不要留纯白（白模观感），压成中性陶土色并记录日志，
                        // 方便判断是“模型包本身少图”还是“路径没匹配上”。
                        var clay = new Color(0.74f, 0.70f, 0.68f, 1f);
                        mat.color = clay;
                        if (mat.HasProperty("_Color")) mat.SetColor("_Color", clay);
                        Debug.LogWarning("[3D] 贴图缺失→中性色兜底：" + mat.name + " tex=" + data.textures[src.texture]);
                    }
                }
                // 眼睛材质：保持虹膜亮度、放宽 alpha 裁剪，避免瞳孔边缘被裁成锯齿。
                bool eye = IsEyeMaterial(mat.name);
                if (mat.HasProperty("_Cutoff"))
                {
                    // 五官贴片内部的虹膜/眼线是带柔和羽化的，阈值太高会把整颗虹膜裁空，
                    // 只剩一圈红色描边。这里单独放宽到 0.05。
                    float cut = detailMat ? 0.22f : (eye ? 0.05f : 0.30f);
                    if (matKey.Contains("五官")) cut = 0.05f;
                    mat.SetFloat("_Cutoff", cut);
                }
                if (mat.HasProperty("_Emission")) mat.SetFloat("_Emission", eye ? 0.05f : 0f);
                if (mat.HasProperty("_SphereStrength")) mat.SetFloat("_SphereStrength", eye ? 0.28f : 0.06f);
                // MMD 球面贴图：SPA 加算贴图负责眼白高光与金属反光。
                if (customShader && src != null && src.sphereMode > 0 && src.sphereMode < 3 &&
                    src.sphere >= 0 && src.sphere < data.textures.Count)
                {
                    if (!sphereCache.ContainsKey(src.sphere))
                        sphereCache[src.sphere] = LoadTexture(data.textures[src.sphere], modelDir, builtinTexturePrefix, builtin);
                    var sph = sphereCache[src.sphere];
                    if (sph != null)
                    {
                        mat.SetTexture("_SphereTex", sph);
                        mat.SetFloat("_SphereMode", src.sphereMode);
                    }
                }
                if (mat.HasProperty("_Mode"))
                {
                    mat.SetFloat("_Mode", 1f);
                    mat.SetOverrideTag("RenderType", "TransparentCutout");
                    mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
                    mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.Zero);
                    mat.SetInt("_ZWrite", 1);
                    mat.EnableKeyword("_ALPHATEST_ON");
                }
                // 瞳孔/高光在 MMD 里是叠在眼白上的贴片。网格几乎共面时深度测试会把虹膜判负，
                // 结果只剩两颗白眼球。这里让虹膜类材质零深度写入、后绘制，并靠 shader 里的
                // Offset 把贴片前移一点点；不再用 ZTest Always——那会让瞳孔穿过刘海浮在头发上。
                if (customShader && (matKey.Contains("睫毛") || matKey.Contains("lash") || matKey.Contains("brow")))
                {
                    // 这套模型的主眼睛（眼白 + 虹膜 + 眼线）画在“睫毛”这张图上，
                    // 必须最后绘制并略微前移，否则会被眼睛位置的底色贴片（“瞳”）整片盖住，
                    // 渲出来只剩两颗粉白椭圆。
                    mat.SetFloat("_Cutoff", 0.05f);
                    mat.SetFloat("_ZWrite", 0f);
                    mat.SetFloat("_ZTest", 4f);
                    mat.renderQueue = 3020;
                }
                else if (customShader && IsIrisMaterial(mat.name))
                {
                    mat.SetFloat("_ZWrite", 0f);
                    mat.SetFloat("_ZTest", 4f); // LEqual
                    mat.renderQueue = 2450;
                }
                else if (detailMat && (matKey.Contains("高光") || matKey.Contains("ハイライト") || matKey.Contains("highlight")))
                {
                    // 高光层是眼白上的一层薄贴片，不能写深度，否则会把虹膜整片挡掉。
                    mat.SetFloat("_ZWrite", 0f);
                    mat.renderQueue = 2455;
                }
                else
                {
                    mat.renderQueue = 2450;
                }
                // V4.2.4b：小穗的「瞳」层原本采的是贴图空白（一条 92×281px 白条），虹膜是空的，
                // 运行时只剩一圈红色描边。这里换成单独绘制的实心瞳孔贴图 pupil_a.png，
                // 走平光（_FaceDetail）保留原色，并叠在「五官」眼白之上、「睫毛」眼线（3020）之下。
                if (data.name.Contains("新月冰冰") && (matKey.Contains("瞳") || matKey.Contains("pupil")))
                {
                    var pupilTex = Resources.Load<Texture2D>("Models/heroine_a_tex/tex/pupil_a");
                    if (pupilTex != null)
                    {
                        mat.mainTexture = pupilTex;
                        if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", pupilTex);
                        if (mat.HasProperty("_MainTex_ST")) mat.SetTextureScale("_MainTex", Vector2.one);
                        Debug.Log("[3D][PupilTex] " + data.name + " <- pupil_a " + pupilTex.width + "x" + pupilTex.height);
                    }
                    else Debug.LogWarning("[3D][PupilTex] pupil_a 未找到，保留原贴图");
                    if (mat.HasProperty("_FaceDetail")) mat.SetFloat("_FaceDetail", 1f);
                    if (mat.HasProperty("_EyeMode")) mat.SetFloat("_EyeMode", 0f);
                    if (mat.HasProperty("_Cutoff")) mat.SetFloat("_Cutoff", 0.08f);
                    if (customShader)
                    {
                        mat.SetFloat("_ZWrite", 0f);
                        mat.SetFloat("_ZTest", 4f);
                        mat.renderQueue = 3000;
                    }
                }
                materials[m] = mat;
            }

            // 5. 统一身高，脚底落在 y=0，水平居中。缩放已烘焙进顶点/骨骼，根节点保持 1。
            Vector3 center = (visMin + visMax) * 0.5f;
            root.transform.localScale = Vector3.one;
            root.transform.localPosition = new Vector3(-center.x * fitScale, -visMin.y * fitScale, -center.z * fitScale);
            // PMX 原始朝向并不统一：MMD 原生模型面朝 -Z，而从游戏提取/转换的模型常常面朝 +Z。
            // 用“脸部材质的重心相对头骨的前后位置”判断朝向，必要时整体转 180°，避免把后脑勺当成脸。
            bool facePositiveZ = DetectFaceForward(data, out float faceDelta);
            root.transform.localRotation = facePositiveZ ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity;
            Debug.Log("[3D][Facing] " + data.name + " faceDeltaZ=" + faceDelta.ToString("0.000")
                + " rotated=" + (facePositiveZ ? "180" : "0"));
            Debug.Log("[3D][Size] " + data.name + " rawHeight=" + data.height.ToString("0.000")
                + " visHeight=" + visHeight.ToString("0.000")
                + " finalHeight=" + (visHeight * fitScale).ToString("0.000")
                + " fitScale=" + fitScale.ToString("0.0000")
                + " rawMin=" + data.boundsMin.ToString("F2") + " rawMax=" + data.boundsMax.ToString("F2")
                + " visMin=" + visMin.ToString("F2") + " visMax=" + visMax.ToString("F2")
                + " rootPos=" + root.transform.localPosition.ToString("F3")
                + " worldPos=" + root.transform.position.ToString("F3"));

            Bounds rawBounds = new Bounds(center * fitScale,
                Vector3.Max(new Vector3(0.2f, 0.2f, 0.2f), (visMax - visMin) * fitScale));
            rawBounds.Expand(0.2f);
            mesh.bounds = rawBounds;

            // 绑定姿势必须在根节点的最终变换之后计算，并在给 Renderer 赋值前写入 Mesh。
            // 否则部分引擎会在 sharedMesh 赋值时缓存默认 identity bindpose，导致模型保持原始尺寸。
            var bindposes = new Matrix4x4[skinBones.Length];
            for (int i = 0; i < skinBones.Length; i++)
            {
                bindposes[i] = skinBones[i].worldToLocalMatrix * root.transform.localToWorldMatrix;
            }
            mesh.bindposes = bindposes;

            // 6. 真正的蒙皮渲染：保留的骨骼参与 GPU 蒙皮，动作由 CharacterRig 驱动。
            var smr = root.AddComponent<SkinnedMeshRenderer>();
            smr.sharedMesh = mesh;
            smr.bones = skinBones;
            smr.rootBone = hips >= 0 ? allBones[hips] : (skinBones.Length > 0 ? skinBones[0] : root.transform);
            smr.sharedMaterials = materials;
            smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            smr.receiveShadows = false;
            smr.updateWhenOffscreen = true;
            smr.localBounds = rawBounds;

            var rig = root.AddComponent<CharacterRig>();
            rig.Initialize(allBones, data.bones, root.transform, smr, morphNames);
            result.root = root;
            result.rig = rig;
            result.skinned = true;
            result.skinBoneCount = skinBones.Length;
            result.vertexCount = mesh.vertexCount;
            result.materialCount = materialCount;
            result.textureCount = textureCache.Count;
            result.morphCount = morphNames.Count;
            result.detail = "verts=" + mesh.vertexCount + " bones=" + data.bones.Count
                + " skinBones=" + skinBones.Length + " materials=" + materialCount
                + " textures=" + textureCache.Count + " morphs=" + morphNames.Count;
            Debug.Log("[3D][Model] " + data.name + " skinned verts=" + mesh.vertexCount
                + " bones=" + data.bones.Count + " skinBones=" + skinBones.Length
                + " rootBone=" + (smr.rootBone != null ? smr.rootBone.name : "null")
                + " bind0=" + (bindposes.Length > 0 ? bindposes[0].ToString() : "none"));
            Debug.Log("[3D][Rig] " + rig.Diagnostic);
            return result;
        }

        /// <summary>
        /// V4.2.5：把眼部五层贴片整体缩小（泠鸢专用）。
        /// 只处理「眼白 / 眼 / 高光 / 眼高光 / 睫眉」，脸皮与头发不参与；
        /// 左右眼按各自的包围盒中心缩放，z 不变，贴片仍贴合原脸面。
        /// </summary>
        private static int ShrinkEyeLayers(Vector3[] positions, int[][] triangles,
            int materialCount, PMXData data, float scale)
        {
            if (positions == null || data == null) return 0;
            var isEyeVert = new bool[positions.Length];
            int marked = 0;
            for (int m = 0; m < materialCount && m < data.materials.Count; m++)
            {
                string mn = data.materials[m].name ?? "";
                bool eye = mn.Contains("眼白") || mn == "眼" || mn.Contains("高光") || mn.Contains("睫眉");
                if (!eye) continue;
                var tri = triangles[m];
                if (tri == null) continue;
                for (int k = 0; k < tri.Length; k++)
                {
                    int vi = tri[k];
                    if (vi < 0 || vi >= positions.Length || isEyeVert[vi]) continue;
                    isEyeVert[vi] = true;
                    marked++;
                }
            }
            if (marked == 0) return 0;

            Vector3 minL = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
            Vector3 maxL = new Vector3(float.MinValue, float.MinValue, float.MinValue);
            Vector3 minR = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
            Vector3 maxR = new Vector3(float.MinValue, float.MinValue, float.MinValue);
            for (int i = 0; i < positions.Length; i++)
            {
                if (!isEyeVert[i]) continue;
                Vector3 p = positions[i];
                if (p.x < 0f) { minL = Vector3.Min(minL, p); maxL = Vector3.Max(maxL, p); }
                else { minR = Vector3.Min(minR, p); maxR = Vector3.Max(maxR, p); }
            }
            bool hasL = minL.x <= maxL.x;
            bool hasR = minR.x <= maxR.x;
            Vector3 cL = hasL ? (minL + maxL) * 0.5f : Vector3.zero;
            Vector3 cR = hasR ? (minR + maxR) * 0.5f : Vector3.zero;

            for (int i = 0; i < positions.Length; i++)
            {
                if (!isEyeVert[i]) continue;
                Vector3 p = positions[i];
                if (p.x < 0f && !hasL) continue;
                if (p.x >= 0f && !hasR) continue;
                Vector3 c = p.x < 0f ? cL : cR;
                positions[i] = new Vector3(
                    c.x + (p.x - c.x) * scale,
                    c.y + (p.y - c.y) * scale,
                    p.z);
            }
            Debug.Log("[3D][EyeShrink] " + data.name + " scale=" + scale.ToString("0.00")
                + " verts=" + marked
                + " Lc=" + cL.ToString("0.00") + " Rc=" + cR.ToString("0.00"));
            return marked;
        }

        /// <summary>
        /// V4.2.4b：「瞳」层 UV 平面投影（新月冰冰专用）。
        /// 换上的 pupil_a.png 是一整张方图，原 UV 是贴图里一条 92×281px 的白条，
        /// 直接沿用会把瞳孔缩成一条线。这里按顶点几何位置重算 UV：
        /// u 按左右眼各自的 x 范围归一化（左眼镜像），v 按整体 y 范围归一化，
        /// 保证贴图正立、两只眼对称、虹膜落在眼球正中。
        /// </summary>
        private static int ProjectPupilUV(Vector3[] positions, Vector2[] uvs, int[][] triangles,
            int materialCount, PMXData data)
        {
            int matIndex = -1;
            for (int m = 0; m < materialCount && m < data.materials.Count; m++)
            {
                string mn = data.materials[m].name ?? "";
                if (mn.Contains("瞳") || mn.ToLowerInvariant().Contains("pupil")) { matIndex = m; break; }
            }
            if (matIndex < 0) return 0;
            var tri = triangles[matIndex];
            if (tri == null || tri.Length < 3) return 0;

            float lxMin = float.MaxValue, lxMax = float.MinValue;
            float rxMin = float.MaxValue, rxMax = float.MinValue;
            float yMin = float.MaxValue, yMax = float.MinValue;
            for (int k = 0; k < tri.Length; k++)
            {
                int vi = tri[k];
                if (vi < 0 || vi >= positions.Length) continue;
                Vector3 p = positions[vi];
                if (p.x < 0f)
                {
                    if (p.x < lxMin) lxMin = p.x;
                    if (p.x > lxMax) lxMax = p.x;
                }
                else
                {
                    if (p.x < rxMin) rxMin = p.x;
                    if (p.x > rxMax) rxMax = p.x;
                }
                if (p.y < yMin) yMin = p.y;
                if (p.y > yMax) yMax = p.y;
            }
            float lw = lxMax - lxMin;
            float rw = rxMax - rxMin;
            float h = yMax - yMin;
            if (lw <= 1e-5f || rw <= 1e-5f || h <= 1e-5f) return 0;

            // 贴图铺满整个眼框会显得虹膜过大（像猫眼），缩到中间 76% 区域，
            // 四周的透明边正好被 alpha 裁剪吃掉，眼框边缘留出眼白和眼线。
            const float pupilScale = 0.76f;
            const float pupilLift = 0.02f;
            var done = new bool[positions.Length];
            int touched = 0;
            for (int k = 0; k < tri.Length; k++)
            {
                int vi = tri[k];
                if (vi < 0 || vi >= positions.Length || done[vi]) continue;
                Vector3 p = positions[vi];
                float u = p.x < 0f ? 1f - (p.x - lxMin) / lw : (p.x - rxMin) / rw;
                float v = (p.y - yMin) / h;
                u = 0.5f + (Mathf.Clamp01(u) - 0.5f) * pupilScale;
                v = 0.5f + (Mathf.Clamp01(v) - 0.5f) * pupilScale + pupilLift;
                uvs[vi] = new Vector2(Mathf.Clamp01(u), Mathf.Clamp01(v));
                done[vi] = true;
                touched++;
            }
            Debug.Log("[3D][PupilUV] " + data.name + " mat=" + data.materials[matIndex].name
                + " verts=" + touched
                + " Lx[" + lxMin.ToString("0.000") + "," + lxMax.ToString("0.000") + "]"
                + " Rx[" + rxMin.ToString("0.000") + "," + rxMax.ToString("0.000") + "]"
                + " y[" + yMin.ToString("0.000") + "," + yMax.ToString("0.000") + "]");
            return touched;
        }

        /// <summary>
        /// 左右袖/衣摆的 UV 对称修复：把左半边（x&lt;0）顶点的 UV 换成右半边镜像顶点的 UV。
        /// 只对“上衣/外套/衬衫”这类服装材质生效，避免误拆左右不对称的装饰。
        /// </summary>
        private static int RepairSymmetricUV(Vector3[] positions, Vector2[] uvs, int[][] triangles,
            int materialCount, PMXData data)
        {
            int vertexCount = positions.Length;
            var pick = new bool[vertexCount];
            bool any = false;
            for (int m = 0; m < materialCount && m < data.materials.Count; m++)
            {
                string n = (data.materials[m].name ?? "").ToLowerInvariant();
                bool clothing = n.Contains("上衣") || n.Contains("外套") || n.Contains("衬衫")
                    || n.Contains("jacket") || n.Contains("coat") || n.Contains("shirt")
                    || n.Contains("sleeve") || n.Contains("袖") || n.Contains("sweater") || n.Contains("hoodie");
                if (!clothing) continue;
                var tri = triangles[m];
                for (int k = 0; k < tri.Length; k++)
                    if (tri[k] >= 0 && tri[k] < vertexCount) pick[tri[k]] = true;
                any = true;
            }
            if (!any) return 0;

            // 坐标已经缩放到米（身高约 1.66），1cm 一格建索引，镜像点在 3×3×3 邻域里找最近。
            const float Cell = 100f;
            var grid = new Dictionary<long, List<int>>();
            for (int i = 0; i < vertexCount; i++)
            {
                if (!pick[i] || positions[i].x <= 0.002f) continue;
                long key = CellKey(positions[i].x, positions[i].y, positions[i].z, Cell);
                List<int> list;
                if (!grid.TryGetValue(key, out list)) { list = new List<int>(4); grid[key] = list; }
                list.Add(i);
            }

            int repaired = 0;
            const float tol = 0.02f * 0.02f;
            for (int i = 0; i < vertexCount; i++)
            {
                if (!pick[i] || positions[i].x >= -0.002f) continue;
                float tx = -positions[i].x, ty = positions[i].y, tz = positions[i].z;
                int cx = Mathf.RoundToInt(tx * Cell), cy = Mathf.RoundToInt(ty * Cell), cz = Mathf.RoundToInt(tz * Cell);
                int best = -1;
                float bestD = tol;
                for (int dx = -1; dx <= 1; dx++)
                    for (int dy = -1; dy <= 1; dy++)
                        for (int dz = -1; dz <= 1; dz++)
                        {
                            List<int> list;
                            if (!grid.TryGetValue(CellKey(cx + dx, cy + dy, cz + dz), out list)) continue;
                            for (int k = 0; k < list.Count; k++)
                            {
                                int j = list[k];
                                float ex = positions[j].x - tx;
                                float ey = positions[j].y - ty;
                                float ez = positions[j].z - tz;
                                float d = ex * ex + ey * ey + ez * ez;
                                if (d < bestD) { bestD = d; best = j; }
                            }
                        }
                if (best >= 0)
                {
                    uvs[i] = uvs[best];
                    repaired++;
                }
            }
            Debug.Log("[3D][UVSym] " + data.name + " repaired=" + repaired);
            return repaired;
        }

        private static long CellKey(float x, float y, float z, float cell)
        {
            return CellKey(Mathf.RoundToInt(x * cell), Mathf.RoundToInt(y * cell), Mathf.RoundToInt(z * cell));
        }

        private static long CellKey(int x, int y, int z)
        {
            return ((long)(x + 20000) << 34) | ((long)(y + 20000) << 17) | (long)(z + 20000);
        }

        private static bool IsIrisMaterial(string name)        {
            if (string.IsNullOrEmpty(name)) return false;
            string low = name.ToLowerInvariant();
            if (name.Contains("白目") || name.Contains("眼白") || low.Contains("sclera")) return false;
            if (name.Contains("眉") || name.Contains("睫毛") || low.Contains("brow") || low.Contains("lash")) return false;
            // 只有明确的“瞳孔/虹膜”材质才允许压过眼白；叫“目/HL”的往往是整片高光角膜，
            // 强制置顶会变成两片玻璃圆片糊在脸上。
            return name.Contains("瞳") || low.Contains("iris") || low.Contains("pupil");
        }

        private static bool IsMaskMaterial(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            string n = name.ToLowerInvariant();
            if (n.Contains("mask") || name.Contains("マスク") || name.Contains("口罩") || name.Contains("面具")) return true;
            // “附加表情”网格（如泠鸢的“附加表情-脸黑”）本应由材质动画按需显隐，
            // 静态运行时却会整片盖在脸上，表现为角色脸发黑。游戏用 Kleider/Morph 表情，
            // 不需要这层附加网格，直接跳过。
            if (name.Contains("附加表情") || name.Contains("脸黑") || name.Contains("眼表情") || name == "泪") return true;
            return false;
            return false;
        }

        private static readonly string[] EyeKeywords = { "目", "眼", "瞳", "eye", "iris", "ハイライト", "白目", "虹彩" };

        private static bool IsEyeMaterial(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            string n = name.ToLowerInvariant();
            for (int i = 0; i < EyeKeywords.Length; i++)
                if (n.Contains(EyeKeywords[i])) return true;
            return false;
        }

        private static int ScoreMorph(string name)
        {
            if (string.IsNullOrEmpty(name)) return 0;
            string n = name.Trim();
            string low = n.ToLowerInvariant();
            if (n == "まばたき" || n == "瞬き" || low == "blink") return 100;
            if (n == "ウィンク" || n == "ウインク" || low == "wink") return 95;
            if (n.Contains("まばたき") || n.Contains("瞬き")) return 90;
            if (n == "あ" || n == "い" || n == "う" || n == "え" || n == "お" ||
                n == "ん" || n == "ワ" || n == "ω" || n == "にやり" || n == "んー") return 86;
            if (n.Contains("口") || n.Contains("くち") || low.Contains("mouth") || low.Contains("lip")) return 84;
            if (n.Contains("にっこり") || n.Contains("笑") || low.Contains("smile") || low.Contains("joy")) return 78;
            if (n.Contains("照") || n.Contains("てれ") || n.Contains("赤面") || low.Contains("blush") || n.Contains("羞")) return 74;
            if (n.Contains("怒") || low.Contains("angry") || n.Contains("むく") || n.Contains("じと")) return 70;
            if (n.Contains("困") || n.Contains("悲") || n.Contains("泣") || low.Contains("sad") || low.Contains("cry") || n.Contains("涙")) return 70;
            if (n.Contains("びっくり") || n.Contains("驚") || n.Contains("おどろ") || low.Contains("surprise")) return 68;
            if (n.Contains("目") || n.Contains("瞳") || low.Contains("eye")) return 60;
            if (n.Contains("眉") || low.Contains("brow") || n.Contains("まゆ")) return 50;
            if (n.Contains("嫌") || n.Contains("恐") || n.Contains("不満") || n.Contains("得意") || n.Contains("ドヤ")) return 40;
            if (n.Contains("ハート") || n.Contains("星") || n.Contains("ぐるぐる")) return 20;
            return 0;
        }

        /// <summary>
        /// 把 PMX 顶点表情转成 Unity BlendShape。MMD 表情权重按 0~1，这里统一建到 100 帧。
        /// 受显存限制只保留最常用的表情（眨眼 / 口型 / 喜怒哀乐），大模型会自动减少数量。
        /// </summary>
        private static List<string> BuildBlendShapes(Mesh mesh, PMXData data, int vertexCount)
        {
            var names = new List<string>();
            if (data.morphs == null || data.morphs.Count == 0 || vertexCount <= 0) return names;

            var picks = new List<KeyValuePair<int, int>>();
            for (int i = 0; i < data.morphs.Count; i++)
            {
                var m = data.morphs[i];
                if (m.type != 1 || m.vertices.Count == 0) continue;
                if (m.vertices.Count > Mathf.Max(64, vertexCount / 2)) continue;
                int score = ScoreMorph(m.name);
                if (score <= 0) continue;
                picks.Add(new KeyValuePair<int, int>(i, score));
            }
            if (picks.Count == 0) return names;
            picks.Sort((a, b) => b.Value.CompareTo(a.Value));

            // 每个形状每顶点约 12 字节位移数据，整体控制在 24MB 以内。
            int maxShapes = Mathf.Clamp(24000000 / Mathf.Max(1, vertexCount * 12), 6, 64);
            var dv = new Vector3[vertexCount];
            var seen = new HashSet<string>();
            float limit = Mathf.Max(0.05f, data.height * 0.5f);

            foreach (var pick in picks)
            {
                if (names.Count >= maxShapes) break;
                var m = data.morphs[pick.Key];
                Array.Clear(dv, 0, vertexCount);
                bool any = false;
                for (int k = 0; k < m.vertices.Count; k++)
                {
                    var off = m.vertices[k];
                    if (off == null || off.index < 0 || off.index >= vertexCount) continue;
                    if (Mathf.Abs(off.offset.x) > limit || Mathf.Abs(off.offset.y) > limit || Mathf.Abs(off.offset.z) > limit) continue;
                    dv[off.index] += off.offset;
                    any = true;
                }
                if (!any) continue;
                string shapeName = m.name;
                if (string.IsNullOrEmpty(shapeName)) shapeName = "morph_" + pick.Key;
                if (seen.Contains(shapeName)) shapeName = shapeName + "#" + pick.Key;
                seen.Add(shapeName);
                mesh.AddBlendShapeFrame(shapeName, 100f, dv, null, null);
                names.Add(shapeName);
            }
            Debug.Log("[3D][Morph] " + data.name + " morphs=" + data.morphs.Count + " shapes=" + names.Count
                + " [" + string.Join(",", names.ToArray()) + "]");
            return names;
        }

        /// <summary>
        /// 判断模型正面朝向：优先用“眼睛材质”的三角形重心，其次用脸部材质。
        /// 眼睛重心明显在模型中心 +Z 侧，说明模型面朝 +Z（提取模型常见），需要整体旋转 180°。
        /// </summary>
        private static bool DetectFaceForward(PMXData data, out float delta)
        {
            delta = 0f;
            if (data == null || data.materials.Count == 0 || data.faces.Length == 0) return false;
            float centerZ = (data.boundsMin.z + data.boundsMax.z) * 0.5f;
            float eyeZ;
            bool hasEye = MaterialCentroidZ(data, IsEyeLikeMaterial, out eyeZ);
            float refZ = centerZ;
            int head = FindBone(data, new[] { "頭", "头", "head" });
            if (head >= 0) refZ = data.bones[head].position.z;
            if (hasEye)
            {
                delta = eyeZ - centerZ;
                return delta > 0.01f * Mathf.Max(0.01f, data.height);
            }
            float faceZ;
            if (!MaterialCentroidZ(data, IsFaceMaterial, out faceZ)) return false;
            delta = faceZ - refZ;
            return delta > 0.002f * Mathf.Max(0.01f, data.height);
        }

        private static bool IsEyeLikeMaterial(string name)
        {
            string n = name ?? "";
            string low = n.ToLowerInvariant();
            if (n.Contains("眉") || n.Contains("睫毛") || low.Contains("brow") || low.Contains("lash")) return false;
            return n.Contains("目") || n.Contains("眼") || n.Contains("瞳") || low.Contains("eye") || n == "HL" || n.StartsWith("HL");
        }

        private static bool IsFaceMaterial(string name)
        {
            string n = name ?? "";
            string low = n.ToLowerInvariant();
            return n.Contains("面") || n.Contains("顔") || n.Contains("顏") || n.Contains("颜") || low.Contains("face") || n.Contains("かお");
        }

        private static bool MaterialCentroidZ(PMXData data, Func<string, bool> match, out float z)
        {
            z = 0f;
            int cursor = 0;
            double sum = 0;
            int used = 0;
            for (int m = 0; m < data.materials.Count; m++)
            {
                int count = Mathf.Max(0, data.materials[m].faceCount);
                if (match(data.materials[m].name))
                {
                    int limit = Mathf.Clamp(count, 0, data.faces.Length - cursor);
                    int step = Mathf.Max(3, (limit / 600) / 3 * 3);
                    for (int k = 0; k + 2 < limit; k += step)
                    {
                        int idx = data.faces[cursor + k];
                        if (idx < 0 || idx >= data.vertices.Count) continue;
                        sum += data.vertices[idx].position.z;
                        used++;
                    }
                }
                cursor += count;
            }
            if (used == 0) return false;
            z = (float)(sum / used);
            return true;
        }

        private static int FindBone(PMXData data, string[] names)
        {
            for (int i = 0; i < data.bones.Count; i++)
            {
                string n = (data.bones[i].name ?? "").Trim();
                for (int k = 0; k < names.Length; k++)
                    if (string.Equals(n, names[k], StringComparison.OrdinalIgnoreCase)) return i;
            }
            return -1;
        }

        private static void PoseArms(ref Vector3[] positions, PMXData data)
        {
            int armL = -1, armR = -1;
            for (int i = 0; i < data.bones.Count; i++)
            {
                string n = (data.bones[i].name ?? "").ToLowerInvariant();
                if (n == "腕.l" || n == "左腕" || n == "leftarm" || n == "left_arm" || n == "左上臂") armL = i;
                if (n == "腕.r" || n == "右腕" || n == "rightarm" || n == "right_arm" || n == "右上臂") armR = i;
            }
            if (armL < 0 && armR < 0) return;
            Vector3 pivotL = armL >= 0 ? data.bones[armL].position : Vector3.zero;
            Vector3 pivotR = armR >= 0 ? data.bones[armR].position : Vector3.zero;
            for (int v = 0; v < positions.Length; v++)
            {
                var vert = data.vertices[v];
                float wL = 0f, wR = 0f;
                for (int k = 0; k < 4; k++)
                {
                    if (armL >= 0 && vert.bones[k] == armL) wL += vert.weights[k];
                    if (armR >= 0 && vert.bones[k] == armR) wR += vert.weights[k];
                }
                if (wL <= 0.001f && wR <= 0.001f) continue;
                Vector3 p = positions[v];
                float aL = -58f * Mathf.Clamp01(wL * 1.8f);
                float aR = 58f * Mathf.Clamp01(wR * 1.8f);
                if (wL > 0.001f)
                {
                    float rad = aL * Mathf.Deg2Rad;
                    Vector3 d = p - pivotL;
                    p = pivotL + new Vector3(d.x * Mathf.Cos(rad) - d.y * Mathf.Sin(rad), d.x * Mathf.Sin(rad) + d.y * Mathf.Cos(rad), d.z);
                }
                if (wR > 0.001f)
                {
                    float rad = aR * Mathf.Deg2Rad;
                    Vector3 d = p - pivotR;
                    p = pivotR + new Vector3(d.x * Mathf.Cos(rad) - d.y * Mathf.Sin(rad), d.x * Mathf.Sin(rad) + d.y * Mathf.Cos(rad), d.z);
                }
                positions[v] = p;
            }
        }

        private static BoneWeight MakeBoneWeight(PMXVertex v, Dictionary<int, int> map, HashSet<int> selected,
            List<PMXBone> bones, int fallback, ref int redirectedVerts, ref int emptyWeightVerts)
        {
            var bw = new BoneWeight();
            int[] bi = new int[4] { fallback, fallback, fallback, fallback };
            float[] wt = new float[4] { 0f, 0f, 0f, 0f };
            int n = 0;
            bool redirected = false;
            for (int k = 0; k < 4; k++)
            {
                int raw = v.bones[k];
                float w = v.weights[k];
                if (raw < 0 || raw >= bones.Count || w <= 0.0001f) continue;
                int target = ResolveSkinBone(raw, map, selected, bones, fallback, ref redirected);
                if (target < 0) continue;

                bool merged = false;
                for (int j = 0; j < n; j++)
                {
                    if (bi[j] == target)
                    {
                        wt[j] += w;
                        merged = true;
                        break;
                    }
                }
                if (merged) continue;
                if (n < 4)
                {
                    bi[n] = target;
                    wt[n] = w;
                    n++;
                }
                else
                {
                    // BDEF4 经重定向后最多仍是 4 个来源；这里只做极端兜底。
                    int min = 0;
                    for (int j = 1; j < 4; j++) if (wt[j] < wt[min]) min = j;
                    bi[min] = target;
                    wt[min] = w;
                }
            }
            if (redirected) redirectedVerts++;
            if (n == 0)
            {
                emptyWeightVerts++;
                int safe = fallback >= 0 ? fallback : 0;
                bi[0] = safe; wt[0] = 1f; n = 1;
            }

            float total = 0f;
            for (int k = 0; k < n; k++) total += wt[k];
            if (total <= 0.0001f) { bi[0] = fallback >= 0 ? fallback : 0; wt[0] = 1f; total = 1f; n = 1; }
            for (int k = 0; k < n; k++) wt[k] /= total;
            for (int k = n; k < 4; k++) { bi[k] = bi[0]; wt[k] = 0f; }

            bw.boneIndex0 = bi[0]; bw.weight0 = wt[0];
            bw.boneIndex1 = bi[1]; bw.weight1 = wt[1];
            bw.boneIndex2 = bi[2]; bw.weight2 = wt[2];
            bw.boneIndex3 = bi[3]; bw.weight3 = wt[3];
            return bw;
        }

        /// <summary>
        /// 被 256 骨上限裁掉的骨骼不能直接丢到 0 号骨，否则裙摆/头发等顶点会被拉向原点。
        /// 沿父骨链找到最近的、仍在蒙皮集合中的祖先，把权重并过去。
        /// </summary>
        private static int ResolveSkinBone(int raw, Dictionary<int, int> map, HashSet<int> selected,
            List<PMXBone> bones, int fallback, ref bool redirected)
        {
            if (raw < 0 || raw >= bones.Count) return fallback;
            int b = raw;
            for (int i = 0; i < 96 && b >= 0 && b < bones.Count; i++)
            {
                if (map.ContainsKey(b))
                {
                    if (b != raw) redirected = true;
                    return map[b];
                }
                b = bones[b].parent;
            }
            redirected = true;
            return fallback;
        }

        public static Texture2D LoadTexture(string path, string modelDir, string builtinTexturePrefix, bool builtin)
        {
            if (string.IsNullOrEmpty(path)) return null;
            string rel = path.Replace('\\', '/').TrimStart('/');
            string noExt = rel;
            int dot = noExt.LastIndexOf('.');
            if (dot >= 0) noExt = noExt.Substring(0, dot);

            if (builtin)
            {
                string resource = builtinTexturePrefix + "/" + noExt;
                var tex = Resources.Load<Texture2D>(resource);
                if (tex != null) return tex;
                tex = Resources.Load<Texture2D>(resource + ".png");
                if (tex != null) return tex;
                // 有些贴图在 Resources 中被 Unity 改名或在根目录。
                string file = noExt.Substring(noExt.LastIndexOf('/') + 1);
                tex = Resources.Load<Texture2D>(builtinTexturePrefix + "/" + file);
                return tex;
            }

            string full = Path.Combine(modelDir ?? "", rel);
            if (!File.Exists(full))
            {
                full = FindTextureFile(modelDir, rel);
            }
            if (!File.Exists(full))
            {
                Debug.LogWarning("[3D] 贴图缺失：" + rel + " dir=" + modelDir);
                return null;
            }
            try
            {
                byte[] bytes = File.ReadAllBytes(full);
                string ext = Path.GetExtension(full).ToLowerInvariant();
                Texture2D tex = null;
                if (ext == ".tga" || ext == ".bmp" || ext == ".dib" || ext == ".dds")
                    tex = TextureDecoder.Decode(bytes, ext);
                if (tex == null)
                {
                    tex = new Texture2D(2, 2, TextureFormat.RGBA32, true);
                    if (!tex.LoadImage(bytes)) { UnityEngine.Object.Destroy(tex); tex = TextureDecoder.Decode(bytes, ext); }
                }
                if (tex == null) return null;
                // PMX 的 UV 常常超出 [0,1]，必须 Repeat；Clamp 会把整张脸采成边缘纯色。
                tex.wrapMode = TextureWrapMode.Repeat;
                tex.filterMode = FilterMode.Bilinear;
                return tex;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[3D] texture load failed " + full + " : " + e.Message);
                return null;
            }
        }

        /// <summary>
        /// 贴图定位兜底：先按同名不同扩展名找，再按文件名忽略大小写/全半角/Unicode 归一化，
        /// 最后按“去掉空格下划线”的宽松比较，兼容日文作者常见的命名差异。
        /// </summary>
        private static string FindTextureFile(string modelDir, string rel)
        {
            if (string.IsNullOrEmpty(modelDir) || !Directory.Exists(modelDir)) return rel;
            string baseName = Path.GetFileNameWithoutExtension(rel);
            string[] extOrder = { "", ".png", ".PNG", ".tga", ".TGA", ".bmp", ".jpg", ".jpeg", ".dds" };
            for (int i = 0; i < extOrder.Length; i++)
            {
                string cand = Path.Combine(modelDir, Path.ChangeExtension(rel, null) + extOrder[i]);
                if (File.Exists(cand)) return cand;
                string candDir = Path.Combine(modelDir, Path.GetDirectoryName(rel) ?? "", baseName + extOrder[i]);
                if (File.Exists(candDir)) return cand;
            }

            string key = Loose(baseName);
            string[] files;
            try { files = Directory.GetFiles(modelDir, "*", SearchOption.AllDirectories); }
            catch { return rel; }
            string looseMatch = null;
            for (int i = 0; i < files.Length; i++)
            {
                string name = Path.GetFileNameWithoutExtension(files[i]);
                if (string.Equals(name, baseName, StringComparison.OrdinalIgnoreCase)) return files[i];
                if (looseMatch == null && Loose(name) == key) looseMatch = files[i];
            }
            return looseMatch ?? rel;
        }

        private static string Loose(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            s = s.Normalize(System.Text.NormalizationForm.FormC).ToLowerInvariant();
            s = s.Replace(" ", "").Replace("_", "").Replace("-", "").Replace("　", "");
            return s;
        }
    }
}
