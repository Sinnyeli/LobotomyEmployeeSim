#!/usr/bin/env python3
"""Writes Assets/Scenes/Facility.unity from the rooms and connections in
Assets/Scripts/Facility/FacilityLayout.cs, using the same wall rules as the
Tools > Facility > Build Greybox editor menu. Run from the repository root:
    python3 Tools/generate_facility_scene.py
"""
import os, re, uuid

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
A = lambda *p: os.path.join(ROOT, "Assets", *p)
guid_of = lambda path: re.search(r"guid: (\w+)", open(path + ".meta").read()).group(1)

src = open(A("Scripts", "Facility", "FacilityLayout.cs")).read()
rooms = [dict(name=n, floor=int(f), kind=k, x=int(x), z=int(z), w=int(w), d=int(d))
         for n, f, k, x, z, w, d in re.findall(
             r'new Room\("([^"]+)", (\d+), RoomKind\.(\w+), (-?\d+), (-?\d+), (\d+), (\d+)(?:, "[^"]*")?\)', src)]
conns = re.findall(r'new Connection\("([^"]+)", "([^"]+)", (\d+)\)', src)
WALL_H = float(re.search(r"wallHeight = ([\d.]+)f", src).group(1))
SPACING = float(re.search(r"floorSpacing = ([\d.]+)f", src).group(1))
T = float(re.search(r"wallThickness = ([\d.]+)f", src).group(1))
by = {r["name"]: r for r in rooms}

def edges(r):
    return [(1, r["z"], r["x"], r["x"] + r["w"]), (1, r["z"] + r["d"], r["x"], r["x"] + r["w"]),
            (0, r["x"], r["z"], r["z"] + r["d"]), (0, r["x"] + r["w"], r["z"], r["z"] + r["d"])]

walls = set()
for r in rooms:
    for o, l, a, b in edges(r):
        walls |= {(r["floor"], o, l, i) for i in range(a, b)}
for A_, B_, w in conns:
    a, b = by[A_], by[B_]
    for o1, l1, a1, b1 in edges(a):
        for o2, l2, a2, b2 in edges(b):
            if o1 != o2 or l1 != l2:
                continue
            lo, hi = max(a1, a2), min(b1, b2)
            if hi - lo <= 0:
                continue
            op = min(int(w), hi - lo)
            s = lo + (hi - lo - op) // 2
            walls -= {(a["floor"], o1, l1, i) for i in range(s, s + op)}
runs = []
lines = {}
for f, o, l, i in walls:
    lines.setdefault((f, o, l), []).append(i)
for (f, o, l), idx in sorted(lines.items()):
    idx.sort()
    s = p = idx[0]
    for j in range(1, len(idx) + 1):
        if j == len(idx) or idx[j] != p + 1:
            runs.append((f, o, l, s, p + 1))
            if j < len(idx):
                s = idx[j]
        if j < len(idx):
            p = idx[j]

MAT = {k: guid_of(A("Material", f"M_{k}.mat")) for k in ["FloorGray", "WallCream", "Teal"]}
SCRIPT = {k: guid_of(A("Scripts", p)) for k, p in {
    "WorkResolver": "WorkType/WorkResolver.cs", "DayManager": "Manager/DayManager.cs",
    "ResearchManager": "Manager/ResearchManager.cs", "DayDebugHUD": "Manager/DayDebugHUD.cs",
    "ShopConsole": "Shop/ShopConsole.cs", "VendingMachine": "Shop/VendingMachine.cs",
    "AbnormalityRoom": "Abnormality/AbnormalityRoom.cs", "DoorController": "Environment/DoorController.cs",
    "AbnormalityEmployeeZone": "Abnormality/AbnormalityEmployeeZone.cs",
    "AbnormalityOuterDoorButton": "Abnormality/AbnormalityOuterDoorButton.cs",
    "AbnormalityinnerDoorButton": "Abnormality/AbnormalityinnerDoorButton.cs",
    "FacilityManager": "Manager/FacilityManager.cs", "AbnormalitySchedule": "Manager/AbnormalitySchedule.cs"}.items()}
