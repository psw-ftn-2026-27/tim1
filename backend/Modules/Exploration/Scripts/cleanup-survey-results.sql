-- Cleanup: poništava seed-survey-results.sql.
-- Odgovori su deo reda upitnika (JSON kolona), pa brisanje tog reda briše i svih 30 odgovora.
-- Ne dira nijedan drugi upitnik.

DELETE FROM exploration."TourSurveys"
WHERE "Id" = 'aaaaaaaa-0000-0000-0000-000000000001';
