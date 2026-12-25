using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShipPainter
{
    /// <summary>A readable copy of a mesh whose data lives only on the graphics card (other mods ship their models that way, e.g.
    /// Wider Ship). Reads the vertex and index buffers back once, when the ship loads. Null if that can't be done.</summary>
    internal static class MeshReader
    {
        internal static Mesh Copy(Mesh src)
        {
            var buffers = new List<GraphicsBuffer>();
            try
            {
                int n = src.vertexCount;
                var attrs = src.GetVertexAttributes();
                var streams = new Dictionary<int, (byte[] data, int stride)>();
                foreach (var a in attrs)
                {
                    if (streams.ContainsKey(a.stream)) continue;
                    var vb = src.GetVertexBuffer(a.stream); buffers.Add(vb);
                    int stride = src.GetVertexBufferStride(a.stream);
                    var data = new byte[stride * n];
                    vb.GetData(data);
                    streams[a.stream] = (data, stride);
                }

                var dst = new Mesh { name = src.name + " (read)", indexFormat = src.indexFormat };
                foreach (var a in attrs)
                {
                    var (data, stride) = streams[a.stream];
                    int off = src.GetVertexAttributeOffset(a.attribute);
                    var v = new Vector4[n];
                    for (int i = 0; i < n; i++) v[i] = Read(data, i * stride + off, a.format, a.dimension);
                    switch (a.attribute)
                    {
                        case VertexAttribute.Position: dst.SetVertices(Array.ConvertAll(v, x => (Vector3)x)); break;
                        case VertexAttribute.Normal: dst.SetNormals(Array.ConvertAll(v, x => (Vector3)x)); break;
                        case VertexAttribute.Tangent: dst.SetTangents(v); break;
                        case VertexAttribute.Color: dst.SetColors(Array.ConvertAll(v, x => (Color)x)); break;
                        case VertexAttribute.TexCoord0:
                        case VertexAttribute.TexCoord1:
                        case VertexAttribute.TexCoord2:
                        case VertexAttribute.TexCoord3:
                            int ch = a.attribute - VertexAttribute.TexCoord0;
                            if (a.dimension <= 2) dst.SetUVs(ch, Array.ConvertAll(v, x => (Vector2)x)); else dst.SetUVs(ch, v);
                            break;
                    }
                }
                if (dst.vertexCount != n) return null;

                var ib = src.GetIndexBuffer(); buffers.Add(ib);
                bool wide = src.indexFormat == IndexFormat.UInt32;
                int count = 0;
                for (int sm = 0; sm < src.subMeshCount; sm++) { var d = src.GetSubMesh(sm); count = Math.Max(count, d.indexStart + d.indexCount); }
                var indices = new int[count];
                if (wide) { var raw = new int[count]; ib.GetData(raw, 0, 0, count); raw.CopyTo(indices, 0); }
                else
                {
                    var raw = new ushort[count];
                    ib.GetData(raw, 0, 0, count);
                    for (int i = 0; i < count; i++) indices[i] = raw[i];
                }
                dst.subMeshCount = src.subMeshCount;
                for (int sm = 0; sm < src.subMeshCount; sm++)
                {
                    var d = src.GetSubMesh(sm);
                    if (d.topology != MeshTopology.Triangles) return null;
                    var tris = new int[d.indexCount];
                    for (int i = 0; i < tris.Length; i++) tris[i] = indices[d.indexStart + i] + d.baseVertex;
                    dst.SetTriangles(tris, sm, false);
                }
                dst.RecalculateBounds();
                return dst;
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning($"{src.name}: couldn't read its mesh back from the graphics card ({e.Message})");
                return null;
            }
            finally { foreach (var b in buffers) b?.Dispose(); }
        }

        static Vector4 Read(byte[] d, int at, VertexAttributeFormat f, int dim)
        {
            var v = new Vector4(0, 0, 0, 1);
            int size = f switch
            {
                VertexAttributeFormat.Float32 => 4,
                VertexAttributeFormat.UInt32 => 4,
                VertexAttributeFormat.SInt32 => 4,
                VertexAttributeFormat.Float16 => 2,
                VertexAttributeFormat.UNorm16 => 2,
                VertexAttributeFormat.SNorm16 => 2,
                VertexAttributeFormat.UInt16 => 2,
                VertexAttributeFormat.SInt16 => 2,
                _ => 1,
            };
            for (int k = 0; k < dim && k < 4; k++)
            {
                int p = at + k * size;
                v[k] = f switch
                {
                    VertexAttributeFormat.Float32 => BitConverter.ToSingle(d, p),
                    VertexAttributeFormat.Float16 => Mathf.HalfToFloat(BitConverter.ToUInt16(d, p)),
                    VertexAttributeFormat.UNorm8 => d[p] / 255f,
                    VertexAttributeFormat.SNorm8 => Math.Max(-1f, (sbyte)d[p] / 127f),
                    VertexAttributeFormat.UNorm16 => BitConverter.ToUInt16(d, p) / 65535f,
                    VertexAttributeFormat.SNorm16 => Math.Max(-1f, BitConverter.ToInt16(d, p) / 32767f),
                    VertexAttributeFormat.UInt8 => d[p],
                    VertexAttributeFormat.SInt8 => (sbyte)d[p],
                    VertexAttributeFormat.UInt16 => BitConverter.ToUInt16(d, p),
                    VertexAttributeFormat.SInt16 => BitConverter.ToInt16(d, p),
                    VertexAttributeFormat.UInt32 => BitConverter.ToUInt32(d, p),
                    _ => BitConverter.ToInt32(d, p),
                };
            }
            return v;
        }
    }
}
