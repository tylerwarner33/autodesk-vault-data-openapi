# Vault Data API Changes in Vault 2027.1 and 2027.2

This document lists the changes between the server specs in `Upstream/`. A structural comparison of the three files
gave these results: operations, parameters, request bodies, responses, and schemas. Changes to description text only
are not in the lists, except where the new text tells a new rule.

| Server spec | `info.version` | Changelog | Operations | Schemas |
| --- | --- | --- | --- | --- |
| `VaultDataApi.2025.2.yml` | 2.0.16 | 2.0.16 | 73 | 74 |
| `VaultDataApi.2027.1.yml` | 2.0.17 | 2.1.0 | 95 (+22) | 95 |
| `VaultDataApi.2027.2.yml` | 2.2.0 | 2.2.0 | 117 (+22) | 115 |

No release removes an operation. Both releases add operations only under `/vaults/{vaultId}`.

## Summary

Before 2027.1, the Vault Data API was almost fully read-only. The only write operations were sessions, jobs, system
options, and Vault options.

- **2027.1 adds lifecycle control and external sync.** You can read lifecycle definitions and states, and change the
  state or the lifecycle definition of files, folders, and items in batches. A new External Sync Tasks API queues work
  for an integration agent (ex. a Vault to Fusion Manage or ERP connector). File versions, folders, and item versions
  now show their lifecycle state.
- **2027.2 adds file and item creation.** You can upload file content in parts, add a new file, check out, check in
  with new content, undo a checkout, and change properties and categories. You can create folders and items (with an
  explicit number or a numbering scheme). New read operations show categories, numbering schemes, and units of
  measure. You can read and write custom attributes on files and items.

## Vault 2027.1 (Changelog 2.1.0)

### New Operations: Lifecycle (Read)

New tag `Lifecycle`.

| Operation | Operation ID | Notes |
| --- | --- | --- |
| `GET /vaults/{vaultId}/lifecycle-definitions` | `getLifecycleDefinitions` | `filter[ids]`, `option[extendedModels]`, paged. With `option[extendedModels]=true`, each definition includes its ordered `states`. |
| `GET /vaults/{vaultId}/lifecycle-definitions/{id}` | `getLifecycleDefinitionById` | |
| `GET /vaults/{vaultId}/lifecycle-states` | `getLifecycleStatesByIds` | `filter[ids]` is **required**. With `option[extendedModels]=true`, each state includes its `lifecycleDefinition`. |
| `GET /vaults/{vaultId}/lifecycle-states/{id}` | `getLifecycleStateById` | |

`LifecycleState` fields: `id`, `name`, `displayName`, `description`, `comments` (predefined comments for a state
change), `isDefault`, `color`, `isReleasedState`, `isObsoleteState`, `displayOrder`.

### New Operations: Lifecycle (Write)

| Operation | Operation ID | Request | Response |
| --- | --- | --- | --- |
| `POST /vaults/{vaultId}/files:update-states` | `updateFileLifecycleStates` | `UpdateLifecycleStatesRequest` | `FileVersionResults` |
| `POST /vaults/{vaultId}/folders:update-states` | `updateFolderLifecycleStatesByMasterIds` | `UpdateLifecycleStatesRequest` | `FolderResults` |
| `POST /vaults/{vaultId}/items:update-states` | `updateItemLifecycleStates` | `UpdateLifecycleStatesRequest` | `ItemVersionResults` |
| `POST /vaults/{vaultId}/files:update-lifecycle-definitions` | `updateFileLifecycleDefinitions` | `UpdateLifecycleDefinitionsRequest` | |
| `POST /vaults/{vaultId}/folders:update-lifecycle-definitions` | `updateFolderLifecycleDefinitions` | `UpdateLifecycleDefinitionsRequest` | |
| `POST /vaults/{vaultId}/items:update-lifecycle-definitions` | `updateItemLifecycleDefinitions` | `UpdateLifecycleDefinitionsRequest` | |

Rules from the spec:

- Each request is a batch. `updateLifecycleStateRequests` or `updateLifecycleDefinitionRequests` must have one or
  more entries. Each request has one optional `comment` for all entries.
