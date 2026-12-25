using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using MySql.Data.MySqlClient;

namespace Symphonia.Backend.Data;

/// <summary>Applies numbered MySQL scripts in order and refuses edits to applied scripts.</summary>
internal static class SchemaMigrations
{
    public static void Run(string connectionString, bool baseline)
    {
        var files = Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "SQL"), "*.sql")
            .OrderBy(Path.GetFileName, StringComparer.Ordinal).ToArray();
        if (files.Length == 0) throw new InvalidOperationException("Missing SQL scripts.");
        using var db = new MySqlConnection(connectionString);
        db.Open();
        Console.WriteLine($"Database: {db.DataSource}/{db.Database}");
        object? Scalar(string sql) => new MySqlCommand(sql, db).ExecuteScalar();
        if (Convert.ToInt32(Scalar("SELECT GET_LOCK('symphonia_schema', 5)")) != 1)
            throw new InvalidOperationException("Another migration is running.");
        try
        {
            Scalar("""
                CREATE TABLE IF NOT EXISTS schema_migrations (
                    version INT PRIMARY KEY, filename VARCHAR(255) NOT NULL,
                    checksum CHAR(64) NOT NULL, applied_at DATETIME NULL
                )
                """);
            var applied = new List<(string File, string Hash)>();
            using (var reader = new MySqlCommand(
                "SELECT filename, checksum, applied_at FROM schema_migrations ORDER BY version", db).ExecuteReader())
            {
                while (reader.Read())
                {
                    if (reader.IsDBNull(2))
                        throw new InvalidOperationException($"Inspect unfinished migration {reader.GetString(0)} before retrying.");
                    applied.Add((reader.GetString(0), reader.GetString(1)));
                }
            }
            if (applied.Count > files.Length || (baseline && applied.Count != 0))
                throw new InvalidOperationException("Check migration history before continuing.");
            if (!baseline && applied.Count == 0 && Convert.ToInt32(Scalar(
                "SELECT COUNT(*) FROM information_schema.tables WHERE table_schema=DATABASE() AND table_name='users'")) > 0)
                throw new InvalidOperationException("Existing users table found. Review it against 001 before using --baseline-users.");

            for (var i = 0; i < files.Length; i++)
            {
                var name = Path.GetFileName(files[i]);
                if (!Regex.IsMatch(name, $@"^{i + 1:D3}_[a-z0-9_]+\.sql$"))
                    throw new InvalidOperationException($"Unexpected migration filename: {name}");
                var sql = File.ReadAllText(files[i]).ReplaceLineEndings("\n");
                var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(sql)));
                if (i < applied.Count)
                {
                    if (applied[i] != (name, hash))
                        throw new InvalidOperationException($"Applied migration changed: {name}");
                    continue;
                }
                if (baseline)
                {
                    if (name != "001_create_users.sql" || Convert.ToInt32(Scalar("""
                        SELECT COUNT(*) FROM information_schema.columns
                        WHERE table_schema=DATABASE() AND table_name='users' AND (
                            (column_name='id' AND column_type='binary(16)' AND column_key='PRI') OR
                            (column_name='username' AND column_type='varchar(32)' AND column_key='UNI') OR
                            (column_name='email' AND column_type='varchar(255)' AND column_key='UNI') OR
                            (column_name='password_hash' AND column_type='varchar(255)') OR
                            (column_name='created_at' AND data_type='datetime' AND column_default='CURRENT_TIMESTAMP') OR
                            (column_name='last_login_at' AND data_type='datetime' AND is_nullable='YES'))
                        """)) != 6)
                        throw new InvalidOperationException("Existing users schema does not match 001.");
                }
                // MySQL DDL can commit independently. An interrupted script must be inspected.
                using var record = new MySqlCommand(
                    "INSERT INTO schema_migrations(version,filename,checksum) VALUES(@v,@file,@hash)", db);
                record.Parameters.AddWithValue("@v", i + 1);
                record.Parameters.AddWithValue("@file", name);
                record.Parameters.AddWithValue("@hash", hash);
                record.ExecuteNonQuery();
                if (!baseline) new MySqlCommand(sql, db).ExecuteNonQuery();
                Scalar($"UPDATE schema_migrations SET applied_at=UTC_TIMESTAMP() WHERE version={i + 1}");
                Console.WriteLine($"{(baseline ? "Recorded existing" : "Applied")} {name}");
                if (baseline) return;
            }
        }
        finally { Scalar("SELECT RELEASE_LOCK('symphonia_schema')"); }
    }
}
