-- Seed: nagrade za današnji srpski datum, za probu kartice za grebanje.
-- Pokreće se nad bazom aplikacije posle migracija. Može se pokrenuti više puta: prvo briše
-- svoje nagrade, kartice i kupone pa ih ponovo pravi. Poništava se skriptom cleanup-scratch-rewards.sql.
--
-- Nagrade se prave nad turama sa cenom koje su već u katalogu Paymenta (najviše 3), da bi veza ka
-- turi radila, pa bar jedna takva tura mora da postoji. Autor nagrade je vlasnik ture i nju ne može
-- da dobije (kao ni onaj ko ju je kupio), zato probu radite drugim nalogom.
--
-- Kartica se grebe samo na dan grebanja (podrazumevano ponedeljak). Za drugi dan pokrenite backend sa
-- promenljivom okruženja Payment__ScratchDay, npr. Payment__ScratchDay=Tuesday.

BEGIN;

-- Korpa pamti kod primenjenog kupona, pa se prvo zaboravlja kod kupona koji se brišu.
UPDATE payment."ShoppingCarts" SET "CouponCode" = NULL
WHERE "CouponCode" IN (
    SELECT coupon."Code" FROM payment."Coupons" AS coupon
    JOIN payment."ScratchCards" AS card ON card."CouponId" = coupon."Id"
    WHERE card."RewardId"::text LIKE 'bbbbbbbb-0000-0000-0000-%');

DELETE FROM payment."Coupons"
WHERE "Id" IN (
    SELECT "CouponId" FROM payment."ScratchCards"
    WHERE "RewardId"::text LIKE 'bbbbbbbb-0000-0000-0000-%');

DELETE FROM payment."ScratchCards"
WHERE "RewardId"::text LIKE 'bbbbbbbb-0000-0000-0000-%';

DELETE FROM payment."ScratchRewards"
WHERE "Id"::text LIKE 'bbbbbbbb-0000-0000-0000-%';

INSERT INTO payment."ScratchRewards"
    ("Id", "OwnerId", "ProductId", "Percent", "Quantity", "GivenCount", "ScratchDate", "WithdrawnOn")
SELECT
    ('bbbbbbbb-0000-0000-0000-' || lpad(tours.n::text, 12, '0'))::uuid,
    tours."OwnerId",
    tours."Id",
    (ARRAY[20, 35, 50])[tours.n],
    (ARRAY[9, 5, 1])[tours.n],
    0,
    tours.today,
    NULL
FROM (
    SELECT
        product."Id",
        product."OwnerId",
        dates.today,
        row_number() OVER (ORDER BY product."Name", product."Id") AS n
    FROM payment."Products" AS product
    CROSS JOIN (SELECT (now() AT TIME ZONE 'Europe/Belgrade')::date AS today) AS dates
    WHERE product."Reference_EntityType" = 'Tour'
        AND product."Price" > 0
        -- Tura može da ima samo jednu nagradu po datumu, pa se preskače ona koja je već ima.
        AND NOT EXISTS (
            SELECT 1 FROM payment."ScratchRewards" AS reward
            WHERE reward."ProductId" = product."Id"
                AND reward."ScratchDate" = dates.today
                AND reward."WithdrawnOn" IS NULL)
) AS tours
WHERE tours.n <= 3;

COMMIT;
