# Shater API — Sprint 1 endpoints

Everything the Flutter app (and any other client) needs for Sprint 1:
register/login, parental consent, and child profiles.

| | |
| --- | --- |
| **Base URL (hosted)** | `https://shater.runasp.net` |
| **Swagger UI** | <https://shater.runasp.net/swagger> |
| **OpenAPI document** | <https://shater.runasp.net/swagger/v1/swagger.json> |
| **Local** | `http://localhost:6200` (Android emulator: `http://10.0.2.2:6200`) |
| **Auth** | `Authorization: Bearer <accessToken>` on every `/api/parent/*` call |
| **Content type** | `application/json` |

A snapshot of the contract is committed as [`openapi.json`](openapi.json) so the app team can
generate a client even when the host is asleep, and
[`shater-sprint1.postman_collection.json`](shater-sprint1.postman_collection.json) can be
imported into Postman/Insomnia directly.

## Response shapes

**Success** — HTTP 200 with a small envelope:

```json
{ "success": true, "data": { } }
```

**Error** — RFC 9110 `ProblemDetails`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "ChildProfile.LimitReached",
  "status": 409,
  "detail": "A parent can create up to 3 child profiles.",
  "traceId": "00-…-00"
}
```

The `title` is a stable error code — switch on it, not on `detail`.

| Status | Meaning in this API |
| --- | --- |
| `200` | Success |
| `400` | Malformed body / missing required field (framework model validation) |
| `401` | Missing, expired or revoked token · invalid credentials · invalid refresh token |
| `403` | Consent not given yet (`ChildProfile.ApprovalRequired`) |
| `404` | Child profile not found / not owned by this parent · no active consent content |
| `409` | Child limit reached (`ChildProfile.LimitReached`) · email already registered |
| `422` | Business validation (`ChildProfile.InvalidBirthdate`) |

---

## 1. Auth — `/api/auth`

### `POST /api/auth/register`

```json
{
  "firstName": "Mona",
  "lastName": "Adel",
  "email": "mona@example.com",
  "password": "Str0ng!Passw0rd",
  "confirmPassword": "Str0ng!Passw0rd"
}
```

`201`:

```json
{
  "message": "Registration successful. Check your email for the verification code.",
  "email": "mona@example.com",
  "requiresEmailVerification": true
}
```

The account is created as `pending` and **no tokens are returned**. A 6-digit code is
emailed to the address and stays valid for 15 minutes. `409` means the email is already
registered.

### `POST /api/auth/verify-email`

```json
{ "email": "mona@example.com", "otp": "482915" }
```

`200` → the same token payload as login (access + refresh token). The account becomes
`Active` once the code is accepted.
`400` → wrong or expired code. `409` → the address is already verified.

### `POST /api/auth/resend-verification-otp`

```json
{ "email": "mona@example.com" }
```

`200`:

```json
{ "message": "If the email belongs to an account that is not verified, a new verification code has been sent." }
```

A fresh 6-digit code is emailed and the previous unused code is invalidated, so only the
latest code works. The response is intentionally generic for unknown addresses (`200`), so
the endpoint does not reveal whether an account exists. `409` means the address is already
verified. `502` means the email could not be sent; the user can retry.

### `POST /api/auth/login`

```json
{ "email": "mona@example.com", "password": "Str0ng!Passw0rd" }
```

`200` → token payload (`accessToken`, `refreshToken`, both expiry timestamps).
`401` → wrong credentials or a disabled/inactive account.
`403` → correct password but the email has not been verified yet; call `/verify-email`.

### `POST /api/auth/refresh`

```json
{ "refreshToken": "CfDJ8…" }
```

`200` → a **new** token pair. Refresh tokens rotate: the old one is revoked, so always
overwrite the stored value. `401` means the session is gone → send the user to login.

### `POST /api/auth/logout`

```json
{ "refreshToken": "CfDJ8…" }
```

`204` → the session is revoked. Safe to call with an already revoked token locally, but the
API answers `401` for an unknown token.

---

## 2. Parental consent — `/api/parent`

### `GET /api/parent/approval-content`

`200`:

```json
{
  "success": true,
  "data": {
    "id": "11111111-1111-1111-1111-111111111111",
    "title": "Parental Consent",
    "description": "Before you create a child profile, please review how we collect, use and protect your child's data.",
    "content": [
      { "heading": "What we collect", "text": "…" },
      { "heading": "How we use it", "text": "…" },
      { "heading": "How we protect it", "text": "…" },
      { "heading": "Your choices", "text": "…" },
      { "heading": "Your consent", "text": "…" }
    ],
    "version": "v1"
  }
}
```

`404` (`ApprovalContent.NotFound`) when no active version is seeded — see
[`deploy/seed-approval-content.sql`](../../deploy/seed-approval-content.sql).

### `POST /api/parent/approval`

```json
{
  "contentId": "11111111-1111-1111-1111-111111111111",
  "decision": "approved"
}
```

`200`:

```json
{ "success": true, "message": "Parent approval submitted successfully", "status": "approved" }
```

- `contentId` — send the `id` from `GET /api/parent/approval-content` (the client must not
  invent it, so a stale consent version is detected).
- `decision` — `approved` or `rejected`; anything else is a validation error.
- Submitting again is safe: it updates the existing approval row.

---

## 3. Child profiles — `/api/parent/children`

Max **3** children per parent. Birthdates are stored truncated to the first day of the month
(`2018-05-17` → `2018-05-01`) and may not be in the future.

### `POST /api/parent/children`

```json
{ "nickname": "Omar", "birthdate": "2018-05-17" }
```

`200`:

```json
{ "success": true, "data": { "id": "…", "nickname": "Omar", "birthdate": "2018-05-01" } }
```

| Failure | Status | `title` |
| --- | --- | --- |
| Consent not given | `403` | `ChildProfile.ApprovalRequired` |
| Already 3 children | `409` | `ChildProfile.LimitReached` |
| Missing/blank nickname or birthdate | `400` | validation errors map |
| Birthdate in the future | `422` | `ChildProfile.InvalidBirthdate` |

### `GET /api/parent/children`

`200`:

```json
{
  "success": true,
  "data": [ { "id": "…", "nickname": "Omar", "birthdate": "2018-05-01" } ]
}
```

The list is empty (`data: []`) for a new parent — not `404`.

### `GET /api/parent/children/{childId}`

`200` → one child. `404` when the id does not exist **or belongs to another parent**
(the API never reveals which).

### `PUT /api/parent/children/{childId}`

```json
{ "nickname": "Omar Ahmed", "birthdate": "2018-05-17" }
```

Both fields are optional — send only what changed. `200` → the updated child, with
`birthdate` normalised to `YYYY-MM-01`.

---

## 4. Health

### `GET /`

`200` `text/plain` → `Shater API is running`. Use it from CI, uptime checks, or to warm the
free host before a demo (cold start on 256 MB RAM).

---

## Suggested client flow (Flutter)

1. `POST /api/auth/register` → open the verify screen; `POST /api/auth/verify-email`
   with the 6-digit code → store `accessToken` (secure storage) + `refreshToken`.
   After that, `POST /api/auth/login` works normally.
2. `GET /api/parent/approval-content` → show consent screen.
3. `POST /api/parent/approval` with `decision: "approved"` → gate passed.
4. `POST /api/parent/children` → child profile created (repeat up to 3).
5. On any `401`, call `/api/auth/refresh` once and retry; if that fails, go back to login.

Dio interceptors: attach the bearer token, and on `401` refresh once with a single-flight
lock so parallel requests do not rotate the refresh token twice.
