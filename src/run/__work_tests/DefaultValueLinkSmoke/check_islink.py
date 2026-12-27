import json
new = json.load(open(r"c:\Users\rad9k\source\repos\m\src\run\m0_desktop\bin\Debug\net10.0-windows7.0\system.m0j", encoding="utf-8"))
nv = {v["Id"]: v["Value"] for v in new["Vertices"]}
print("meta 40", nv.get(40))
print("ShowHeader defaults")
for v in new["Vertices"]:
    if v.get("Value") in ("ShowHeader", "FontSize", "Red", "GridStyle", "Reposition", "FormalTextLanguageProcessing"):
        metas = []
        for e in v.get("Edges") or []:
            if e.get("MetaStoreId") == 0:
                metas.append(nv.get(e.get("MetaId")))
        if any(m in ("$DefaultValue", "$DefaultValueLink") for m in metas):
            print(v["Id"], v["Value"], metas)
