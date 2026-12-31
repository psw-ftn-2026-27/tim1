#!/bin/bash
# usage: server.sh ENV PORT ; starts the already built host against the separate database
S=/tmp/claude-1000/s/341585846845/scratchpad
cd /home/marko/faks/semestar7/psv/projekat/tim1-bezbednost/backend/Host.Api
PW=$(python3 -c "
import json;c=json.load(open('appsettings.Development.json'))['ConnectionStrings']['Database'];print(dict(p.split('=',1) for p in c.split(';') if p)['Password'])")
export ASPNETCORE_ENVIRONMENT=${1:-Development} ASPNETCORE_URLS=http://127.0.0.1:${2:-5100}
export ConnectionStrings__Database="Host=localhost;Port=5432;Database=${DB:-explorer_bezbednost};Username=postgres;Password=$PW"
export Images__RootFolder=$S/images Email__Host=127.0.0.1 Email__Port=1125 Email__ClientBaseUrl=http://localhost:4300 RateLimiting__PublicFormRequestsPerHour=${RL:-100}
exec dotnet bin/Debug/net10.0/Host.Api.dll
