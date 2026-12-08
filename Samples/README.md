# Samples

Samples that use the C# API client that Kiota generates from this repository's spec (`VaultDataApi.yml`, the newest
server spec with the overlay applied).

- [Snippets](Snippets/README.md): short code to copy, one file for each task.
- The sample folders: full applications that run each snippet against a Vault server.

## Folder Layout

```text
Samples/
  README.md                     This file
  Snippets/                     Short code to copy, one file for each task
  VaultDataApi.Samples.slnx     All of the sample projects
  Directory.Build.props         Settings for all projects (net10.0, nullable)
  VaultDataApi.Client/          The generated client, with Vault sign-in and DI registration
  ViewerIntegration/            Sample: show a Vault PDF in the Autodesk Viewer
```

## Samples

| Sample | Minimum Vault | Contents |
| --- | --- | --- |
| [ViewerIntegration](ViewerIntegration/README.md) | 2025.2 | Show a PDF from Vault in the Autodesk Viewer through a proxy endpoint. A working version of the [viewer integration tutorial](https://aps.autodesk.com/en/docs/vaultdataapi/v2/tutorials/viewer-integration/). |

No Vault release removes an operation, so a sample works on its minimum release and each newer release.

## How the Samples Use the Generated Client

The samples do not use a NuGet package or a copy of the client. `VaultDataApi.Client.csproj` compiles the generated
files directly:

```xml
<Compile Include="..\..\Generated\ApiClients\CSharp\**\*.cs" LinkBase="Generated" />
```

So each build uses the client that is in `Generated/ApiClients/CSharp/`. Each sample references
`VaultDataApi.Client` with a `ProjectReference`. For the sign-in, the DI registration, and the necessary client
settings, see [VaultDataApi.Client](VaultDataApi.Client/README.md).

The Build Samples workflow generates the client from `VaultDataApi.yml` on each pull request, then builds the samples.
A spec change that breaks a sample fails on its pull request.

## Requirements

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).
- A Vault server with the Vault Data API (see Minimum Vault), or a Vault Gateway.
- A Vault user name and password, or an access token.

## Connect to Vault

Set the `Vault` configuration section with [user secrets](https://learn.microsoft.com/en-us/aspnet/core/security/app-secrets)
or environment variables (ex. `Vault__ServerUrl`). Do not write a password or a token in `appsettings.json`.

| Setting | Value |
| --- | --- |
| `ServerUrl` | The Vault server address, with no path (ex. `http://vaultserver`) |
| `VaultName`, `UserName`, `Password` | Sign in one time with `POST /sessions` |
| `AccessToken` | Or use a Vault session token (`V:...`) or a three-legged APS token. The `Bearer` prefix is optional. |

Run each command from the repository root:

```powershell
dotnet user-secrets --project Samples/ViewerIntegration set "Vault:ServerUrl" "http://vaultserver"
```

```powershell
dotnet user-secrets --project Samples/ViewerIntegration set "Vault:VaultName" "Vault"
```

```powershell
dotnet user-secrets --project Samples/ViewerIntegration set "Vault:UserName" "administrator"
```

```powershell
dotnet user-secrets --project Samples/ViewerIntegration set "Vault:Password" "your-password"
```

## Build and Run

```powershell
dotnet build Samples/VaultDataApi.Samples.slnx
```

```powershell
dotnet run --project Samples/ViewerIntegration
```