- `entityUrl` must use the File or Item URL, not the FileVersion or ItemVersion URL.
- A state change entry can also set a `revision` (files and items only). This changes the state and the revision in
  one step.
- A definition change entry must supply `entityUrl`, `lifecycleDefinitionUrl`, and `lifecycleStateUrl`. The state
  must belong to that definition.

### New Operations: External Sync

New tag `Ext Sync Tasks`.

| Operation | Operation ID | Notes |
| --- | --- | --- |
| `GET /vaults/{vaultId}/vault-options/ext-sync-configs` | `getExtSyncConfigs` | Returns a map of config ID to config content. The `configId` and `workflowType` of a task come from here. |
| `GET /vaults/{vaultId}/ext-sync-tasks` | `getExtSyncTasks` | Filters: `filter[entityIds]`, `filter[entityId]`, `filter[entityId]-starts`, `filter[workflowType]`, `filter[workflowType]-starts`. Paged. |
| `POST /vaults/{vaultId}/ext-sync-tasks` | `addExtSyncTask` | Body `CreateExtSyncTaskRequest`. |
| `POST /vaults/{vaultId}/ext-sync-tasks:batch-create` | `addExtSyncTasks` | Body is an array of `CreateExtSyncTaskRequest`. An empty array returns an empty list. |
| `POST /vaults/{vaultId}/ext-sync-tasks:find-by-entity-ids` | `queryExtSyncTasks` | Body `{ "entityIds": [...], "workflowType": "..." }`. Spec example: `Adsk.UploadItem`. |
| `GET /vaults/{vaultId}/ext-sync-tasks/{id}` | `getExtSyncTaskById` | |
| `POST /vaults/{vaultId}/ext-sync-tasks/{id}:resubmit` | `resubmitExtSyncTaskById` | Resubmits a failed task. |
| `DELETE /vaults/{vaultId}/ext-sync-tasks/{id}` | `deleteExtSyncTaskById` | Idempotent: returns `204` also when the task does not exist. |
| `GET /vaults/{vaultId}/items/{id}/ext-sync-infos` | `getAllItemExtSyncInfos` | Paged. |
| `GET /vaults/{vaultId}/items/{id}/ext-sync-infos/{infoName}` | `getItemExtSyncInfoByName` | |
| `GET /vaults/{vaultId}/item-versions/{id}/ext-sync-infos` | `getAllItemVersionExtSyncInfos` | Paged. |
| `GET /vaults/{vaultId}/item-versions/{id}/ext-sync-infos/{infoName}` | `getItemVersionExtSyncInfoByName` | |

`CreateExtSyncTaskRequest` requires `entityId`, `entityClassId` (ex. `FILE`, `ITEM`, `CO`), `configId`,
`workflowType`, and `description`. Optional: `params` (string map), `executeImmediately`, `predecessorTaskId` (a task
that must complete first). Task `status` values: `Ready`, `Running`, `Success`, `Failure`, `Suspended`.

`ExtSyncInfo` is sync metadata stored on the entity: `name`, `value`, `syncMappingId` (the sync target when an entity
syncs to more than one location; null for a single target), `createDateTime`.

### Changes to Existing Operations

| Operation | Change | Effect on clients |
| --- | --- | --- |
| `GET /vaults/{vaultId}/file-versions` | 200 response changed from `FileVersionCollection` to `FileVersionResults`. | **Breaking.** The new schema has no `pagination` object, but the operation still accepts `limit` and `cursorState`. It adds an optional `included` object. |
| `GET /vaults/{vaultId}/file-versions/{id}/item-versions` | 200 response changed from `ItemVersionCollection` to `ItemVersionResults`. | **Breaking.** No `pagination` object. |
| `GET /vaults/{vaultId}/file-versions` | Query parameter `filter[State]` renamed to `filter[state]`. | **Breaking** for generated clients. |
| `GET /vaults/{vaultId}/change-orders` | `filter[State]` renamed to `filter[state]`. `filter[openCOsOnly]` renamed to `filter[openCosOnly]`. | **Breaking** for generated clients. |
| `POST /vaults/{vaultId}/jobs` | Request body changed from `Job` to the new `CreateJobRequest` (`jobType`, `priority`, `description`, `params`). | Clients no longer send read-only fields. |
| `GET /vaults/{vaultId}/file-versions/{id}/uses` | New `option[includeRelatedDocuments]` (default `false`). | New feature. |
| `GET /vaults/{vaultId}/vault-options` | New `filter[name]`. | New feature. |
| All paged operations | `limit` now has `minimum: 1` and `maximum: 1000`. | A value outside the range is now invalid. |
| `GET /openapi-spec.yml`, `GET /server-info`, `POST /sessions`, `POST /sessions/win-auth` | `security` changed from not set to `[]` (no authentication). | Code generators now know that these operations need no token. |
| Many operations | New documented `400`, `401`, or `403` responses. `DELETE /sessions/{id}` now points its `401` at the correct shared response (it pointed at `400`). | Better error typing. |
| All operations | Summaries changed to title case. Many error descriptions now tell the cause and the fix. | Text only. |

