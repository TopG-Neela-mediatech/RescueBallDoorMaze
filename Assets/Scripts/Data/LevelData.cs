using System;
using UnityEngine;

namespace tmkoc.balldoormaze
{
    [Serializable] public struct TileRect { public int x0, y0, x1, y1; }
    [Serializable] public struct TilePoint { public int x, y; }
    /// <summary>A tap button on the floor: rolling over it opens its barrier (index) and starts a moving barrier (index, -1 = none).</summary>
    [Serializable] public struct SwitchSpec { public int number, x, y, gate, shutter; }
    /// <summary>A moving barrier: open / closed seconds, cycling from the moment its switch is pressed.</summary>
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
        [Tooltip("The animated animal in the cage (a name of AnimalStage).")]
        public string friend;
        public Sprite board;
        [Tooltip("Seconds on the clock.")]
        public float timeLimit = 60f;

        [Header("Maze")]
        public TileRect[] carve;
        public TilePoint start, goal;
        public SwitchSpec[] switches;
        public TilePoint[] gates;
        public TilePoint[] holes;
        public ShutterSpec[] shutters;
    }
}
