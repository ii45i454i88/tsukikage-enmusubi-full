import sys, os, onnx
d = r"D:\galagame\WebTTS\model_local"
for g in ["decoder/decoder.onnx", "flow/flow_pre.onnx", "flow/flow_dit_q8.onnx", "flow/hift_fp32.onnx"]:
    m = onnx.load(os.path.join(d, g), load_external_data=False)
    print("=====", g)
    init = {i.name for i in m.graph.initializer}
    for vi in m.graph.input:
        if vi.name in init: continue
        t = vi.type.tensor_type
        dims = [(dd.dim_value if dd.HasField("dim_value") else (dd.dim_param or "?")) for dd in t.shape.dim]
        print("  IN ", vi.name, onnx.TensorProto.DataType.Name(t.elem_type), dims)
    for vi in m.graph.output:
        t = vi.type.tensor_type
        dims = [(dd.dim_value if dd.HasField("dim_value") else (dd.dim_param or "?")) for dd in t.shape.dim]
        print("  OUT", vi.name, onnx.TensorProto.DataType.Name(t.elem_type), dims)