### Changes to Schemas

New data:

- `FileVersionExtended`, `FolderExtended`, and `ItemVersion` have a new `lifecycleState` property.
- `Job` has a new `status` property: `Ready`, `Running`, `Success`, `Failure`.

Type corrections (these change generated client types):

- `User.isActive`: string to boolean.
- `Job.isOnSite`: string to boolean.
- `BOMStructureEnum`: string names to integers `0` to `5` (`0` Normal, `1` Purchased, `2` Inseparable, `3` Phantom,
  `4` Reference, `5` DynamicPhantom).
- `ComponentTypeEnum`: string names to integers, **and the numbers move by one**: `1` Part, `2` Assembly, `3` Virtual,
  `4` Standard, `5` Purchased, `6` Document. The 2025.2 description started at `0`.
- `BOMTypeEnum`: the enum list was empty. It now has `Effective` and `Tip`.
- `AuthTypeEnum`: now declares `type: string`.
- `ItemCollection.results` and `ProfileAttributeDefinitionCollection.results`: a single object to an array. The 2025.2
  spec was wrong here.
- Date properties (ex. `createDate`, `checkinDate`, `lastModifiedDate`) now have `format: date-time`. Generated
  clients now use a date type instead of a string.

Structure:

- Most `$ref` properties are now wrapped in `allOf: [{$ref}]` so that each property can have its own description.
  Some code generators make a new wrapper type for each `allOf`. Check the generated client after the update.
- `ECOComment2` is replaced by `ECOCommentNode` (for the `parent` and `replies` of an `ECOComment`).
- `PasswordPolicyOptionsEnum` and `PasswordPolicySetting` are removed. No operation used them.
- New `UserEffectiveSetting` and `UserEffectiveSettingCollection` schemas refer to
  `GET /users/{userId}/effective-settings`, but no release has this path. Expect it in a later release.

## Vault 2027.2 (Changelog 2.2.0)

### New Operations: File Upload (Chunked)

These three operations put file content on the server. The result is an `uploadTicket`. Add File and Check In File use
the ticket.

| Step | Operation | Operation ID | Request | Response |
| --- | --- | --- | --- | --- |
| 1 | `POST /vaults/{vaultId}/file-uploads` | `createFileUpload` | `{ "fileName": "..." }` | `201` `FileUploadSession` |
| 2 | `PUT /vaults/{vaultId}/file-uploads/{uploadId}/parts/{partIndex}` | `uploadFileContentPart` | Raw bytes | `200` `FileUploadSession` |
| 3 | `POST /vaults/{vaultId}/file-uploads/{uploadId}:complete` | `completeFileUpload` | None | `200` `FileUploadCompletion` |

Rules from the spec:

- `FileUploadSession` gives `uploadId`, `uploadSessionToken`, `state` (`open`, `uploading`), `maxPartSize`, and
  `totalBytes`.
- Send the token in the `X-Vault-Upload-Session` header on each part and on the complete request. **Each part response
  gives a new token.** Use the newest token for the next request.
- Start at `partIndex` `0`. Parts are append-only. If you do not know whether a part arrived (ex. a network timeout),
  start a new upload. Do not send the part again.
- Send the raw bytes as the body. A multipart form body returns `415`. A request without `Content-Length` returns
  `411`. Vault does not use `Content-Type` to find the file type. The `fileName` extension sets the type.
