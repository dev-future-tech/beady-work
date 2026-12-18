#!/usr/bin/env bash
# Tilt's image build: build with Podman on this machine (which keeps the layer cache), then load the image into minikube.
# minikube runs CRI-O, so Tilt cannot build straight into it.
#
#   build-image.sh <image ref> <build context>
set -euo pipefail

ref="$1"
context="$2"
profile="${MINIKUBE_PROFILE:-minikube}"

podman build -t "$ref" "$context"

archive="$(mktemp "${TMPDIR:-/tmp}/beady-image.XXXXXX")"
trap 'rm -f "$archive"' EXIT
# mktemp creates the file, which podman save refuses to overwrite.
rm -f "$archive"
podman save -o "$archive" "$ref"
minikube -p "$profile" image load "$archive"
podman rmi "$ref" >/dev/null 2>&1 || true

# Drop this project's older builds from minikube, or every rebuild fills the disk a little more.
# The one still running cannot be removed yet and goes on a later build.
repository="${ref%:*}"
for old in $(minikube -p "$profile" image ls | grep "^$repository:" | grep -vx "$ref" || true); do
  minikube -p "$profile" image rm "$old" >/dev/null 2>&1 || true
done
