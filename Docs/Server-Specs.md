# Server Specs

How this repository keeps the Autodesk spec and the local fixes apart, and which server specs it has. To add a
server spec or change a fix, read [Development](Development.md).

## Files

| File | Contents | Edit by hand |
| --- | --- | --- |
| `Upstream/VaultDataApi.<year>.<update>.yml` | One spec for each Vault release, exactly as the Vault server returned it. Keep the older files for reference. | No. Add a new file for a new release. |
| `VaultDataApi.overlay.yml` | The local fixes, as [OpenAPI Overlay](https://spec.openapis.org/overlay/v1.1.0.html) actions. Each action has a target and a description that tells why. | Yes |
| `VaultDataApi.yml` | The newest server spec with the overlay applied. Kiota generates the API clients from this file. | No. Build it. |
| `VaultDataApi.upstream-changelog-version.txt` | The changelog version that `VaultDataApi.yml` agrees with. The weekly spec check reads it. | Yes, when you add a server spec. |

Git stores the files in `Upstream/` byte-for-byte (see `.gitattributes`), so you can compare a new download with
`cmp`.

## Server Specs in This Repository

| File | Vault release | `info.version` | Changelog version |
| --- | --- | --- | --- |
| `Upstream/VaultDataApi.2025.2.yml` | 2025.2 | 2.0.16 | 2.0.16 |
| `Upstream/VaultDataApi.2027.1.yml` | 2027.1 | 2.0.17 | 2.1.0 |
| `Upstream/VaultDataApi.2027.2.yml` | 2027.2 | 2.2.0 | 2.2.0 |

Add a row for each new server spec.

## File Names

Name each file `VaultDataApi.<year>.<update>.yml` (ex. `VaultDataApi.2027.1.yml`). Name a base release with `.0`
(ex. `VaultDataApi.2028.0.yml`), so that it sorts before its updates. The newest release is the file with the highest
name. The Check Spec Overlay workflow fails on a file in `Upstream/` with a different name.

## Version Numbers

The [changelog](https://aps.autodesk.com/en/docs/vaultdataapi/v2/change_history/changelog/) version and the
`info.version` of the spec can be different numbers. Ex. a Vault 2027.1 server with the changelog 2.1.0 operations
returns a spec with `info.version: 2.0.17`. The Vault 2027.2 spec has `info.version: 2.2.0`, the same as its changelog
version. Do not think that the two numbers always agree. Only the tags and paths in a spec show which changelog
version it agrees with.

## Where the Spec Comes From

Autodesk does not publish the spec file on a public host. Each Vault server serves it, with no authentication, at
`{VaultServerAddress}/AutodeskDM/Services/api/vault/v2/openapi-spec.yml`
([Get OpenAPI Specification](https://aps.autodesk.com/en/docs/vaultdataapi/v2/reference/http/getapispec-GET/)). The
spec agrees with the Vault release that is installed on that server.

## Compare Two Releases

```powershell
git diff --no-index --ignore-cr-at-eol Upstream/VaultDataApi.<older>.yml Upstream/VaultDataApi.<newer>.yml
```

To see only the local fixes on the newest release:

```powershell
git diff --no-index --ignore-cr-at-eol Upstream/VaultDataApi.<newest>.yml VaultDataApi.yml
```