- `FileUploadCompletion` gives `size`, `checksum`, and `uploadTicket`.

### New Operations: Files and Folders

| Operation | Operation ID | Request | Response | Notes |
| --- | --- | --- | --- | --- |
| `POST /vaults/{vaultId}/files` | `addFile` | `AddFileRequest` (`folderId`, `uploadTicket`, `name`, `comment`) | `201` `FileObject` | Adds a new file only. It does not update an existing file. `409` on a conflict. |
| `POST /vaults/{vaultId}/files/{id}:checkout` | `checkoutFile` | None | `200` `FileVersion` | Checks out the current version for the signed-in user. |
| `POST /vaults/{vaultId}/files/{id}:checkin` | `checkinFile` | `CheckinFileRequest` (`comment`, `keepCheckedOut`, `uploadTicket`), optional | `201` or `200` `FileVersion` | See the check-in results below. |
| `POST /vaults/{vaultId}/files/{id}:undo-checkout` | `undoCheckoutFile` | None | `200` `FileVersion` | Returns the current committed version. |
| `POST /vaults/{vaultId}/files/{id}:update-properties` | `updateFileProperties` | `UpdatePropertiesRequest` (`properties`: array of `Property`) | `200` `FileVersion` | User-defined properties only. The file must be checked out. |
| `POST /vaults/{vaultId}/files:update-categories` | `updateFileCategories` | `UpdateCategoriesRequest` (`updateFileCategoryRequests`: `entityUrl` and `categoryUrl`, `comment`) | `200` `FileVersionResults` | Batch. |
| `POST /vaults/{vaultId}/files/latest` | `getLatestFilesByMasterIds` | Array of file master IDs (int64) | `200` `FileVersionResults` | A read operation that uses POST. `option[checkedInOnly]=true` returns the highest checked-in version instead of a checked-out tip. `option[propDefIds]` selects properties. |
| `POST /vaults/{vaultId}/folders` | `createFolder` | `CreateFolderRequest` (`parentFolderId`, `name`, `isLibrary`, `categoryId`) | `201` `Folder` | See the folder rules below. |

Check-in results:

- `201 Created`: Vault made a new version.
- `200 OK` and `isCheckedOut=true`: Vault found no changes and kept the checkout.
- `200 OK` and `isCheckedOut=false`: Vault found no changes and released the checkout.
- Without `uploadTicket`, Vault checks in with no new content.

Folder rules:

- `parentFolderId` accepts the alias `root` (case-insensitive) for the vault root folder.
- The operation makes one folder only. It does not make a path of more than one folder.
- `isLibrary` must agree with the parent folder. Only a folder directly below the root can set `isLibrary: true` when
  the root is not a library folder.
- A folder with the same name under the same parent returns `409`.
- The operation does not support `Idempotency-Key`.

### New Operations: Items

| Operation | Operation ID | Request | Response |
| --- | --- | --- | --- |
| `POST /vaults/{vaultId}/items` | `createItem` | `CreateItemRequest` | `201` `Item` |

`CreateItemRequest`:

- `categoryUrl` is required.
- Send **exactly one** of `itemNumber` (an explicit number) or `numberingSchemeUrl` (a generated number). Both or
  neither returns `400`.
- `numberingSchemeFieldInputs`: the values for the free-text and predefined-list fields of the scheme, in the order of
  those fields. Omit it or send an empty array for a fully automatic scheme.
- Optional: `unitUrl` (default: the category default unit), `title`, `description`, `comment`.
- `properties`: an array of `{ propertyDefinitionUrl, value }`. Vault writes them in the same transaction as the item
  commit.
- A number that is already in use returns `409`.

### New Operations: Categories, Numbering Schemes, and Units of Measure

New tags `Category`, `Numbering`, and `Unit of Measure`.

