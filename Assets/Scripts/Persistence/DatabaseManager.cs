using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using MySqlConnector;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Saves session results to MySQL. Trajectories and mouse positions stay local.
public class DatabaseManager : MonoBehaviour
{
    [Serializable]
    class Config
    {
        public string server, database, user, password;
        public uint port;
    }

    // Snapshot of a finished session, kept in memory so a failed save can be retried.
    class Result
    {
        public string id, shooter;
        public DateTime endedAt;
        public float duration;
        public int total;
        public (int number, float time, int score)[] shots;
    }

    SessionManager session;
    ShootingController shooting;
    [SerializeField] TMP_Text statusText;
    [SerializeField] Button retryButton;

    Result pending;

    void Awake()
    {
        session = GetComponent<SessionManager>();
        shooting = GetComponent<ShootingController>();
        retryButton.gameObject.SetActive(false);
        statusText.text = "";
    }

    void OnEnable() => session.SessionEnded += OnSessionEnded;
    void OnDisable() => session.SessionEnded -= OnSessionEnded;

    void OnSessionEnded()
    {
        // Copy the data now so a restart cannot change what gets saved
        pending = new Result
        {
            id = session.SessionId,
            shooter = session.ShooterName,
            endedAt = DateTime.Now,
            duration = session.Elapsed,
            total = shooting.Shots.Sum(s => s.score),
            shots = shooting.Shots.Select(s => (s.number, s.time, s.score)).ToArray()
        };
        Save();
    }

    // Also used by the Retry button.
    public async void Save()
    {
        if (pending == null) return;
        var result = pending;
        retryButton.gameObject.SetActive(false);
        statusText.text = "Saving results...";

        try
        {
            // dbconfig.json sits in the project root, or next to the .exe in a build
            string path = Path.Combine(Application.dataPath, "..", "dbconfig.json");
            var config = JsonUtility.FromJson<Config>(File.ReadAllText(path));
            await Task.Run(() => Write(config, result));
            statusText.text = "Results saved";
        }
        catch (Exception e)
        {
            Debug.LogWarning($"Database save failed: {e.Message}");
            statusText.text = "Database save failed";
            retryButton.gameObject.SetActive(true);
        }
    }

    // Runs on a background thread. The transaction saves everything or nothing, and
    // INSERT IGNORE makes a retry safe if the earlier attempt did reach the database.
    static void Write(Config c, Result r)
    {
        var builder = new MySqlConnectionStringBuilder
        {
            Server = c.server, Port = c.port, Database = c.database,
            UserID = c.user, Password = c.password, ConnectionTimeout = 5, 
            SslMode = MySqlSslMode.None, AllowPublicKeyRetrieval = true
        };

        using var connection = new MySqlConnection(builder.ConnectionString);
        connection.Open();
        using var transaction = connection.BeginTransaction();

        using (var cmd = new MySqlCommand(
            "INSERT IGNORE INTO sessions (id, shooter_name, ended_at, duration_sec, shots_fired, total_score) " +
            "VALUES (@id, @shooter, @ended, @duration, @count, @total)",
            connection, transaction))
        {
            cmd.Parameters.AddWithValue("@id", r.id);
            cmd.Parameters.AddWithValue("@shooter", r.shooter);
            cmd.Parameters.AddWithValue("@ended", r.endedAt);
            cmd.Parameters.AddWithValue("@duration", r.duration);
            cmd.Parameters.AddWithValue("@count", r.shots.Length);
            cmd.Parameters.AddWithValue("@total", r.total);
            cmd.ExecuteNonQuery();
        }

        foreach (var shot in r.shots)
        {
            using var cmd = new MySqlCommand(
                "INSERT IGNORE INTO shots (session_id, shot_number, time_sec, score, hit) " +
                "VALUES (@id, @number, @time, @score, @hit)",
                connection, transaction);
            cmd.Parameters.AddWithValue("@id", r.id);
            cmd.Parameters.AddWithValue("@number", shot.number);
            cmd.Parameters.AddWithValue("@time", shot.time);
            cmd.Parameters.AddWithValue("@score", shot.score);
            cmd.Parameters.AddWithValue("@hit", shot.score > 0);
            cmd.ExecuteNonQuery();
        }

        transaction.Commit();
    }
}