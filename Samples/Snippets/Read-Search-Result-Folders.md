# Read the Folder of a Search Result

Minimum Vault: 2025.2. Full sample: [ViewerIntegration](../ViewerIntegration/README.md).

A search result has only `parentFolderId`. The folder is in the `included.folder` map of the response.

From [VaultEndpoints.cs](../ViewerIntegration/VaultEndpoints.cs):

```csharp
FileVersionResults? fileVersions = await vaultApiClient
	.Vaults[vaultId]
	.FileVersions
	.GetAsync(configuration => configuration.QueryParameters.Q = "pdf");

IReadOnlyDictionary<string, Folder> folders = await (fileVersions?.Included?.Folder)
	.GetIncludedAsync(Folder.CreateFromDiscriminatorValue);
```

`GetIncludedAsync` is in [VaultDataApi.Client](../VaultDataApi.Client/README.md#read-included-folders-and-property-definitions).
Kiota does not generate dictionaries from `additionalProperties`, so the map entries are untyped without it.
