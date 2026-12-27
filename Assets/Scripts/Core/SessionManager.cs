using System;
using UnityEngine;

// Owns the session lifecycle: state, timer and the rules for moving between states.
public enum SessionState { Ready, Running, Paused, Ended }

public class SessionManager : MonoBehaviour
{
    ShootingController shooting;
    [SerializeField] float duration = 60f;
    [SerializeField] GameObject restartConfirmPanel;

    public SessionState State { get; private set; } = SessionState.Ready;
    public float Elapsed { get; private set; }
    public string ShooterName => "Shooter 01";
    public string SessionId { get; private set; }
    public DateTime StartedAt { get; private set; }
    public bool IsConfirmingRestart => restartConfirmPanel.activeSelf;
    // Clamped so the HUD never shows a negative time.
    public float TimeLeft => Mathf.Max(0f, duration - Elapsed);
    public event Action SessionEnded;

    SessionState stateBeforeConfirm;

    void Awake()
    {
        shooting = GetComponent<ShootingController>();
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

    // One button handles both pause and resume.
    public void TogglePause()
    {
        if (State == SessionState.Running) SetState(SessionState.Paused);
        else if (State == SessionState.Paused) SetState(SessionState.Running);
    }

    // Reached from the End button, the time limit, the shot limit or UDP.
    // The state check makes sure SessionEnded fires only once per session.
    public void End()
    {
        if (State != SessionState.Running && State != SessionState.Paused) return;
        restartConfirmPanel.SetActive(false);
        SetState(SessionState.Ended);
        SessionEnded?.Invoke();
    }

    // Restarting an active session discards progress, so pause and ask first.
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

    // Single place that changes state, so shooting is only enabled while Running.
    void SetState(SessionState next)
    {
        State = next;
        shooting.CanShoot = next == SessionState.Running;
    }
}