using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Builds a greybox of the facility (floors and walls from cubes) out of a FacilityLayout.
// Walls are laid on a 1 m grid. Where two rooms share an edge, the wall is built once,
// and where they are connected an opening is cut, centred on the shared edge.
public static class FacilityGreyboxBuilder
{
    private const string RootName = "Facility Greybox";
    private const string DefaultLayoutPath = "Assets/Scripts/Facility/FacilityLayout.asset";


    [MenuItem("Tools/Facility/Build Greybox")]
    public static void BuildFromMenu()
    {
        FacilityLayout layout = Selection.activeObject as FacilityLayout;

        if (layout == null)
        {
            layout = FindOrCreateLayout();
        }

        Build(layout);
    }


    private static FacilityLayout FindOrCreateLayout()
    {
        string[] guids = AssetDatabase.FindAssets("t:FacilityLayout");

        if (guids.Length > 0)
        {
            return AssetDatabase.LoadAssetAtPath<FacilityLayout>(
                AssetDatabase.GUIDToAssetPath(guids[0])
            );
        }

        FacilityLayout layout = ScriptableObject.CreateInstance<FacilityLayout>();

        AssetDatabase.CreateAsset(layout, DefaultLayoutPath);
        AssetDatabase.SaveAssets();

        Debug.Log("Created " + DefaultLayoutPath + " with the default layout.");

        return layout;
    }


    // Key for one 1 m wall piece: floor, direction, the grid line it sits on, and its index along that line.
    private struct Segment
    {
        public int floor;
        public bool alongX;
        public int line;
        public int index;

        public Segment(int floor, bool alongX, int line, int index)
        {
            this.floor = floor;
            this.alongX = alongX;
            this.line = line;
            this.index = index;
        }
    }


    private struct Edge
    {
        public bool alongX;
        public int line;
        public int start;
        public int end;

        public Edge(bool alongX, int line, int start, int end)
        {
            this.alongX = alongX;
            this.line = line;
            this.start = start;
            this.end = end;
        }
    }


    public static void Build(FacilityLayout layout)
    {
        if (layout == null)
        {
            Debug.LogError("No FacilityLayout to build from.");

            return;
        }

        GameObject old = GameObject.Find(RootName);

        if (old != null)
        {
            Undo.DestroyObjectImmediate(old);
        }

        GameObject root = new GameObject(RootName);

        Undo.RegisterCreatedObjectUndo(root, "Build Facility Greybox");

        Material floorMat = LoadMaterial("M_FloorGray");
        Material wallMat = LoadMaterial("M_WallCream");
        Material cellMat = LoadMaterial("M_Teal");

        Dictionary<string, FacilityLayout.Room> byName = new Dictionary<string, FacilityLayout.Room>();
        Dictionary<int, Transform> floorRoots = new Dictionary<int, Transform>();
        HashSet<Segment> walls = new HashSet<Segment>();

        // Rooms: floors, ceilings, anchors, and every wall piece around them.
        foreach (FacilityLayout.Room room in layout.rooms)
        {
            if (room == null || string.IsNullOrEmpty(room.name))
            {
                continue;
            }

            if (byName.ContainsKey(room.name))
            {
                Debug.LogWarning("Duplicate room name '" + room.name + "'. Skipping the second one.");

                continue;
            }

            byName.Add(room.name, room);

            Transform floorRoot = GetFloorRoot(root.transform, floorRoots, room.floor, layout);

            BuildRoom(layout, room, floorRoot, room.kind == FacilityLayout.RoomKind.ContainmentCell ? cellMat : floorMat);

            foreach (Edge edge in GetEdges(room))
            {
                for (int i = edge.start; i < edge.end; i++)
                {
                    walls.Add(new Segment(room.floor, edge.alongX, edge.line, i));
                }
            }
        }

        // Connections: cut openings out of the shared wall.
        foreach (FacilityLayout.Connection connection in layout.connections)
        {
            if (connection == null)
            {
                continue;
            }

            if (!byName.TryGetValue(connection.roomA, out FacilityLayout.Room a) ||
                !byName.TryGetValue(connection.roomB, out FacilityLayout.Room b))
            {
                Debug.LogWarning("Connection " + connection.roomA + " - " + connection.roomB + " names a missing room.");

                continue;
            }

            if (!CutOpening(a, b, connection.openingWidth, walls))
            {
                Debug.LogWarning("Rooms " + a.name + " and " + b.name + " do not share a wall, so no opening was cut.");
            }
        }

        BuildWalls(layout, walls, floorRoots, wallMat);

        Selection.activeGameObject = root;

        Debug.Log("Built facility greybox: " + byName.Count + " rooms.");
    }


    // --------------------------------------------------
    // ROOMS
    // --------------------------------------------------

    private static void BuildRoom(FacilityLayout layout, FacilityLayout.Room room, Transform parent, Material floorMat)
    {
        float y = layout.FloorY(room.floor);

        Vector3 center = new Vector3(
            room.corner.x + room.size.x * 0.5f,
            y,
            room.corner.y + room.size.y * 0.5f
        );

        GameObject roomObject = new GameObject(room.name);

        roomObject.transform.SetParent(parent, false);
        roomObject.transform.position = center;

        // Elevator shafts stay open top and bottom so the existing elevator can run through them.
        if (room.kind == FacilityLayout.RoomKind.ElevatorShaft)
        {
            CreateAnchor("Elevator Anchor", roomObject.transform);

            return;
        }

        CreateCube(
            "Floor",
            roomObject.transform,
            center + Vector3.down * 0.1f,
            new Vector3(room.size.x, 0.2f, room.size.y),
            floorMat
        );

        if (layout.buildCeilings)
        {
            CreateCube(
                "Ceiling",
                roomObject.transform,
                center + Vector3.up * (layout.wallHeight + 0.1f),
                new Vector3(room.size.x, 0.2f, room.size.y),
                floorMat
            );
        }

        if (room.kind == FacilityLayout.RoomKind.ContainmentCell)
        {
            CreateAnchor("Abnormality Spawn", roomObject.transform);
        }
    }


