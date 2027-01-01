"""Makes the sample rooms of the tests in the format of VRoom, with furniture of plain boxes.

    python make.py

The rooms are described from the street: u to the right, v into the shop. No network and no real models.
"""
import json, math, os, struct

HERE = os.path.dirname(os.path.abspath(__file__))
SITE = "https://models.example/"


def glb(name, boxes):
    """boxes: (x, y, z, width, height, depth, colour). x and z are the middle, y is the bottom. Front to +z in Unity."""
    data, views, accessors, meshes, materials, nodes = b"", [], [], [], [], []

    def add(raw, target, **accessor):
        nonlocal data
        views.append({"buffer": 0, "byteOffset": len(data), "byteLength": len(raw), "target": target})
        accessors.append({"bufferView": len(views) - 1, **accessor})
        data += raw + b"\0" * (-len(raw) % 4)
        return len(accessors) - 1

    for x, y, z, w, h, d, colour in boxes:
        points, normals, corners = [], [], []
        for axis in range(3):
            for side in (-1, 1):
                a, b = [i for i in range(3) if i != axis]
                first = len(points)
                for s, t in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
                    p = [0, 0, 0]
                    p[axis], p[a], p[b] = side, s, t
                    points.append((p[0] * w / 2, p[1] * h / 2, p[2] * d / 2))
                    n = [0, 0, 0]
                    n[axis] = side
                    normals.append(n)
                quad = [0, 1, 2, 0, 2, 3]
                if (side == 1) == (axis == 1):
                    quad = quad[::-1]
                corners += [first + i for i in quad]
        flat = b"".join(struct.pack("<3f", *p) for p in points)
        position = add(flat, 34962, componentType=5126, count=24, type="VEC3", min=[-w / 2, -h / 2, -d / 2], max=[w / 2, h / 2, d / 2])
        normal = add(b"".join(struct.pack("<3f", *n) for n in normals), 34962, componentType=5126, count=24, type="VEC3")
        index = add(struct.pack("<36H", *corners), 34963, componentType=5123, count=36, type="SCALAR")
        materials.append({"pbrMetallicRoughness": {"baseColorFactor": [*colour, 1], "metallicFactor": 0, "roughnessFactor": 0.7}})
        meshes.append({"primitives": [{"attributes": {"POSITION": position, "NORMAL": normal}, "indices": index, "material": len(materials) - 1}]})
        # glTF looks the other way along x than Unity.
        nodes.append({"mesh": len(meshes) - 1, "translation": [-x, y + h / 2, z]})
    head = json.dumps({"asset": {"version": "2.0"}, "scene": 0, "scenes": [{"nodes": list(range(len(nodes)))}], "nodes": nodes, "meshes": meshes, "materials": materials,
                       "accessors": accessors, "bufferViews": views, "buffers": [{"byteLength": len(data)}]}, separators=(",", ":")).encode()
    head += b" " * (-len(head) % 4)
    total = 12 + 8 + len(head) + 8 + len(data)
    with open(os.path.join(HERE, name + ".glb"), "wb") as file:
        file.write(struct.pack("<4sII", b"glTF", 2, total) + struct.pack("<I4s", len(head), b"JSON") + head + struct.pack("<I4s", len(data), b"BIN\0") + data)


WOOD, DARK, STEEL, CREAM, GREEN = (0.55, 0.36, 0.2), (0.08, 0.08, 0.09), (0.6, 0.62, 0.65), (0.9, 0.85, 0.75), (0.12, 0.36, 0.2)


