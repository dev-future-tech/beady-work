# AWS (Amazon EKS)

**Not yet deployed or tested.** This overlay renders, but nothing here creates AWS resources.

## Must already exist

- An EKS cluster with the AWS Load Balancer Controller and an IAM OIDC provider.
- An ECR repository holding the image.
- Amazon RDS for PostgreSQL 18, encrypted, with automated backups, holding databases `beady` and `keycloak`.
- A private S3 bucket: public access blocked, default encryption, versioning on, and old versions expired after 30
  days (deleted photos remain until then).
- An ACM certificate for both host names.
- An IAM role for the `beady-web` service account allowing only `s3:GetObject`, `s3:PutObject` and `s3:DeleteObject`
  on that bucket.
- Secrets in the `beady` namespace:
  - `beady-web-secrets`: `ConnectionStrings__Database` (with `SSL Mode=Require`), `Oidc__ClientSecret`,
    `DataProtection__Certificate`, `DataProtection__CertificatePassword`.
  - `beady-keycloak-secrets`: `KC_DB_URL`, `KC_DB_USERNAME`, `KC_DB_PASSWORD`, `KC_BOOTSTRAP_ADMIN_USERNAME`,
    `KC_BOOTSTRAP_ADMIN_PASSWORD`.

Replace the `example.com`, `REGION`, account and `REPLACE` placeholders, then `kubectl apply -k deploy/k8s/overlays/aws`.

## Before storing real data

Restore the database and a deleted photo from backup, and record the steps. The constitution requires a tested
restore.
