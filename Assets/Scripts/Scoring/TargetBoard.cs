using System;
using UnityEngine;

// Builds the circle target from its zone list and scores impacts against the same list,
// so what is drawn always matches what is scored.
public class TargetBoard : MonoBehaviour
{
    [Serializable]
    public struct Zone
    {
        public float radius;
        public int points;
        public Color color;
    }

    [SerializeField] Material baseMaterial; // URP Unlit

    // Ordered from the centre outwards
    [SerializeField] Zone[] zones =
    {
        new Zone { radius = 0.10f, points = 10, color = Color.yellow },
        new Zone { radius = 0.25f, points = 8,  color = Color.red },
        new Zone { radius = 0.45f, points = 6,  color = Color.blue },
        new Zone { radius = 0.70f, points = 4,  color = Color.black },
        new Zone { radius = 1.00f, points = 2,  color = Color.white },
    };

    public System.Collections.Generic.IReadOnlyList<Zone> Zones => zones;
    public Plane Surface => new Plane(-transform.forward, transform.position);

    void Awake()
    {
        // Outer discs first, each smaller one slightly nearer the camera
        for (int i = zones.Length - 1; i >= 0; i--)
        {
            var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(disc.GetComponent<Collider>());
            disc.name = $"Zone_{zones[i].points}";
            disc.transform.SetParent(transform, false);
            disc.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            float diameter = zones[i].radius * 2f;
            disc.transform.localScale = new Vector3(diameter, 0.001f, diameter);
            disc.transform.localPosition = new Vector3(0f, 0f, -0.003f * (zones.Length - i));

            var r = disc.GetComponent<Renderer>();
            r.material = baseMaterial;
            r.material.color = zones[i].color;
        }
    }

    // Score by distance from the centre in the board's local space. A point on a boundary
    // gets the higher score.
    public int ScoreAt(Vector3 worldPoint)
    {
        Vector3 local = transform.InverseTransformPoint(worldPoint);
        float distance = new Vector2(local.x, local.y).magnitude;

        foreach (var zone in zones)
            if (distance <= zone.radius) return zone.points;

        return 0; // miss
    }
}