MODELS = {
    "bed": [(0, 0, 0, 1.6, 0.4, 2.0, WOOD), (0, 0.4, 0, 1.55, 0.15, 1.95, CREAM), (0, 0.55, 0.35, 1.56, 0.04, 1.25, GREEN), (0, 0, -1.02, 1.7, 1.1, 0.06, WOOD)],
    "wardrobe": [(0, 0, 0, 1.0, 2.0, 0.55, WOOD), (0, 0.05, 0.28, 0.02, 1.9, 0.02, DARK)],
    "desk": [(0, 0.71, 0, 1.2, 0.04, 0.6, WOOD), (-0.55, 0, 0, 0.05, 0.71, 0.55, WOOD), (0.55, 0, 0, 0.05, 0.71, 0.55, WOOD)],
    "reception": [(0, 0, 0, 2.4, 1.05, 0.6, WOOD), (0, 1.05, 0, 2.5, 0.05, 0.7, DARK)],
    "stove": [(0, 0, 0, 0.9, 0.9, 0.65, STEEL), (0, 0.9, 0, 0.9, 0.04, 0.65, DARK)],
    "table": [(0, 0.72, 0, 0.8, 0.04, 0.8, WOOD), (0, 0, 0, 0.08, 0.72, 0.08, DARK)],
    "plant": [(0, 0, 0, 0.35, 0.35, 0.35, WOOD), (0, 0.35, 0, 0.5, 0.7, 0.5, GREEN)],
}


def typed(value):
    if isinstance(value, bool):
        return {"booleanValue": value}
    if isinstance(value, int):
        return {"integerValue": str(value)}
    if isinstance(value, float):
        return {"doubleValue": value}
    if isinstance(value, str):
        return {"stringValue": value}
    if isinstance(value, list):
        return {"arrayValue": {"values": [typed(v) for v in value]}}
    return {"mapValue": {"fields": {k: typed(v) for k, v in value.items()}}}


class Room:
    """turn: the entrance is in this outside wall, 0 to 3, so the tests see that a room is turned to the street."""

    def __init__(self, project, name, width, depth, turn, **finish):
        self.project, self.name, self.size, self.turn = project, name, (width, depth), turn
        self.parts = []
        self.put("exterior", [dict(width=float(w), height=3.0, angle=90.0) for w in self.sides()])
        self.root = dict(format=1, floors=1, closed=True, ox=0.0, oz=0.0, h0=0.0, **finish)

    def sides(self):
        w, d = self.size
        return (w, d, w, d) if self.turn % 2 == 0 else (d, w, d, w)

    def put(self, part, many, parent="vroom-apartment", name=None):
        for data in many:
            index = sum(1 for p in self.parts if p[2]["part"] == part)
            self.parts.append(("%s-%d" % (part, index), parent, dict(part=part, index=index, **data), name or part))

    def plan(self, u, v):
        """From the street to the plan of VRoom. The outside walls run around: along x, up z, back, down."""
        w, d = self.size
        return [(u, v), (d - v, u), (w - u, d - v), (v, w - u)][self.turn]

    def opening(self, side, at, width, window=False, sill=0.9, height=2.1):
        """side: 0 the street, 1 right, 2 back, 3 left; at runs along the wall as VRoom counts it."""
        wall = "exterior-%d" % ((side + self.turn) % 4)
        self.put("opening", [dict(pos=float(at), width=float(width), height=float(height), sill=float(sill if window else 0), window=window, closed=False)], wall)

    def inner(self, u1, v1, u2, v2, doors=()):
        (x1, z1), (x2, z2) = self.plan(u1, v1), self.plan(u2, v2)
        wall = "inner-%d" % sum(1 for p in self.parts if p[2]["part"] == "inner")
        self.put("inner", [dict(x1=float(x1), z1=float(z1), x2=float(x2), z2=float(z2), height=3.0, thickness=0.12)])
        for at, width in doors:
            self.put("opening", [dict(pos=float(at), width=float(width), height=2.1, sill=0.0, window=False, closed=False)], wall)

    def piece(self, model, u, v, angle, y=0.0):
        x, z = self.plan(u, v)
        self.put("piece", [dict(title=model, url=SITE + model + ".glb", x=float(x), y=float(y), z=float(z), angle=float((angle - 90 * self.turn) % 360))], name=model)

    def finish(self, u, v, **what):
        x, z = self.plan(u, v)
        self.put("finroom", [dict(x=float(x), z=float(z), **what)])

    def save(self, name, upper=None):
        """A second floor is written as VRoom writes it: the same parts with the prefix "upper-", and a stair."""
        objects = [dict(id="vroom-apartment", name=self.name, metadata=dict(properties=dict(vroom=self.root)))]
        objects += [dict(id=i, parentId=p, name=n, metadata=dict(properties=dict(vroom=d))) for i, p, d, n in self.parts]
        if upper:
            above = {k: v for k, v in upper.root.items() if k != "floors"}
            objects.append(dict(id="vroom-upper", parentId="vroom-apartment", name="2", metadata=dict(properties=dict(vroom=dict(part="upper", **above)))))
            for i, p, d, n in upper.parts:
                parent = "vroom-upper" if p == "vroom-apartment" else "upper-" + p
                objects.append(dict(id="upper-" + i, parentId=parent, name=n, metadata=dict(properties=dict(vroom=dict(d, part="upper-" + d["part"])))))
            stairs = dict(part="stairs", shape=0, x=15.9, z=8.5, angle=0.0, width=1.5)
            objects.append(dict(id="stairs", parentId="vroom-apartment", name="Stairs", metadata=dict(properties=dict(vroom=stairs))))
        scene = dict(schemaVersion="1.0.0", sceneId=self.project, objects=objects)
        fields = dict(name=self.name, ownerUid="nobody", listingId="", scene=scene, revision=7, app="vroom")
        document = dict(name="projects/vroom-8ef42/databases/(default)/documents/vroom_projects/" + self.project, fields={k: typed(v) for k, v in fields.items()})
        with open(os.path.join(HERE, name + ".json"), "w", encoding="utf-8", newline="\n") as file:
            json.dump(document, file, ensure_ascii=False, separators=(",", ":"))


