// End-to-end checks of the patient accounts (charges, payments and the totals) against a running API.
// It creates doctors, patients and bookings, so point it at a separate database, never at real data.
//   node scripts/verify-accounts.mjs http://localhost:52700
// ADMIN_EMAIL and ADMIN_PASSWORD must match the Admin section that API runs with.
const base = process.argv[2];
if (!base) throw new Error('Usage: node scripts/verify-accounts.mjs <api url>');

const run = Date.now().toString(36);
let passed = 0;
let failed = 0;
const check = (name, ok, detail) => {
  if (ok) passed++;
  else failed++;
  console.log(`${ok ? 'ok  ' : 'FAIL'} ${name}${ok ? '' : ` -> ${JSON.stringify(detail)}`}`);
};

async function call(method, path, token, body) {
  const headers = { ...(token && { Authorization: `Bearer ${token}` }), ...(body && { 'Content-Type': 'application/json' }) };
  const response = await fetch(`${base}/api/${path}`, { method, headers, body: body && JSON.stringify(body) });
  const json = await response.json().catch(() => undefined);
  return { status: response.status, data: json?.data ?? json, key: json?.error?.messageKey };
}

const cairo = (days = 0) => new Intl.DateTimeFormat('en-CA', { timeZone: 'Africa/Cairo' }).format(Date.now() + days * 864e5);
const today = cairo();
const yesterday = cairo(-1);
const PASSWORD = `Pass-${run}`;

async function register(name) {
  const email = `${name}-${run}@example.com`;
  const workingDays = [0, 1, 2, 3, 4, 5, 6].map((dayOfWeek) => ({ dayOfWeek, isActive: true, fromTime: '12:00 AM', toTime: '11:40 PM' }));
  const result = await call('POST', 'auth/register', null, {
    displayName: `د. ${name}`, specialtyId: 1, mobile: '01012345678', email, password: PASSWORD, clinicName: 'عيادة الاختبار',
    consultationFee: 300, followupFee: 150, slug: `${name}-${run}`, pageTemplate: 0, workingDays,
  });
  return { token: result.data.token, email };
}

const { token: A, email: emailA } = await register('acc-a');
const { token: B } = await register('acc-b');
const branch = (await call('GET', 'branches', A)).data[0];
const walkIn = async (patientMobile, extra = {}) => (await call('POST', 'appointments', A, {
  patientName: 'مريض الحسابات', patientMobile, fkBranchId: branch.id, appointmentDate: today, visitType: 0, bookingSource: 2, ...extra })).data;
const account = async (id) => (await call('GET', `accounts/patients/${id}`, A)).data;
const day = async (date) => (await call('GET', `accounts/days/${date}`, A)).data;
const charge = (token, body) => call('POST', 'accounts/charges', token, { title: 'حشو', amount: 500, date: today, ...body });
const pay = (token, id, body) => call('POST', `accounts/charges/${id}/payments`, token, { amount: 100, date: today, paymentMethod: 0, ...body });

// ── Visit fees ──
const visit = await walkIn('01200000001');
const patientId = visit.fkPatientId;
check('a fee isn’t owed before the patient arrives', (await account(patientId)).charged === 0);
await call('POST', `appointments/check-in/${visit.id}`, A);
let state = await account(patientId);
check('it’s owed once they arrive', state.charged === 300 && state.remaining === 300 && state.charges[0].appointmentId === visit.id, state);
await call('POST', `appointments/collect-fee/${visit.id}`, A);
await call('POST', `appointments/collect-fee/${visit.id}`, A);
state = await day(today);
check('a collected fee counts once, today, as cash', state.totals.received === 300 && state.totals.receivedCash === 300 && state.payments.length === 1, state);
const prepaid = await walkIn('01200000002', { paymentStatus: 1, paymentMethod: 0 });
check('a fee paid while booking counts too', (await day(today)).totals.received === 600);
await call('PUT', 'appointments', A, { ...prepaid, paymentStatus: 0 });
check('and stops counting when it’s set back to unpaid', (await day(today)).totals.received === 300);

