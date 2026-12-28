# Shooting Simulation

A small 3D shooting simulation: one shooter ("Shooter 01"), one circle target, 60 seconds and 10 shots per session. Built with Unity 6.7 LTS (URP) for Windows.

## Setup

1. **Database.** Install MySQL Server, run `schema.sql`, then create a user:
   ```sql
   CREATE USER 'shooting_app'@'localhost' IDENTIFIED BY 'your_password';
   GRANT SELECT, INSERT ON shooting_sim.* TO 'shooting_app'@'localhost';
   ```
2. **Config.** Copy `dbconfig.example.json` to `dbconfig.json` and set the password. Place it next to the `.exe` (build) or in the project root (editor).
3. **Run** the `.exe`, or open `Assets/Scenes/ShootingSim.unity` and press Play.

The project uses MySqlConnector, installed through NuGetForUnity. The game still runs without a database and reports the failed save.

## Running a session

| Control | Effect |
|---|---|
| Start | Begins the session |
| Mouse | Aims the gun; left click fires |
| Pause / Resume | Stops or continues timing and firing |
| End | Finishes the session and keeps the results |
| Restart | Clears the session; asks first if one is active |

A session also ends after 60 seconds or 10 shots.

## Scoring

| Distance from centre (m) | Points |
|---|---|
| up to 0.10 | 10 |
| up to 0.25 | 8 |
| up to 0.45 | 6 |
| up to 0.70 | 4 |
| up to 1.00 | 2 |
| over 1.00 | 0 (miss) |

A shot exactly on a boundary gets the higher score.

## Analysis and replay

After a session ends, **Analysis** shows numbered impacts, trajectories and a shot list. **Replay** plays the shots back with their original timing and can be repeated.

Each shot stores its order, time, mouse position, muzzle position, impact point and score. A score of 0 is a miss. The trail is a straight line from the stored muzzle position to the stored impact point (no ballistics).

## MySQL

Results are saved automatically when a session ends: session ID, shooter, date, duration, shot count, total score, and per-shot order, time, hit/miss and points. Trajectories and mouse positions stay local. **Retry Save** repeats a failed save.

## UDP listener

Listens on `127.0.0.1`, ports 5005 and 5006. To change them, add `udpconfig.json` next to the `.exe`: `{"ports":[6000,6001]}`.

Messages are plain UTF-8 text: `START`, `PAUSE`, `RESUME` or `END` (not case-sensitive).

```powershell
.\send-udp.ps1 START 5005
.\send-udp.ps1 PAUSE 5006
```

The listener starts and stops with the game. Each port has its own background thread, and messages are queued for the main thread. Unknown or oversized messages and socket errors are reported without stopping the game.

## Report

After a session ends, **Export** writes a CSV to the `Reports` folder. **Print** sends a text copy to the Windows default printer through Notepad.

## Code structure (`Assets/Scripts`)

| Script | Role |
|---|---|
| SessionManager | State, timer and controls |
| ShootingController, AimController | Mouse aiming, firing and shot records |
| TargetBoard | Target zones, hit detection and scoring |
| ShotRecord | Data for one shot |
| ReplayController | Analysis and replay |
| DatabaseManager | MySQL saving |
| UdpListener | UDP input |
| ReportController | Export and print |
| HudController | On-screen status |

## Known limitations

- Only the latest session can be reviewed. Restarting or closing the game clears its local replay data.
