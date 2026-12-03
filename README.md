# aps-vault-data-openapi

This repo is used for updating the Autodesk Vault Data API OpenAPI specification since it is not currently included in the [aps-sdk-openapi](https://github.com/autodesk-platform-services/aps-sdk-openapi) repo. The versioning from the [Vault Data API OpenAPI specification endpoint](https://aps.autodesk.com/en/docs/vaultdataapi/v2/reference/http/getapispec-GET/) will remain to know if it is synced. A text comparison can be used to know what has been updated.

## What is OpenAPI?

From the [OpenAPI Specification](https://github.com/OAI/OpenAPI-Specification):

> The OpenAPI Specification (OAS) defines a standard, programming language-agnostic interface description for HTTP APIs, which allows both humans and computers to discover and understand the capabilities of a service without requiring access to source code, additional documentation, or inspection of network traffic. When properly defined via OpenAPI, a consumer can understand and interact with the remote service with a minimal amount of implementation logic. Similar to what interface descriptions have done for lower-level programming, the OpenAPI Specification removes guesswork in calling a service.

## Server Spec and Local Fixes

The Autodesk spec and the local fixes are kept in different files:

| File | Contents | Edit by hand |
| --- | --- | --- |
| `Upstream/VaultDataApi.<year>.<update>.yml` | One spec for each Vault release, exactly as the Vault server returned it. Keep the older files for reference. | No. Add a new file for a new release. |
| `VaultDataApi.overlay.yml` | The local fixes, as [OpenAPI Overlay](https://spec.openapis.org/overlay/v1.1.0.html) actions. Each action has a target and a description that tells why. | Yes |
| `VaultDataApi.yml` | The newest server spec with the overlay applied. Kiota generates the API clients from this file. | No. Build it. |

### Server Specs

| File | Vault release | `info.version` | Changelog version |
| --- | --- | --- | --- |
| `Upstream/VaultDataApi.2025.2.yml` | 2025.2 | 2.0.16 | 2.0.16 |
| `Upstream/VaultDataApi.2027.1.yml` | 2027.1 | 2.0.17 | 2.1.0 |

Name a base release with `.0` (ex. `VaultDataApi.2028.0.yml`), so that it sorts before its updates. The newest release is the file with the highest name. The [changelog](https://aps.autodesk.com/en/docs/vaultdataapi/v2/change_history/changelog/) version and the `info.version` are different numbers (ex. changelog 2.1.0 is `info.version` 2.0.17).

To compare two releases:

```powershell
git diff --no-index --ignore-cr-at-eol Upstream/VaultDataApi.<older>.yml Upstream/VaultDataApi.<newer>.yml
```

### Add a Server Spec or Change a Fix

1. Get the spec from `{VaultServerAddress}/AutodeskDM/Services/api/vault/v2/openapi-spec.yml`. Save the raw response to a file (ex. Postman "Save response to file"). Do not copy it from the response pane.
2. Save it as `Upstream/VaultDataApi.<year>.<update>.yml` without edits, and add a row to the table above. Git stores the files in `Upstream/` byte-for-byte (see `.gitattributes`), so a new download can be compared with `cmp`.
3. Build `VaultDataApi.yml` from the newest server spec (needs Node.js):

```powershell
npx openapi-format@1.34.0 Upstream/VaultDataApi.2027.1.yml --overlayFile VaultDataApi.overlay.yml --output VaultDataApi.yml --no-sort
```

The Check Spec Overlay workflow runs on each pull request that changes one of these files. It fails if an overlay target is not in the newest server spec (ex. Autodesk moved or fixed that part), or if `VaultDataApi.yml` is not the built spec.

## Automated API Client Generation

This repository includes an automated GitHub Actions workflow that generates API clients using [Microsoft Kiota](https://learn.microsoft.com/en-us/openapi/kiota/overview) whenever the OpenAPI specification (`VaultDataApi.yml`) is updated via a pull request.

### How It Works

1. **Trigger**: The workflow automatically runs when a pull request modifies `VaultDataApi.yml`.
2. **Generation**: Uses Microsoft Kiota to generate API clients for specified languages (currently C#).
3. **Artifact**: The generated clients are uploaded as a workflow artifact for comparison & review.
4. **Comment**: A summary comment is added to the PR with details about the generated clients.
4. **Merge**: Once the PR is approved & merged, another workflow will run to generate the API clients & commit the changes.

## Weekly Spec Check

Autodesk does not publish the spec file on a public host. Each Vault server serves it at `{VaultServerAddress}/AutodeskDM/Services/api/vault/v2/openapi-spec.yml`. The Check Upstream Spec workflow reads the public [Vault Data API changelog](https://aps.autodesk.com/en/docs/vaultdataapi/v2/change_history/changelog/) each week. For each changelog version that is newer than `VaultDataApi.changelog-version.txt`, it opens an issue that names the minimum Vault release. A version that is not Released gets its status in the title (ex. "(Beta)"), and the run opens a new issue when Autodesk marks it Released.

The changelog version is not the `info.version` of the spec. Ex. a Vault 2027.1 server with the changelog 2.1.0 operations returns a spec with `info.version: 2.0.17`. When you add a server spec to `Upstream/`, also set `VaultDataApi.changelog-version.txt` to the changelog version that the new spec agrees with (the last column of the server spec table).

## Resources

### Documentation

- [Vault Data API](https://aps.autodesk.com/en/docs/vaultdataapi/v2/reference/http/)

### Repositories

- Autodesk: [aps-sdk-openapi](https://github.com/autodesk-platform-services/aps-sdk-openapi)

### Blogs

- [Become an early adopter of the new Vault Data APIs](https://aps.autodesk.com/blog/become-early-adopter-new-vault-data-apis)
- [OpenAPI Specs Are Here](https://aps.autodesk.com/blog/openapi-specs-are-here)
- [Using APS OpenAPI Specs with Postman](https://aps.autodesk.com/blog/using-aps-openapi-specs-postman)
- [Generate Your Own APS Clients Using OpenAPI and Microsoft Kiota](https://aps.autodesk.com/blog/generate-your-own-aps-clients-using-openapi-and-microsoft-kiota)

### Recordings

- Autodesk University: [OpenAPI Unleashed: Powering AI Agents and Low-Code Automations with Autodesk Platform Services.](https://www.autodesk.com/autodesk-university/class/OpenAPI-Unleashed-Powering-AI-Agents-and-Low-Code-Automations-with-Autodesk-Platform-Services-2025)
