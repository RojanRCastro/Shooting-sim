using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using TMPro;
using UnityEngine;

// Listens for START, PAUSE, RESUME and END on several local UDP ports.
public class UdpListener : MonoBehaviour
{
    [Serializable] class Config { public int[] ports; }

    SessionManager session;
    [SerializeField] TMP_Text messageText;
    [SerializeField] int[] defaultPorts = { 5005, 5006 };

    // Thread-safe queues pass data from the receive threads to the main thread.
    readonly ConcurrentQueue<(int port, string text)> messages = new ConcurrentQueue<(int, string)>();
    readonly ConcurrentQueue<string> errors = new ConcurrentQueue<string>();
    readonly List<UdpClient> clients = new List<UdpClient>();
    readonly List<Thread> threads = new List<Thread>();
    volatile bool running;

    void Awake()
    {
        session = GetComponent<SessionManager>();
    }

    void OnEnable()
    {
        running = true;
        foreach (int port in LoadPorts())
        {
            try
            {
                var client = new UdpClient(new IPEndPoint(IPAddress.Loopback, port));
                var thread = new Thread(() => Receive(client, port)) { IsBackground = true };
                clients.Add(client);
                threads.Add(thread);
                thread.Start();
                Debug.Log($"UDP listening on {port}");
            }
            catch (Exception e)
            {
                errors.Enqueue($"Cannot open port {port}: {e.Message}");
            }
        }
    }

    void OnDisable()
    {
        running = false;
        foreach (var client in clients) client.Close(); // unblocks Receive
        foreach (var thread in threads) thread.Join(500);
        clients.Clear();
        threads.Clear();
    }

    // udpconfig.json overrides the default ports without rebuilding.
    int[] LoadPorts()
    {
        try
        {
            string path = Path.Combine(Application.dataPath, "..", "udpconfig.json");
            if (File.Exists(path))
            {
                var config = JsonUtility.FromJson<Config>(File.ReadAllText(path));
                if (config?.ports != null && config.ports.Length > 0) return config.ports;
            }
        }
        catch (Exception e)
        {
            errors.Enqueue($"Bad udpconfig.json: {e.Message}");
        }
        return defaultPorts;
    }

    // Background thread: no Unity calls here
    void Receive(UdpClient client, int port)
    {
        var sender = new IPEndPoint(IPAddress.Any, 0);
        while (running)
        {
            try
            {
                byte[] data = client.Receive(ref sender);
                if (data.Length > 256) errors.Enqueue($"Port {port}: message too long");
                else messages.Enqueue((port, Encoding.UTF8.GetString(data).Trim()));
            }
            catch (ObjectDisposedException) { break; }
            catch (SocketException e)
            {
                if (!running) break;
                errors.Enqueue($"Port {port}: {e.Message}");
                Thread.Sleep(100);
            }
        }
    }

    // Main thread: safe to touch Unity objects
    void Update()
    {
        while (errors.TryDequeue(out var error)) Show(error);
        while (messages.TryDequeue(out var m)) Handle(m.port, m.text);
    }

    void Handle(int port, string text)
    {
        switch (text.ToUpperInvariant())
        {
            case "START":
                session.StartSession();
                break;
            case "PAUSE":
                if (session.State == SessionState.Running) session.TogglePause();
                break;
            case "RESUME":
                if (session.State == SessionState.Paused && !session.IsConfirmingRestart) session.TogglePause();
                break;
            case "END":
                session.End();
                break;
            default:
                Show($"Port {port}: unknown message '{text}'");
                return;
        }
        Show($"Port {port}: {text.ToUpperInvariant()}");
    }

    void Show(string line)
    {
        Debug.Log(line);
        messageText.text = line;
    }
}