# VaultDataApi.Client

Compiles the Kiota-generated client in `Generated/ApiClients/CSharp/`, and adds what each sample needs to use it.

| File | Contents |
| --- | --- |
| `VaultDataApi.Client.csproj` | Compiles `Generated/ApiClients/CSharp/**/*.cs`, with the Kiota packages |
| `ServiceCollectionExtensions.cs` | `AddVaultApiClient`: registers a singleton `VaultApiClient` |
| `VaultOptions.cs` | The `Vault` configuration section |
| `VaultAccessTokenProvider.cs` | Signs in with `POST /sessions` and keeps the session token, or uses a configured access token |
| `VaultAuthenticationProvider.cs` | Adds `Authorization: Bearer {token}` to each request |
| `VaultSessionRefreshHandler.cs` | After a `401` (ex. the Vault session ended), signs in again and sends the request one more time |
| `IncludedResourceExtensions.cs` | `GetIncludedAsync`: reads the `included` maps of a response as typed models |

## Use the Client

```csharp
builder.Services.AddVaultApiClient(builder.Configuration.GetSection(VaultOptions.SectionName));
```

Then inject `VaultApiClient`:

```csharp
VaultCollection? vaults = await vaultApiClient.Vaults.GetAsync();
```

## Necessary Client Settings

- **Set the base URL before you create the client.** The spec has a relative server URL
  (`/AutodeskDM/Services/api/vault/v2`). If `BaseUrl` is empty, the `VaultApiClient` constructor sets it to that
  relative URL, and each request fails.
- **Use a custom authentication provider.** The Kiota `BaseBearerTokenAuthenticationProvider` refuses URLs that do not
  use HTTPS, and many on-premises Vault servers use HTTP.

## Read Included Folders and Property Definitions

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
