import json
import sys

path = sys.argv[1] if len(sys.argv) > 1 else r"c:\Users\rad9k\source\repos\m\src\generate\m0_SYSTEM_GENERATE\bin\Debug\system.m0j"
data = json.load(open(path, encoding="utf-8"))
values = {vertex["Id"]: vertex["Value"] for vertex in data["Vertices"]}
print("verts", len(data["Vertices"]))

default_value_link = [vertex for vertex in data["Vertices"] if vertex.get("Value") == "$DefaultValueLink"]
print("DefaultValueLink count", len(default_value_link))
for vertex in default_value_link:
    print(" dvl", vertex["Id"])
    for edge in vertex.get("Edges") or []:
        meta = values.get(edge["MetaId"], edge["MetaId"]) if edge.get("MetaStoreId") == 0 else edge["MetaId"]
        to = values.get(edge["ToId"], edge["ToId"]) if edge.get("ToStoreId") == 0 else edge["ToId"]
        print("  edge", meta, "->", to)

if default_value_link:
    default_value_link_id = default_value_link[0]["Id"]
    print("usages:")
    for vertex in data["Vertices"]:
        for edge in vertex.get("Edges") or []:
            if edge.get("MetaStoreId") == 0 and edge.get("MetaId") == default_value_link_id:
                to = values.get(edge["ToId"], edge["ToId"]) if edge.get("ToStoreId") == 0 else edge["ToId"]
                print(" ", vertex["Id"], vertex["Value"], "->", to)

default_value_ids = [vertex_id for vertex_id, value in values.items() if value == "$DefaultValue"]
print("DefaultValue meta", default_value_ids)
for name in ["FormalTextLanguageProcessing", "GridStyle", "Reposition", "ShowHeader", "FontSize"]:
    for vertex in data["Vertices"]:
        if vertex.get("Value") != name:
            continue
        metas = []
        for edge in vertex.get("Edges") or []:
            if edge.get("MetaStoreId") == 0:
                metas.append(values.get(edge.get("MetaId")))
        interesting = [meta for meta in metas if meta in ("$DefaultValue", "$DefaultValueLink")]
        if interesting:
            print(vertex["Id"], name, interesting)

print("CurrentUser", [vertex_id for vertex_id, value in values.items() if value == "CurrentUser"])
