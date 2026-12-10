-- Seed: jedan upitnik autora explorer1 sa 30 anonimnih odgovora, za probu stranice rezultata.
-- Pokreće se nad bazom aplikacije posle migracija. Može se pokrenuti više puta: prvo briše
-- svoj upitnik pa ga ponovo pravi. Poništava se skriptom cleanup-survey-results.sql.
--
-- Odgovori nisu povezani sa pravim korisnicima: UserId je izveden iz rednog broja i ne postoji u Identity.
-- Raspored lokacija: 14 odgovora oko centra Novog Sada, 9 oko Petrovaradina, 7 raširenih po Vojvodini,
-- pa najtraženija oblast jasno postoji. Svaki šesti odgovor nema tip prevoza.

BEGIN;

DELETE FROM exploration."TourSurveys"
WHERE "Id" = 'aaaaaaaa-0000-0000-0000-000000000001';

INSERT INTO exploration."TourSurveys" ("Id", "AuthorId", "Name", "Description", "Status", "Responses")
SELECT
    'aaaaaaaa-0000-0000-0000-000000000001'::uuid,
    '20000000-0000-0000-0000-000000000001'::uuid, -- explorer1@explorer.dev
    '[Seed] Kakve ture želite u Vojvodini?',
    'Probni upitnik sa 30 odgovora za proveru stranice rezultata.',
    'Published',
    jsonb_agg(
        jsonb_build_object(
            'Id', md5('seed-response-' || n)::uuid,
            'UserId', md5('seed-user-' || n)::uuid,
            -- TourDifficulty u JSON-u: 0 Easy, 1 Moderate, 2 Hard
            'Difficulties', CASE
                WHEN n % 7 = 0 THEN '[0,1,2]'
                WHEN n % 5 = 0 THEN '[0]'
                WHEN n % 5 = 1 THEN '[1]'
                WHEN n % 5 = 2 THEN '[0,1]'
                WHEN n % 5 = 3 THEN '[1,2]'
                ELSE '[2]'
            END::jsonb,
            'Tags', (
                SELECT jsonb_agg(DISTINCT (ARRAY['history', 'nature', 'food', 'museums', 'architecture', 'family',
                                                 'adventure', 'photography', 'nightlife', 'culture', 'wine', 'hiking'])[((n * 7 + j * 5) % 12) + 1])
                FROM generate_series(0, n % 4) AS j
            ),
            'Location', jsonb_build_object('Latitude', round(lat, 5), 'Longitude', round(lon, 5)),
            'Transport', CASE
                WHEN n % 6 = 0 THEN NULL
                ELSE (ARRAY['Walking', 'Bicycle', 'Car'])[(n % 3) + 1]
            END
        )
        ORDER BY n
    )
FROM (
    SELECT
        n,
        CASE
            WHEN n <= 14 THEN 45.2671 + ((n * 37) % 17 - 8) / 1000.0
            WHEN n <= 23 THEN 45.2517 + ((n * 29) % 17 - 8) / 1000.0
            ELSE (ARRAY[45.77, 46.10, 45.38, 45.20, 45.00, 45.25, 45.57])[n - 23]
        END AS lat,
        CASE
            WHEN n <= 14 THEN 19.8335 + ((n * 53) % 23 - 11) / 1000.0
            WHEN n <= 23 THEN 19.8650 + ((n * 41) % 23 - 11) / 1000.0
            ELSE (ARRAY[19.11, 19.67, 20.39, 19.93, 19.82, 19.39, 19.64])[n - 23]
        END AS lon
    FROM generate_series(1, 30) AS n
) AS points;

COMMIT;
