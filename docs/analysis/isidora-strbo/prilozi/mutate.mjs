// Rucno mutaciono testiranje placanja korpe (modul Payment).
//
// Za svaku mutaciju: ubaci jednu gresku u KLON repozitorijuma, prevedi, sacuvaj prevedene
// testove i vrati kod. Zatim pokreni testove paralelno, svaku mutaciju nad sopstvenom bazom:
// prvo jedinicne, pa ceo Payment.Tests ako su jedinicni prosli.
//
// Pokretanje: node mutate.mjs <klon1> [<klon2> ...] <izlazni folder>
// Skripta menja klonove, zato joj nikad ne prosledjivati radni direktorijum.
import { spawn } from 'node:child_process';
import { cpSync, mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import { join, resolve } from 'node:path';

const P = 'backend/Modules/Payment/';
const PRICING = P + 'Payment.Domain/Purchases/CartPricing.cs';
const CHECKOUT = P + 'Payment.Domain/Purchases/CartCheckout.cs';
const COUPON = P + 'Payment.Domain/Coupons/Coupon.cs';
const WALLET = P + 'Payment.Domain/Wallets/Wallet.cs';
const DISCOUNTS = P + 'Payment.Application/Checkout/CheckoutDiscounts.cs';
const CARD_READ = P + 'Payment.Infrastructure/Persistence/GiftCards/GiftCardReadRepository.cs';

// [oznaka, opis, [[fajl, staro, novo], ...]]
const MUTATIONS = [
  ['M00', 'bez izmene (kontrola)', []],
  ['M01', 'zaokruzivanje popusta ToEven umesto AwayFromZero', [[PRICING, 'MidpointRounding.AwayFromZero', 'MidpointRounding.ToEven']]],
  ['M02', 'kupon istice u samom trenutku isteka (> u >=)', [[COUPON, 'now > ExpiresAt', 'now >= ExpiresAt']]],
  ['M03', 'kupon od 1% je odbijen (< u <=)', [[COUPON, 'percent < 1 ', 'percent <= 1 ']]],
  ['M04', 'kupon se ne trosi pri placanju', [[CHECKOUT, '        coupon?.Use(now);\n', '']]],
  ['M05', 'ostatak kartice propada posle prve stavke', [[CHECKOUT, 'cardLeft -= cardShare;', 'cardLeft = 0m;']]],
  ['M06', 'udeo kartice nije ogranicen cenom stavke', [[CHECKOUT, 'Math.Min(cardLeft, itemPrice)', 'cardLeft']]],
  ['M07', 'kartica ogranicena cenom pre kupona, a ne posle', [[PRICING, 'Math.Min(giftCard.Amount, afterCoupon)', 'Math.Min(giftCard.Amount, total)']]],
  ['M08', 'tudja poklon kartica moze da plati korpu', [
    [PRICING, 'giftCard.EnsureUsableBy(cart.OwnerId, now)', 'giftCard.EnsureUsableBy(giftCard.RecipientId, now)'],
    [CHECKOUT, 'giftCard?.Use(cart.OwnerId, now)', 'giftCard?.Use(giftCard.RecipientId, now)']]],
  ['M09', 'nepostojeca kartica se precuti umesto 404', [[DISCOUNTS,
    'GetByIdAsync(giftCardId.Value)\n            ?? throw new NotFoundException("The gift card does not exist.");', 'GetByIdAsync(giftCardId.Value);']]],
  ['M10', 'istekle kartice se nude za placanje', [[CARD_READ,
    '.Where(giftCard => giftCard.RecipientId == recipientId && giftCard.UsedAt == null && giftCard.ExpiresAt >= now)',
    '.Where(giftCard => giftCard.RecipientId == recipientId && giftCard.UsedAt == null)']]],
  ['M11', 'opsti kupon vazi i za proizvode drugih prodavaca', [[PRICING, 'product.OwnerId == coupon.OwnerId', 'true']]],
  ['M12', 'opsti kupon spusta najjeftiniju stavku', [[PRICING, '.OrderByDescending(', '.OrderBy(']]],
  ['M13', 'prodavac zaradjuje umanjeno za karticu', [[CHECKOUT,
    'sellerWallet.ReceivePayment(product.Reference, product.Name, itemPrice)',
    'sellerWallet.ReceivePayment(product.Reference, product.Name, itemPrice - cardShare)']]],
  ['M14', 'kupac sa tacno dovoljno novca je odbijen (> u >=)', [[WALLET, 'price > AvailableBalance', 'price >= AvailableBalance']]],
  ['M15', 'kartica se ne moze kupiti za ceo saldo (> u >=)', [[WALLET,
    'if (amount > AvailableBalance)\n        {\n            throw new DomainException("You do not',
    'if (amount >= AvailableBalance)\n        {\n            throw new DomainException("You do not']]],
  ['M16', 'kupon se pripisuje svakoj kupovini iz korpe', [[CHECKOUT,
    'paid.Item.Reference == price.CouponReference ? coupon!.Id : null', 'coupon?.Id']]],
];

function run(args, env = {}) {
  return new Promise(done => {
    const child = spawn('dotnet', args, { env: { ...process.env, ...env } });
    let output = '';
    child.stdout.on('data', data => (output += data));
    child.stderr.on('data', data => (output += data));
    child.on('close', exit => done({ exit, output }));
  });
}

async function build(clone, out, [code, , edits]) {
  const originals = new Map();
  try {
    for (const [file, before, after] of edits) {
      const path = join(clone, file);
      const raw = readFileSync(path, 'utf8');
      if (!originals.has(path)) originals.set(path, raw);
      const text = raw.replaceAll('\r\n', '\n');
      if (text.split(before).length !== 2) throw new Error(`${code}: ocekivano tacno jedno pojavljivanje: ${before}`);
      const changed = text.replace(before, () => after);
      writeFileSync(path, raw.includes('\r\n') ? changed.replaceAll('\n', '\r\n') : changed);
    }
    const project = join(clone, P, 'Payment.Tests');
    const { exit, output } = await run(['build', project, '-v', 'q', '-nologo']);
    if (exit !== 0) throw new Error(`${code} se ne prevodi:\n${output.slice(-1500)}`);
    cpSync(join(project, 'bin/Debug/net10.0'), join(out, code), { recursive: true });
  } finally {
    for (const [path, raw] of originals) writeFileSync(path, raw);
  }
}

async function test(out, code) {
  const env = { EXPLORER_TEST_DATABASE: `Host=localhost;Port=5432;Database=explorer-${code.toLowerCase()};Username=postgres;Password=admin` };
  const dll = join(out, code, 'Payment.Tests.dll');
  let record;
  for (const [stage, extra] of [['jedinicni', ['--filter', 'FullyQualifiedName~.Unit.']], ['svi', []]]) {
    const start = Date.now();
    const { exit, output } = await run(['test', dll, '--logger', 'console;verbosity=normal', ...extra], env);
    writeFileSync(join(out, `${code}-${stage}.log`), output);
    const failed = [...new Set([...output.matchAll(/^\s+Failed (Payment\S+)/gm)].map(match => match[1]))];
    record = { code, stage, exit, total: output.match(/Total tests:\s*(\d+)/)?.[1], failed, seconds: Math.round((Date.now() - start) / 1000) };
    if (exit !== 0) break;
  }
  console.log(JSON.stringify(record));
  return record;
}

async function pool(items, workers, work) {
  const queue = [...items];
  const results = [];
  await Promise.all(workers.map(async worker => {
    while (queue.length) results.push(await work(queue.shift(), worker));
  }));
  return results;
}

const paths = process.argv.slice(2).map(path => resolve(path));
const out = paths.pop();
mkdirSync(out);
const start = Date.now();
await pool(MUTATIONS, paths, (mutation, clone) => build(clone, out, mutation));
console.log(`prevedeno za ${Math.round((Date.now() - start) / 1000)} s`);
const records = await pool(MUTATIONS.map(([code]) => code), [1, 2, 3, 4, 5, 6], code => test(out, code));
records.sort((a, b) => a.code.localeCompare(b.code));
writeFileSync(join(out, 'rezultati.json'), JSON.stringify(records.map(record => ({
  ...record, opis: MUTATIONS.find(([code]) => code === record.code)[1] })), null, 1));
console.log(`ukupno ${Math.round((Date.now() - start) / 1000)} s`);
