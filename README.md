# Autodesk Vault Data OpenAPI

The [OpenAPI](https://github.com/OAI/OpenAPI-Specification) specification of the Autodesk Vault Data API, with local
fixes, and C# API clients generated from it with [Microsoft Kiota](https://learn.microsoft.com/en-us/openapi/kiota/overview).
Autodesk does not include this spec in [aps-sdk-openapi](https://github.com/autodesk-platform-services/aps-sdk-openapi).

## Contents

| Path | Contents |
| --- | --- |
| `Upstream/` | One unedited spec for each Vault release, as the Vault server returned it |
| `VaultDataApi.overlay.yml` | The local fixes, as OpenAPI Overlay actions |
| `VaultDataApi.yml` | The newest server spec with the fixes applied |
| `Generated/ApiClients/CSharp/` | The C# API client, generated from `VaultDataApi.yml` |
| `Samples/` | Samples that use the generated C# API client (ex. show a PDF from Vault in the Autodesk Viewer) |

The newest spec is from Vault 2027.2 (changelog version 2.2.0). A weekly check of the
[Vault Data API changelog](https://aps.autodesk.com/en/docs/vaultdataapi/v2/change_history/changelog/) opens an issue
for each new version.

## Documentation

- [Server Specs](https://github.com/tylerwarner33/autodesk-vault-data-openapi/blob/main/Docs/Server-Specs.md): the files, the server specs, and their version numbers.
- [Development](https://github.com/tylerwarner33/autodesk-vault-data-openapi/blob/main/Docs/Development.md): add a server spec, change a fix, build the spec, and the workflows.
- [Samples](https://github.com/tylerwarner33/autodesk-vault-data-openapi/blob/main/Samples/README.md): samples that use the generated C# API client.

## Resources

### Documentation

- [Vault Data API](https://aps.autodesk.com/en/docs/vaultdataapi/v2/reference/http/)
- [Vault Data API changelog](https://aps.autodesk.com/en/docs/vaultdataapi/v2/change_history/changelog/)
- [OpenAPI Overlay Specification 1.1.0](https://spec.openapis.org/overlay/v1.1.0.html)

### Repositories

- Autodesk: [aps-sdk-openapi](https://github.com/autodesk-platform-services/aps-sdk-openapi)

### Blogs

- [Become an early adopter of the new Vault Data APIs](https://aps.autodesk.com/blog/become-early-adopter-new-vault-data-apis)
- [OpenAPI Specs Are Here](https://aps.autodesk.com/blog/openapi-specs-are-here)
- [Using APS OpenAPI Specs with Postman](https://aps.autodesk.com/blog/using-aps-openapi-specs-postman)
- [Generate Your Own APS Clients Using OpenAPI and Microsoft Kiota](https://aps.autodesk.com/blog/generate-your-own-aps-clients-using-openapi-and-microsoft-kiota)

### Recordings

- Autodesk University: [OpenAPI Unleashed: Powering AI Agents and Low-Code Automations with Autodesk Platform Services.](https://www.autodesk.com/autodesk-university/class/OpenAPI-Unleashed-Powering-AI-Agents-and-Low-Code-Automations-with-Autodesk-Platform-Services-2025)

## License

[MIT](https://github.com/tylerwarner33/autodesk-vault-data-openapi/blob/main/LICENSE) for the overlay, scripts,
workflows, and documentation of this repository only. It does not apply to the Vault Data API specs in `Upstream/`,
which are the property of Autodesk, Inc. Autodesk and Vault are trademarks of Autodesk, Inc.