# Day each prototype abnormality arrives, in cell order (Cell 1..4). None = not designed yet.
ARRIVALS = [(1, "P01_ListeningLantern"), (2, None), (3, None), (4, None)]
ABN_DATA = lambda f: guid_of(A("Prefabs", "ScriptableObject", "Abnormality", f + ".asset"))
PLAYER = guid_of(A("Prefabs", "Player.prefab"))

out, nid = [], [1000]
def new_id():
    nid[0] += 10
    return nid[0]
fmt = lambda v: ("%.4f" % v).rstrip("0").rstrip(".") if v != int(v) else str(int(v))
vec = lambda x, y, z: "{x: %s, y: %s, z: %s}" % (fmt(x), fmt(y), fmt(z))
HDR = "  m_ObjectHideFlags: 0\n  m_CorrespondingSourceObject: {fileID: 0}\n  m_PrefabInstance: {fileID: 0}\n  m_PrefabAsset: {fileID: 0}\n"

class Node:
    def __init__(self, name, pos=(0, 0, 0), scale=(1, 1, 1), parent=None, static=False):
        self.go, self.tr, self.name, self.pos, self.scale = new_id(), new_id(), name, pos, scale
        self.parent, self.children, self.comps, self.static, self.layer = parent, [], [], static, 0
        if parent:
            parent.children.append(self)
    def emit(self):
        comps = "".join("  - component: {fileID: %d}\n" % c for c in [self.tr] + [c for c, _ in self.comps])
        out.append(f"--- !u!1 &{self.go}\nGameObject:\n{HDR}  serializedVersion: 6\n  m_Component:\n{comps}"
                   f"  m_Layer: {self.layer}\n  m_Name: {self.name}\n  m_TagString: Untagged\n  m_Icon: {{fileID: 0}}\n"
                   f"  m_NavMeshLayer: 0\n  m_StaticEditorFlags: {4294967295 if self.static else 0}\n  m_IsActive: 1\n")
        kids = "".join("  - {fileID: %d}\n" % c.tr for c in self.children) or None
        out.append(f"--- !u!4 &{self.tr}\nTransform:\n{HDR}  m_GameObject: {{fileID: {self.go}}}\n  serializedVersion: 2\n"
                   f"  m_LocalRotation: {{x: 0, y: 0, z: 0, w: 1}}\n  m_LocalPosition: {vec(*self.pos)}\n"
                   f"  m_LocalScale: {vec(*self.scale)}\n  m_ConstrainProportionsScale: 0\n"
                   + (f"  m_Children:\n{kids}" if kids else "  m_Children: []\n")
                   + f"  m_Father: {{fileID: {self.parent.tr if self.parent else 0}}}\n  m_LocalEulerAnglesHint: {{x: 0, y: 0, z: 0}}\n")
        for cid, body in self.comps:
            out.append(body.replace("$ID", str(cid)).replace("$GO", str(self.go)))
        for c in self.children:
            c.emit()

def cube(name, parent, pos, scale, mat):
    n = Node(name, pos, scale, parent, static=True)
    n.comps.append((new_id(), f"--- !u!33 &$ID\nMeshFilter:\n{HDR}  m_GameObject: {{fileID: $GO}}\n"
                    "  m_Mesh: {fileID: 10202, guid: 0000000000000000e000000000000000, type: 0}\n"))
    n.comps.append((new_id(), f"--- !u!23 &$ID\nMeshRenderer:\n{HDR}  m_GameObject: {{fileID: $GO}}\n  m_Enabled: 1\n"
                    "  m_CastShadows: 1\n  m_ReceiveShadows: 1\n  m_DynamicOccludee: 1\n  m_StaticShadowCaster: 0\n"
                    "  m_MotionVectors: 1\n  m_LightProbeUsage: 1\n  m_ReflectionProbeUsage: 1\n  m_RayTracingMode: 2\n"
                    "  m_RayTraceProcedural: 0\n  m_RenderingLayerMask: 1\n  m_RendererPriority: 0\n  m_Materials:\n"
                    f"  - {{fileID: 2100000, guid: {mat}, type: 2}}\n  m_StaticBatchInfo:\n    firstSubMesh: 0\n"
                    "    subMeshCount: 0\n  m_StaticBatchRoot: {fileID: 0}\n  m_ProbeAnchor: {fileID: 0}\n"
                    "  m_LightProbeVolumeOverride: {fileID: 0}\n  m_ScaleInLightmap: 1\n  m_ReceiveGI: 1\n  m_PreserveUVs: 0\n"
                    "  m_IgnoreNormalsForChartDetection: 0\n  m_ImportantGI: 0\n  m_StitchLightmapSeams: 1\n"
                    "  m_SelectedEditorRenderState: 3\n  m_MinimumChartSize: 4\n  m_AutoUVMaxDistance: 0.5\n"
                    "  m_AutoUVMaxAngle: 89\n  m_LightmapParameters: {fileID: 0}\n  m_SortingLayerID: 0\n"
                    "  m_SortingLayer: 0\n  m_SortingOrder: 0\n  m_AdditionalVertexStreams: {fileID: 0}\n"))
    n.comps.append((new_id(), f"--- !u!65 &$ID\nBoxCollider:\n{HDR}  m_GameObject: {{fileID: $GO}}\n  m_Material: {{fileID: 0}}\n"
                    "  m_IncludeLayers:\n    serializedVersion: 2\n    m_Bits: 0\n  m_ExcludeLayers:\n    serializedVersion: 2\n"
                    "    m_Bits: 0\n  m_LayerOverridePriority: 0\n  m_IsTrigger: 0\n  m_ProvidesContacts: 0\n  m_Enabled: 1\n"
                    "  serializedVersion: 3\n  m_Size: {x: 1, y: 1, z: 1}\n  m_Center: {x: 0, y: 0, z: 0}\n"))
    return n

