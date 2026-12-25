# Symphonia on Windows

Open Git Bash in this folder and run `dotnet run`. Ctrl+C stops the API.
The MySQL84 Windows service starts automatically and stays running.
For a schema change, stop the API and run `dotnet run -- --migrate`.
This invokes the project's SQL runner. Normal API startup never applies SQL files.

In Unity, select the object with MainMenuManager and set **Server Environment**
before entering Play Mode. Development uses https://localhost:7084 and an independent
`symphonia_dev` database. Staging uses https://192.168.0.245:7084 on Ubuntu.
Create a separate local account. Stop Play Mode before switching environments.

## Configuration

MySQL listens on 127.0.0.1:3306. Its programs are in Program Files and its data
and my.ini are in ProgramData under MySQL/MySQL Server 8.4. Use MySQL Workbench
with Standard TCP/IP, 127.0.0.1, port 3306 and schema symphonia_dev.
The development credentials live in .NET User Secrets under ConnectionStrings:DefaultConnection,
ConnectionStrings:Migrations and Jwt:Key. Keep them outside Git.

Unity pins the two certificates separately in ProfileMenuUI.cs. Renewing a certificate
requires updating the corresponding SHA-256 fingerprint. No Windows trust changes are needed for Unity.

## SQL changes

Keep applied SQL files unchanged. Add the next file under SQL, starting with
`002_create_profiles.sql` for example. Use plain MySQL statements without CLI
commands such as DELIMITER. Never put test data in migrations.
The runner checks filenames and checksums and records each version in schema_migrations.
MySQL schema changes may commit even on failure. Inspect any unfinished version
and the actual schema before repairing its history or retrying.

On a future Ubuntu deployment, back up the database and review SHOW CREATE TABLE users
against 001 first. Build the updated image with SQL included. Supply a separate,
database-scoped ConnectionStrings__Migrations secret to the one-off migration container.
For an existing matching users table without history, run the image with
`--baseline-users` once to record 001. Then use `--migrate` to apply pending files.
Fresh databases only need `--migrate`. Normal API startup never changes the schema.
Deploy compatible schema additions before the API that uses them.


## Lifetime statistics

Stop the old API and Unity Play Mode before upgrading. Back up the target database,
apply 003 with the migration runner, then start the new API before playing again.
Avoid mixing old clients or servers during the upgrade. Scores uploaded without
device counters after migration cannot reliably be distinguished from retries.

Migration 003 seeds one user_song_statistics row per player and song from retained
scores. Earlier discarded plays cannot be recovered. Unity sends pre-upgrade
records separately on first sync. Legacy UUIDs prevent counting restored scores
again even after they leave the top ten.

Each local player-song file owns a random deviceId for its cumulative counters.
Keep that file on one device. Cloning it across machines or restoring stale copies
can cause new plays to be treated as retries. Reinstallation creates a new stream.
The server stores the latest checkpoint per stream in the song row. Row size grows
with distinct installations and legacy IDs, not with repeated normal plays.

POST /api/scores/sync commits the score merge and counter deltas together.
GET /api/users/me returns synchronized statistics, or null before the first play.
Reopen account details after offline sync to refresh the displayed numbers.
The server calculates retained scores from judgments. Aggregate counters are
client-reported and are unsuitable for competitive ranking without validation.
