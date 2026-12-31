// Calls every endpoint of the controllers as a visitor, an assistant, another doctor and the admin, against a running API.
// A new endpoint is tested by itself. When this script fails for it, decide who may open it, then add it to a list below.
// It creates and deletes data, so point it at a separate database, never at real data.
//   node scripts/verify-access.mjs http://127.0.0.1:52700
// ADMIN_EMAIL and ADMIN_PASSWORD must match the Admin section that API runs with. Run that API with a PaymentAccounts__InstaPay__Account and
// ReverseProxy__TrustedAddresses__0=127.0.0.1, because this script speaks for many visitors.
import { readdirSync, readFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';

const base = process.argv[2];
if (!base) throw new Error('Usage: node scripts/verify-access.mjs <api url>');

// Open without signing in
const PUBLIC = [
  'POST api/auth/register', 'POST api/auth/login', 'POST api/auth/login-assistant', 'POST api/auth/login-admin',
  'POST api/auth/refresh', 'POST api/auth/logout', 'GET api/auth/check-slug/1',
  'GET api/cities', 'GET api/governorates', 'GET api/specialties', 'GET api/subscriptions/plans', 'GET api/subscriptions/trial-days',
  'GET api/public/human-check', 'POST api/public/bookings', 'POST api/public/demo-requests',
  'GET api/public/doctors/1', 'GET api/public/doctors/1/slots',
  'GET api/public/patient-records/1', 'GET api/public/patient-records/1/photos', 'GET api/public/patient-records/1/documents',
  'GET uploads/1', 'GET api/webhooks/whatsapp', 'POST api/webhooks/whatsapp',
];
// Open to assistants. Everything else of the clinic is for the doctor only.
const ASSISTANT = [
  /^\w+ api\/appointments(?!\/1$)/, /^(GET|PUT|POST) api\/appointments\/1$/, /^(GET|PUT|POST) api\/patients(\/1|\/by-mobile|\/GetWithPaging)?$/,
  /^GET api\/branches$/, /^GET api\/doctor-settings\/payment-methods$/,
  /^GET api\/accounts\/(patients(\/1)?|charge-titles|payments\/1\/attachment)$/, /^POST api\/accounts\/(charges|charges\/1\/payments|attachments)$/,
  /^GET api\/medical-documents\/(by-patient\/1|files)$/, /^POST api\/medical-documents(\/files)?$/,
];

const run = Date.now().toString(36);
let passed = 0;
let failed = 0;
const check = (name, ok, detail) => {
  if (ok) passed++;
  else failed++;
  if (!ok) console.log(`FAIL ${name} -> ${JSON.stringify(detail)}`);
};

let visitor = 0;
async function call(method, path, token, body) {
  const address = `10.${20 + ((visitor >> 8) & 127)}.${visitor & 255}.7`;
  visitor++;
  const headers = { 'X-Forwarded-For': address, 'Content-Type': 'application/json', ...(token && { Authorization: `Bearer ${token}` }) };
  let response = await fetch(`${base}/${path}`, { method, headers, body: method === 'GET' ? undefined : JSON.stringify(body ?? {}) });
  // The endpoint takes a file
  if (response.status === 415) {
    delete headers['Content-Type'];
    const form = new FormData();
    form.append('file', new Blob(['x']), 'a.png');
    response = await fetch(`${base}/${path}`, { method, headers, body: form });
  }
  const text = await response.text();
  let json;
  try { json = JSON.parse(text); } catch { /* a file or an empty body */ }
  return { status: response.status, data: json?.data ?? json, key: json?.error?.messageKey, text };
}

// ── Every endpoint, read from the code of the controllers ──
const folder = fileURLToPath(new URL('../Sehatak.Api/Controllers/', import.meta.url));
const code = readdirSync(folder, { recursive: true }).filter((f) => f.endsWith('Controller.cs')).map((f) => readFileSync(folder + f, 'utf8'));
const actions = (text) => [...text.matchAll(/\[Http(Get|Post|Put|Delete)(?:\("([^"]*)"\))?\]/g)].map((m) => [m[1].toUpperCase(), m[2] ?? '']);
const inherited = actions(code.find((text) => text.includes('class GenericBaseController')));
const endpoints = new Set();
for (const text of code) {
  if (text.includes('class GenericBaseController')) continue;
  const root = text.match(/\[Route\("([^"]*)"\)\]/)[1];
  for (const [method, path] of [...actions(text), ...(/: GenericBaseController</.test(text) ? inherited : [])]) {
    const full = path.startsWith('/') ? path.slice(1) : [root, path].filter(Boolean).join('/');
    endpoints.add(`${method} ${full.replace(/\{[^}]*\}/g, '1')}`);
  }
}
console.log(`${endpoints.size} endpoints`);

const workingDays = [0, 1, 2, 3, 4, 5, 6].map((dayOfWeek) => ({ dayOfWeek, isActive: true, fromTime: '12:00 AM', toTime: '11:40 PM' }));
const signUp = async (name) => (await call('POST', 'api/auth/register', null, {
  displayName: `د. ${name}`, specialtyId: 1, mobile: '01012345678', email: `${name}-${run}@example.com`, password: `Pass-${run}`, clinicName: 'عيادة',
  consultationFee: 300, followupFee: 150, slug: `${name}-${run}`, pageTemplate: 0, workingDays })).data.token;
const A = await signUp('access-a');
const B = await signUp('access-b');
const admin = (await call('POST', 'api/auth/login-admin', null, { email: process.env.ADMIN_EMAIL, password: process.env.ADMIN_PASSWORD })).data?.token;

// Assistants need a plan that has them
const receipt = new FormData();
receipt.append('file', new Blob([new Uint8Array([0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a, ...new Array(40).fill(0)])], { type: 'image/png' }), 'r.png');
for (const [name, value] of Object.entries({ plan: 2, billingCycle: 0, paymentMethod: 'instapay' })) receipt.append(name, value);
await fetch(`${base}/api/subscriptions/upload-receipt`, { method: 'POST', headers: { Authorization: `Bearer ${A}` }, body: receipt });
const { id: subscriptionId } = (await call('GET', 'api/subscriptions/current', A)).data;
await call('POST', `api/admin/subscriptions/${subscriptionId}/activate`, admin, { plan: 2, billingCycle: 0 });

const assistantEmail = `access-s-${run}@example.com`;
const added = await call('POST', 'api/assistants', A, { name: 'مساعد', email: assistantEmail, password: `Pass-${run}`, isActive: true });
const S = (await call('POST', 'api/auth/login-assistant', null, { email: assistantEmail, password: `Pass-${run}` })).data?.token;
check('everyone signed in', A && B && S && admin, { A: !!A, B: !!B, S: !!S, admin: !!admin, added });
if (failed) process.exit(1);

// The same token with one letter of its signature changed, and one whose role was edited
const forged = A.slice(0, -10) + (A.at(-10) === 'x' ? 'y' : 'x') + A.slice(-9);
const [head, payload, signature] = A.split('.');
const edited = [head, Buffer.from(Buffer.from(payload, 'base64url').toString().replaceAll('"Doctor"', '"Admin"')).toString('base64url'), signature].join('.');

// Refused before anything is read or changed, so an endpoint can be called with an empty body
for (const endpoint of endpoints) {
  const [method, path] = endpoint.split(' ');
  const isPublic = PUBLIC.includes(endpoint);
  const isAdmin = path.startsWith('api/admin/');
  if (isPublic) continue;

  check(`a visitor is refused ${endpoint}`, (await call(method, path)).status === 401);
  check(`a forged token is refused ${endpoint}`, (await call(method, path, forged)).status === 401 && (await call(method, path, edited)).status === 401);
  if (isAdmin) {
    check(`a doctor is refused ${endpoint}`, (await call(method, path, B)).status === 403);
    check(`an assistant is refused ${endpoint}`, (await call(method, path, S)).status === 403);
  } else {
    const byAssistant = (await call(method, path, S)).status;
    const isOpen = ASSISTANT.some((pattern) => pattern.test(endpoint)) && endpoint !== 'DELETE api/appointments/1';
    check(`an assistant is ${isOpen ? 'let into' : 'refused'} ${endpoint}`, isOpen ? byAssistant !== 403 : byAssistant === 403, byAssistant);
    if (endpoint !== 'PUT api/auth/password')
      check(`the admin is refused ${endpoint}`, (await call(method, path, admin)).status === 403);
  }
}

// ── The rows of one doctor, asked for by another ──
const today = new Intl.DateTimeFormat('en-CA', { timeZone: 'Africa/Cairo' }).format(Date.now());
const list = async (path, token) => (await call('GET', path, token)).data;
const branch = (await list('api/branches', A))[0];
const booked = await call('POST', 'api/appointments', A, { patientName: 'مريض سري', patientMobile: '01234567890', fkBranchId: branch.id, appointmentDate: today, visitType: 0, bookingSource: 2 });
const booking = booked.data;
check('the first doctor books', booking, booked.text);
const patientId = booking.fkPatientId;
await call('POST', `api/appointments/check-in/${booking.id}`, A);
await call('POST', `api/appointments/start-exam/${booking.id}`, A);
const visit = (await call('POST', 'api/visits', A, { fkAppointmentId: booking.id, notes: 'سر', prescription: { items: [{ drugName: 'Panadol' }], photos: [] }, requests: [] })).data;
const charge = (await call('POST', 'api/accounts/charges', A, { patientId, title: 'جلسة', amount: 500, date: today })).data;
await call('POST', 'api/medical-documents', A, { fkPatientId: patientId, documentType: 0, title: 'تحليل', documentDate: today, files: [] });
const assistant = (await list('api/assistants', A))[0];
check('the first doctor has the data', patientId && visit?.id && charge && assistant, { patientId, visit, charge });

const doctorA = await list('api/doctors/me', A);
const before = JSON.stringify([await list(`api/patients/${patientId}`, A), await list(`api/appointments/${booking.id}`, A), await list('api/branches', A), await list('api/assistants', A), doctorA, await list(`api/accounts/patients/${patientId}`, A)]);
const chargeId = charge.id ?? charge.chargeId ?? (await list(`api/accounts/patients/${patientId}`, A)).charges.find((c) => c.chargeId)?.chargeId;
const appointment = await list(`api/appointments/${booking.id}`, A);
const patient = await list(`api/patients/${patientId}`, A);
const attacks = [
  ['GET', `api/patients/${patientId}`], ['PUT', 'api/patients', { ...patient, name: 'اتغير' }], ['DELETE', `api/patients/${patientId}`],
  ['GET', `api/patients/${patientId}/access-link`], ['POST', `api/patients/${patientId}/access-link/regenerate`], ['GET', `api/patients/${patientId}/shared-record`], ['PUT', `api/patients/${patientId}/shared-record/people`, [patientId]],
  ['GET', `api/appointments/${booking.id}`], ['PUT', 'api/appointments', { ...appointment, notes: 'اتغير' }], ['DELETE', `api/appointments/${booking.id}`],
  ...['confirm', 'check-in', 'start-exam', 'complete', 'cancel', 'no-show', 'prioritize', 'collect-fee'].map((step) => ['POST', `api/appointments/${step}/${booking.id}`]),
  ['POST', `api/appointments/change-patient/${booking.id}`, { patientId }], ['GET', `api/appointments/${booking.id}/payment-attachment`],
  ['POST', 'api/appointments', { fkPatientId: patientId, patientName: 'x y', patientMobile: '01234567890', fkBranchId: branch.id, appointmentDate: today, visitType: 0, bookingSource: 2 }],
  ['GET', `api/visits/${visit?.id}`], ['PUT', 'api/visits', { ...visit, notes: 'اتغير' }], ['POST', 'api/visits', { fkAppointmentId: booking.id, notes: 'اتغير' }],
  ['GET', `api/prescriptions/${visit?.prescription?.id}`],
  ['PUT', 'api/branches', { ...branch, name: 'اتغير' }], ['GET', `api/branches/${branch.id}`], ['DELETE', `api/branches/${branch.id}`],
  ['GET', `api/assistants/${assistant?.id}`], ['PUT', 'api/assistants', { ...assistant, password: 'Stolen-pass-1' }], ['DELETE', `api/assistants/${assistant?.id}`],
  ['PUT', `api/accounts/charges/${chargeId}`, { patientId, title: 'x', amount: 1, date: today }], ['DELETE', `api/accounts/charges/${chargeId}`],
  ['POST', `api/accounts/charges/${chargeId}/payments`, { amount: 100, date: today, paymentMethod: 0 }], ['POST', 'api/accounts/charges', { patientId, title: 'x', amount: 1, date: today }],
  ['POST', 'api/medical-documents', { fkPatientId: patientId, documentType: 0, title: 'x', documentDate: today, files: ['a.png'] }],
  ['GET', `api/doctors/${doctorA.id}`], ['PUT', 'api/doctors', { ...doctorA, displayName: 'اتغير' }],
];
for (const [method, path, body] of attacks) {
  const result = await call(method, path, B, body);
  check(`another doctor is refused ${method} ${path}`, result.status >= 400 && result.status < 500 && !result.text.includes('مريض سري'), [result.status, result.text.slice(0, 200)]);
}
for (const path of [`api/visits/by-patient/${patientId}`, `api/medical-documents/by-patient/${patientId}`, `api/accounts/patients/${patientId}`, 'api/patients', 'api/appointments', 'api/visits', 'api/prescriptions', 'api/accounts/debt', `api/accounts/days/${today}`, 'api/appointments/queue/today', 'api/appointments/waiting-screen', 'api/dashboard/overview', 'api/whatsapp-messages', 'api/doctors', 'api/branches', 'api/assistants', 'api/subscriptions']) {
  const { status, text } = await call('GET', path, B);
  check(`another doctor sees nothing in ${path}`, status < 500 && !/مريض سري|01234567890|"سر"|access-a|access-s/.test(text), [status, text.slice(0, 200)]);
}
const after = JSON.stringify([await list(`api/patients/${patientId}`, A), await list(`api/appointments/${booking.id}`, A), await list('api/branches', A), await list('api/assistants', A), await list('api/doctors/me', A), await list(`api/accounts/patients/${patientId}`, A)]);
check('nothing of the first doctor changed', before === after, { before, after });

// ── What someone can’t give themselves ──
await call('PUT', 'api/doctors', B, { ...(await list('api/doctors/me', B)), id: doctorA.id, isActive: false, trialEndDate: '2099-01-01T00:00:00Z' });
await call('POST', 'api/subscriptions', B, { plan: 3, status: 1, expiresAt: '2099-01-01T00:00:00Z' });
await call('PUT', 'api/subscriptions', B, { id: 1, plan: 3, status: 1, expiresAt: '2099-01-01T00:00:00Z' });
const plan = (await call('GET', 'api/subscriptions/current', B)).text;
check('a doctor can’t give themselves a plan or a longer trial', !plan.includes('2099'), plan.slice(0, 300));
check('no password or its hash comes back', !/passwordHash|password_hash|\$2[aby]\$/i.test((await call('GET', 'api/doctors/me', B)).text + (await call('GET', 'api/assistants', A)).text + (await call('GET', 'api/doctors', B)).text));

// ── A stopped assistant, and files by a made-up path ──
await call('PUT', 'api/assistants', A, { ...assistant, isActive: false });
check('a stopped assistant is out at once', (await call('GET', 'api/patients', S)).status === 401);
for (const path of ['uploads/..%2f..%2fappsettings.json', 'uploads/%2e%2e/appsettings.json', 'uploads/private/medical/1/a.png', 'uploads/medical/1/a.png', 'uploads/receipts/1/a.png', 'uploads/documents/1/a.png', 'uploads/C:%5cWindows%5cwin.ini', 'appsettings.json', 'swagger/index.html'])
  check(`nothing at ${path}`, (await call('GET', path)).status === 404);
for (const name of ['..%2f..%2fappsettings.json', '%2e%2e%5cappsettings.json'])
  check(`no medical file at ${name}`, [400, 404].includes((await call('GET', `api/prescriptions/photos?name=${name}&fileName=${name}`, A)).status));

console.log(`\n${passed} passed, ${failed} failed`);
process.exitCode = failed ? 1 : 0;