def trigger(name, parent, pos, size):
    n = Node(name, pos, parent=parent)
    n.layer = 2  # Ignore Raycast, so it never blocks button presses or work
    n.comps.append((new_id(), f"--- !u!65 &$ID\nBoxCollider:\n{HDR}  m_GameObject: {{fileID: $GO}}\n  m_Material: {{fileID: 0}}\n"
                    "  m_IncludeLayers:\n    serializedVersion: 2\n    m_Bits: 0\n  m_ExcludeLayers:\n    serializedVersion: 2\n"
                    "    m_Bits: 0\n  m_LayerOverridePriority: 0\n  m_IsTrigger: 1\n  m_ProvidesContacts: 0\n  m_Enabled: 1\n"
                    f"  serializedVersion: 3\n  m_Size: {vec(*size)}\n  m_Center: {{x: 0, y: 0, z: 0}}\n"))
    return n

def script(node, name, fields=""):
    cid = new_id()
    node.comps.append((cid, f"--- !u!114 &$ID\nMonoBehaviour:\n{HDR}  m_GameObject: {{fileID: $GO}}\n  m_Enabled: 1\n"
                       f"  m_EditorHideFlags: 0\n  m_Script: {{fileID: 11500000, guid: {SCRIPT[name]}, type: 3}}\n"
                       "  m_Name: \n  m_EditorClassIdentifier: \n" + fields))
    return cid

# ---------------- containment units ----------------
# Every cell opens south onto its hall. Inside: a 2 m deep review room (between the outer
# door and the inner wall), then the abnormality's chamber. Doors slide sideways into the walls.
cells = []  # (cell node, AbnormalityRoom component id)
REVIEW_DEPTH = 2

def door(name, parent, z, mat):
    holder = Node(name, (0, 0, z), parent=parent)
    panel = cube("Panel", holder, (0, WALL_H / 2, 0), (2, WALL_H, T * 0.6), mat)
    cid = script(holder, "DoorController",
                 "  doorParts:\n  - doorObject: {fileID: %d}\n    openAxis: 0\n    openDistance: 2\n    openSpeed: 3\n" % panel.tr)
    return cid

def button(name, parent, pos, kind, fields):
    b = cube(name, parent, pos, (0.3, 0.3, 0.15), MAT["Teal"])
    script(b, kind, fields)

