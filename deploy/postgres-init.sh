#!/bin/sh
(
set -eu
if [ "$DB_USERNAME" = postgres ] || [ "$DB_NAME" = postgres ]; then
    echo "Choose a non-postgres DB_USERNAME and DB_NAME for Atelier." >&2
    exit 1
fi
export DB_PASSWORD="$(cat /run/secrets/db_password)"

psql --set=ON_ERROR_STOP=1 --username postgres --dbname postgres <<'SQL'
\getenv app_user DB_USERNAME
\getenv app_password DB_PASSWORD
\getenv app_db DB_NAME
SELECT format('CREATE ROLE %I LOGIN PASSWORD %L', :'app_user', :'app_password')
WHERE :'app_user' <> 'postgres'
\gexec
SELECT format('CREATE DATABASE %I OWNER %I', :'app_db', :'app_user')
\gexec
SQL
)
