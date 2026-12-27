using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class HudController : MonoBehaviour
{
    [SerializeField] SessionManager session;
    [SerializeField] ShootingController shooting;

    [SerializeField] TMP_Text stateText, timeText, shotsText, scoreText, lastShotText;
    [SerializeField] Button startButton, pauseButton, endButton;
    [SerializeField] TMP_Text pauseButtonLabel;

    void Update()
    {
        var state = session.State;
        var shots = shooting.Shots;
        bool active = state == SessionState.Running || state == SessionState.Paused;

        stateText.text = state.ToString();
        timeText.text = $"Time: {session.TimeLeft:0.0}";
        shotsText.text = $"Shots: {shooting.MaxShots - shots.Count}/{shooting.MaxShots}";
        scoreText.text = $"Score: {shots.Sum(s => s.score)}";
        lastShotText.text = shots.Count > 0 ? $"Last: {shots[shots.Count - 1].score}" : "Last: -";

        startButton.interactable = state == SessionState.Ready;
        pauseButton.interactable = active;
        endButton.interactable = active;
        pauseButtonLabel.text = state == SessionState.Paused ? "Resume" : "Pause";
    }
}