def build_containment_unit(r, rn):
    w, d = r["w"], r["d"]
    south, inner_z = -d / 2, -d / 2 + REVIEW_DEPTH
    spawn = Node("Abnormality Spawn", (0, 0, (inner_z + d / 2) / 2), parent=rn)
    unit = Node("Containment Unit", parent=rn)
    # Inner wall with a 2 m opening for the abnormality door.
    side = (w - 2) / 2
    for sx in (-1, 1):
        cube("Inner Wall", unit, (sx * (1 + side / 2), WALL_H / 2, inner_z), (side, WALL_H, T), MAT["WallCream"])
    outer = door("Outer Door", unit, south, MAT["Teal"])
    inner = door("Abnormality Door", unit, inner_z, MAT["Teal"])
    room = script(rn, "AbnormalityRoom",
                  "  abnormalitySpawnPoint: {fileID: %d}\n  outerDoor: {fileID: %d}\n  abnormalityDoor: {fileID: %d}\n"
                  "  currentState: 0\n  playersInside: []\n" % (spawn.tr, outer, inner))
    zone = trigger("Employee Zone", unit, (0, WALL_H / 2, 0), (w - 0.4, WALL_H, d - 0.4))
    script(zone, "AbnormalityEmployeeZone", "  room: {fileID: %d}\n" % room)
    ref = "  room: {fileID: %d}\n" % room
    button("Entrance Button", unit, (1.6, 1.3, south - 0.2), "AbnormalityOuterDoorButton", ref + "  buttonType: 0\n")
    button("Exit Button", unit, (1.6, 1.3, south + 0.2), "AbnormalityOuterDoorButton", ref + "  buttonType: 1\n")
    button("Extraction Button", unit, (1.6, 1.3, inner_z - 0.2), "AbnormalityinnerDoorButton", ref)
    cells.append((r["name"], room))

# ---------------- facility ----------------
facility = Node("Facility Greybox")
floors = {}
for f in sorted({r["floor"] for r in rooms}):
    fn = Node("Top Floor" if f == 0 else f"Floor {f} (below)", (0, -f * SPACING, 0), parent=facility)
    floors[f] = (fn, Node("Walls", parent=fn))
for r in rooms:
    fn, _ = floors[r["floor"]]
    cx, cz = r["x"] + r["w"] / 2, r["z"] + r["d"] / 2
    rn = Node(r["name"], (cx, 0, cz), parent=fn)
    if r["kind"] == "ElevatorShaft":
        Node("Elevator Anchor", parent=rn)
        continue
    cube("Floor", rn, (0, -0.1, 0), (r["w"], 0.2, r["d"]), MAT["Teal"] if r["kind"] == "ContainmentCell" else MAT["FloorGray"])
    if r["kind"] == "ContainmentCell":
        build_containment_unit(r, rn)
    if r["kind"] == "Hub":
        # Shop console against the hub's north side, facing south into the room.
        console = Node("Console", (0, 0, r["d"] / 2 - 1.5), parent=rn)
        spawn = Node("Spawn Point", (0, 0.5, -1.5), parent=console)
        body = cube("Body", console, (0, 0.6, 0), (1.2, 1.2, 0.6), MAT["Teal"])
        script(body, "ShopConsole", "  gear: []\n  spawnPoint: {fileID: %d}\n  reviveCost: 10\n" % spawn.tr)
        # Food vending machine in the south-east corner, facing north into the room.
        vend = Node("Vending Machine", (r["w"] / 2 - 1.5, 0, -r["d"] / 2 + 1), parent=rn)
        drop = Node("Dispense Point", (0, 0.4, 1.0), parent=vend)
        vbody = cube("Body", vend, (0, 1, 0), (1, 2, 0.8), MAT["WallCream"])
        script(vbody, "VendingMachine", "  catalog: []\n  dispensePoint: {fileID: %d}\n" % drop.tr)
for f, o, l, s, e in runs:
    _, wn = floors[f]
    length, mid = e - s + T, (s + e) / 2
    if o:
        cube("Wall", wn, (mid, WALL_H / 2, l), (length, WALL_H, T), MAT["WallCream"])
    else:
        cube("Wall", wn, (l, WALL_H / 2, mid), (T, WALL_H, length), MAT["WallCream"])

# ---------------- managers ----------------
managers = Node("Managers")
resolver = script(managers, "WorkResolver")
for k in ["DayManager", "ResearchManager", "DayDebugHUD"]:
    script(managers, k)
cells.sort()
fm = script(managers, "FacilityManager", "  rooms:\n" + "".join(
    "  - room: {fileID: %d}\n    isAvailable: 1\n    assignedAbnormality: {fileID: 0}\n" % c for _, c in cells))
