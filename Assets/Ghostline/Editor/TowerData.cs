using UnityEngine;

namespace Ghostline.EditorTools
{
    /// Level design as data. One letter per 2 m cell; walls appear wherever letters differ.
    /// Positions are in cells: cell centre = n + 0.5. Yaw 0 looks north (+Z), 90 east.
    /// Doors: "type col row edge [clearance] [sign]" where edge N/E is the cell's north/east side.
    ///   door = anyone with clearance, forceable   vault = needs real clearance   open   vent   laser
    public class FloorSpec
    {
        public string title, rows, exterior, windows, noCeiling = "";
        public string[] rooms;      // "id|label|#light"
        public string[] doors, props, colliderless;
        public string[] cams;       // "col row yaw sweep"
        public string[] enemies;    // "kind | col row yaw wait | ..."
        public string[] fuses;      // "col row yaw ROOMS"
        public string[] noise;      // "model col row yaw"
        public string[] platforms;  // "col row yaw": a deck with two ramps, to walk over
        public string[] cans;       // "col row": something to throw, standing on whatever is there
        public Vector3 spawn;       // col, row, yaw
    }

    public static class TowerData
    {
        public static readonly FloorSpec[] Floors =
        {
            new FloorSpec
            {
                title = "Floor 1: lobby",
                rows =
@"WWWWWWSSSSSSSEEEEEOOOOOOOO
WWWWWWSSSSSSSEEEEEOOOOOOOO
WWWWWWSSSSSSSEEEEEOOOOOOOO
WWWWWWSSSSSSSEEEEEOOOOOOOO
HHHHHHHHHHHHHHHHHHOOOOOOOO
HHHHHHHHHHHHHHHHHHOOOOOOOO
DDDDDDDLLLLLLLLLLLOOOOOOOO
DDDDDDDLLLLLLLLLLLOOOOOOOO
DDDDDDDLLLLLLLLLLLBBBBBBBB
DDDDDDDLLLLLLLLLLLBBBBBBBB
DDDDDDDLLLLLLLLLLLBBBBBBBB
DDDDDDDLLLLLLLLLLLBBBBBBBB
AAAAAAAAAAAAAAAAAAAAAAAAAA
AAAAAAAAAAAAAAAAAAAAAAAAAA
AAAAAAAAAAAAAAAAAAAAAAAAAA
AAAAAAAAAAAAAAAAAAAAAAAAAA",
                exterior = "A", windows = "LBO",
                rooms = new[] { "A|Service street|#7a5cff", "D|Loading dock|#ffb469", "L|Lobby|#9fe8ff", "B|Cafeteria|#ff8fd0", "O|Offices|#8fb8ff", "H|Staff corridor|#b9d4ff", "W|Maintenance|#ffa64d", "S|Security|#ff6a78", "E|Lift lobby|#ffd08a" },
                doors = new[]
                {
                    "door 3 3 N 1 Dock", "door 11 3 N 0", "door 12 3 N 0", "door 3 9 N 0", "open 11 9 N", "open 12 9 N", "door 9 11 N 1 Security", "door 3 11 N 0 Maint",
                    "vent 5 13 E", "vault 15 11 N 1 StaffLift", "open 17 10 E", "open 17 6 E", "door 21 7 N 0 Offices", "door 6 6 E 1 Dock"
                },
                props = new[]
                {
                    // street
                    "Dumpster 5.6 3.4 180", "Crate 1.2 3.3 12", "Crate 7.2 3.3 -8", "Car 9 0.9 90", "Car 20 0.9 -90", "StreetLamp 3.5 0.2 0", "StreetLamp 14.5 0.2 0", "StreetLamp 23 0.2 0", "Planter 15.5 3.2 0", "Planter 8.9 3.2 0", "Dumpster 18 3.4 180",
                    // dock
                    "Crate 1.2 8.6 0", "Crate 1.9 8.6 14", "Crate 1.2 6.8 5", "Crate 5.6 8.3 0", "Crate 5.7 5.0 9", "Crate 2.1 5.6 -12", "Crate 4.9 7.1 0", "Crate 0.7 5.0 0",
                    // lobby
                    "Reception 12.5 8.4 180", "Pillar 9.5 6.5 0", "Pillar 15.5 6.5 0", "Sofa 8.0 5.6 90", "Sofa 17.0 8.6 -90", "Planter 10.6 5.2 90", "Planter 14.4 5.2 90", "Planter 9.2 9.0 0", "Plant 7.5 9.4 0", "Plant 17.4 4.5 0",
                    // corridor
                    "Planter 6.5 11.6 0", "Planter 13.3 10.4 0", "Crate 0.7 11.4 0", "Plant 17.4 11.5 0",
                    // maintenance
                    "Crate 0.7 15.2 4", "Crate 1.5 15.3 -9", "ServerRack 4.6 15.6 180", "Crate 4.4 12.6 0", "ServerRack 0.4 12.7 90",
                    // security
                    "Desk 7.5 13.6 0", "Chair 7.5 13.1 0", "Desk 11.4 14.4 -90", "ServerRack 6.5 15.6 180", "ServerRack 7.0 15.6 180", "ServerRack 12.5 15.6 180", "Planter 9.8 13.2 0",
                    // lift lobby
                    "Plant 13.5 15.5 0", "Plant 17.5 15.5 0", "Sofa 13.5 13.6 90",
                    // offices
                    "Desk 20 14 0", "Chair 20 13.4 0", "Desk 23.4 14 0", "Chair 23.4 13.4 0", "Desk 20 11.6 0", "Chair 20 11 0", "Desk 23.4 11.6 0", "Chair 23.4 11 0", "Planter 21.8 12.8 90", "Plant 25.4 15.4 0", "Plant 18.6 15.4 0", "Planter 22 9.3 0",
                    // cafeteria
                    "LabTable 20.5 5.6 0", "LabTable 23.2 5.6 0", "Sofa 25.3 7 -90", "Planter 19 4.5 0", "Plant 25.4 4.5 0"
                },
                colliderless = new[] { "Sign_Lobby 12.5 9.8 180 3.2", "Sign_Noodles 21.5 -0.3 0 4.6", "Sign_Hotel 4.5 -0.3 0 5.4", "Sign_Neuro 12.5 -0.3 0 3.7", "Sign_Mordane 13 3.8 180 10.5" },
                cams = new[] { "7.15 9.3 135 34", "17.8 4.4 -55 30", "17.8 11.6 -115 25", "6.8 9.6 -135 35", "10.5 3.85 180 40" },
                enemies = new[]
                {
                    "Merc | 12 2.6 180 99",
                    "Guard | 10.5 7.3 180 4 | 15.8 7.4 180 3 | 16.3 5.2 270 3 | 8.6 7.6 90 4",
                    "Guard | 6.5 10.5 90 4 | 16.3 10.8 270 6",
                    "Borg | 11 12.8 270 6 | 8.5 14.6 180 5 | 11.5 7.2 180 14",
                    "Merc | 19 9.6 0 4 | 21.9 14.6 180 5 | 24.6 10 270 3 | 21.5 6.6 180 5"
                },
                fuses = new[] { "2.6 15.85 180 HSW", "0.12 7.8 90 DL" },
                noise = new[] { "Vending 24.4 4.5 0", "Vending 8.2 11.6 180", "Speaker 7.6 4.5 0", "Speaker 14.6 11.6 180" },
                platforms = new[] { "3.4 6.9 0" },
                cans = new[] { "2.6 2.2", "20.6 5.6", "8.8 11.2", "20 14", "5.6 8.3" },
                spawn = new Vector3(1.6f, 1.6f, 62)
            },
            new FloorSpec
            {
                title = "Floor 2: robotics",
                rows =
@"EEEEERRRRRRRRRRRRKKKKKKKKK
EEEEERRRRRRRRRRRRKKKKKKKKK
EEEEERRRRRRRRRRRRKKKKKKKKK
EEEEERRRRRRRRRRRRKKKKKKKKK
HHHHHRRRRRRRRRRRRKKKKKKKKK
HHHHHRRRRRRRRRRRRKKKKKKKKK
HHHHHRRRRRRRRRRRRKKKKKKKKK
HHHHHCCCCCCCCCCCCCCCCCCCCC
HHHHHCCCCCCCCCCCCCCCCCCCCC
HHHHHCCCCCCCCCCCCCCCCCCCCC
GGGGGGGGGMMMMMMMMQQQQXXXXX
GGGGGGGGGMMMMMMMMQQQQXXXXX
GGGGGGGGGMMMMMMMMQQQQXXXXX
GGGGGGGGGMMMMMMMMQQQQXXXXX
GGGGGGGGGMMMMMMMMQQQQXXXXX
GGGGGGGGGMMMMMMMMQQQQXXXXX",
                exterior = "", windows = "CKQEG",
                rooms = new[] { "E|Arrivals|#ffd08a", "H|Decontamination|#9fe8ff", "R|Robotics lab|#ff7a6a", "K|Server core|#5fd8ff", "C|Main corridor|#b9c8ff", "G|Genetics|#6dffb0", "M|Monitoring|#d48bff", "Q|Break area|#ff8fd0", "X|Executive lift|#ffc36a" },
                doors = new[]
                {
                    "door 2 11 N 0", "open 4 7 E", "door 4 10 E 0 Robotics", "door 11 8 N 0 Robotics", "laser 16 12 E", "laser 21 8 N 0 Core", "door 2 5 N 0 Genetics",
                    "door 12 5 N 3 Monitor", "vent 8 2 E", "open 18 5 N", "open 19 5 N", "vault 20 3 E 2 ExecLift", "vault 23 5 N 2 ExecLift"
                },
                props = new[]
                {
                    "Plant 0.5 12.5 0", "Plant 4.5 12.5 0", "Sofa 0.5 14 90",
                    "Planter 3.2 9.4 0", "Crate 0.7 11.4 0", "Crate 0.7 6.6 0", "Planter 1.6 8.2 90",
                    // robotics
                    "Tank 6.2 15.2 0", "Tank 8.2 15.2 0", "Tank 10.2 15.2 0", "Tank 12.2 15.2 0", "Tank 14.2 15.2 0", "LabTable 8.5 12.6 0", "LabTable 11.2 12.6 0", "LabTable 13.9 12.6 0", "Crate 5.8 13.2 0", "Crate 16.2 15.3 0", "LabTable 8.5 10.6 0", "Crate 13.6 10.3 10", "Crate 5.7 9.6 0", "Planter 15.9 10 90",
                    // core
                    "ServerRack 18.6 14 0", "ServerRack 19.1 14 0", "ServerRack 19.6 14 0", "ServerRack 21.6 14 0", "ServerRack 22.1 14 0", "ServerRack 22.6 14 0", "ServerRack 18.6 11.6 180", "ServerRack 19.1 11.6 180", "ServerRack 19.6 11.6 180", "ServerRack 22.3 11.6 180", "ServerRack 22.8 11.6 180", "ServerRack 23.3 11.6 180", "Crate 25.3 9.6 0", "Crate 17.7 9.6 0",
                    // corridor
                    "Pillar 8 7.5 0", "Pillar 14 7.5 0", "Pillar 20 7.5 0", "Planter 6 6.4 0", "Planter 10.9 8.5 0", "Planter 16.4 6.4 0", "Planter 17.6 8.5 0", "Planter 24.4 8.5 0", "Crate 25.4 6.5 0",
                    // genetics
                    "Tank 0.8 4.9 0", "Tank 0.8 3.2 0", "Tank 0.8 1.5 0", "LabTable 3.4 3.4 90", "LabTable 5.6 3.4 90", "Planter 7.6 4.8 0", "LabTable 4.4 0.5 180", "Crate 7.2 0.8 0",
                    // monitoring
                    "Desk 10.5 4.6 180", "Chair 10.5 5.2 180", "HoloTable 13.2 3 0", "ServerRack 16.6 4.6 -90", "ServerRack 16.6 4.1 -90", "ServerRack 16.6 3.6 -90", "Crate 9.8 0.7 0", "Desk 15.6 0.7 0", "Planter 11.2 1.7 90",
                    "Sofa 17.6 1.5 90", "Sofa 19 0.5 0", "Plant 20.5 0.5 0", "Plant 17.5 5.4 0",
                    "Plant 21.5 0.5 0", "Plant 25.5 0.5 0", "Sofa 25.4 3 -90"
                },
                colliderless = new string[0],
                cams = new[] { "5.2 6.2 45 30", "25.8 6.3 -50 30", "16.8 9.3 -45 34", "25.8 15.8 -135 38", "9.2 5.8 135 35" },
                enemies = new[]
                {
                    "Sentry | 9.5 7.2 90 3 | 24 7.2 90 6",
                    "Sentry | 7 11.6 90 3 | 15 11.6 270 3 | 15 14 180 2 | 7 14 180 2",
                    "Drone | 18.5 10.3 90 1 | 24.6 10.3 0 1 | 24.6 12.8 270 1 | 20.6 12.8 180 2",
                    "Drone | 22.5 7.8 180 1 | 18.5 4 180 3 | 18.4 1.6 0 2",
                    "Android | 14.8 4.6 270 6 | 14.9 1.4 270 9 | 10.2 3.2 90 5",
                    "Borg | 5 5 180 5 | 2 1.6 90 4 | 6.4 2.2 90 5"
                },
                fuses = new[] { "0.12 0.7 90 GMC", "5.12 11.6 90 RK" },
                noise = new[] { "Vending 18.2 0.5 0", "Speaker 10 5.5 180", "Speaker 12.8 9.5 0", "Vending 4.5 6.4 -90" },
                platforms = new[] { "23.5 3.2 0" },
                cans = new[] { "1.2 12.4", "8.5 12.6", "18.8 1.2", "3.4 3.4", "10.4 6.5" },
                spawn = new Vector3(2.5f, 13.6f, 180)
            },
            new FloorSpec
            {
                title = "Floor 3: penthouse",
                rows =
@"TTTTTTTTTTTTTTTTTTTTTTTTTT
TTTTTTTTTTTTTTTTTTTTTTTTTT
TTTTTTTTTTTTTTTTTTTTTTTTTT
TTTTTTTTTTTTTTTTTTTTTTTTTT
PPPPPPPPJJJJJJJJJJIIIIIIII
PPPPPPPPJJJJJJJJJJIIIIIIII
PPPPPPPPJJJJJJJJJJIIIIIIII
PPPPPPPPJJJJJJJJJJIIIIIIII
PPPPPPPPJJJJJJJJJJIIIIIIII
PPPPPPPPJJJJJJJJJJIIIIIIII
CCCCCCCCCCCCCCCCCCCCCCCCCC
CCCCCCCCCCCCCCCCCCCCCCCCCC
EEEEEBBBBBBBBSSSSSSSNNNNNN
EEEEEBBBBBBBBSSSSSSSNNNNNN
EEEEEBBBBBBBBSSSSSSSNNNNNN
EEEEEBBBBBBBBSSSSSSSNNNNNN",
                exterior = "T", windows = "PJICB", noCeiling = "J",
                rooms = new[] { "T|Terrace|#7a5cff", "P|Mordane's office|#ffc98a", "J|Monument hall|#ffe0a6", "I|Immersion suite|#ff6fd0", "C|Gallery|#c9b8ff", "E|Private lift|#ffd08a", "B|Bar|#ffa860", "S|Security post|#ff6a78", "N|Panic room|#ff5566" },
                doors = new[]
                {
                    "door 2 3 N 0", "door 4 1 E 0 Bar", "door 3 5 N 3 Office", "open 12 5 N", "open 13 5 N", "door 7 8 E 0 Office", "door 17 8 E 0 Immersion", "vent 24 5 N", "open 9 3 N", "open 10 3 N",
                    "door 16 3 N 3 Security", "vault 23 3 N 4 Panic", "vent 12 1 E", "door 10 11 N 0", "door 15 11 N 0", "vent 1 11 N"
                },
                props = new[]
                {
                    "Plant 0.5 3.5 0", "Plant 4.5 3.5 0", "Sofa 0.6 1.6 90",
                    "Bar 8.6 0.86 0", "Sofa 6 3.4 180", "Plant 12.4 3.4 0", "Planter 11.8 2.6 90",
                    "Desk 14.8 2.6 180", "Chair 14.8 3.1 180", "ServerRack 13.5 0.4 0", "ServerRack 14 0.4 0", "Crate 19.4 3.3 0", "ServerRack 19.6 0.4 0",
                    "Sofa 21 0.6 0", "Crate 25.3 0.7 0", "Crate 25.3 3.3 0",
                    "Planter 5.6 5.6 0", "Planter 8.4 4.4 0", "Planter 15.6 5.6 0", "Planter 19.4 4.5 0", "Planter 22 5.6 0", "Plant 0.5 5.5 0", "Plant 25.5 4.5 0",
                    "ExecDesk 3.6 9 180", "Sofa 1.4 6.6 0", "Plant 0.6 11.4 0", "Plant 7.4 11.4 0", "Plant 7.4 6.6 0", "Planter 5.4 7.2 90",
                    "Pillar 9.4 7.4 0", "Pillar 16.6 7.4 0", "Pillar 9.4 10.6 0", "Pillar 16.6 10.6 0", "Planter 10.8 6.6 0", "Planter 15.2 6.6 0", "Planter 12.9 11.5 0",
                    "Sofa 25.2 8 -90", "Planter 19.4 7 0", "Planter 24.2 6.6 0", "Plant 18.6 11.4 0", "Plant 25.4 11.4 0", "Planter 20.4 10.6 90",
                    "Crate 5 13 0", "Crate 5.6 13.2 20", "Planter 8 12.6 0", "Planter 12.8 13.4 90", "Crate 15.8 15.2 0", "Planter 3 14.6 0", "Crate 10.4 15.2 0"
                },
                colliderless = new string[0],
                cams = new[] { "0.2 5.8 135 25", "17.8 6.2 -45 34", "13.2 3.8 135 34", "8.3 12.2 45 40" },
                enemies = new[]
                {
                    "Escort | 5.6 8 0 1",
                    "Android | 10.4 8.6 90 4 | 10.4 6.4 0 5",
                    "Guard | 17.6 2.4 270 7 | 15.6 1.2 90 5 | 21 4.9 90 13",
                    "Merc | 24.4 5.2 270 5 | 18.4 5 90 5",
                    "Drone | 6 13 90 2 | 12 14.4 90 1 | 16 13 0 2"
                },
                fuses = new[] { "5.12 2.2 90 BCJ", "19.88 2.4 -90 SI" },
                noise = new[] { "Speaker 11 7 0", "Vending 5.5 0.6 90", "Speaker 18.5 6.5 0", "Speaker 6.2 15.4 180" },
                platforms = new[] { "18 14 90" },
                cans = new[] { "1.6 1.2", "7.2 3.2", "14.8 2.6", "9.6 5.6", "19 11.2" },
                spawn = new Vector3(2.5f, 1.5f, 0)
            }
        };
    }
}
