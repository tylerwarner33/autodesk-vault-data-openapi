# Snippets

Short code to copy for the Vault Data API with the Kiota-generated C# client. Each file shows one task.

| Snippet | Minimum Vault | Full sample |
| --- | --- | --- |
| [Show a PDF in the Autodesk Viewer](Show-PDF-In-Viewer.md) | 2025.2 | [ViewerIntegration](../ViewerIntegration/README.md) |
| [Read the Folder of a Search Result](Read-Search-Result-Folders.md) | 2025.2 | [ViewerIntegration](../ViewerIntegration/README.md) |

## Snippets and Samples

| | Snippets | Samples |
| --- | --- | --- |
| Purpose | The smallest code for one task, with the reason for each line | A full application that runs that code against a Vault server |
| Contents | Only the code for the task | UI, error handling, configuration, and sign-in |
| Checked by CI | No: Markdown only | Yes: the Build Samples workflow compiles them on each pull request |
| Use them to | Read, copy code into your application, or write about a task | Run, debug, or make sure that a snippet works |

CI does not compile the snippets. So each snippet names the sample file that it comes from. When you change that file,
update the snippet also.

All C# snippets use a `VaultApiClient` from [VaultDataApi.Client](../VaultDataApi.Client/README.md):

```csharp
builder.Services.AddVaultApiClient(builder.Configuration.GetSection(VaultOptions.SectionName));
```