arrivals = "".join(
    "  - day: %d\n    roomIndex: %d\n    abnormality: %s\n" % (
        day, i, "{fileID: 11400000, guid: %s, type: 2}" % ABN_DATA(f) if f else "{fileID: 0}")
    for i, (day, f) in enumerate(ARRIVALS))
script(managers, "AbnormalitySchedule", "  facilityManager: {fileID: %d}\n  arrivals:\n%s" % (fm, arrivals))

# ---------------- light (as in SampleScene) ----------------
sample = open(A("Scenes", "SampleScene.unity")).read()
docs = {m.group(1): m.group(0) for m in re.finditer(r"^--- !u!\d+ &(\d+)\n.*?(?=^--- |\Z)", sample, re.S | re.M)}
light = [docs[i] for i in ("705507993", "705507994", "705507995")]

# ---------------- player prefab ----------------
PI, STRIP = new_id(), new_id()
TR, INTER, RAY, ROOTGO = "76585167572728304", "2562980515354389548", "6138600650615175732", "6438816410781921246"
def mod(target, path, value="", ref="{fileID: 0}"):
    return (f"    - target: {{fileID: {target}, guid: {PLAYER}, type: 3}}\n      propertyPath: {path}\n"
            f"      value: {value}\n      objectReference: {ref}\n")
player = (f"--- !u!1001 &{PI}\nPrefabInstance:\n  m_ObjectHideFlags: 0\n  serializedVersion: 2\n  m_Modification:\n"
          "    serializedVersion: 3\n    m_TransformParent: {fileID: 0}\n    m_Modifications:\n"
          + mod(TR, "m_LocalPosition.x", 0) + mod(TR, "m_LocalPosition.y", 1.1) + mod(TR, "m_LocalPosition.z", -6)
          + mod(TR, "m_LocalRotation.w", 1) + mod(TR, "m_LocalRotation.x", 0) + mod(TR, "m_LocalRotation.y", 0)
          + mod(TR, "m_LocalRotation.z", 0)
          + mod(INTER, "workRaycast", "", "{fileID: %d}" % STRIP)
          + mod(INTER, "bareHandWorkAction", "", "{fileID: 11400000, guid: 047a0319a06afc4e1a0ca6ad8ed7e6e7, type: 2}")
          + mod(RAY, "workResolver", "", "{fileID: %d}" % resolver) + mod(RAY, "workLayer.m_Bits", 64)
          + mod(ROOTGO, "m_Name", "Player")
          + "    m_RemovedComponents: []\n    m_RemovedGameObjects: []\n    m_AddedGameObjects: []\n    m_AddedComponents: []\n"
          f"  m_SourcePrefab: {{fileID: 100100000, guid: {PLAYER}, type: 3}}\n"
          f"--- !u!114 &{STRIP} stripped\nMonoBehaviour:\n  m_CorrespondingSourceObject: {{fileID: {RAY}, guid: {PLAYER}, type: 3}}\n"
          f"  m_PrefabInstance: {{fileID: {PI}}}\n  m_PrefabAsset: {{fileID: 0}}\n  m_GameObject: {{fileID: 0}}\n  m_Enabled: 1\n"
          f"  m_EditorHideFlags: 0\n  m_Script: {{fileID: 11500000, guid: {guid_of(A('Scripts', 'WorkType', 'WorkRaycast.cs'))}, type: 3}}\n"
          "  m_Name: \n  m_EditorClassIdentifier: \n")

# ---------------- write ----------------
header = sample[:sample.index("--- !u!1 &")] if False else re.match(r"(.*?)(?=^--- !u!1 &)", sample, re.S | re.M).group(1)
facility.emit()
managers.emit()
roots = [705507995, managers.tr, PI, facility.tr]
scene = (header + "".join(light) + "".join(out) + player
         + "--- !u!1660057539 &9223372036854775807\nSceneRoots:\n  m_ObjectHideFlags: 0\n  m_Roots:\n"
         + "".join("  - {fileID: %d}\n" % r for r in roots))
path = A("Scenes", "Facility.unity")
open(path, "w").write(scene)
if not os.path.exists(path + ".meta"):
    open(path + ".meta", "w").write(f"fileFormatVersion: 2\nguid: {uuid.uuid4().hex}\nDefaultImporter:\n"
                                    "  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n")
print(f"Wrote {path}: {len(rooms)} rooms, {len(runs)} walls")
