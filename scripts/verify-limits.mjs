// Checks the limits that stop a program from flooding the API, against a running API.
// It creates a doctor and bookings, so point it at a separate database, never at real data.
//   node scripts/verify-limits.mjs http://127.0.0.1:52700
// Run that API with ReverseProxy__TrustedAddresses__0=127.0.0.1, because this script speaks for many visitors.
const base = process.argv[2];
if (!base) throw new Error('Usage: node scripts/verify-limits.mjs <api url>');

const run = Date.now().toString(36);
let failed = 0;
const check = (name, ok, detail) => {
  if (!ok) failed++;
  console.log(`${ok ? 'ok  ' : 'FAIL'} ${name}${ok ? '' : ` -> ${JSON.stringify(detail)}`}`);
};

let visitor = 0;
const newAddress = () => `203.0.113.${++visitor}`;
async function call(method, path, { address = newAddress(), token, body, form } = {}) {
  const headers = { 'X-Forwarded-For': address, ...(token && { Authorization: `Bearer ${token}` }), ...(body && { 'Content-Type': 'application/json' }) };
  const response = await fetch(`${base}/${path}`, { method, headers, body: form ?? (body && JSON.stringify(body)) });
  const json = await response.json().catch(() => undefined);
  return { status: response.status, headers: response.headers, data: json?.data ?? json, key: json?.error?.messageKey };
}
const repeat = async (times, request) => { const all = []; for (let i = 0; i < times; i++) all.push(await request(i)); return all; };
// A few at a time: Windows refuses hundreds of connections that open in the same moment.
const together = async (times, request) => { const all = []; while (all.length < times) all.push(...await Promise.all(Array.from({ length: Math.min(40, times - all.length) }, request))); return all; };
const count = (results, status) => results.filter(r => r.status === status).length;

const email = `limits-${run}@example.com`;
const password = `Pass-${run}`;
const signUp = await call('POST', 'api/auth/register', { body: {
  displayName: 'د. حدود', specialtyId: 1, mobile: '01012345678', email, password, clinicName: 'عيادة', consultationFee: 1, followupFee: 1,
  slug: `limits-${run}`, pageTemplate: 0,
  workingDays: [0, 1, 2, 3, 4, 5, 6].map(dayOfWeek => ({ dayOfWeek, isActive: true, fromTime: '05:00 PM', toTime: '07:00 PM' })) } });
const token = signUp.data?.token;
check('sign-up works', token, signUp);
check('answers carry the security headers', signUp.headers.get('x-content-type-options') === 'nosniff' && signUp.headers.get('x-frame-options') === 'DENY');

// ── Addresses ──
const login = (address, who, word = 'wrong') => call('POST', 'api/auth/login', { address, body: { email: who, password: word } });
const oneAddress = await repeat(12, i => login('198.51.100.1', `nobody-${i}-${run}@example.com`));
check('one address gets 10 sign-in attempts a minute', count(oneAddress, 429) === 2, oneAddress.map(r => r.status));
check('another visitor behind the same proxy still signs in', (await login('198.51.100.2', email, password)).data?.token);
check('a visitor can’t pretend to be another one', (await login('198.51.100.50, 198.51.100.1', `nobody-${run}@example.com`)).status === 429);
const sameNetwork = await repeat(12, i => login(`2001:db8:1:1::${i + 1}`, `v6-${i}-${run}@example.com`));
check('the addresses of one IPv6 connection count as one', count(sameNetwork, 429) === 2, sameNetwork.map(r => r.status));

// ── Password guessing from many addresses ──
const guesses = await repeat(10, () => login(undefined, email));
check('an account stops after 10 attempts from any address', guesses.some(r => r.key === 'AUTH.ACCOUNT_LOCKED'), guesses.map(r => r.status));
check('even the right password waits', (await login(undefined, email, password)).key === 'AUTH.ACCOUNT_LOCKED');
const unknown = await repeat(11, () => login(undefined, `unknown-${run}@example.com`));
check('an email without an account answers the same way', unknown[10].key === 'AUTH.ACCOUNT_LOCKED');
check('the device that is signed in keeps working', (await call('GET', 'api/branches', { token })).status === 200);

// ── Fake bookings ──
const branchId = (await call('GET', 'api/branches', { token })).data[0].id;
const day = offset => new Date(Date.now() + offset * 864e5).toISOString().slice(0, 10);
const book = (patientMobile, appointmentDate, timeSlot = null) => call('POST', 'api/public/bookings', { body: {
  patientName: 'اسم وهمي', patientMobile, branchId, appointmentDate, timeSlot, visitType: 0, whatsappOptIn: false } });
const withoutTime = await repeat(8, i => book(`0110000000${i}`, day(2)));
check('a day of 6 times takes 6 online bookings without a time', count(withoutTime, 200) === 6 && withoutTime[7].key === 'BOOKING.DAY_FULL', withoutTime.map(r => [r.status, r.key]));
check('a free time of that day can still be booked', (await book('01100000020', day(2), '17:00:00')).status === 200);
const clinicBooking = await call('POST', 'api/appointments', { token, body: {
  patientName: 'مريض العيادة', patientMobile: '01100000030', fkBranchId: branchId, appointmentDate: day(2), visitType: 0, bookingSource: 1 } });
check('the clinic itself still adds patients to that day', clinicBooking.status === 200, clinicBooking);
const sameMobile = await repeat(6, i => book('01100000099', day(3 + i)));
check('a mobile gets 5 coming online bookings', count(sameMobile, 200) === 5 && sameMobile[5].key === 'BOOKING.TOO_MANY_FOR_MOBILE', sameMobile.map(r => [r.status, r.key]));

// ── Every endpoint ──
const cities = await together(640, () => call('GET', 'api/cities', { address: '198.51.100.3' }));
check('one address gets 600 requests a minute on an endpoint without its own limit', count(cities, 200) === 600 && count(cities, 429) === 40, count(cities, 429));
const png = Uint8Array.from([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0]);
const upload = () => { const form = new FormData(); form.append('file', new Blob([png]), 'a.png'); return call('POST', 'api/medical-documents/files', { token, form }); };
const uploads = await together(305, upload);
check('a clinic uploads 300 files a day', count(uploads, 200) === 300 && uploads.filter(r => r.key === 'FILE.DAILY_LIMIT').length === 5, uploads.map(r => r.status).slice(295));
const big = new FormData();
big.append('file', new Blob([new Uint8Array(13 * 1024 * 1024)]), 'a.png');
const tooBig = await call('PUT', 'api/doctors/photo', { token, form: big }).catch(() => ({ status: 'closed' }));
check('a request over 12 MB is refused', [400, 413, 429, 'closed'].includes(tooBig.status), tooBig.status);

console.log(failed ? `\n${failed} failed` : '\nall passed');
process.exitCode = failed ? 1 : 0;