// ── Charges and payments ──
check('a charge can be added with a first payment', (await charge(A, { patientId, title: 'تقويم', amount: 10000, date: yesterday, paidNow: 2000, paymentMethod: 1 })).status === 200);
state = await account(patientId);
const braces = state.charges.find((c) => c.title === 'تقويم');
check('charged, paid and remaining add up', state.charged === 10300 && state.paid === 2300 && state.remaining === 8000, state);
check('an instalment on another day', (await pay(A, braces.chargeId, { amount: 1500.5 })).status === 200);
state = { today: await day(today), yesterday: await day(yesterday) };
check('the work counts on its own day', state.yesterday.totals.charged === 10000 && state.today.totals.charged === 300, state);
check('each payment counts on the day it was received', state.yesterday.totals.receivedElectronic === 2000 && state.today.totals.received === 1800.5, state);
const month = (await call('GET', `accounts/months/${Number(today.slice(0, 4))}/${Number(today.slice(5, 7))}`, A)).data;
check('the month shows the same totals', month.find((d) => d.date === today).received === 1800.5, month);
check('the dashboard shows the same number for today', (await call('GET', 'dashboard/overview', A)).data.today.collected === 1800.5);

for (const [name, request, key] of [
  ['more than what is left', pay(A, braces.chargeId, { amount: 7000 }), 'ACCOUNTS.MORE_THAN_REMAINING'],
  ['a payment of zero', pay(A, braces.chargeId, { amount: 0 }), 'ACCOUNTS.INVALID_AMOUNT'],
  ['a negative payment', pay(A, braces.chargeId, { amount: -50 }), 'ACCOUNTS.INVALID_AMOUNT'],
  ['a payment tomorrow', pay(A, braces.chargeId, { date: cairo(1) }), 'ACCOUNTS.INVALID_DATE'],
  ['a charge without a name', charge(A, { patientId, title: ' ' }), 'ACCOUNTS.TITLE_REQUIRED'],
  ['paying more than the charge at once', charge(A, { patientId, paidNow: 501 }), 'ACCOUNTS.MORE_THAN_REMAINING'],
  ['deleting a charge that has payments', call('DELETE', `accounts/charges/${braces.chargeId}`, A), 'ACCOUNTS.HAS_PAYMENTS'],
  ['an amount below what was paid', call('PUT', `accounts/charges/${braces.chargeId}`, A, { title: 'تقويم', amount: 3000, date: yesterday }), 'ACCOUNTS.LESS_THAN_PAID'],
]) {
  const result = await request;
  check(`refuses ${name}`, result.status === 400 && result.key === key, result);
}

await charge(A, { patientId, title: 'خلع', amount: 400 });
const extraction = (await account(patientId)).charges.find((c) => c.title === 'خلع');
const race = await Promise.all([1, 2, 3, 4].map(() => pay(A, extraction.chargeId, { amount: 300 })));
check('4 payments at the same moment can’t pass what is left', race.filter((r) => r.status === 200).length === 1, race);
const payment = (await account(patientId)).charges.find((c) => c.title === 'خلع').payments[0];
check('the doctor can delete a payment, then its charge', (await call('DELETE', `accounts/payments/${payment.paymentId}`, A)).status === 200
  && (await call('DELETE', `accounts/charges/${extraction.chargeId}`, A)).status === 200);
check('the doctor can change the amount', (await call('PUT', `accounts/charges/${braces.chargeId}`, A, { title: 'تقويم', amount: 9000, date: yesterday })).status === 200
  && (await account(patientId)).remaining === 5499.5);

// ── Lists ──
const balances = async (query) => (await call('GET', `accounts/patients?${query}`, A)).data;
const owing = await balances('onlyOwing=true');
check('the list of debts has this patient only', owing.list.length === 1 && owing.list[0].remaining === 5499.5, owing);
check('the search finds by mobile', (await balances('search=01200000001')).list.length === 1 && (await balances('search=0999')).list.length === 0);
const debt = (await call('GET', 'accounts/debt', A)).data;
check('the total debt', debt.remaining === 5499.5 && debt.patientsCount === 1, debt);
check('names used before are offered again', (await call('GET', 'accounts/charge-titles', A)).data.join() === 'تقويم');

