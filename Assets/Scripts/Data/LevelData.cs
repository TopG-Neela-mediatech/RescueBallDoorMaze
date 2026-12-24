using System;
using UnityEngine;

namespace tmkoc.balldoormaze
{
    /// <summary>Which rescue plays beside the board.</summary>
    public enum RescueKind { Door, Pen, Lift, Boat, Exit, Cage }

    [Serializable] public struct TileRect { public int x0, y0, x1, y1; }
    [Serializable] public struct TilePoint { public int x, y; }
    /// <summary>A floor switch: opens gate (index, -1 = none) and starts shutter (index, -1 = none).</summary>
    [Serializable] public struct SwitchSpec { public int number, x, y, gate, shutter; }
    /// <summary>A sliding shutter: open / closed seconds, cycling from the moment its switch is pressed.</summary>
    [Serializable] public struct ShutterSpec { public int x, y; public float open, closed; }

    /// <summary>
    /// One maze (13 x 13 tiles, y down; the playable part is tiles 2-10). Written by the scene builder from Docs/Tools/levels.json,
    /// which comes from the GDD prototype "Rescue Ball.html". The board picture is baked from the same file.
    /// </summary>
    [CreateAssetMenu(fileName = "Level_New", menuName = "Rescue Ball/Level Data")]
    public class LevelData : ScriptableObject
    {
        public string title;
        [TextArea] public string objective;
        [TextArea] public string tip;
        public RescueKind rescue;
        [Tooltip("Sprite name (art library) of the friend who is stuck.")]
        public string friend;
        public Sprite board;

        [Header("Maze")]
        public TileRect[] carve;
        public TilePoint start, goal;
        public SwitchSpec[] switches;
        public TilePoint[] gates;
        public TilePoint[] holes;
        public ShutterSpec[] shutters;
    }
}
