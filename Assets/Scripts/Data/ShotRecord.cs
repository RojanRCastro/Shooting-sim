using System;
using UnityEngine;

[Serializable]
public class ShotRecord
{
    public int number;
    public float time;       // seconds
    public Vector2 mouse;    // screen position
    public Vector3 origin;   // muzzle
    public Vector3 impact;   // point on target plane
    public int score;
}
