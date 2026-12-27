using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static System.FormattableString;

// Exports the finished session as CSV and prints a tab-separated text copy.
public class ReportController : MonoBehaviour
{
    [SerializeField] Button exportButton, printButton;
    [SerializeField] TMP_Text statusText;

    SessionManager session;
    ShootingController shooting;
    TargetBoard target;

    void Awake()
    {
        session = GetComponent<SessionManager>();
        shooting = GetComponent<ShootingController>();
        target = FindAnyObjectByType<TargetBoard>();
    }

    void Update()
    {
        bool ended = session.State == SessionState.Ended;
        exportButton.interactable = ended;
        printButton.interactable = ended;
        if (!ended) statusText.text = "";
    }

    public void ExportCsv()
    {
        if (session.State != SessionState.Ended) return;
        try
        {
            statusText.text = "Exported: " + Save("csv", Build(','));
        }
        catch (Exception e)
        {
            statusText.text = "Export failed: " + e.Message;
        }
    }

    public void Print()
    {
        if (session.State != SessionState.Ended) return;
        try
        {
            string path = Save("txt", Build('\t'));
            Process.Start("notepad.exe", $"/p \"{path}\""); // default printer
            statusText.text = "Sent to printer";
        }
        catch (Exception e)
        {
            statusText.text = "Print failed: " + e.Message;
        }
    }

    string Save(string extension, string content)
    {
        string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Reports"));
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, $"session_{session.SessionId}.{extension}");
        File.WriteAllText(path, content, Encoding.UTF8);
        return path;
    }

    // One builder for both outputs, so the CSV and printout cannot disagree.
    // Numbers use invariant formatting so decimals do not clash with the CSV separator.
    string Build(char sep)
    {
        var shots = shooting.Shots;
        var text = new StringBuilder();
        void Row(params string[] cells) => text.AppendLine(string.Join(sep.ToString(), cells));

        string status = shots.Count >= shooting.MaxShots ? "Shot limit reached"
                      : session.TimeLeft <= 0f ? "Time expired"
                      : "Ended by shooter";

        Row("SHOOTING SESSION REPORT");
        Row("Shooter", session.ShooterName);
        Row("Session ID", session.SessionId);
        Row("Date", Invariant($"{session.StartedAt:yyyy-MM-dd HH:mm:ss}"));
        Row("Duration (s)", Invariant($"{session.Elapsed:0.00}"));
        Row("Status", status);
        Row("Scenario", "Single circle target, 60 s, 10 shots");
        Row("Target zones",
            string.Join("; ", target.Zones.Select(z => Invariant($"r {z.radius:0.00} m = {z.points} pts"))));
        Row("Total score", shots.Sum(s => s.score).ToString());
        Row("Shot count", shots.Count.ToString());
        Row("");

        Row("Shot", "Time (s)", "X (m)", "Y (m)", "Result", "Points");
        foreach (var s in shots)
        {
            Vector3 p = target.transform.InverseTransformPoint(s.impact);
            Row(s.number.ToString(), Invariant($"{s.time:0.00}"),
                Invariant($"{p.x:0.000}"), Invariant($"{p.y:0.000}"),
                s.score > 0 ? "Hit" : "Miss", s.score.ToString());
        }

        Row("");
        Row("ANALYSIS");
        if (shots.Count == 0)
        {
            Row("No shots fired");
            return text.ToString();
        }

        int hits = shots.Count(s => s.score > 0);
        float distance = shots.Average(s =>
            ((Vector2)target.transform.InverseTransformPoint(s.impact)).magnitude);

        Row("Hits", hits.ToString());
        Row("Misses", (shots.Count - hits).ToString());
        Row("Accuracy (%)", Invariant($"{100f * hits / shots.Count:0.0}"));
        Row("Average points", Invariant($"{shots.Average(s => s.score):0.00}"));
        Row("Best shot (pts)", shots.Max(s => s.score).ToString());
        Row("Mean distance from centre (m)", Invariant($"{distance:0.000}"));
        return text.ToString();
    }
}