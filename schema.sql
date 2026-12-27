CREATE DATABASE IF NOT EXISTS shooting_sim;
USE shooting_sim;

CREATE TABLE IF NOT EXISTS sessions (
                                        id            CHAR(36) PRIMARY KEY,
    shooter_name  VARCHAR(50) NOT NULL,
    ended_at      DATETIME NOT NULL,
    duration_sec  FLOAT    NOT NULL,
    shots_fired   INT      NOT NULL,
    total_score   INT      NOT NULL
    );

CREATE TABLE IF NOT EXISTS shots (
                                     session_id    CHAR(36) NOT NULL,
    shot_number   INT      NOT NULL,
    time_sec      FLOAT    NOT NULL,
    score         INT      NOT NULL,
    hit           BOOLEAN  NOT NULL,
    PRIMARY KEY (session_id, shot_number),
    FOREIGN KEY (session_id) REFERENCES sessions(id) ON DELETE CASCADE
    );