#!/bin/sh
set -eu
export POSTGRES_PASSWORD="$(od -An -N32 -tx1 /dev/urandom | tr -d ' \n')"
exec docker-entrypoint.sh postgres "$@"