| Operation | Operation ID | Notes |
| --- | --- | --- |
| `GET /vaults/{vaultId}/categories` | `getCategories` | `filter[entityClassId]`. Without the filter, returns the categories of all entity classes that use categories. Paged. |
| `GET /vaults/{vaultId}/categories/{id}` | `getCategoryById` | |
| `GET /vaults/{vaultId}/numbering-schemes` | `getNumberingSchemes` | `filter[entityClassId]`. Each result has `isActive`, `isDefault`, and `isSystem`. Filter on these in the client. Paged. |
| `GET /vaults/{vaultId}/numbering-schemes/{id}` | `getNumberingSchemeById` | |
| `GET /vaults/{vaultId}/units-of-measure` | `getUnitsOfMeasure` | Paged. |
| `GET /vaults/{vaultId}/units-of-measure/{id}` | `getUnitOfMeasureById` | |

- `Category`: `name`, `displayName`, `systemName`, `entityClassId` (integer), `entityClassBaseId` (ex. `FILE`, `ITEM`),
  `assignmentType` (`Assignable`, `Default`, `Disabled`), `color`.
- `NumberingScheme`: `isActive`, `isInUse`, `isDefault`, `isSystem`, `provider`, `reuseNumbers`, `toUpperCase`, and
  `fields`. Each field has `index` and `type` (`FixedText`, `FreeText`, `Delimiter`, `PredefinedList`,
  `Autogenerated`, `Complex`, `WorkgroupLabel`), plus the limits for its type (ex. `minLength`, `maxLength`,
  `rangeFrom`, `rangeTo`, `stepSize`, `zeroPadding`, `codeList`).
- `UnitOfMeasure`: `name`, `abbreviation`, `systemName`, `conversion` (factor to the base unit),
  `baseUnitOfMeasureId`, `isSystem`.

### New Operations: Custom Attributes

| Operation | Operation ID | Notes |
| --- | --- | --- |
| `GET /vaults/{vaultId}/files/{id}/attributes` | `getFileAttributes` | `namespc` is required. `attribute` is optional. Returns an array of `EntityAttribute`. |
| `PUT /vaults/{vaultId}/files/{id}/attributes` | `setFileAttribute` | `namespc` and `attribute` are required. The body is a JSON string. An empty string clears the attribute. Returns `204`. |
| `GET /vaults/{vaultId}/items/{id}/attributes` | `getItemAttributes` | Same as files. |
| `PUT /vaults/{vaultId}/items/{id}/attributes` | `setItemAttribute` | Same as files. |

`EntityAttribute`: `entityId`, `namespace`, `attribute`, `value`, `isCloaked`. When the caller has no access to the
entity, `isCloaked` is `true` and `value` is null. These are the same as the custom entity attributes of the Vault
SOAP API (ex. `PropertyService.GetEntityAttributes`). Add-ins use them to keep their own data on an entity.

### Changes to Existing Operations and Schemas

- `GET /vaults/{vaultId}/file-versions/{id}/svf/bubble.json` has a new `422` response: the DWF/x translation failed
  (error code `8022`). Vault remembers the failure for that file version. A retry without `overwrite=true` does not
  start a new translation.
- `FileAssociation` has a new `refId` property (nullable): the reference ID of the child in the parent (ex. a CAD
  application handle).
- `CreateExtSyncTaskRequest.executeImmediately` is now public. In 2027.1 it had `x-private: true`.
- New shared `409` response: the request conflicts with the Vault state (ex. an item number that is in use).

## Notes for Testing and Client Code

- **Scopes.** Each operation lists `BearerTokenAuth` or `3-legged` with no scopes. The `3-legged` scheme declares
  `data:read`, `data:write`, and `data:create`, but the spec does not tell which scope each write operation needs. Test
  the write operations with a 3-legged token that has `data:read data:write data:create`, and then without
  `data:create`, to find the rule.
- **No pagination on `*Results`.** `FileVersionResults`, `FolderResults`, and `ItemVersionResults` have no
  `pagination`. `GET /file-versions` still accepts `limit` and `cursorState`. Test whether the server still sends a
  next page link that the spec does not declare.
- **Type differences.** `Category.entityClassId` is an integer, but `NumberingScheme.entityClassId` is a string
  (ex. `ITEM`). `FileUploadCompletion.checksum` is an integer with no `format`, so a generated client can make it a
  32-bit integer. `Category.name` and `Category.displayName` have the same description.
- **Discriminators.** The local overlay adds `entityType` discriminators to `FileVersionResults` and `FolderResults`.
  Check that the update and upload operations return `entityType` on each result.
