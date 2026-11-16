# Notes API Reference (Demo module)

`NotesController` is the **reference implementation** for new tables (see `CLAUDE.md`). It shows the full
Controller → Factory → UOW → Repository pattern of ZeeZole AI.

- **Base path:** `/api/v1/demo/notes`
- **Content-Type:** `application/json` (camelCase)
- **Payload encryption:** handled by `NetworkSecurityMiddleware`. The bodies below are what the controller receives and
  returns after decryption. On the wire they travel as `{"request":"..."}` / `{"response":"..."}` with
  `X-Payload-Enc: 1` (`../../../Documentation/NetworkSecurity.md`).
- **Auth:** tokenless for now. All five routes are in `TokenValidationMiddleware.PermittedRoutes` until the login
  module exists.
- **Table:** `Demo.Notes`

## Envelope

Request (POST / PUT / DELETE bodies): the DTO itself, for example `{ "noteDetails": "First note" }`.

Response (HTTP status is always `200`; check `isSuccessful`):

```json
{ "data": { }, "isSuccessful": true, "errorCode": 200, "message": "", "errorMessage": "Success, Note created successfully!" }
```

| errorCode | Meaning |
|---|---|
| `200` | Success |
| `500` | Validation failed in `SetInput` (missing field, invalid id) |
| `3000` | Repository error: not found, soft-deleted, DB error |
| `4000` | Unexpected error inside the UOW |
| `401` | Missing or invalid token (only for routes not in `PermittedRoutes`) |

## Field reference (`NotesPatchDto`)

| Field | Type | Required | Notes |
|---|---|---|---|
| `noteId` | number | Update / Delete | Ignored on create |
| `noteDetails` | string (50) | ✅ | |
| `noteDescription` | string (50) | – | Defaults to `""` |

## Endpoints

### 1. Create: `POST /create-notes`

```json
{ "noteDetails": "First note", "noteDescription": "Demo" }
```

Returns the created `NotesTblModel`: `noteId`, `noteDetails`, `noteDescription`, `status`, `createdBy`, `lastModifiedBy`, `sys_DateCreated`, `sys_DateLastModified`.

Missing `noteDetails` returns:

```json
{ "message": "", "errorMessage": "Invalid Note details to proceed!", "data": null, "isSuccessful": false, "errorCode": 500 }
```

### 2. Get all: `GET /get-all-notes`

Returns every note with `status != 3`.

### 3. Get by id: `GET /get-notes-by-id/{noteId}`

`noteId` is a route segment. A deleted or unknown id returns `isSuccessful: false`, `errorCode: 3000`.

### 4. Update: `PUT /update-notes`

```json
{ "noteId": 1, "noteDetails": "Edited note", "noteDescription": "Demo" }
```

### 5. Delete: `DELETE /delete-notes`

```json
{ "noteId": 1 }
```

Soft delete: the row stays, with `Status = 3`. Returns `data: true`.

## Testing (from `ArchiTemplateNet10/`)

```bash
node tools/payload.mjs call POST   http://localhost:1313/api/v1/demo/notes/create-notes '{"noteDetails":"First note"}'
node tools/payload.mjs call GET    http://localhost:1313/api/v1/demo/notes/get-all-notes
node tools/payload.mjs call GET    http://localhost:1313/api/v1/demo/notes/get-notes-by-id/1
node tools/payload.mjs call PUT    http://localhost:1313/api/v1/demo/notes/update-notes '{"noteId":1,"noteDetails":"Edited"}'
node tools/payload.mjs call DELETE http://localhost:1313/api/v1/demo/notes/delete-notes '{"noteId":1}'
```
