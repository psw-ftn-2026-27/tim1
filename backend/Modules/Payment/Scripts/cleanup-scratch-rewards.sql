-- Cleanup: poništava seed-scratch-rewards.sql.
-- Briše nagrade iz seed skripte, kartice ogrebane za njih i kupone tih kartica. Kupovine napravljene
-- tim kuponima ostaju. Ne dira nagrade koje su ponudili autori.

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

COMMIT;