// ── Another doctor ──
check('another doctor sees nothing', (await call('GET', `accounts/patients/${patientId}`, B)).status === 404
  && (await call('GET', 'accounts/patients', B)).data.list.length === 0 && (await call('GET', `accounts/days/${today}`, B)).data.totals.received === 0);
check('and changes nothing', (await charge(B, { patientId })).status === 404 && (await pay(B, braces.chargeId)).status === 404
  && (await call('DELETE', `accounts/charges/${braces.chargeId}`, B)).status === 404
  && (await call('DELETE', `accounts/payments/${braces.payments[0].paymentId}`, B)).status === 404);

// ── The assistant ──
const admin = (await call('POST', 'auth/login-admin', null, { email: process.env.ADMIN_EMAIL, password: process.env.ADMIN_PASSWORD })).data.token;
const subscriptions = (await call('POST', 'admin/subscriptions/GetWithPaging', admin, { pageNumber: 1, pageSize: 50 })).data.list;
const activated = await call('POST', `admin/subscriptions/${subscriptions.find((s) => s.doctorEmail === emailA)?.id}/activate`, admin, { plan: 2, billingCycle: 0 });
check('the paid plan is on, so an assistant can be added', activated.status === 200, activated);

const email = `helper-${run}@example.com`;
await call('POST', 'assistants', A, { name: 'مساعد', email, password: PASSWORD, isActive: true });
const S = (await call('POST', 'auth/login-assistant', null, { email, password: PASSWORD })).data.token;
check('an assistant adds a charge and a payment', (await charge(S, { patientId, title: 'تنظيف' })).status === 200 && (await pay(S, braces.chargeId)).status === 200);
check('and sees what the patient owes', (await call('GET', `accounts/patients/${patientId}`, S)).data.remaining === 5899.5
  && (await call('GET', 'accounts/patients', S)).status === 200);
const refused = await Promise.all([
  call('GET', `accounts/days/${today}`, S), call('GET', 'accounts/months/2026/1', S), call('GET', 'accounts/debt', S),
  call('PUT', `accounts/charges/${braces.chargeId}`, S, { title: 'x', amount: 1, date: today }),
  call('DELETE', `accounts/charges/${braces.chargeId}`, S), call('DELETE', `accounts/payments/${braces.payments[0].paymentId}`, S),
]);
check('but not the totals of the clinic, and can’t change or delete', refused.every((r) => r.status === 403), refused.map((r) => r.status));

// ── The file of an electronic transfer ──
const png = Buffer.from('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==', 'base64');
const pdf = Buffer.from('%PDF-1.4\n%%EOF\n');
const upload = async (token, content) => {
  const form = new FormData();
  form.append('file', new Blob([content]), 'transfer');
  const response = await fetch(`${base}/api/accounts/attachments`, { method: 'POST', headers: token ? { Authorization: `Bearer ${token}` } : {}, body: form });
  const json = await response.json().catch(() => undefined);
  return { status: response.status, data: json?.data, key: json?.error?.messageKey };
};
const open = async (token, path) => {
  const response = await fetch(`${base}/api/${path}`, { headers: token ? { Authorization: `Bearer ${token}` } : {} });
  return { status: response.status, type: response.headers.get('content-type'), body: Buffer.from(await response.arrayBuffer()) };
};
const sameFile = (file, content, type) => file.status === 200 && file.type === type && file.body.equals(content);
const visitById = async (id) => (await call('GET', `appointments/${id}`, A)).data;

const picture = (await upload(S, png)).data;
const document = (await upload(A, pdf)).data;
check('a picture and a PDF upload', /^[0-9a-f]{32}\.png$/.test(picture) && /^[0-9a-f]{32}\.pdf$/.test(document), [picture, document]);
check('anything else is refused', (await upload(A, '<script>alert(1)</script>')).key === 'FILE.INVALID_IMAGE_OR_PDF');
const tooLarge = Buffer.alloc(10 * 1024 * 1024 + 1); png.copy(tooLarge);
check('so is a file over 10 MB', (await upload(A, tooLarge)).key === 'FILE.TOO_LARGE');
check('and one without signing in', (await upload(null, png)).status === 401);

