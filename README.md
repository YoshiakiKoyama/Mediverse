# Symphonia

Symphonia is a piano rhythm game with MIDI import, local play, and account-based score synchronization.

| Folder | Contents |
| --- | --- |
| [Symphonia](Symphonia/) | Unity game. Open this folder in Unity Hub using the [project editor version](Symphonia/ProjectSettings/ProjectVersion.txt). |
| [Symphonia.Backend](Symphonia.Backend/) | ASP.NET Core API, .NET 10, EF Core and MySQL 8.4. |
| [Symphonia.Website](Symphonia.Website/) | Reserved for the [planned website](WEBSITE_REQUIREMENTS.txt). |

## Local development

Open the game in Unity and start from `Assets/Scenes/StartupScene.unity`. Guest play works without the API.

For accounts and score sync, follow the [backend setup notes](Symphonia.Backend/DEVELOPMENT.md).
Configure the local database connections and JWT signing key in .NET User Secrets.
Review the SQL migrations before applying them. Start the configured API from Git Bash with

```bash
cd Symphonia.Backend
dotnet run
```

Unity checks the HTTPS certificate fingerprint configured in
[ApiClient.cs](Symphonia/Assets/Scripts/Networking/ApiClient.cs). A new development machine
needs its own matching local certificate configuration. Keep private keys and database backups outside Git.
