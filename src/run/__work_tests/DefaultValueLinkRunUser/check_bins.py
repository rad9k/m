import json

old = json.load(open(r"c:\Users\rad9k\source\repos\m\src\run\m0_desktop\bin\x64\Debug\net10.0-windows7.0\system.m0j", encoding="utf-8"))
ov = {v["Id"]: v for v in old["Vertices"]}
vals = {v["Id"]: v["Value"] for v in old["Vertices"]}

def show(vertex_id):
    v = ov[vertex_id]
    print("vertex", vertex_id, v["Value"])
    for e in v.get("Edges") or []:
        meta = vals.get(e["MetaId"], e["MetaId"]) if e.get("MetaStoreId") == 0 else e["MetaId"]
        to = vals.get(e["ToId"], e["ToId"]) if e.get("ToStoreId") == 0 else e["ToId"]
        print(" ", meta, "->", to, "metaId", e["MetaId"], "toId", e["ToId"], "toStore", e["ToStoreId"])

for vertex_id, value in vals.items():
    if value in ("FormalTextLanguageProcessing", "GridStyle", "Reposition"):
        show(vertex_id)