def bedroom(name, project, size, turn=1):
    room = Room(project, "Номер", size, size, turn, finFloor="f-lam-oak", finWall="w-p-milk")
    room.opening(0, 1.0, 0.9)
    room.opening(2, size / 2, 1.4, True)
    room.piece("bed", size - 1.2, size - 1.25, 180)
    room.piece("wardrobe", 0.75, size - 0.5, 180)
    room.piece("desk", size - 0.9, 0.5, 0)
    room.piece("plant", 0.45, 1.8, 0)
    room.save(name)


def catalog():
    rows = []
    for name in MODELS:
        fields = dict(slug=name, title=name, model=SITE + name + ".glb", modelLow="", tags=["VRoom"] )
        rows.append(dict(document=dict(fields={k: typed(v) for k, v in fields.items()})))
    with open(os.path.join(HERE, "catalog.json"), "w", encoding="utf-8", newline="\n") as file:
        json.dump(rows, file, separators=(",", ":"))


for title, boxes in MODELS.items():
    glb(title, boxes)
bedroom("room", "0" * 31 + "1", 4.2)
bedroom("big", "0" * 31 + "2", 20.0)


def floor(project, ground):
    """A whole floor of the hotel: bedrooms behind inner walls, each with its door and its bed."""
    room = Room(project, "Поверх", 18.0, 11.5, 0, finFloor="f-lam-oak", finWall="w-p-milk")
    back = [(0.0, 4.5), (4.5, 9.0), (9.0, 13.5)]
    for left, right in back:
        room.inner(left, 7.0, right, 7.0, [(1.0, 0.9)])
        room.piece("bed", left + 2.9, 10.2, 180)
        room.piece("wardrobe", left + 0.7, 11.0, 180)
    for u in (4.5, 9.0, 13.5):
        room.inner(u, 7.0, u, 11.5)
    if ground:
        room.opening(0, 11.6, 1.4, height=2.3)
        room.piece("reception", 7.4, 4.4, 180)
        room.piece("stove", 2.5, 4.6, 180)
        for u, v in ((13.5, 1.8), (16.0, 1.8), (13.5, 3.6)):
            room.piece("table", u, v, 0)
        room.piece("plant", 0.5, 0.5, 0)
    else:
        for i in range(4):
            left = i * 4.5
            room.inner(left, 4.5, left + 4.5, 4.5, [(1.0, 0.9)])
            room.piece("bed", left + 2.9, 1.3, 0)
            room.piece("desk", left + 2.9, 3.9, 180)
        for u in (4.5, 9.0, 13.5):
            room.inner(u, 0.0, u, 4.5)
    return room


ground = floor("0" * 31 + "3", True)
ground.save("floor1")
two = floor("0" * 31 + "4", True)
two.save("house", floor("0" * 31 + "4", False))

catalog()