    private static IEnumerable<Edge> GetEdges(FacilityLayout.Room room)
    {
        int x0 = room.corner.x;
        int z0 = room.corner.y;
        int x1 = x0 + room.size.x;
        int z1 = z0 + room.size.y;

        yield return new Edge(true, z0, x0, x1);  // south
        yield return new Edge(true, z1, x0, x1);  // north
        yield return new Edge(false, x0, z0, z1); // west
        yield return new Edge(false, x1, z0, z1); // east
    }


    private static bool CutOpening(FacilityLayout.Room a, FacilityLayout.Room b, int width, HashSet<Segment> walls)
    {
        if (a.floor != b.floor)
        {
            return false;
        }

        bool cut = false;

        foreach (Edge ea in GetEdges(a))
        {
            foreach (Edge eb in GetEdges(b))
            {
                if (ea.alongX != eb.alongX || ea.line != eb.line)
                {
                    continue;
                }

                int lo = Mathf.Max(ea.start, eb.start);
                int hi = Mathf.Min(ea.end, eb.end);
                int shared = hi - lo;

                if (shared <= 0)
                {
                    continue;
                }

                int opening = Mathf.Clamp(width, 1, shared);
                int start = lo + (shared - opening) / 2;

                for (int i = start; i < start + opening; i++)
                {
                    walls.Remove(new Segment(a.floor, ea.alongX, ea.line, i));
                }

                cut = true;
            }
        }

        return cut;
    }


    // --------------------------------------------------
    // WALLS
    // --------------------------------------------------

    private static void BuildWalls(
        FacilityLayout layout,
        HashSet<Segment> walls,
        Dictionary<int, Transform> floorRoots,
        Material wallMat)
    {
        // Group pieces by floor, direction and line, then merge runs into single walls.
        Dictionary<(int, bool, int), List<int>> lines = new Dictionary<(int, bool, int), List<int>>();

        foreach (Segment s in walls)
        {
            var key = (s.floor, s.alongX, s.line);

            if (!lines.TryGetValue(key, out List<int> list))
            {
                list = new List<int>();
                lines.Add(key, list);
            }

            list.Add(s.index);
        }

        foreach (var pair in lines)
        {
            int floor = pair.Key.Item1;
            bool alongX = pair.Key.Item2;
            int line = pair.Key.Item3;
            List<int> indices = pair.Value;

            indices.Sort();

            Transform parent = floorRoots[floor].Find("Walls");
            float y = layout.FloorY(floor);

            int runStart = indices[0];
            int previous = indices[0];

            for (int i = 1; i <= indices.Count; i++)
            {
                bool endOfRun = i == indices.Count || indices[i] != previous + 1;

                if (endOfRun)
                {
                    CreateWall(layout, parent, alongX, line, runStart, previous + 1, y, wallMat);

                    if (i < indices.Count)
                    {
                        runStart = indices[i];
                    }
                }

                if (i < indices.Count)
                {
                    previous = indices[i];
                }
            }
        }
    }


    private static void CreateWall(
        FacilityLayout layout,
        Transform parent,
        bool alongX,
        int line,
        int start,
        int end,
        float floorY,
        Material material)
    {
        float length = end - start + layout.wallThickness;
        float mid = (start + end) * 0.5f;
        float h = layout.wallHeight;
        float t = layout.wallThickness;

        Vector3 position = alongX
            ? new Vector3(mid, floorY + h * 0.5f, line)
            : new Vector3(line, floorY + h * 0.5f, mid);

        Vector3 scale = alongX
            ? new Vector3(length, h, t)
            : new Vector3(t, h, length);

        CreateCube("Wall", parent, position, scale, material);
    }


    // --------------------------------------------------
    // HELPERS
    // --------------------------------------------------

    private static Transform GetFloorRoot(
        Transform root,
        Dictionary<int, Transform> floorRoots,
        int floor,
        FacilityLayout layout)
    {
        if (floorRoots.TryGetValue(floor, out Transform existing))
        {
            return existing;
        }

        GameObject floorObject = new GameObject(floor == 0 ? "Top Floor" : "Floor " + floor + " (below)");

        floorObject.transform.SetParent(root, false);

        GameObject walls = new GameObject("Walls");

        walls.transform.SetParent(floorObject.transform, false);

        floorRoots.Add(floor, floorObject.transform);

        return floorObject.transform;
    }


    private static GameObject CreateCube(string name, Transform parent, Vector3 position, Vector3 scale, Material material)
    {
        GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);

        cube.name = name;
        cube.transform.SetParent(parent, true);
        cube.transform.position = position;
        cube.transform.localScale = scale;
        cube.isStatic = true;

        if (material != null)
        {
            cube.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        return cube;
    }


    private static void CreateAnchor(string name, Transform parent)
    {
        GameObject anchor = new GameObject(name);

        anchor.transform.SetParent(parent, false);
    }


    private static Material LoadMaterial(string name)
    {
        string[] guids = AssetDatabase.FindAssets(name + " t:Material");

        if (guids.Length == 0)
        {
            return null;
        }

        return AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guids[0]));
    }
}
