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
        public string[] blocks = new string[0];     // "material col row width depth height [bottom] [air]" in metres: plain boxes. air = walk through it
        public float height;        // of the whole floor, so floors never overlap
        public string style;        // "A:Dock K:Crew": which panels, floor and lamps each room gets, see ArenaBuilder. Empty = Mordane Tower
        public string skin;         // "Wall:Plaster": shared models wear other colours on this floor
        public string ambient = "#2c3560 #2a2346 #14121f";      // light from above, the sides and below
        public bool street;         // the open part is at ground level, so no railing
        public string dim = "";     // rooms that are always dark
        public Vector3 spawn;       // col, row, yaw
    }

    public static class TowerData
    {
        public static readonly FloorSpec[] Floors =
        {
            new FloorSpec
            {
                title = "Floor 1: lobby", height = 0, street = true,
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
                title = "Floor 2: robotics", height = 60,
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
                title = "Floor 3: penthouse", height = 120,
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
            },

            // ------------------------------------------------------------ Encore: Halo Arena
            new FloorSpec
            {
                title = "Floor 1: backstage", height = -60,
                style = "A:Dock L:Dock T:Dock K:Crew X:Crew C:Cafe H:Sound S:Guard D:Lounge",
                skin = "Wall:Plaster Panel:Plum Dark:Soot Metal:Steel Light:Cream Floor:Plank Fabric:Velvet Cloth:Velvet NCyan:NWarm",
                ambient = "#6f625f #77625a #4a3833",
                rows =
@"TTTTTTSSSSSSSXXXXXDDDDDDDD
TTTTTTSSSSSSSXXXXXDDDDDDDD
TTTTTTSSSSSSSXXXXXDDDDDDDD
TTTTTTSSSSSSSXXXXXDDDDDDDD
KKKKKKKKKKKKKKKKKKKKKKKKKK
KKKKKKKKKKKKKKKKKKKKKKKKKK
LLLLLLLLLCCCCCCKKHHHHHHHHH
LLLLLLLLLCCCCCCKKHHHHHHHHH
LLLLLLLLLCCCCCCKKHHHHHHHHH
LLLLLLLLLCCCCCCKKHHHHHHHHH
LLLLLLLLLCCCCCCKKHHHHHHHHH
LLLLLLLLLCCCCCCKKHHHHHHHHH
AAAAAAAAAAAAAAAAAAAAAAAAAA
AAAAAAAAAAAAAAAAAAAAAAAAAA
AAAAAAAAAAAAAAAAAAAAAAAAAA
AAAAAAAAAAAAAAAAAAAAAAAAAA",
                exterior = "", windows = "",
                rooms = new[] { "A|Artist entrance|#ffd0a0", "L|Loading bay|#ffb469", "C|Catering|#ffe2b8", "K|Crew corridor|#ffcf9a", "H|Rehearsal hall|#ff9fc8", "T|Storage|#ffa64d", "S|Security office|#d5ece4", "X|Stage lift|#ffd08a", "D|Dressing rooms|#ffc4d4" },
                doors = new[]
                {
                    "door 4 3 N 1 Loading", "door 11 3 N 0 Catering", "door 15 3 N 1", "door 21 3 N 0 Rehearsal", "open 8 6 E", "open 14 6 E", "door 16 7 E 0 Rehearsal", "door 3 9 N 0 Loading", "open 11 9 N", "open 22 9 N",
                    "door 3 11 N 0 Storage", "door 9 11 N 1 Security", "vault 15 11 N 1 StageLift", "door 21 11 N 0 Stars", "vent 5 13 E"
                },
                props = new[]
                {
                    // artist entrance
                    "Car 18.6 0.9 90", "TourBus 8.5 0.85 -90", "FlightCase 13.2 3.4 0", "CaseStack 13.9 3.3 11", "CaseStack 1.2 2.6 0", "CaseStack 23.8 3.4 4", "FlightCase 24.5 3.4 0", "CaseLong 18.4 3.3 0", "FlightCase 14.3 0.8 -8", "CaseLong 5.6 2.4 90",
                    // loading bay
                    "FlightCase 1.2 8.8 0", "CaseStack 1.9 8.8 12", "Crate 1.2 6.2 5", "CaseStack 6.8 8.4 0", "Crate 6.9 5.0 9", "FlightCase 2.2 4.6 -12", "FlightCase 7.0 6.0 0", "Crate 6.2 8.4 6", "Lorry 0.3 5.5 90",
                    // catering
                    "Buffet 11 5.6 0", "Buffet 13.2 5.6 0", "Buffet 11 8 0", "Sofa 14.2 8.2 -90", "Plant 9.6 4.5 0", "Planter 9.7 8.4 90",
                    // crew corridor
                    "CaseLong 6.6 11.6 0", "FlightCase 12.6 10.4 0", "CaseStack 13.2 10.4 8", "CaseLong 18.4 11.6 0", "CaseStack 0.7 10.4 0", "FlightCase 25.3 11.4 0", "AmpRack 16.5 5.2 -90",
                    // rehearsal hall
                    "TrussMast 19.4 7.2 0", "TrussMast 24 7.2 0", "Sofa 25.2 5.4 -90", "Amp 18.0 4.4 0", "Amp 18.6 4.4 0", "Guitars 25.2 9.6 180", "Keys 20.4 9.5 180", "Drums 25.2 7.9 -90",
                    // storage
                    "FlightCase 0.7 15.2 4", "Crate 1.5 15.3 -9", "CaseStack 4.6 12.6 0", "Crate 0.7 12.8 0", "AmpRack 3.4 15.6 180", "AmpRack 2.9 15.6 180", "FlightCase 4.8 15.2 0",
                    // security office
                    "Desk 7.5 13.8 0", "Chair 7.5 13.3 0", "Desk 11.4 14.4 -90", "ServerRack 6.6 15.6 180", "ServerRack 12.4 15.6 180", "Planter 9.8 13.3 0",
                    // stage lift
                    "FlightCase 13.6 12.6 0", "Plant 17.5 15.5 0", "Plant 13.5 15.5 0",
                    // dressing rooms
                    "Vanity 19.5 15.4 180", "Chair 19.5 14.8 180", "Vanity 22.5 15.4 180", "Chair 22.5 14.8 180", "Sofa 25.3 13.6 -90", "Blooms 20.8 13.4 90", "Plant 18.5 12.5 0", "FlightCase 24.6 15.2 0", "CostumeRail 24 12.6 0", "CostumeRail 19.7 12.6 0"
                },
                colliderless = new string[0],
                cams = new[] { "9.5 3.85 180 40", "25.8 11.8 -120 25", "17.2 9.8 135 34", "6.2 15.8 135 30" },
                enemies = new[]
                {
                    "Guard | 15.6 2.2 90 5 | 7 2.7 90 4",
                    "Guard | 18.6 8.6 90 4 | 22.6 5.2 180 5 | 19 5.2 0 4",
                    "Merc | 2 10.9 90 5 | 24 10.9 270 5",
                    "Borg | 11 12.8 270 6 | 8.5 14.8 180 5 | 12.2 7 180 13"
                },
                fuses = new[] { "0.12 7 90 LC", "25.88 12.6 -90 DKH", "5.88 14.8 -90 TS" },
                noise = new[] { "Vending 9.5 9.6 180", "Speaker 23.2 9.5 180", "Speaker 18.4 12.4 0", "Vending 8.4 11.6 180" },
                platforms = new[] { "3.9 6.9 0", "21.8 7.4 90" },
                cans = new[] { "22.4 2.2", "11 5.6", "7.5 13.8", "19.5 15.4", "13.2 3.4" },
                spawn = new Vector3(24.4f, 1.6f, 270)
            },
            new FloorSpec
            {
                title = "Floor 2: the arena", height = 90,
                style = "M:Lounge H:Sound R:Roof L:Arena S:Arena W:Arena C:Arena E:Arena B:Sound N:Bar",
                skin = "Wall:Plum Panel:Plum Dark:Soot Metal:Rosegold Light:Pearl Floor:Soot Fabric:Velvet Cloth:Velvet Wood:Walnut NCyan:NPink",
                ambient = "#4a3a6a #54365f #2a1c30",
                rows =
@"MMMMMMMHHHHHHHHHRRRRRRRRRR
MMMMMMMHHHHHHHHHRRRRRRRRRR
MMMMMMMHHHHHHHHHRRRRRRRRRR
MMMMMMMHHHHHHHHHRRRRRRRRRR
LLLLLSSSSSSSSSSSSSSSSWWWWW
LLLLLSSSSSSSSSSSSSSSSWWWWW
LLLLLSSSSSSSSSSSSSSSSWWWWW
CCCCCCCCCCCCCCCCCCCCCCCCCC
CCCCCCCCCCCCCCCCCCCCCCCCCC
CCCCCCCCCCCCCCCCCCCCCCCCCC
CCCCCCCCCCCCCCCCCCCCCCCCCC
CCCCCCCCCCCCCCCCCCCCCCCCCC
EEEEEEBBBBBBBBBNNNNNNNNNNN
EEEEEEBBBBBBBBBNNNNNNNNNNN
EEEEEEBBBBBBBBBNNNNNNNNNNN
EEEEEEBBBBBBBBBNNNNNNNNNNN",
                exterior = "R", windows = "MCNBLWH", noCeiling = "CS", dim = "C",
                rooms = new[] { "M|Mirelle's suite|#ffc4dc", "H|Hologram room|#8fe4ff", "R|Rooftop|#7a5cff", "L|Left wing|#ffa0d8", "S|Main stage|#ff6fd0", "W|Right wing|#ffa0d8", "C|The crowd|#8a4dff", "E|Stage lift|#ffd08a", "B|Control booth|#ffc890", "N|Bar|#ffbf80" },
                doors = new[]
                {
                    "open 2 3 N", "open 3 3 N", "vent 5 1 E", "door 8 3 N 2 Booth", "door 14 1 E 2", "open 19 3 N", "open 20 3 N",
                    "door 2 8 N 2", "door 23 8 N 2", "vent 25 8 N", "open 4 9 E", "open 4 10 E", "open 4 11 E", "open 20 9 E", "open 20 10 E", "open 20 11 E",
                    "open 5 8 N", "open 6 8 N", "open 7 8 N", "open 8 8 N", "open 9 8 N", "open 10 8 N", "open 11 8 N", "open 12 8 N", "open 13 8 N", "open 14 8 N", "open 15 8 N", "open 16 8 N", "open 17 8 N", "open 18 8 N", "open 19 8 N", "open 20 8 N",
                    "door 2 11 N 0 Suite", "door 10 11 N 0 HoloRoom", "door 6 13 E 0", "door 15 13 E 0", "door 23 11 N 0"
                },
                blocks = new[]
                {
                    // people, standing in groups with room to slip between them. ArenaBuilder fills the boxes
                    "Crowd 2.75 5.05 5.4 1.3 1.7", "Crowd 6.65 5.05 5.4 1.3 1.7", "Crowd 10.55 5.05 5.4 1.3 1.7", "Crowd 14.45 5.05 5.4 1.3 1.7", "Crowd 18.35 5.05 5.4 1.3 1.7", "Crowd 22.25 5.05 5.4 1.3 1.7",
                    "Crowd 4.70 6.425 5.4 1.3 1.7", "Crowd 8.60 6.425 5.4 1.3 1.7", "Crowd 12.50 6.425 5.4 1.3 1.7", "Crowd 16.40 6.425 5.4 1.3 1.7", "Crowd 20.30 6.425 5.4 1.3 1.7", "Crowd 24.20 6.425 5.4 1.3 1.7",
                    "Crowd 2.75 7.8 5.4 1.3 1.7", "Crowd 6.65 7.8 5.4 1.3 1.7", "Crowd 10.55 7.8 5.4 1.3 1.7", "Crowd 14.45 7.8 5.4 1.3 1.7", "Crowd 18.35 7.8 5.4 1.3 1.7", "Crowd 22.25 7.8 5.4 1.3 1.7",
                    // the stage, the screen behind it, the glass in front of it
                    "Soot 13 10.05 21 3.8 0.6", "Soot 13 11.05 21 0.2 4.4", "None 10.6 10.48 2.1 1.7 1.1 0.6", "None 14.9 10.62 1.5 0.5 1.2 0.6", "None 9.4 10.72 1 0.5 1.4 0.6",
                    "Glass 13 9 31.6 0.06 1.5", "Rosegold 13 9 31.6 0.08 0.05 1.5 air",
                    // the frame the lights hang from
                    "None 7.9 10.9 0.3 0.3 7.4", "None 18.1 10.9 0.3 0.3 7.4",
                    // the desk in the control booth
                    "None 10.5 3.2 5 0.7 0.95"
                },
                props = new[]
                {
                    "Bouquet 0.5 3.5 0", "Bouquet 5.4 3.5 0", "Sofa 0.6 1.6 90",
                    "AmpRack 6.5 3.4 -90", "AmpRack 6.5 2.9 -90", "Chair 9.6 2.7 0", "Chair 11.4 2.7 0", "FlightCase 14.2 3.3 0", "ServerRack 13.6 0.4 0", "CaseStack 6.8 0.7 0",
                    "Bar 20.5 0.86 0", "Sofa 17 3.4 180", "Sofa 25.3 2 -90", "Blooms 23.4 2.6 90", "Blooms 16.2 1.9 90", "Bouquet 25.4 3.5 0",
                    "FlightCase 0.7 9.6 0", "CaseStack 0.8 11.3 9", "FlightCase 4.2 9.5 0", "CaseStack 25.2 11.3 0", "FlightCase 21.8 11.4 0", "FlightCase 22 9.5 -8",
                    "Sofa 0.7 13.2 90", "Vanity 2.4 15.4 180", "Bouquet 0.5 15.5 0", "Bouquet 6.5 15.5 0", "Blooms 4.6 14.4 90", "Bouquet 6.5 12.5 0", "CostumeRail 5.2 15.5 0",
                    "HoloTable 9 14.4 0", "AmpRack 7.6 15.6 180", "AmpRack 8.1 15.6 180", "ServerRack 14.4 15.6 180", "ServerRack 14.9 15.6 180", "CaseLong 13 13.4 90", "FlightCase 7.8 12.6 0"
                },
                colliderless = new[] { "MixDesk 10.5 3.2 180 0" },
                cams = new[] { "0.2 4.2 60 30", "25.8 8.8 -120 30", "15.8 15.8 -135 35", "14.8 3.8 -75 20" },
                enemies = new[]
                {
                    "Escort | 15.6 10.4 200 1",
                    "Guard | 3 8.55 90 3 | 23 8.55 270 3",
                    "Merc | 24.4 4.36 270 4 | 12 4.36 180 3 | 4.4 4.36 90 4",
                    "Drone | 2.2 5.74 90 2 | 13 7.11 90 1 | 24.6 7.11 270 2",
                    "Android | 12.5 2 270 6 | 8 1.4 90 7",
                    "Guard | 24.6 10.6 270 6 | 21.6 9.8 180 4"
                },
                fuses = new[] { "0.12 10.4 90 LM", "25.88 10.2 -90 WS", "25.88 1 -90 NB" },
                noise = new[] { "Speaker 6.2 11.5 180", "Speaker 19.8 11.5 180", "Vending 15.6 3.4 180", "Vending 5.5 0.6 0", "Speaker 14.2 12.5 0" },
                platforms = new[] { "7.15 10.05 90", "18.85 10.05 90" },
                cans = new[] { "1.6 1.4", "17.6 2.4", "4.2 9.5", "2.4 15.4", "21.8 11.4", "24.4 5.6" },
                spawn = new Vector3(2.5f, 1.5f, 0)
            }
        };
    }
}
