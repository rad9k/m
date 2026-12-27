import json

old = json.load(open(r"c:\Users\rad9k\source\repos\m\src\run\m0_desktop\bin\x64\Debug\net10.0-windows7.0\system.m0j", encoding="utf-8"))
new = json.load(open(r"c:\Users\rad9k\source\repos\m\src\run\m0_desktop\bin\Debug\net10.0-windows7.0\system.m0j", encoding="utf-8"))
ov = {v["Id"]: v for v in old["Vertices"]}
nv = {v["Id"]: v for v in new["Vertices"]}
mismatch = [i for i in ov if nv.get(i, {}).get("Value") != ov[i]["Value"]]
print("old id+value mismatches", len(mismatch), "sample", mismatch[:8])
print("extra", [(i, nv[i]["Value"]) for i in nv if i not in ov])
dvl = [v for v in new["Vertices"] if v.get("Value") == "$DefaultValueLink"]
print("dvl", [(v["Id"], v.get("Edges")) for v in dvl])
if dvl:
    dvlid = dvl[0]["Id"]
    hits = []
    for v in new["Vertices"]:
        for e in v.get("Edges") or []:
            if e.get("MetaStoreId") == 0 and e.get("MetaId") == dvlid:
                to_id = e.get("ToId")
                to_val = nv.get(to_id, {}).get("Value") if e.get("ToStoreId") == 0 else to_id
                hits.append((v["Id"], v.get("Value"), to_val, to_id))
    print("dvl edges", hits)
print("CurrentUser", [i for i, v in nv.items() if v.get("Value") == "CurrentUser"])
print("Organisation", [i for i, v in nv.items() if v.get("Value") == "Organisation"])
print("id57", nv.get(57, {}).get("Value"))

oldlib = json.load(open(r"c:\Users\rad9k\source\repos\m\src\run\m0_desktop\bin\x64\Debug\net10.0-windows7.0\lib.m0j", encoding="utf-8"))
newlib = json.load(open(r"c:\Users\rad9k\source\repos\m\src\run\m0_desktop\bin\Debug\net10.0-windows7.0\lib.m0j", encoding="utf-8"))

def collect(data):
    sys_ids = set(int(k) for k, v in data["StoreIdDictionary"].items() if "ROOT" in str(v.get("Identifier", "")))
    refs = []
    for v in data["Vertices"]:
        for e in v.get("Edges") or []:
            if e.get("MetaStoreId") in sys_ids and isinstance(e.get("MetaId"), int):
                refs.append(e["MetaId"])
            if e.get("ToStoreId") in sys_ids and isinstance(e.get("ToId"), int):
                refs.append(e["ToId"])
    return refs

om = collect(oldlib)
nm = collect(newlib)
print("lib refs", len(om), len(nm), "same", sum(1 for a, b in zip(om, nm) if a == b))

oldquick = json.load(open(r"c:\Users\rad9k\source\repos\m\src\run\m0_desktop\bin\x64\Debug\net10.0-windows7.0\quick.m0j", encoding="utf-8"))
newquick = json.load(open(r"c:\Users\rad9k\source\repos\m\src\run\m0_desktop\bin\Debug\net10.0-windows7.0\quick.m0j", encoding="utf-8"))
print("quick old", collect(oldquick))
print("quick new", collect(newquick))
print("quick same", collect(oldquick) == collect(newquick))
