#!/usr/bin/env bash
# Creates random secrets for the local overlay, once. The files are ignored by git.
# To start over, delete them AND the namespace (kubectl delete namespace beady): the database keeps the old password.
set -euo pipefail

dir="$(cd "$(dirname "$0")/../k8s/overlays/local" && pwd)"
web="$dir/web.secret.env"
infra="$dir/infra.secret.env"
[[ -f "$web" && -f "$infra" ]] && exit 0

umask 077
random() { openssl rand -hex 16; }
database="$(random)" client="$(random)" access="$(random)" secret="$(random)" certificate="$(random)"

work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT
openssl req -x509 -newkey rsa:2048 -nodes -days 3650 -subj "/CN=beady-data-protection" \
  -keyout "$work/key.pem" -out "$work/cert.pem" 2>/dev/null
openssl pkcs12 -export -inkey "$work/key.pem" -in "$work/cert.pem" -passout "pass:$certificate" -out "$work/keys.pfx"

cat > "$web" <<ENV
ConnectionStrings__Database=Host=postgres;Database=beady;Username=beady;Password=$database
Oidc__ClientSecret=$client
ObjectStorage__AccessKey=$access
ObjectStorage__SecretKey=$secret
DataProtection__Certificate=$(base64 < "$work/keys.pfx" | tr -d '\n')
DataProtection__CertificatePassword=$certificate
ENV

cat > "$infra" <<ENV
POSTGRES_PASSWORD=$database
BEADY_CLIENT_SECRET=$client
S3_ACCESS_KEY=$access
S3_SECRET_KEY=$secret
KC_ADMIN_PASSWORD=$(random)
DEV_USER_PASSWORD=$(random)
ENV
echo "Created local secrets in $dir"
