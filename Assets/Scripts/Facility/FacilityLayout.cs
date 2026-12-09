using System;
using UnityEngine;

// Room rectangles for the greybox facility, in metres on a 1 m grid.
// X runs west to east, Z runs south to north. Floor 0 is the top floor,
// floor 1 sits floorSpacing metres below it.
// Edit the numbers here, then run Tools > Facility > Build Greybox.
[CreateAssetMenu(
    fileName = "FacilityLayout",
    menuName = "Game/Facility Layout"
)]
public class FacilityLayout : ScriptableObject
{
    public enum RoomKind
    {
        Hub,
        Hallway,
        ContainmentCell,
        ElevatorShaft
    }


    [Serializable]
    public class Room
    {
        public string name;
        public int floor;
        public RoomKind kind;

        [Tooltip("South-west corner (x, z) in metres.")]
        public Vector2Int corner;

        [Tooltip("Width along X and depth along Z in metres.")]
        public Vector2Int size;

        [Tooltip("Section of the facility this room belongs to. Some abnormalities affect their whole wing.")]
        public string wing;

        public Room(string name, int floor, RoomKind kind, int x, int z, int width, int depth, string wing = "")
        {
            this.name = name;
            this.wing = wing;
            this.floor = floor;
            this.kind = kind;
            corner = new Vector2Int(x, z);
            size = new Vector2Int(width, depth);
        }
    }


    [Serializable]
    public class Connection
    {
        public string roomA;
        public string roomB;

        [Tooltip("Opening width in metres, centred on the shared wall.")]
        public int openingWidth;

        public Connection(string roomA, string roomB, int openingWidth)
        {
            this.roomA = roomA;
            this.roomB = roomB;
            this.openingWidth = openingWidth;
        }
    }


    [Header("Heights")]
    public float wallHeight = 4f;
    public float floorSpacing = 6f;
    public float wallThickness = 0.2f;
    public bool buildCeilings = false;


    public Room[] rooms =
    {
        // ---------------- Top floor ----------------
        new Room("Main Hub", 0, RoomKind.Hub, -12, -12, 24, 24, "Central"),
        new Room("Side Hub W", 0, RoomKind.Hub, -28, -14, 16, 16, "West"),
        new Room("Side Hub E", 0, RoomKind.Hub, 12, -14, 16, 16, "East"),
        new Room("Containment Hall W", 0, RoomKind.Hallway, -28, 2, 16, 5, "West"),
        new Room("Containment Hall E", 0, RoomKind.Hallway, 12, 2, 16, 5, "East"),
        new Room("Cell 1", 0, RoomKind.ContainmentCell, -26, 7, 6, 6, "West"),
        new Room("Cell 2", 0, RoomKind.ContainmentCell, 20, 7, 6, 6, "East"),
        new Room("Elevator Hall W", 0, RoomKind.Hallway, -34, -8, 6, 4, "West"),
        new Room("Elevator Hall E", 0, RoomKind.Hallway, 28, -8, 6, 4, "East"),
        new Room("Elevator W", 0, RoomKind.ElevatorShaft, -33, -4, 3, 3, "West"),
        new Room("Elevator E", 0, RoomKind.ElevatorShaft, 30, -4, 3, 3, "East"),

        // ---------------- Bottom floor ----------------
        new Room("Lower Containment Hall", 1, RoomKind.Hallway, -12, -3, 24, 6, "Lower"),
        new Room("Cell 3", 1, RoomKind.ContainmentCell, -9, 3, 6, 6, "Lower"),
        new Room("Cell 4", 1, RoomKind.ContainmentCell, 3, 3, 6, 6, "Lower"),
        new Room("Lower Side Hub W", 1, RoomKind.Hub, -28, -8, 16, 16, "Lower"),
        new Room("Lower Side Hub E", 1, RoomKind.Hub, 12, -8, 16, 16, "Lower"),
        new Room("Lower Elevator Hall W", 1, RoomKind.Hallway, -34, -12, 6, 8, "Lower"),
        new Room("Lower Elevator Hall E", 1, RoomKind.Hallway, 28, -12, 6, 8, "Lower"),
        new Room("Lower Elevator W", 1, RoomKind.ElevatorShaft, -33, -4, 3, 3, "Lower"),
        new Room("Lower Elevator E", 1, RoomKind.ElevatorShaft, 30, -4, 3, 3, "Lower")
    };


    public Connection[] connections =
    {
        new Connection("Main Hub", "Side Hub W", 4),
        new Connection("Main Hub", "Side Hub E", 4),
        new Connection("Main Hub", "Containment Hall W", 4),
        new Connection("Main Hub", "Containment Hall E", 4),
        new Connection("Containment Hall W", "Cell 1", 2),
        new Connection("Containment Hall E", "Cell 2", 2),
        new Connection("Side Hub W", "Elevator Hall W", 4),
        new Connection("Side Hub E", "Elevator Hall E", 4),
        new Connection("Elevator Hall W", "Elevator W", 3),
        new Connection("Elevator Hall E", "Elevator E", 3),

        new Connection("Lower Containment Hall", "Cell 3", 2),
        new Connection("Lower Containment Hall", "Cell 4", 2),
        new Connection("Lower Containment Hall", "Lower Side Hub W", 4),
        new Connection("Lower Containment Hall", "Lower Side Hub E", 4),
        new Connection("Lower Side Hub W", "Lower Elevator Hall W", 4),
        new Connection("Lower Side Hub E", "Lower Elevator Hall E", 4),
        new Connection("Lower Elevator Hall W", "Lower Elevator W", 3),
        new Connection("Lower Elevator Hall E", "Lower Elevator E", 3)
    };


    public float FloorY(int floor)
    {
        return -floor * floorSpacing;
    }


    // --------------------------------------------------
    // WINGS (runtime)
    // --------------------------------------------------

    private static FacilityLayout defaultLayout;

    // The layout built from the defaults in this file. Used at runtime when nothing else is assigned.
    public static FacilityLayout Default
    {
        get
        {
            if (defaultLayout == null)
            {
                defaultLayout = CreateInstance<FacilityLayout>();
            }

            return defaultLayout;
        }
    }


    // The room containing a world position, or null when it is outside every room.
    public Room FindRoomAt(Vector3 position)
    {
        int floor = Mathf.FloorToInt((-position.y + floorSpacing * 0.5f) / floorSpacing);

        foreach (Room room in rooms)
        {
            if (room == null || room.floor != floor)
            {
                continue;
            }

            if (position.x >= room.corner.x && position.x <= room.corner.x + room.size.x &&
                position.z >= room.corner.y && position.z <= room.corner.y + room.size.y)
            {
                return room;
            }
        }

        return null;
    }


    // The wing at a world position, or an empty string when it is in none.
    public string FindWingAt(Vector3 position)
    {
        Room room = FindRoomAt(position);

        return room != null && room.wing != null ? room.wing : "";
    }
}
