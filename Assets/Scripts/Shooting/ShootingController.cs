using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class ShootingController : MonoBehaviour
{
    [SerializeField] Camera cam;
    [SerializeField] Transform muzzle;
    [SerializeField] TargetBoard target;
    [SerializeField] GameObject bulletMarkPrefab;
    [SerializeField] int maxShots = 10;

    readonly List<ShotRecord> shots = new List<ShotRecord>();
    readonly List<GameObject> marks = new List<GameObject>();

    public IReadOnlyList<ShotRecord> Shots => shots;
    public int MaxShots => maxShots;
    public bool CanShoot { get; set; }
    public float SessionTime { get; set; }
    public event Action<ShotRecord> ShotFired;

    void Update()
    {
        var mouse = Mouse.current;
        if (mouse == null || !mouse.leftButton.wasPressedThisFrame) return;
        if (!CanShoot || shots.Count >= maxShots) return;
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;

        Vector2 screen = mouse.position.ReadValue();
        Ray ray = cam.ScreenPointToRay(screen);
        if (!target.Surface.Raycast(ray, out float enter)) return;

        Vector3 impact = ray.GetPoint(enter);
        var shot = new ShotRecord
        {
            number = shots.Count + 1,
            time = SessionTime,
            mouse = screen,
            origin = muzzle.position,
            impact = impact,
            score = target.ScoreAt(impact)
        };
        shots.Add(shot);

        Vector3 markPos = impact - target.transform.forward * 0.03f;
        marks.Add(Instantiate(bulletMarkPrefab, markPos, target.transform.rotation));

        ShotFired?.Invoke(shot);
    }

    public void ResetShots()
    {
        foreach (var mark in marks) Destroy(mark);
        marks.Clear();
        shots.Clear();
    }
    
    public void SetMarkVisible(int index, bool visible) => marks[index].SetActive(visible);
}