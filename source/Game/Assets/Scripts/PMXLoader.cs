using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace Tsukikage
{
    public class PMXMaterial
    {
        public string name;
        public Color diffuse = Color.white;
        public int texture = -1;
        public int sphere = -1;
        public int sphereMode; // 0 无 / 1 乘算(SPH) / 2 加算(SPA) / 3 子贴图
        public int toon = -1;
        public bool doubleSided;
        public int faceCount;
        public bool alphaBlend;
    }

    public class PMXBone
    {
        public string name;
        public Vector3 position;
        public int parent = -1;
        public bool ik;
        public bool appendRotation;
        public bool appendTranslation;
    }

    public class PMXVertex
    {
        public Vector3 position;
        public Vector3 normal;
        public Vector2 uv;
        public int[] bones = new int[4] { -1, -1, -1, -1 };
        public float[] weights = new float[4];
    }

    public class PMXMorphOffset
    {
        public int index;
        public Vector3 offset;
    }

    public class PMXMorph
    {
        public string name;
        public byte panel;
        public byte type;
        public List<PMXMorphOffset> vertices = new List<PMXMorphOffset>();
        public int boneIndex = -1;
        public Vector3 boneTranslation;
        public Quaternion boneRotation = Quaternion.identity;
    }

    public class PMXData
    {
        public string name;
        public string comment;
        public int additionalUvs;
        public List<PMXVertex> vertices = new List<PMXVertex>();
        public int[] faces = new int[0];
        public List<PMXMaterial> materials = new List<PMXMaterial>();
        public List<PMXBone> bones = new List<PMXBone>();
        public List<string> textures = new List<string>();
        public List<PMXMorph> morphs = new List<PMXMorph>();
        public Vector3 boundsMin;
        public Vector3 boundsMax;
        public float height = 1.6f;
    }

    /// <summary>
    /// PMX 2.0/2.1 读取器。读取角色显示需要的顶点、面、材质（含球面贴图）、
    /// 骨骼、贴图表与表情变形，跳过刚体、物理等不影响立绘的数据。
    /// </summary>
    public static class PMXLoader
    {
        public static PMXData Load(byte[] bytes, out string error)
        {
            error = null;
            try
            {
                using (var ms = new MemoryStream(bytes, false))
                using (var br = new BinaryReader(ms, Encoding.UTF8))
                {
                    var data = new PMXData();
                    string magic = Encoding.ASCII.GetString(br.ReadBytes(4));
                    if (!magic.StartsWith("PMX", StringComparison.Ordinal))
                    {
                        error = "不是 PMX 文件";
                        return null;
                    }
                    float version = br.ReadSingle();
                    if (version < 1.99f || version > 2.2f)
                    {
                        error = "PMX 版本不支持：" + version.ToString("0.0");
                        return null;
                    }

                    byte headerSize = br.ReadByte();
                    long headerStart = ms.Position;
                    byte encoding = br.ReadByte();
                    data.additionalUvs = br.ReadByte();
                    int vertexIndexSize = br.ReadByte();
                    int textureIndexSize = br.ReadByte();
                    int materialIndexSize = br.ReadByte();
                    int boneIndexSize = br.ReadByte();
                    int morphIndexSize = br.ReadByte();
                    int rigidIndexSize = br.ReadByte();

                    long headerEnd = headerStart + headerSize;
                    if (headerEnd > ms.Position && headerEnd <= ms.Length) ms.Position = headerEnd;

                    if (encoding != 0 && encoding != 1)
                    {
                        error = "PMX 文本编码未知：" + encoding;
                        return null;
                    }
                    if (!ValidIndexSize(vertexIndexSize) || !ValidIndexSize(textureIndexSize) ||
                        !ValidIndexSize(materialIndexSize) || !ValidIndexSize(boneIndexSize) ||
                        !ValidIndexSize(morphIndexSize) || !ValidIndexSize(rigidIndexSize))
                    {
                        error = "PMX 索引宽度异常";
                        return null;
                    }

                    data.name = ReadString(br, encoding);
                    ReadString(br, encoding);
                    data.comment = ReadString(br, encoding);
                    ReadString(br, encoding);

                    int vertexCount = br.ReadInt32();
                    if (vertexCount <= 0 || vertexCount > 500000)
                    {
                        error = "PMX 顶点数量异常：" + vertexCount;
                        return null;
                    }
                    data.vertices.Capacity = vertexCount;
                    Vector3 min = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
                    Vector3 max = new Vector3(float.MinValue, float.MinValue, float.MinValue);

                    for (int i = 0; i < vertexCount; i++)
                    {
                        var v = new PMXVertex();
                        v.position = ReadVector3(br);
                        v.normal = ReadVector3(br);
                        v.uv = ReadVector2(br);
                        for (int uv = 0; uv < data.additionalUvs; uv++) br.ReadBytes(16);
                        byte weightType = br.ReadByte();
                        ReadWeight(br, weightType, boneIndexSize, v);
                        br.ReadSingle(); // edge scale
                        data.vertices.Add(v);
                        min = Vector3.Min(min, v.position);
                        max = Vector3.Max(max, v.position);
                    }

                    int faceIndexCount = br.ReadInt32();
                    if (faceIndexCount < 0 || faceIndexCount > 6000000 || faceIndexCount % 3 != 0)
                    {
                        error = "PMX 面索引数量异常：" + faceIndexCount;
                        return null;
                    }
                    data.faces = new int[faceIndexCount];
                    for (int i = 0; i < faceIndexCount; i++)
                        data.faces[i] = ReadVertexIndex(br, vertexIndexSize);

                    int textureCount = br.ReadInt32();
                    if (textureCount < 0 || textureCount > 10000) { error = "PMX 贴图数量异常"; return null; }
                    data.textures.Capacity = textureCount;
                    for (int i = 0; i < textureCount; i++) data.textures.Add(ReadString(br, encoding));

                    int materialCount = br.ReadInt32();
                    if (materialCount < 0 || materialCount > 20000) { error = "PMX 材质数量异常"; return null; }
                    for (int i = 0; i < materialCount; i++)
                    {
                        var m = new PMXMaterial();
                        m.name = ReadString(br, encoding);
                        ReadString(br, encoding);
                        m.diffuse = new Color(br.ReadSingle(), br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
                        br.ReadBytes(12); // specular
                        br.ReadSingle(); // shininess
                        br.ReadBytes(12); // ambient
                        byte flags = br.ReadByte();
                        m.doubleSided = (flags & 1) != 0;
                        br.ReadBytes(16); // edge color
                        br.ReadSingle(); // edge size
                        m.texture = ReadSignedIndex(br, textureIndexSize);
                        m.sphere = ReadSignedIndex(br, textureIndexSize);
                        m.sphereMode = br.ReadByte();
                        bool sharedToon = br.ReadByte() == 1;
                        if (sharedToon) m.toon = br.ReadByte();
                        else m.toon = ReadSignedIndex(br, textureIndexSize);
                        ReadString(br, encoding); // memo
                        m.faceCount = br.ReadInt32();
                        m.alphaBlend = m.diffuse.a < 0.985f;
                        data.materials.Add(m);
                    }

                    int boneCount = br.ReadInt32();
                    if (boneCount <= 0 || boneCount > 20000)
                    {
                        error = "PMX 骨骼数量异常：" + boneCount;
                        return null;
                    }
                    data.bones.Capacity = boneCount;
                    for (int i = 0; i < boneCount; i++)
                    {
                        var b = new PMXBone();
                        b.name = ReadString(br, encoding);
                        ReadString(br, encoding);
                        b.position = ReadVector3(br);
                        b.parent = ReadSignedIndex(br, boneIndexSize);
                        br.ReadInt32(); // transform order
                        ushort flags = br.ReadUInt16();
                        if ((flags & 0x0001) != 0) ReadSignedIndex(br, boneIndexSize);
                        else br.ReadBytes(12);
                        if ((flags & 0x0300) != 0)
                        {
                            ReadSignedIndex(br, boneIndexSize);
                            br.ReadSingle();
                            b.appendRotation = (flags & 0x0100) != 0;
                            b.appendTranslation = (flags & 0x0200) != 0;
                        }
                        if ((flags & 0x0400) != 0) br.ReadBytes(12);
                        if ((flags & 0x0800) != 0) br.ReadBytes(24);
                        if ((flags & 0x2000) != 0) br.ReadInt32();
                        b.ik = (flags & 0x0020) != 0;
                        if (b.ik)
                        {
                            ReadSignedIndex(br, boneIndexSize);
                            br.ReadInt32();
                            br.ReadSingle();
                            int linkCount = br.ReadInt32();
                            if (linkCount < 0 || linkCount > 256) throw new Exception("IK 链接数量异常");
                            for (int k = 0; k < linkCount; k++)
                            {
                                ReadSignedIndex(br, boneIndexSize);
                                byte hasLimit = br.ReadByte();
                                if (hasLimit != 0) br.ReadBytes(24);
                            }
                        }
                        data.bones.Add(b);
                    }

                    // 表情（变形）：只保留顶点变形与骨骼变形，其余类型按规范跳过。
                    // 少数转换器写出的表情段落不规范，解析失败时保留已读到的部分，不影响模型显示。
                    if (ms.Position < ms.Length - 4)
                    {
                        try
                        {
                        int morphCount = br.ReadInt32();
                        if (morphCount < 0 || morphCount > 5000) morphCount = 0;
                        for (int i = 0; i < morphCount; i++)
                        {
                            if (ms.Position >= ms.Length) break;
                            var morph = new PMXMorph();
                            morph.name = ReadString(br, encoding);
                            ReadString(br, encoding);
                            morph.panel = br.ReadByte();
                            morph.type = br.ReadByte();
                            int offCount = br.ReadInt32();
                            if (offCount < 0 || offCount > 2000000) throw new Exception("表情偏移数量异常");
                            switch (morph.type)
                            {
                                case 0: // group
                                    br.ReadBytes(offCount * morphIndexSize);
                                    break;
                                case 1: // vertex
                                    morph.vertices.Capacity = Mathf.Min(offCount, 65536);
                                    for (int k = 0; k < offCount; k++)
                                    {
                                        int idx = ReadVertexIndex(br, vertexIndexSize);
                                        Vector3 off = ReadVector3(br);
                                        if (morph.vertices.Count < 40000) morph.vertices.Add(new PMXMorphOffset { index = idx, offset = off });
                                        else morph.vertices.Add(null);
                                    }
                                    break;
                                case 2: // bone
                                    if (offCount > 0)
                                    {
                                        morph.boneIndex = ReadSignedIndex(br, boneIndexSize);
                                        morph.boneTranslation = ReadVector3(br);
                                        float x = br.ReadSingle(), y = br.ReadSingle(), z = br.ReadSingle(), w = br.ReadSingle();
                                        morph.boneRotation = new Quaternion(x, y, z, w);
                                        for (int k = 1; k < offCount; k++)
                                        {
                                            ReadSignedIndex(br, boneIndexSize);
                                            br.ReadBytes(28);
                                        }
                                    }
                                    break;
                                case 3: case 4: case 5: case 6: case 7:
                                    br.ReadBytes(offCount * 16);
                                    break;
                                case 8: // material
                                    br.ReadBytes(offCount * (materialIndexSize + 113));
                                    break;
                                case 9: // flip
                                    br.ReadBytes(offCount * (morphIndexSize + 68));
                                    break;
                                case 10: // impulse
                                    br.ReadBytes(offCount * (rigidIndexSize + 25));
                                    break;
                                default:
                                    br.ReadBytes(offCount * 16);
                                    break;
                            }
                            data.morphs.Add(morph);
                        }
                        }
                        catch (Exception me)
                        {
                            Debug.LogWarning("[3D] 表情解析提前结束（不影响模型）：" + me.Message + " morphs=" + data.morphs.Count);
                        }
                    }

                    data.boundsMin = min;
                    data.boundsMax = max;
                    data.height = Mathf.Max(0.1f, max.y - min.y);
                    if (data.vertices.Count == 0 || data.faces.Length == 0)
                    {
                        error = "PMX 没有可显示网格";
                        return null;
                    }
                    return data;
                }
            }
            catch (Exception e)
            {
                error = "PMX 解析失败：" + e.Message;
                Debug.LogWarning("[3D] " + error + "\n" + e);
                return null;
            }
        }

        private static bool ValidIndexSize(int size)
        {
            return size == 1 || size == 2 || size == 4;
        }

        private static void ReadWeight(BinaryReader br, byte type, int boneIndexSize, PMXVertex v)
        {
            if (type == 0) // BDEF1
            {
                v.bones[0] = ReadSignedIndex(br, boneIndexSize);
                v.weights[0] = 1f;
            }
            else if (type == 1) // BDEF2
            {
                v.bones[0] = ReadSignedIndex(br, boneIndexSize);
                v.bones[1] = ReadSignedIndex(br, boneIndexSize);
                float w = br.ReadSingle();
                v.weights[0] = w;
                v.weights[1] = 1f - w;
            }
            else if (type == 2 || type == 4) // BDEF4 / QDEF
            {
                for (int i = 0; i < 4; i++) v.bones[i] = ReadSignedIndex(br, boneIndexSize);
                for (int i = 0; i < 4; i++) v.weights[i] = br.ReadSingle();
            }
            else if (type == 3) // SDEF：按 BDEF2 近似
            {
                v.bones[0] = ReadSignedIndex(br, boneIndexSize);
                v.bones[1] = ReadSignedIndex(br, boneIndexSize);
                float w = br.ReadSingle();
                v.weights[0] = w;
                v.weights[1] = 1f - w;
                br.ReadBytes(36);
            }
            else
            {
                throw new Exception("未知顶点权重类型：" + type);
            }
        }

        private static string ReadString(BinaryReader br, int encoding)
        {
            int length = br.ReadInt32();
            if (length < 0 || length > 16 * 1024 * 1024) throw new Exception("PMX 字符串长度异常：" + length);
            byte[] raw = br.ReadBytes(length);
            return encoding == 0 ? Encoding.Unicode.GetString(raw) : Encoding.UTF8.GetString(raw);
        }

        private static Vector3 ReadVector3(BinaryReader br)
        {
            return new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
        }

        private static Vector2 ReadVector2(BinaryReader br)
        {
            return new Vector2(br.ReadSingle(), br.ReadSingle());
        }

        private static int ReadVertexIndex(BinaryReader br, int size)
        {
            if (size == 1) return br.ReadByte();
            if (size == 2) return br.ReadUInt16();
            if (size == 4) return (int)br.ReadUInt32();
            throw new Exception("顶点索引宽度错误：" + size);
        }

        private static int ReadSignedIndex(BinaryReader br, int size)
        {
            if (size == 1) return br.ReadSByte();
            if (size == 2) return br.ReadInt16();
            if (size == 4) return br.ReadInt32();
            throw new Exception("索引宽度错误：" + size);
        }
    }
}
