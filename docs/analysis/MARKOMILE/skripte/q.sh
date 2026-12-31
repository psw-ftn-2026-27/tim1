#!/bin/bash
# psql on the separate database only
export PGPASSWORD=$(python3 -c "
import json;c=json.load(open('/home/marko/faks/semestar7/psv/projekat/tim1-bezbednost/backend/Host.Api/appsettings.Development.json'))['ConnectionStrings']['Database'];print(dict(p.split('=',1) for p in c.split(';') if p)['Password'])")
exec psql -h localhost -U postgres -d ${DB:-explorer_bezbednost} -At "$@"
