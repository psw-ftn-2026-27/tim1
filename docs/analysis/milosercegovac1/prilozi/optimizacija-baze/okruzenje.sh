CS=$(grep -oE '"Database": *"[^"]+"' /c/PSW/tim1/backend/Host.Api/appsettings.Development.json | sed -E 's/.*: *"(.*)"/\1/')
export PGPASSWORD=$(echo "$CS" | sed -E 's/.*Password=([^;]*).*/\1/')
export ConnectionStrings__Database=$(echo "$CS" | sed 's/Database=explorer;/Database=explorer-perf;/')
export ASPNETCORE_ENVIRONMENT=Development ASPNETCORE_URLS=http://localhost:5077
PSQL="/c/Program Files/PostgreSQL/18/bin/psql.exe"
q(){ "$PSQL" -h localhost -U postgres -d "${DB:-explorer-perf}" -v ON_ERROR_STOP=1 "$@"; }