const transferPatient = (await walkIn('01200000009')).fkPatientId;
await charge(S, { patientId: transferPatient, title: 'زراعة', paidNow: 100, paymentMethod: 1, attachment: picture });
const implant = async () => (await account(transferPatient)).charges.find((c) => c.title === 'زراعة');
const { chargeId: implantId } = await implant();
await pay(A, implantId, { paymentMethod: 1, attachment: document });
await pay(A, implantId, { paymentMethod: 1 });
await pay(A, implantId, { paymentMethod: 0, attachment: picture });
let transfers = (await implant()).payments;
check('the file is optional, and only for electronic payments', transfers.map((p) => p.hasAttachment).join() === 'true,true,false,false', transfers);
const [first, second, third] = transfers.map((p) => `accounts/payments/${p.paymentId}/attachment`);
check('the doctor and the assistant open it', sameFile(await open(A, first), png, 'image/png') && sameFile(await open(S, second), pdf, 'application/pdf'));
check('a payment without a file has none to open', (await open(A, third)).status === 404);
check('another doctor and a visitor can’t open it', (await open(B, first)).status === 404 && (await open(null, first)).status === 401);

const { data: chargeB } = await call('POST', 'appointments', B, { patientName: 'مريض آخر', patientMobile: '01200000010',
  fkBranchId: (await call('GET', 'branches', B)).data[0].id, appointmentDate: today, visitType: 0, bookingSource: 2 });
const doctorA = (await visitById(visit.id)).fkDoctorId;
const stolen = await Promise.all([picture, `../${doctorA}/${picture}`, `..\\${doctorA}\\${picture}`].map((attachment) =>
  call('POST', `appointments/collect-fee/${chargeB.id}`, B, { paymentMethod: 1, attachment })));
check('another doctor can’t attach it to their own payment', stolen.every((r) => r.key === 'FILE.NOT_FOUND'), stolen);

await call('DELETE', `accounts/payments/${transfers[0].paymentId}`, A);
check('deleting a payment deletes its file', (await pay(A, implantId, { paymentMethod: 1, attachment: picture })).key === 'FILE.NOT_FOUND');

const feeFile = (id) => `appointments/${id}/payment-attachment`;
const cashBooking = await walkIn('01200000011');
const collected = await call('POST', `appointments/collect-fee/${cashBooking.id}`, S, { paymentMethod: 1, attachment: (await upload(S, png)).data });
let fee = await visitById(cashBooking.id);
check('collecting a fee can change it to electronic, with a file', collected.status === 200 && fee.paymentMethod === 1 && fee.hasPaymentAttachment
  && !fee.paymentAttachment && sameFile(await open(S, feeFile(cashBooking.id)), png, 'image/png'), fee);
check('another doctor can’t open the file of a fee', (await open(B, feeFile(cashBooking.id))).status === 404);
const feePayment = (await day(today)).payments.find((p) => p.appointmentId === cashBooking.id);
check('the day shows that it has a file', feePayment?.hasAttachment === true, feePayment);

const paidBooking = await walkIn('01200000012', { paymentStatus: 1, paymentMethod: 1, paymentAttachment: (await upload(A, png)).data });
check('a booking paid now can have one', sameFile(await open(A, feeFile(paidBooking.id)), png, 'image/png'));
const edit = async (changes) => call('PUT', 'appointments', A, { ...(await visitById(paidBooking.id)), ...changes });
await edit({ notes: 'ملاحظة' });
check('editing the booking keeps it', (await visitById(paidBooking.id)).hasPaymentAttachment === true);
await edit({ paymentAttachment: (await upload(A, pdf)).data });
check('a new one replaces it', sameFile(await open(A, feeFile(paidBooking.id)), pdf, 'application/pdf'));
await edit({ paymentMethod: 0 });
check('and it goes when the fee becomes cash', (await visitById(paidBooking.id)).hasPaymentAttachment === false && (await open(A, feeFile(paidBooking.id))).status === 404);

console.log(`\n${passed} passed, ${failed} failed`);
process.exitCode = failed ? 1 : 0;