- **Renamed filters.** Code that sends `filter[State]` or `filter[openCOsOnly]` to a 2027 server must change to
  `filter[state]` and `filter[openCosOnly]`. Test whether the server still accepts the old names (it can be case
  insensitive).

## Test Plan

Each scenario lists the operations in order and the result to check. Use a test vault.

1. **Read the configuration.**
   `GET /categories?filter[entityClassId]=FILE`, `GET /categories?filter[entityClassId]=ITEM`,
   `GET /numbering-schemes?filter[entityClassId]=ITEM`, `GET /units-of-measure`,
   `GET /lifecycle-definitions?option[extendedModels]=true`.
   Check: the values agree with the Vault client and ADMS. Keep the IDs and URLs for the next scenarios.
2. **Create a folder.**
   `POST /folders` with `parentFolderId: "root"`. Then the same request again.
   Check: `201`, then `409`. Make a child folder with a different `isLibrary` value than its parent and check that it
   fails.
3. **Upload and add a file.**
   `POST /file-uploads` with `fileName: "test.txt"`. Send one part, then `:complete`. `POST /files` with the ticket.
   Check: `size` and `checksum` agree with the local file. `GET /file-versions/{id}/content` returns the same bytes.
4. **Upload in more than one part.**
   Use a file that is larger than `maxPartSize`. Use the new token from each part response.
   Check: `totalBytes` grows. Send a part with an old token, a multipart body (`415`), and a body without
   `Content-Length` (`411`).
5. **Check out, change, and check in.**
   `:checkout`, `:update-properties`, then `:checkin` with a new upload ticket.
   Check: `201` and a new version. Check in again without changes and with `keepCheckedOut: true` (`200`,
   `isCheckedOut=true`), then without `keepCheckedOut` (`200`, `isCheckedOut=false`). Try `:update-properties` on a
   file that is not checked out.
6. **Undo a checkout.**
   `:checkout`, then `:undo-checkout`.
   Check: the returned version is the committed version. The file is not checked out in the Vault client.
7. **Get the latest versions.**
   `POST /files/latest` with master IDs, with and without `option[checkedInOnly]=true`, while one file is checked out.
   Check: the checked-out tip is returned only without the option.
8. **Change categories.**
   `POST /files:update-categories` for two files.
   Check: the category in the Vault client. The response has the new file versions.
9. **Change lifecycle state and definition.**
   `POST /files:update-lifecycle-definitions`, then `POST /files:update-states` with and without `revision`. Do the same
   for folders and items.
   Check: a FileVersion URL in `entityUrl` fails. A state from a different definition fails. `lifecycleState` shows in
   `GET /file-versions?option[extendedModels]=true`.
10. **Create items.**
    `POST /items` with `itemNumber`, then with `numberingSchemeUrl` (and `numberingSchemeFieldInputs` for a scheme
    with input fields), then with both, then with neither, then with a number that is in use.
    Check: `201`, `201`, `400`, `400`, `409`. Check `unitUrl` and `properties` on the new item.
11. **Custom attributes.**
    `PUT /files/{id}/attributes?namespc=MyApp&attribute=Key1` with `"value1"`, then `GET`. Then `PUT` with `""`.
    Check: the value, then a null value. Do the same for items. Read as a user without access and check `isCloaked`.
12. **External sync.**
    `GET /vault-options/ext-sync-configs`. `POST /ext-sync-tasks` for an item. `GET /ext-sync-tasks/{id}` until the
    status changes. `:find-by-entity-ids`. `:resubmit` on a failed task. `DELETE` two times.
    Check: `204` both times. `GET /items/{id}/ext-sync-infos` after a successful sync.
13. **Jobs.**
    `POST /jobs` with `CreateJobRequest`, then `GET /jobs/{id}`.
    Check: the `status` value and that `isOnSite` is a boolean.
14. **Regressions from 2027.1.**
    `GET /file-versions` with `limit=2` (pagination), `filter[state]` and `filter[State]`,
    `GET /change-orders?filter[openCosOnly]=true`, `GET /file-versions/{id}/uses?option[includeRelatedDocuments]=true`,
    `GET /vault-options?filter[name]=...`, and a BOM read (check that `bOMStructure` and `componentType` are integers).
