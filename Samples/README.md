# Samples

Samples that use the Kiota-generated C# client in `Generated/ApiClients/CSharp/`. Each sample builds against the
newest generated client, so a sample shows how the current client works.

| Sample | Contents |
| --- | --- |
| [ViewerIntegration](ViewerIntegration/README.md) | Show a PDF from Vault in the Autodesk Viewer, through a proxy endpoint. A working version of the [Integrate Autodesk Viewer with Vault](https://aps.autodesk.com/en/docs/vaultdataapi/v2/tutorials/viewer-integration/) tutorial. |

## Requirements

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).
- A Vault server (2025.2 or newer) with the Vault Data API, or a Vault Gateway.
- A Vault user name and password, or an access token.

## Projects

| Path | Contents |
| --- | --- |
| `VaultDataApi.Samples.slnx` | The solution with all of the samples |
| `VaultDataApi.Client/` | Compiles the generated client, and registers it for dependency injection with Vault authentication |
| `ViewerIntegration/` | The viewer integration sample (ASP.NET Core) |

Build all of the samples:

```powershell
dotnet build Samples/VaultDataApi.Samples.slnx
```

## Connect to Vault

`VaultDataApi.Client` reads the `Vault` configuration section. Set `ServerUrl`, and set one of these:

- `VaultName`, `UserName`, and `Password`. The client signs in one time with `POST /sessions` and keeps the session
  token.
- `AccessToken`. A Vault session token (`V:...`), or a three-legged APS token of a user with an Autodesk ID that maps to
  a Vault user. The `Bearer` prefix is optional.

Do not write a password or a token in `appsettings.json`. Use [user secrets](https://learn.microsoft.com/en-us/aspnet/core/security/app-secrets):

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

You can also use environment variables (ex. `Vault__ServerUrl`).

### Use the Client in Your Code

```csharp
builder.Services.AddVaultApiClient(builder.Configuration.GetSection(VaultOptions.SectionName));
```

Then inject `VaultApiClient`:

```csharp
VaultCollection? vaults = await vaultApiClient.Vaults.GetAsync();
```

Two settings in `VaultDataApi.Client` are necessary for the generated client:

- **Set the base URL before you create the client.** The spec has a relative server URL
  (`/AutodeskDM/Services/api/vault/v2`). If `BaseUrl` is empty, the `VaultApiClient` constructor sets it to that
  relative URL, and each request fails.
- **Use a custom authentication provider.** The Kiota `BaseBearerTokenAuthenticationProvider` refuses URLs that do not
  use HTTPS, and many on-premises Vault servers use HTTP. `VaultAuthenticationProvider` adds
  `Authorization: Bearer {token}` to each request.

### Read Included Folders and Property Definitions

A collection response can include folders and property definitions in maps that use the resource ID as the key (ex.
`included.folder`). A search result then has only `parentFolderId`, and its folder is in that map.

The spec is correct (`additionalProperties: $ref Folder`), but Kiota does not generate dictionaries from
`additionalProperties`. It puts each entry in `AdditionalData` as an `UntypedObject`. `GetIncludedAsync` changes these
entries into the generated models:

```csharp
IReadOnlyDictionary<string, Folder> folders = await (fileVersions?.Included?.Folder)
	.GetIncludedAsync(Folder.CreateFromDiscriminatorValue);
```

It works for each `included` map, because each generated map class is an `IAdditionalDataHolder`.
