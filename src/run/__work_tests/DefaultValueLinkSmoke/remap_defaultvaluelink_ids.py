import json
import os
import shutil

INSERTED_ID = 248
NEW_MAX_ID = 4295

TARGETS = [
    r"c:\Users\rad9k\source\repos\m\src\generate\m0_SYSTEM_GENERATE\bin\Debug",
    r"c:\Users\rad9k\source\repos\m\src\run\m0_desktop\bin\Debug\net10.0-windows7.0",
    r"c:\Users\rad9k\source\repos\m\src\run\m0_console\bin\Debug\net10.0",
    r"c:\Users\rad9k\source\repos\m\src\run\__work_tests\DefaultValueLinkSmoke\bin\Debug\net10.0",
]


def remap_id(value):
    if not isinstance(value, int):
        return value
    if value == INSERTED_ID:
        return NEW_MAX_ID
    if value > INSERTED_ID:
        return value - 1
    return value


def system_store_ids(data):
    ids = set()
    for key, store in data.get("StoreIdDictionary", {}).items():
        identifier = str(store.get("Identifier", ""))
        if identifier == "$-0$ROOT$STORE$" or identifier.endswith("system.m0j"):
            ids.add(int(key))
    return ids


def remap_system(data):
    for vertex in data["Vertices"]:
        vertex["Id"] = remap_id(vertex["Id"])
        for edge in vertex.get("Edges") or []:
            if edge.get("MetaStoreId") == 0:
                edge["MetaId"] = remap_id(edge.get("MetaId"))
            if edge.get("ToStoreId") == 0:
                edge["ToId"] = remap_id(edge.get("ToId"))
    data["Vertices"].sort(key=lambda vertex: vertex["Id"] if isinstance(vertex["Id"], int) else 0)
    return data


def remap_external(data):
    root_ids = system_store_ids(data)
    for vertex in data["Vertices"]:
        for edge in vertex.get("Edges") or []:
            if edge.get("MetaStoreId") in root_ids:
                edge["MetaId"] = remap_id(edge.get("MetaId"))
            if edge.get("ToStoreId") in root_ids:
                edge["ToId"] = remap_id(edge.get("ToId"))
    return data


def load(path):
    with open(path, encoding="utf-8") as handle:
        return json.load(handle)


def save(path, data):
    with open(path, "w", encoding="utf-8", newline="") as handle:
        json.dump(data, handle, ensure_ascii=False, separators=(",", ":"))


def main():
    source_dir = TARGETS[0]
    system_path = os.path.join(source_dir, "system.m0j")
    system = load(system_path)
    values = {vertex["Id"]: vertex["Value"] for vertex in system["Vertices"]}
    if values.get(INSERTED_ID) != "$DefaultValueLink":
        raise SystemExit("Expected $DefaultValueLink at id %s, found %r" % (INSERTED_ID, values.get(INSERTED_ID)))
    if max(values) != NEW_MAX_ID:
        raise SystemExit("Expected max id %s, found %s" % (NEW_MAX_ID, max(values)))

    remap_system(system)
    save(system_path, system)

    for name in ("lib.m0j", "quick.m0j"):
        path = os.path.join(source_dir, name)
        data = load(path)
        remap_external(data)
        save(path, data)

    for target_dir in TARGETS[1:]:
        os.makedirs(target_dir, exist_ok=True)
        for name in ("system.m0j", "lib.m0j", "quick.m0j", "_bootstrap.m0j"):
            src = os.path.join(source_dir, name)
            dst = os.path.join(target_dir, name)
            if os.path.exists(src):
                shutil.copy2(src, dst)
                print("copied", dst)

    remapped = load(system_path)
    remapped_values = {vertex["Id"]: vertex["Value"] for vertex in remapped["Vertices"]}
    print("DefaultValueLink id", [vertex_id for vertex_id, value in remapped_values.items() if value == "$DefaultValueLink"])
    print("CurrentUser", [vertex_id for vertex_id, value in remapped_values.items() if value == "CurrentUser"])
    print("Organisation", [vertex_id for vertex_id, value in remapped_values.items() if value == "Organisation"])
    print("$DefaultViewVisualiser", remapped_values.get(57))


if __name__ == "__main__":
    main()
