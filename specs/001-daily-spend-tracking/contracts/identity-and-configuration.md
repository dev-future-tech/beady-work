# Contract: Identity and Configuration

## Keycloak
- Realm `beady`; confidential client `beady-web`; standard flow only; PKCE `S256`.
- Redirect URI `{app}/signin-oidc`; post-logout URI `{app}/signout-callback-oidc`.
- Client role `app-user`, mapped into the ID token as a `roles` claim. An administrator grants it.
- Claims used: `iss`, `sub`, `name` (display only), `roles`.
- The realm export holds no secrets or real users.

## Environment variables
| Name | Secret | Purpose |
|------|--------|---------|
| `ConnectionStrings__Database` | yes | PostgreSQL |
| `Oidc__Authority` | no | Public issuer URL |
| `Oidc__MetadataAddress` | no | In-cluster discovery URL, if different |
| `Oidc__ClientId` | no | `beady-web` |
| `Oidc__ClientSecret` | yes | |
| `Oidc__RequireHttpsMetadata` | no | `false` only in the local overlay |
| `ObjectStorage__ServiceUrl` | no | Empty for Amazon S3 |
| `ObjectStorage__Region` | no | |
| `ObjectStorage__Bucket` | no | |
| `ObjectStorage__ForcePathStyle` | no | `true` for SeaweedFS |
| `ObjectStorage__AccessKey`, `ObjectStorage__SecretKey` | yes | Local only; on AWS use the pod's IAM role |
| `DataProtection__Certificate`, `DataProtection__CertificatePassword` | yes | Encrypts session keys |
| `App__DefaultCurrency` | no | For example `AUD` |
| `App__PublicUrl` | no | External address of the application |

Missing required settings stop the application at startup with a message that names the setting.
