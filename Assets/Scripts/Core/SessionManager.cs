using System;
using UnityEngine;

public enum SessionState { Ready, Running, Paused, Ended }

public class SessionManager : MonoBehaviour
{
    [SerializeField] ShootingController shooting;
    [SerializeField] float duration = 60f;
    [SerializeField] GameObject restartConfirmPanel;

    public SessionState State { get; private set; } = SessionState.Ready;
    public float Elapsed { get; private set; }
    public string ShooterName => "Shooter 01";
    public string SessionId { get; private set; }
    public DateTime StartedAt { get; private set; }
    public bool IsConfirmingRestart => restartConfirmPanel.activeSelf;
    public float TimeLeft => Mathf.Max(0f, duration - Elapsed);
    public event Action SessionEnded;

    SessionState stateBeforeConfirm;

    void Awake()
    {
        restartConfirmPanel.SetActive(false);
        SetState(SessionState.Ready);
    }

    void OnEnable() => shooting.ShotFired += OnShotFired;
    void OnDisable() => shooting.ShotFired -= OnShotFired;

    void Update()
    {
        if (State != SessionState.Running) return;

        Elapsed = Mathf.Min(Elapsed + Time.deltaTime, duration);
        shooting.SessionTime = Elapsed;
        if (Elapsed >= duration) End();
    }

    // Button handlers
    public void StartSession()
    {
        if (State != SessionState.Ready) return;
        SessionId = Guid.NewGuid().ToString();
        StartedAt = DateTime.Now;
        SetState(SessionState.Running);
    }

    public void TogglePause()
    {
        if (State == SessionState.Running) SetState(SessionState.Paused);
        else if (State == SessionState.Paused) SetState(SessionState.Running);
    }

    public void End()
    {
        if (State != SessionState.Running && State != SessionState.Paused) return;
        restartConfirmPanel.SetActive(false);
        SetState(SessionState.Ended);
        SessionEnded?.Invoke();
    }

    public void RequestRestart()
    {
        if (State == SessionState.Ready || State == SessionState.Ended)
        {
            ConfirmRestart();
            return;
        }
        if (restartConfirmPanel.activeSelf) return;

        stateBeforeConfirm = State;
        SetState(SessionState.Paused);
        restartConfirmPanel.SetActive(true);
    }

    public void ConfirmRestart()
    {
        restartConfirmPanel.SetActive(false);
        shooting.ResetShots();
        Elapsed = 0f;
        shooting.SessionTime = 0f;
        SetState(SessionState.Ready);
    }

    public void CancelRestart()
    {
        restartConfirmPanel.SetActive(false);
        SetState(stateBeforeConfirm);
    }

    void OnShotFired(ShotRecord shot)
    {
        if (shooting.Shots.Count >= shooting.MaxShots) End();
    }

    void SetState(SessionState next)
    {
        State = next;
        shooting.CanShoot = next == SessionState.Running;
    }
}