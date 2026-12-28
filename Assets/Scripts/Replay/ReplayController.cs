using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Local analysis view and replay, available once a session has ended.
public class ReplayController : MonoBehaviour
{
    SessionManager session;
    ShootingController shooting;
    [SerializeField] LineRenderer trailPrefab;
    [SerializeField] GameObject panel;
    [SerializeField] GameObject analysisCamera;
    [SerializeField] TMP_Text shotListText, replayTimeText;
    [SerializeField] Button analysisButton, replayButton;
    [SerializeField] float travelTime = 0.3f;

    readonly List<LineRenderer> trails = new List<LineRenderer>();

    void Awake()
    {
        session = GetComponent<SessionManager>();
        shooting = GetComponent<ShootingController>();
        panel.SetActive(false);
        analysisCamera.SetActive(false);
    }

    void Update()
    {
        bool ended = session.State == SessionState.Ended;
        analysisButton.interactable = ended;
        replayButton.interactable = ended;
        if (!ended && panel.activeSelf) Close();
    }

    public void OpenAnalysis()
    {
        if (session.State != SessionState.Ended) return;
        ResetView();
        panel.SetActive(true);
        analysisCamera.SetActive(true);

        foreach (var shot in shooting.Shots) CreateTrail(shot);
        shotListText.text = string.Join("\n", shooting.Shots.Select(s =>
            $"#{s.number}   {s.time:0.00}s   {(s.score > 0 ? "Hit" : "Miss")}   {s.score} pts"));
        replayTimeText.text = "";
    }

    public void Replay()
    {
        if (session.State != SessionState.Ended) return;
        OpenAnalysis();
        StartCoroutine(PlayBack());
    }

    public void Close()
    {
        ResetView();
        panel.SetActive(false);
        analysisCamera.SetActive(false);
    }

    // Reads the recorded shots only and never changes them
    IEnumerator PlayBack()
    {
        var shots = shooting.Shots;
        for (int i = 0; i < shots.Count; i++)
        {
            trails[i].enabled = false;
            trails[i].transform.GetChild(0).gameObject.SetActive(false);
            shooting.SetMarkVisible(i, false);
        }

        // The clock follows the recorded shot times, so replay keeps the original pacing.
        float end = shots.Count > 0 ? shots[shots.Count - 1].time + travelTime : 0f;
        float clock = 0f;

        while (true)
        {
            for (int i = 0; i < shots.Count; i++)
            {
                if (clock < shots[i].time) continue;

                float progress = Mathf.Clamp01((clock - shots[i].time) / travelTime);
                trails[i].enabled = true;
                trails[i].SetPosition(1, Vector3.Lerp(shots[i].origin, shots[i].impact, progress));
                if (progress >= 1f)
                {
                    shooting.SetMarkVisible(i, true);
                    trails[i].transform.GetChild(0).gameObject.SetActive(true);
                }
            }

            replayTimeText.text = $"Replay: {Mathf.Min(clock, end):0.0}s";
            if (clock >= end) yield break;

            yield return null;
            clock += Time.deltaTime;
        }
    }

    void CreateTrail(ShotRecord shot)
    {
        var trail = Instantiate(trailPrefab);
        trail.positionCount = 2;
        trail.SetPosition(0, shot.origin);
        trail.SetPosition(1, shot.impact);
        trails.Add(trail);

        // Number each impact so it can be matched to the shot list
        var label = new GameObject("Label").AddComponent<TextMeshPro>();
        label.text = shot.number.ToString();
        label.fontSize = 1f;
        label.color = Color.magenta;
        label.alignment = TextAlignmentOptions.Center;
        label.transform.position = shot.impact + new Vector3(0f, 0.07f, -0.05f);
        label.transform.SetParent(trail.transform, true); // destroyed with its trail
    }

    void ResetView()
    {
        StopAllCoroutines();
        foreach (var trail in trails) Destroy(trail.gameObject);
        trails.Clear();
        for (int i = 0; i < shooting.Shots.Count; i++) shooting.SetMarkVisible(i, true);
    }
}