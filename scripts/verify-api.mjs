// End-to-end checks of the booking, permission and plan rules against a running API.
// It creates doctors, patients and bookings, so point it at a separate database, never at real data.
//   node scripts/verify-api.mjs http://localhost:52700
// Run that API with PaymentAccounts__InstaPay__Account set to a test value, and without a Vodafone Cash account.
// ADMIN_EMAIL and ADMIN_PASSWORD must match the Admin section that API runs with.
const base = process.argv[2];
if (!base) throw new Error('Usage: node scripts/verify-api.mjs <api url>');

const run = Date.now().toString(36);
let passed = 0;
const failures = [];
const check = (name, ok, detail) => {
  if (ok) passed++;
  else failures.push(name);
  console.log(`${ok ? 'ok  ' : 'FAIL'} ${name}${ok ? '' : ` -> ${JSON.stringify(detail)}`}`);
};

async function call(method, path, { token, body, form } = {}) {
  const headers = token ? { Authorization: `Bearer ${token}` } : {};
  if (body !== undefined) headers['Content-Type'] = 'application/json';
  const response = await fetch(`${base}/api/${path}`, { method, headers, body: form ?? (body === undefined ? undefined : JSON.stringify(body)) });
  const text = await response.text();
  let json;
  try { json = JSON.parse(text); } catch { json = undefined; }
  return { status: response.status, json, data: json?.data ?? json, key: json?.error?.messageKey };
}

// Cairo dates, the same as the API
const cairo = (days = 0) => new Intl.DateTimeFormat('en-CA', { timeZone: 'Africa/Cairo' }).format(Date.now() + days * 864e5);
const weekday = date => new Date(`${date}T12:00:00Z`).getUTCDay();
const nextDay = (from, wanted) => { for (let i = from; ; i++) if (wanted(weekday(cairo(i)))) return cairo(i); };
const openDate = nextDay(1, d => d !== 5);
const friday = nextDay(1, d => d === 5);
const PASSWORD = `Pass-${run}`;

async function register(name, overrides = {}) {
  const body = {
    displayName: `د. اختبار ${name}`, specialtyId: 1, mobile: '01012345678', email: `${name}-${run}@example.com`, password: PASSWORD,
    clinicName: 'عيادة الاختبار', consultationFee: 300, followupFee: 150, slug: `${name}-${run}`, pageTemplate: 0,
    workingDays: [0, 1, 2, 3, 4, 5, 6].map(dayOfWeek => ({ dayOfWeek, isActive: dayOfWeek !== 6, fromTime: '05:00 PM', toTime: '10:00 PM' })),
    ...overrides,
  };
  return { body, result: await call('POST', 'auth/register', { body }) };
}

// ── Sign-up ──
const a = await register('a');
check('sign-up works', a.result.data?.token, a.result);
const A = a.result.data.token;
const slug = a.body.slug;
const b = await register('b');
const B = b.result.data.token;
check('sign-up refuses a bad link', (await register('c', { slug: '-Bad Slug' })).result.status === 400);
const badHours = { workingDays: [{ dayOfWeek: 0, isActive: true, fromTime: '10:00 PM', toTime: '05:00 PM' }] };
check('sign-up refuses an end before the start', (await register('d', badHours)).result.key === 'BRANCH.INVALID_HOURS');
check('a refused sign-up leaves no account', (await call('GET', `auth/check-slug/d-${run}`)).data === true);
check('a taken link shows as taken', (await call('GET', `auth/check-slug/${slug}`)).data === false);

const branch = (await call('GET', 'branches', { token: A })).data[0];
const online = (mobile, date, timeSlot, extra = {}) => call('POST', 'public/bookings', {
  body: { patientName: 'مريض تجريبي', patientMobile: mobile, branchId: branch.id, appointmentDate: date, timeSlot, visitType: 0, ...extra } });
const clinic = (token, body) => call('POST', 'appointments', { token, body: {
  patientName: 'مريض العيادة', patientMobile: '01155550000', fkBranchId: branch.id, appointmentDate: openDate, visitType: 0, bookingSource: 1, ...body } });

// ── Slots and booking ──
const slots = (await call('GET', `public/doctors/${slug}/slots?branchId=${branch.id}&date=${openDate}`)).data;
check('15 slots of 20 minutes, from 5 to 10 PM', slots.length === 15 && slots[0] === '05:00 PM' && slots.at(-1) === '09:40 PM', slots);
check('no slots on a day off', (await call('GET', `public/doctors/${slug}/slots?branchId=${branch.id}&date=${friday}`)).data.length === 0);
check("another doctor's link can't read this branch", (await call('GET', `public/doctors/${b.body.slug}/slots?branchId=${branch.id}&date=${openDate}`)).status === 404);

const race = await Promise.all(['01100000001', '01100000002', '01100000003', '01100000004'].map(m => online(m, openDate, '17:00:00')));
check('4 simultaneous bookings of one slot: exactly one wins', race.filter(r => r.status === 200).length === 1
  && race.filter(r => r.key === 'BOOKING.SLOT_TAKEN').length === 3, race.map(r => [r.status, r.key]));
check('an online booking waits for approval by default', race.find(r => r.status === 200)?.data.status === 0);
check('the public answer carries no patient data', !JSON.stringify(race.find(r => r.status === 200)?.json).match(/patient|mobile/i));
const left = (await call('GET', `public/doctors/${slug}/slots?branchId=${branch.id}&date=${openDate}`)).data;
check('a taken slot is no longer offered', left.length === 14 && !left.includes('05:00 PM'), left);

const refused = async (name, key, request) => { const r = await request; check(name, r.status === 400 && r.key === key, [r.status, r.json]); };
await refused('refuses a day off', 'BOOKING.DAY_CLOSED', clinic(A, { appointmentDate: friday, timeSlot: '17:00:00' }));
await refused('refuses a past date', 'BOOKING.DATE_NOT_ALLOWED', clinic(A, { appointmentDate: '2020-01-05', timeSlot: '17:00:00' }));
await refused('refuses a time outside the hours', 'BOOKING.OUTSIDE_HOURS', clinic(A, { timeSlot: '03:07:00' }));
await refused('refuses an impossible time', 'BOOKING.INVALID_TIME', clinic(A, { timeSlot: '-01:00:00' }));
await refused('refuses a day off without a time too', 'BOOKING.DAY_CLOSED', clinic(A, { appointmentDate: friday }));
await refused('refuses a past date without a time too', 'BOOKING.DATE_NOT_ALLOWED', clinic(A, { appointmentDate: '2020-01-05' }));
await refused("refuses 'online' as the clinic's own source", 'BOOKING.INVALID_SOURCE', clinic(A, { bookingSource: 0, timeSlot: '18:00:00' }));
await refused('refuses a bad mobile number', 'BOOKING.INVALID_MOBILE', clinic(A, { patientMobile: '12345', timeSlot: '18:00:00' }));
await refused('patients: refuses a date after the 14 days', 'BOOKING.DATE_NOT_ALLOWED',
  online('01100000005', nextDay(15, d => d !== 5), '17:00:00'));

await call('PUT', 'doctor-settings/booking', { token: A, body: { autoConfirmOnline: true, bookingWindowDays: 30 } });
const later = await online('01100000005', nextDay(15, d => d !== 5), '17:00:00');
check('settings: longer window and automatic confirmation apply', later.status === 200 && later.data.status === 1, later.json);
check('settings: refuses 0 days', (await call('PUT', 'doctor-settings/booking', { token: A, body: { bookingWindowDays: 0 } })).status === 400);

// ── Status order ──
const step = (action, id, token = A) => call('POST', `appointments/${action}/${id}`, { token });
const page = async (token, query) => (await call('POST', `appointments/GetWithPaging?${query}`, { token, body: { pageNumber: 1, pageSize: 50 } })).data;
const list = async token => (await call('GET', 'appointments', { token })).data;
const pending = (await list(A)).find(x => x.status === 0);
check('pending can’t be checked in', (await step('check-in', pending.id)).key === 'BOOKING.INVALID_TRANSITION');
const edited = await call('PUT', 'appointments', { token: A, body: { ...pending, status: 4, notes: 'ملاحظة' } });
check('an edit saves the notes and can’t change the status', edited.data.status === 0 && edited.data.notes === 'ملاحظة', edited.json);
check('confirm works', (await step('confirm', pending.id)).status === 200);
for (const action of ['check-in', 'no-show'])
  check(`${action} is refused before the day comes`, (await step(action, pending.id)).key === 'BOOKING.NOT_TODAY');
check('refuses very long notes', (await call('PUT', 'appointments', { token: A, body: { ...pending, notes: 'x'.repeat(1001) } })).key === 'BOOKING.NOTES_TOO_LONG');

const phone = await clinic(A, { timeSlot: '18:00:00' });
check("the clinic's own booking is confirmed", phone.data.status === 1, phone.json);
const moved = await call('PUT', 'appointments', { token: A, body: { ...phone.data, timeSlot: '17:00:00' } });
check('can’t move onto a taken slot', moved.key === 'BOOKING.SLOT_TAKEN', moved.json);
check('can move to a free slot', (await call('PUT', 'appointments', { token: A, body: { ...phone.data, timeSlot: '18:20:00' } })).data.timeSlot === '18:20:00');
await step('cancel', phone.data.id);
check('a cancelled slot is free again', (await clinic(A, { timeSlot: '18:20:00', patientMobile: '01155550001' })).status === 200);

// ── Bookings without a time ──
const noTime = [];
for (const [mobile, bookingSource] of [['01155560001', 1], ['01155560002', 2]]) noTime.push(await clinic(A, { bookingSource, patientMobile: mobile }));
check('several bookings of one day can have no time', noTime.every(r => r.status === 200 && r.data.timeSlot == null), noTime.map(r => r.json));
const onlineNoTime = await online('01155560003', openDate, null);
check('a patient can book online without a time', onlineNoTime.status === 200 && onlineNoTime.data.timeSlot == null, onlineNoTime.json);
const freeBefore = (await call('GET', `public/doctors/${slug}/slots?branchId=${branch.id}&date=${openDate}`)).data;
const timed = await call('PUT', 'appointments', { token: A, body: { ...noTime[0].data, timeSlot: '21:00:00' } });
const freeWith = (await call('GET', `public/doctors/${slug}/slots?branchId=${branch.id}&date=${openDate}`)).data;
check('a time can be added later, and only then it is taken', timed.data?.timeSlot === '21:00:00' && freeBefore.includes('09:00 PM') && !freeWith.includes('09:00 PM'), timed.json);
const untimed = await call('PUT', 'appointments', { token: A, body: { ...timed.data, timeSlot: null } });
check('and removed again, which frees it', untimed.status === 200 && untimed.data.timeSlot == null
  && (await call('GET', `public/doctors/${slug}/slots?branchId=${branch.id}&date=${openDate}`)).data.includes('09:00 PM'), untimed.json);

const today = cairo();
if (weekday(today) === 5) console.log('skip walk-in checks: today is a day off');
else {
  const walkIns = [];
  for (const m of ['01200000001', '01200000002']) walkIns.push(await clinic(A, { bookingSource: 2, appointmentDate: today, patientMobile: m }));
  // An online booking of today that waits for the clinic to say who the patient is
  const T = await register('t');
  const branchT = (await call('GET', 'branches', { token: T.result.data.token })).data[0].id;
  const asT = (method, path, body) => call(method, path, { token: T.result.data.token, body });
  await asT('POST', 'appointments', { patientName: 'احمد', patientMobile: '01255550001', fkBranchId: branchT, appointmentDate: today, visitType: 0, bookingSource: 1 });
  const late = await online('01255550001', today, null, { branchId: branchT, patientName: 'ااحمد' });
  if (late.status !== 200) console.log('skip the arrival check: the clinic is closed for today');
  else {
    const row = (await asT('GET', 'appointments/queue/today')).data.expected.find(x => x.fkPatientId === 0);
    await asT('POST', `appointments/confirm/${row.id}`);
    check('a patient can’t arrive before the clinic says who they are', (await asT('POST', `appointments/check-in/${row.id}`)).key === 'BOOKING.PATIENT_NOT_CHOSEN');
    await asT('POST', `appointments/choose-patient/${row.id}`, { patientId: null });
    check('and goes in after that', (await asT('POST', `appointments/check-in/${row.id}`)).status === 200
      && (await asT('POST', `appointments/start-exam/${row.id}`)).status === 200);
  }
  check('two walk-ins without a time join today', walkIns.every(r => r.status === 200), walkIns.map(r => r.json));
  check('a booking without a time shows none', walkIns.every(r => r.data.timeSlot == null), walkIns.map(r => r.json));
  // At the same time, so two arrivals can't get one number
  await Promise.all(walkIns.map(w => step('check-in', w.data.id)));
  await step('prioritize', walkIns[1].data.id);
  const queue = (await call('GET', 'appointments/queue/today', { token: A })).data;
  check('the urgent patient is first in the waiting column', queue.waiting[0].id === walkIns[1].data.id && queue.waiting.length === 2, queue.waiting);
  check('each arrival has its own queue number', queue.waiting.map(x => x.queueNumber).sort().join() === '1,2', queue.waiting);
  for (const action of ['start-exam', 'complete']) {
    const r = await step(action, walkIns[1].data.id);
    check(`${action} works in order`, r.status === 200, r.json);
    if (action === 'start-exam') {
      const screen = (await call('GET', 'appointments/waiting-screen', { token: A })).data;
      check('the waiting screen shows the current and the next patient', screen.currentQueueNumber === queue.waiting[0].queueNumber
        && screen.nextQueueNumber === queue.waiting[1].queueNumber, screen);
      const second = await step('start-exam', walkIns[0].data.id);
      check('a second patient can’t go in, and the answer names the first', second.status === 409
        && second.key === 'BOOKING.PATIENT_IN_EXAM' && second.json.error.details.patientName[0] === walkIns[1].data.patientName, second.json);
    }
  }
  check('completed can’t be cancelled', (await step('cancel', walkIns[1].data.id)).status === 400);
  // The patient of a booking was chosen wrongly
  for (const x of (await asT('GET', 'appointments/queue/today')).data.withDoctor) await asT('POST', `appointments/complete/${x.id}`);
  const bookT = async (patientName, patientMobile) => (await clinic(T.result.data.token, { fkBranchId: branchT, appointmentDate: today, patientName, patientMobile })).data;
  const wrong = await bookT('احمد', '01255550011'), next = await bookT('سعاد', '01255550012');
  for (const x of [wrong, next]) await asT('POST', `appointments/check-in/${x.id}`);
  await asT('POST', `appointments/collect-fee/${wrong.id}`);
  const place = (await asT('GET', 'appointments/queue/today')).data.waiting[0].queueNumber;
  const change = (body, id = wrong.id) => asT('POST', `appointments/change-patient/${id}`, body);
  check('a new patient needs a name and a mobile', (await change({ patientName: 'منى' })).key === 'BOOKING.INVALID_MOBILE');
  check('a patient that isn’t there can’t be chosen', (await change({ patientId: 999999 })).status === 404);
  check('another doctor can’t change the patient', (await call('POST', `appointments/change-patient/${wrong.id}`, { token: A, body: { patientId: 1 } })).status === 404);
  await change({ patientName: 'منى', patientMobile: '01255550011' });
  const moved = (await asT('GET', 'appointments/queue/today')).data.waiting;
  check('the booking goes to the new patient and keeps its place', moved[0].id === wrong.id && moved[0].patientName === 'منى'
    && moved[0].queueNumber === place && moved[1].id === next.id, moved);
  const account = async id => (await asT('GET', `accounts/patients/${id}`)).data;
  check('the paid fee goes with it', (await account(moved[0].fkPatientId))?.charges.length === 1 && (await account(wrong.fkPatientId))?.charges.length === 0,
    [await account(moved[0].fkPatientId), await account(wrong.fkPatientId)]);
  await change({ patientId: wrong.fkPatientId });
  await change({ patientName: 'مني', patientMobile: '01255550011' });
  check('the same name and mobile don’t open a second file', (await asT('GET', 'patients/by-mobile?mobile=01255550011')).data.length === 2);
  await asT('POST', `appointments/start-exam/${wrong.id}`);
  check('the patient can’t change once the examination starts', (await change({ patientId: wrong.fkPatientId })).key === 'BOOKING.CANNOT_CHANGE_PATIENT');

  // Its own doctor, so the free times of today are known. Late in the evening there are none left.
  const Q = (await register('q')).result.data.token;
  const branchQ = (await call('GET', 'branches', { token: Q })).data[0].id;
  const free = (await call('GET', `appointments/available-slots?branchId=${branchQ}&date=${today}`, { token: Q })).data;
  const to24 = time => { const [h, m] = time.split(/[: ]/).map(Number); return `${(h % 12) + 12}:${String(m).padStart(2, '0')}:00`; };
  const arrivals = [];
  for (const timeSlot of [free[1] ? to24(free[1]) : null, null, free[0] ? to24(free[0]) : null])
    arrivals.push((await clinic(Q, { fkBranchId: branchQ, appointmentDate: today, timeSlot, patientName: `مريض ${arrivals.length}`, patientMobile: `0125000000${arrivals.length}` })).data);
  const expected = (await call('GET', 'appointments/queue/today', { token: Q })).data.expected.map(x => x.id);
  if (free.length > 1) check('before arrival, a time comes first', expected.join() === [arrivals[2].id, arrivals[0].id, arrivals[1].id].join(), expected);
  for (const { id } of arrivals) await step('check-in', id, Q);
  const inOrder = arrivals.map(x => x.id).join();
  const waiting = (await call('GET', 'appointments/queue/today', { token: Q })).data.waiting;
  check('patients wait by order of arrival, whatever their time', waiting.map(x => x.id).join() === inOrder, waiting);
  check('the appointment list has the same order', (await page(Q, `fromDate=${today}&toDate=${today}`)).list.map(x => x.id).join() === inOrder);
  const overview = (await call('GET', 'dashboard/overview', { token: Q })).data;
  check('the overview has the same order and the same next patient', overview.upcomingToday.map(x => x.id).join() === inOrder
    && overview.nextAppointment.id === arrivals[0].id, overview);
  await step('collect-fee', walkIns[0].data.id);
  check('the fee is marked as paid', (await list(A)).find(x => x.id === walkIns[0].data.id).paymentStatus === 1);
}

// ── Appointment list ──
const dayList = await page(A, `fromDate=${openDate}&toDate=${openDate}`);
check('one day lists only that day, with names', dayList.list.length > 1 && dayList.list.every(x => x.appointmentDate.startsWith(openDate) && x.patientName && x.patientMobile), dayList.list);
check('a mobile typed with Arabic digits finds its bookings', (await page(A, `search=${encodeURIComponent('٠١١٥٥٥٥٠٠٠١')}`)).list.map(x => x.patientMobile).join() === '01155550001');
check('status tabs take several statuses', (await page(A, 'statuses=5&statuses=6')).list.every(x => x.status >= 5));
const past = await page(A, `toDate=${cairo(-1)}`);
check('nothing before the clinic opened', past.list.length === 0 && past.paginationInfo.totalItems === 0, past);
check("another doctor's list is empty", (await page(B, `fromDate=${today}`)).list.length === 0);

// ── Tenant isolation ──
check("another doctor can't confirm this appointment", (await step('cancel', pending.id, B)).status === 404);
check("another doctor can't book in this branch", (await clinic(B, { timeSlot: '19:00:00' })).status === 404);
check('another doctor sees no patients', (await call('GET', 'patients', { token: B })).data.length === 0);

// ── Trial limits and mass assignment ──
const newBranch = { name: 'فرع تاني', isActive: true, consultationFee: 100, followupFee: 50, consultationDuration: 20, followupDuration: 20 };
check('trial: second branch refused', (await call('POST', 'branches', { token: A, body: newBranch })).key === 'PLAN.LIMIT_REACHED');
check('refuses a duration of 0', (await call('PUT', 'branches', { token: A, body: { ...branch, consultationDuration: 0 } })).status === 400);
const me = (await call('GET', 'doctors', { token: A })).data[0];
await call('PUT', 'doctors', { token: A, body: { ...me, bio: 'نبذة', trialEndDate: '2099-01-01T00:00:00Z', slug: 'stolen', isActive: false } });
const after = (await call('GET', 'doctors', { token: A })).data[0];
check('a profile update can’t extend the trial, move the link or change the state',
  after.trialEndDate === me.trialEndDate && after.slug === me.slug && after.isActive && after.bio === 'نبذة', after);
check('a doctor can’t delete the account row', (await call('DELETE', `doctors/${me.id}`, { token: A })).status === 403);
check('nobody can write a WhatsApp log row', (await call('POST', 'whatsapp-messages', { token: A, body: { status: 'sent' } })).status === 403);
const fill = await Promise.all(Array.from({ length: 34 }, (_, i) =>
  call('POST', 'patients', { token: B, body: { name: `مريض ${i}`, mobile: `0100000${String(i).padStart(4, '0')}` } })));
check('trial: exactly 30 of 34 simultaneous patients are added', fill.filter(r => r.status === 200).length === 30, fill.map(r => r.status));

// ── Patient search ──
const find = async (token, search) => (await call('POST', `patients/GetWithPaging?search=${encodeURIComponent(search)}`,
  { token, body: { pageNumber: 1, pageSize: 5 } })).data;
check('search finds part of a name', (await find(B, 'مريض 1')).paginationInfo.totalItems > 1);
check('search finds a number typed with Arabic digits', (await find(A, '٠١١٥٥٥٥٠٠٠٠')).list[0]?.mobile === '01155550000');
check("search never returns another clinic's patients", (await find(B, '01155550000')).paginationInfo.totalItems === 0);
check('sign-in returns the specialty in both languages', a.result.data.specialtyName && a.result.data.specialtyNameAr, a.result.data);

// ── Branches ──
const branchList = async token => (await call('GET', 'branches', { token })).data;
const main = (await branchList(A))[0];
const todayCount = (await call('POST', `appointments/GetWithPaging?fromDate=${today}&toDate=${today}&branchId=${main.id}`, { token: A, body: {} })).data.list.filter(x => x.status !== 5).length;
check("a branch counts today's bookings without the cancelled", main.todayBookingsCount === todayCount, [main.todayBookingsCount, todayCount]);
check('a branch with bookings can’t be deleted', (r => r.status === 409 && r.key === 'BRANCH.HAS_BOOKINGS')(await call('DELETE', `branches/${main.id}`, { token: A })));
const onlyBranch = (await branchList(B))[0];
check('the only branch can’t be deleted', (await call('DELETE', `branches/${onlyBranch.id}`, { token: B })).key === 'BRANCH.LAST_ONE');
check("another doctor can't delete a branch", (await call('DELETE', `branches/${main.id}`, { token: B })).status === 404);
for (const [what, change] of [['a blank name', { name: '  ' }], ['a huge fee', { consultationFee: 1e9 }], ['a very long address', { address: 'x'.repeat(501) }],
  ['a day listed twice', { workingDays: [main.workingDays[0], main.workingDays[0]] }]])
  check(`a branch refuses ${what}`, (await call('PUT', 'branches', { token: A, body: { ...main, ...change } })).status === 400);
check('a branch refuses an unknown city', (await call('PUT', 'branches', { token: A, body: { ...main, fkCityId: 999999 } })).key === 'BRANCH.INVALID_CITY');
check('a branch refuses an empty working day', (await call('PUT', 'branches', { token: A, body: { ...main, workingDays: [null] } })).key === 'BRANCH.INVALID_HOURS');
check('text with a NUL character is refused, not a server error', (await call('PUT', 'branches', { token: A, body: { ...main, name: 'a\u0000b' } })).status === 400);
check('a huge page number is not a server error', (await call('POST', 'patients/GetWithPaging?pageNumber=2147483647&pageSize=2147483647', { token: A, body: {} })).status === 200);
check('WhatsApp says it is not connected', (u => u.data?.isConnected === false && u.data.sent === 0)(await call('GET', 'whatsapp-messages/usage', { token: A })));
check('no number can be linked while the Meta app is not set up', (r => r.status === 200 && r.data.isAvailable === false && !r.data.displayNumber)(await call('GET', 'whatsapp-account', { token: A }))
  && (r => r.status === 400 && r.key === 'WHATSAPP.NOT_AVAILABLE')(await call('POST', 'whatsapp-account', { token: A, body: { code: 'x', businessAccountId: '100001', phoneNumberId: '100001' } })));
check('the empty message log opens and clears', (await call('GET', 'whatsapp-messages/counts', { token: A })).data?.length === 0
  && (await call('POST', 'whatsapp-messages/GetWithPaging?status=read', { token: A, body: { pageNumber: 1, pageSize: 10 } })).data?.list.length === 0 && (await call('DELETE', 'whatsapp-messages', { token: A })).status === 200);
check('an unsigned message report is refused', (await call('POST', 'webhooks/whatsapp', { body: {} })).status === 403);

// ── Patient file, visits and prescriptions ──
const patientFile = (await find(A, '01155550000')).list[0];
check('a list row has the last booking, and skips cancelled ones', /^\d{4}-\d{2}-\d{2}$/.test((await find(A, '01155550001')).list[0].lastBookingDate ?? '') && !patientFile.lastBookingDate, patientFile);
const renamed = await call('PUT', 'patients', { token: A, body: { ...patientFile, name: ' مريض معدل ', gender: 1, chronicDiseases: ['سكر', ' سكر ', 'ضغط', ''] } });
check('editing keeps the code and cleans the diseases', renamed.data?.name === 'مريض معدل' && renamed.data.patientCode === patientFile.patientCode
  && renamed.data.chronicDiseases.sort().join() === 'سكر,ضغط', renamed.json);
check('the chronic filter finds only that patient', (await call('POST', 'patients/GetWithPaging?hasChronicDisease=true', { token: A, body: {} })).data.list.map(x => x.id).join() === `${patientFile.id}`);
check('the gender filter works', (await call('POST', 'patients/GetWithPaging?gender=1', { token: A, body: {} })).data.list.map(x => x.id).join() === `${patientFile.id}`);
check('the birth date is kept, and one in the future is refused', (await call('PUT', 'patients', { token: A, body: { ...renamed.data, birthDate: '1990-05-01' } })).data?.birthDate === '1990-05-01'
  && (await call('PUT', 'patients', { token: A, body: { ...renamed.data, birthDate: cairo(2) } })).key === 'PATIENT.INVALID_BIRTH_DATE');
check("a patient can't take another one's mobile", (await call('PUT', 'patients', { token: A, body: { ...patientFile, mobile: '01155550001' } })).key === 'PATIENT.MOBILE_EXISTS');
// ── One mobile for a family ──
const familyMobile = '01155550020';
const familyDate = nextDay(20, d => d !== 5);
const family = (timeSlot, patientName, extra = {}) => clinic(A, { timeSlot, appointmentDate: familyDate, patientName, patientMobile: familyMobile, ...extra });
const byMobile = async (token, mobile) => (await call('GET', `patients/by-mobile?mobile=${encodeURIComponent(mobile)}`, { token })).data;
const mother = (await family('17:00:00', 'أم أحمد')).data;
check('another name on a registered mobile is asked about', (await family('17:20:00', 'أحمد')).key === 'BOOKING.MOBILE_OF_ANOTHER_PATIENT');
const child = (await family('17:20:00', 'أحمد', { isNewPatient: true })).data;
check('a new patient can have the same mobile', child?.fkPatientId && child.fkPatientId !== mother.fkPatientId, child);
check('the same name goes to that patient', (await family('17:40:00', 'أحمد')).data?.fkPatientId === child.fkPatientId);
const chosen = (await family('18:40:00', 'اسم تاني', { fkPatientId: mother.fkPatientId })).data;
check('a chosen patient gets the booking, whatever name was typed', chosen?.fkPatientId === mother.fkPatientId && chosen.patientName === 'أم أحمد', chosen);
check('the mobile finds the whole family, the oldest first', (await byMobile(A, '+20 115 555 0020')).map(p => p.id).join() === `${mother.fkPatientId},${child.fkPatientId}`);
check("another doctor can't find them or book for them", (await byMobile(B, familyMobile)).length === 0
  && (await call('POST', 'appointments', { token: B, body: { patientName: 'أحمد', patientMobile: familyMobile, fkPatientId: child.fkPatientId, appointmentDate: familyDate,
    fkBranchId: (await call('GET', 'branches', { token: B })).data[0].id, timeSlot: '17:00:00', visitType: 0, bookingSource: 1 } })).status === 404);
const childFile = (await call('GET', `patients/${child.fkPatientId}`, { token: A })).data;
check('spaces and spellings don’t make another name', (await family('19:00:00', ' احمد ')).data?.fkPatientId === child.fkPatientId);
check('one more letter does', (await family('19:20:00', 'ااحمد')).key === 'BOOKING.MOBILE_OF_ANOTHER_PATIENT');

check('a patient who shares a mobile can still be edited', (await call('PUT', 'patients', { token: A, body: { ...childFile, name: 'أحمد علي' } })).data?.name === 'أحمد علي');

check("another doctor can't read or edit the patient", (await call('GET', `patients/${patientFile.id}`, { token: B })).status === 404
  && (await call('PUT', 'patients', { token: B, body: { ...patientFile, name: 'سرقة' } })).status === 404);
const saveVisit = (token, body) => call('POST', 'visits', { token, body });
check('no visit before the examination', (await saveVisit(A, { fkAppointmentId: pending.id, notes: 'x' })).status === 400);
const examined = (await page(A, 'statuses=4')).list[0];
if (!examined) console.log('skip visit checks: nobody was examined today');
else {
  check('refuses an empty visit', (await saveVisit(A, { fkAppointmentId: examined.id, notes: '  ' })).key === 'VISIT.EMPTY');
  check('refuses very long notes on a visit', (await saveVisit(A, { fkAppointmentId: examined.id, notes: 'x'.repeat(5001) })).key === 'VISIT.TEXT_TOO_LONG');
  const saves = await Promise.all(['أ', 'ب'].map(notes => saveVisit(A, { fkAppointmentId: examined.id, notes, prescription: { items: [{ drugName: `دواء ${run}` }], brandingType: 0 } })));
  check('two saves at once make one visit', saves.every(r => r.status === 200) && saves[0].data.id === saves[1].data.id, saves.map(r => r.json));
  const visitRow = (await call('GET', `visits/${saves[0].data.id}`, { token: A })).data;
  check('a visit reads back with what a print needs', visitRow.prescription.items[0].drugName === `دواء ${run}` && visitRow.patientName && visitRow.doctorName && visitRow.branchName
    && visitRow.visitDate.startsWith(examined.appointmentDate.slice(0, 10)), visitRow);
  check("another doctor can't reach the visit", (await call('GET', `visits/${visitRow.id}`, { token: B })).status === 404
    && (await saveVisit(B, { fkAppointmentId: examined.id, notes: 'x' })).status === 404
    && (await call('GET', `visits/by-patient/${examined.fkPatientId}`, { token: B })).data.length === 0);
  check('visits are counted on the patient', (await call('GET', `patients/${examined.fkPatientId}`, { token: A })).data.visitsCount === 1);

  // The consultation that the doctor sets while writing the visit
  const later = nextDay(14, d => d !== 5);
  const withFollowUp = (followUp, notes = 'ملاحظة') => saveVisit(A, { fkAppointmentId: examined.id, notes, prescription: visitRow.prescription, followUp: followUp && { fkBranchId: branch.id, appointmentDate: later, ...followUp } });
  const booked = await withFollowUp({ timeSlot: '18:00:00' });
  const followUp = booked.data?.followUp;
  const row = (await call('GET', `appointments/${followUp?.id}`, { token: A })).data;
  check('a consultation is booked with the visit, as a confirmed follow-up of the same patient', row?.visitType === 1 && row.status === 1 && row.feeAmount === 150
    && row.paymentStatus === 0 && row.fkPatientId === examined.fkPatientId && row.appointmentDate.startsWith(later), [booked.json, row]);
  check('its time is taken', !(await call('GET', `appointments/available-slots?branchId=${branch.id}&date=${later}&visitType=1`, { token: A })).data.includes('06:00 PM')
    && (await clinic(A, { appointmentDate: later, timeSlot: '18:00:00' })).key === 'BOOKING.SLOT_TAKEN');
  check('it comes back with the visit', [(await call('GET', `visits/${visitRow.id}`, { token: A })).data.followUp?.id,
    (await call('GET', `visits/by-patient/${examined.fkPatientId}`, { token: A })).data[0].followUp?.id].every(id => id === followUp.id));
  const again = await Promise.all(['١', '٢'].map(notes => withFollowUp({ timeSlot: '18:00:00' }, notes)));
  check('saving again books nothing new', again.every(r => r.data?.followUp?.id === followUp.id), again.map(r => r.json));
  await clinic(A, { appointmentDate: later, timeSlot: '19:00:00', patientName: 'مريض معدل' });
  const refused = [await withFollowUp({ timeSlot: '19:00:00' }, 'مرفوض'), await withFollowUp({ timeSlot: '18:07:00' }), await withFollowUp({ timeSlot: '18:00:00', appointmentDate: cairo(-1) }),
    await withFollowUp({ timeSlot: '18:00:00', appointmentDate: friday })];
  check('refuses a consultation at a bad time', refused.map(r => r.key).join() === 'BOOKING.SLOT_TAKEN,BOOKING.OUTSIDE_HOURS,BOOKING.DATE_NOT_ALLOWED,BOOKING.DAY_CLOSED', refused.map(r => r.json));
  check('a refused consultation saves nothing of the visit', (await call('GET', `visits/${visitRow.id}`, { token: A })).data.notes !== 'مرفوض');
  check("refuses another clinic's branch", (await withFollowUp({ timeSlot: '18:20:00', fkBranchId: (await call('GET', 'branches', { token: B })).data[0].id })).status === 404);
  const moved = await withFollowUp({ timeSlot: '20:00:00' });
  check('a new time moves the same consultation', moved.data?.followUp?.id === followUp.id && (await call('GET', `appointments/${followUp.id}`, { token: A })).data.timeSlot === '20:00:00', moved.json);
  const noHour = await withFollowUp({ timeSlot: null });
  check('its time can be left out', noHour.data?.followUp?.id === followUp.id && noHour.data.followUp.timeSlot == null, noHour.json);
  check('saving without it cancels it', !(await withFollowUp(null)).data.followUp && (await call('GET', `appointments/${followUp.id}`, { token: A })).data.status === 5);
  const second = (await withFollowUp({ timeSlot: '20:00:00' })).data?.followUp;
  check('and a new one can be set after that', second && second.id !== followUp.id, second);
  await call('POST', `appointments/cancel/${second.id}`, { token: A });
  check('one cancelled from the bookings leaves the visit too', !(await call('GET', `visits/${visitRow.id}`, { token: A })).data.followUp);
  check('a visit and a prescription can’t be deleted', (await call('DELETE', `visits/${visitRow.id}`, { token: A })).status === 403
    && (await call('DELETE', 'prescriptions/1', { token: A })).status === 403);
}
check('prescriptions start in the doctor’s name', (await call('GET', 'doctor-settings/prescription', { token: A })).data.brandingType === 1);
check('refuses an unknown prescription branding', (await call('PUT', 'doctor-settings/prescription', { token: A, body: { brandingType: 7 } })).status === 400);

// ── Settings ──
const saveProfile = (token, body) => call('PUT', 'doctors', { token, body });
const mine = (await call('GET', 'doctors/me', { token: B })).data;
const profile = { ...mine, displayName: '  د. اختبار ب ', whatsapp: '٠١٠٩٩٩٩٠٠٠١', phone: '02 2345 6789', yearsOfExperience: 9, bio: 'نبذة', academicTitle: 'استشاري',
  qualifications: ['بكالوريوس', ' ', 'ماجستير', 'بكالوريوس'], services: ['حشو'], facebookUrl: 'facebook.com/test', instagramUrl: '', pageTemplate: 2, slug: 'stolen' };
const savedProfile = (await saveProfile(B, profile)).data;
check('the profile saves clean values', savedProfile.displayName === 'د. اختبار ب' && savedProfile.whatsapp === '01099990001' && savedProfile.phone === '0223456789'
  && savedProfile.qualifications.join() === 'بكالوريوس,ماجستير' && savedProfile.services.join() === 'حشو' && savedProfile.facebookUrl === 'https://facebook.com/test', savedProfile);
check('a profile update leaves the link and the template', savedProfile.slug === mine.slug && savedProfile.pageTemplate === mine.pageTemplate, savedProfile);
check('the lists show on the public page', (await call('GET', `public/doctors/${mine.slug}`)).data.services.join() === 'حشو');
for (const [name, change, key] of [
  ['an empty name', { displayName: ' ' }, 'SETTINGS.NAME_REQUIRED'], ['an unknown specialty', { fkSpecialtyId: 99999 }, 'SETTINGS.INVALID_SPECIALTY'],
  ['a bad WhatsApp number', { whatsapp: '123' }, 'BOOKING.INVALID_MOBILE'], ['a bad phone', { phone: 'abc' }, 'SETTINGS.INVALID_PHONE'],
  ['99 years of experience', { yearsOfExperience: 99 }, 'SETTINGS.INVALID_EXPERIENCE'], ['a script as a social link', { facebookUrl: 'javascript:alert(1)//facebook.com' }, 'SETTINGS.INVALID_SOCIAL_URL'],
  ['another site as Instagram', { instagramUrl: 'https://evil.example/instagram.com' }, 'SETTINGS.INVALID_SOCIAL_URL'], ['31 services', { services: Array.from({ length: 31 }, (_, i) => `s${i}`) }, 'SETTINGS.LIST_TOO_LONG'],
]) check(`the profile refuses ${name}`, (r => r.status === 400 && r.key === key)(await saveProfile(B, { ...profile, ...change })));
check("a doctor can't save another's profile", (await saveProfile(B, { ...profile, id: me.id })).status === 404);

const saveSlug = (token, value) => call('PUT', 'doctors/slug', { token, body: { slug: value } });
check('the link refuses a bad shape', (await saveSlug(B, 'Bad Link')).key === 'AUTH.INVALID_SLUG');
check('the link refuses a taken one', (await saveSlug(B, slug)).status === 409);
check('a new link replaces the old one', (await saveSlug(B, `new-${run}`)).data === `new-${run}` && (await call('GET', `public/doctors/new-${run}`)).status === 200
  && (await call('GET', `public/doctors/${mine.slug}`)).status === 404);
const linkRace = await Promise.all([saveSlug(A, `race-${run}`), saveSlug(B, `race-${run}`)]);
check('two doctors can’t take one link together', linkRace.map(r => r.status).sort().join() === '200,409', linkRace.map(r => r.json));
await saveSlug(A, slug);

const booking = { autoConfirmOnline: false, bookingWindowDays: 14, acceptCash: false, acceptElectronic: true, notifyMobile: '+20 101 234 5678' };
const saveBooking = body => call('PUT', 'doctor-settings/booking', { token: A, body });
check('booking settings save', (await saveBooking(booking)).data.notifyMobile === '01012345678');
check('one payment method has to stay on', (await saveBooking({ ...booking, acceptElectronic: false })).key === 'SETTINGS.PAYMENT_METHOD_REQUIRED');
check('refuses a bad alert number', (await saveBooking({ ...booking, notifyMobile: '12' })).key === 'BOOKING.INVALID_MOBILE');
check('a booking can’t use a method that is off', (await clinic(A, { timeSlot: '20:20:00', paymentMethod: 0, patientMobile: '01155550010' })).key === 'BOOKING.PAYMENT_NOT_ACCEPTED');
const electronic = await clinic(A, { timeSlot: '20:20:00', paymentMethod: 1, patientMobile: '01155550010' });
check('and can use one that is on', electronic.status === 200, electronic.json);
await saveBooking({ ...booking, acceptCash: true });
check('a domain is checked', (await call('PUT', 'doctor-settings/domain', { token: A, body: { customDomain: 'http://x' } })).key === 'SETTINGS.INVALID_DOMAIN'
  && (await call('PUT', 'doctor-settings/domain', { token: A, body: { customDomain: 'WWW.Example.com' } })).data.customDomain === 'www.example.com');

const refer = (token, extra = {}) => call('POST', 'referrals', { token, body: { colleagueName: 'د. زميل', colleagueMobile: '01055554444', status: 'rewarded', ...extra } });
const referral = await refer(A);
check('a referral starts pending, whatever the request says', referral.data?.status === 'pending', referral.json);
check('the same colleague only once', (await refer(A)).key === 'REFERRAL.ALREADY_SENT');
check('refuses a referral with a bad mobile', (await refer(A, { colleagueMobile: '1' })).key === 'BOOKING.INVALID_MOBILE');
check('a doctor can’t change a referral', (await call('PUT', 'referrals', { token: A, body: { ...referral.data, status: 'rewarded' } })).status === 403);
check("another doctor doesn't see it", (await call('GET', 'referrals', { token: B })).data.length === 0);

// ── Page editor ──
const editor = (await call('GET', 'page-editor', { token: A })).data;
const publicPage = async () => (await call('GET', `public/doctors/${slug}`)).data;
check('the editor starts from the published page', !editor.hasDraft && editor.content.pageSections.length === 10 && editor.page.displayName && editor.publishedAt, editor);
const png = new Uint8Array([0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a, ...new Array(40).fill(0)]);
const upload = (content, name, type, fields = {}) => {
  const form = new FormData();
  form.append('file', new Blob([content], { type }), name);
  for (const [k, v] of Object.entries(fields)) form.append(k, v);
  return form;
};
const sendPhoto = (token, content) => call('POST', 'page-editor/photos', { token, form: upload(content, 'photo.png', 'image/png') });
const photoUrl = (await sendPhoto(A, png)).data;
check('a portfolio photo uploads', photoUrl?.includes('/uploads/portfolio/'), photoUrl);
check('a page that only claims to be a photo is refused', (await sendPhoto(A, '<script>')).key === 'FILE.INVALID_TYPE');
const content = {
  ...editor.content, pageTemplate: 2, pageTextAr: { bio: ' عنوان ', patientMessage: 'رسالة', patientPromise: '' },
  pageSections: [...editor.content.pageSections].reverse().map(s => ({ ...s, isEnabled: s.sectionKey !== 'about' })),
  portfolioItems: [
    { itemType: 4, title: 'سؤال', text: 'إجابة' }, { itemType: 0, url: 'https://youtu.be/dQw4w9WgXcQ' }, { itemType: 1, title: 'حالة', text: '+500' },
    { itemType: 2, url: photoUrl }, { itemType: 3, title: 'منى', text: 'ممتاز', hasConsent: true },
  ],
};
const saveDraft = (token, extra = {}) => call('PUT', 'page-editor/draft', { token, body: { ...content, ...extra } });
const publicBefore = JSON.stringify(await publicPage());
const draft = await saveDraft(A);
check('a draft saves', draft.data?.hasDraft && draft.data.content.pageTextAr.bio === 'عنوان' && draft.data.content.portfolioItems.length === 5, draft.json);
check('patients never see a draft', JSON.stringify(await publicPage()) === publicBefore);
check('the draft comes back later', (await call('GET', 'page-editor', { token: A })).data.content.pageTemplate === 2);
check("another doctor doesn't get it", !(await call('GET', 'page-editor', { token: B })).data.hasDraft);
const item = (extra) => ({ portfolioItems: [extra] });
for (const [name, extra, key] of [
  ['hiding the booking', { pageSections: content.pageSections.map(s => ({ ...s, isEnabled: s.sectionKey !== 'booking' })) }, 'PROFILE_PAGE.SECTION_REQUIRED'],
  ['hiding the top of the page', { pageSections: content.pageSections.map(s => ({ ...s, isEnabled: s.sectionKey !== 'hero' })) }, 'PROFILE_PAGE.SECTION_REQUIRED'],
  ['a missing section', { pageSections: content.pageSections.slice(1) }, 'PROFILE_PAGE.INVALID_SECTIONS'],
  ['an unknown section', { pageSections: [...content.pageSections.slice(1), { sectionKey: 'x', isEnabled: true }] }, 'PROFILE_PAGE.INVALID_SECTIONS'],
  ['an unknown template', { pageTemplate: 9 }, 'PROFILE_PAGE.INVALID_TEMPLATE'],
  ['a long headline', { pageTextAr: { bio: 'x'.repeat(161) } }, 'SETTINGS.TEXT_TOO_LONG'],
  ['a script as a video', item({ itemType: 0, url: 'javascript:alert(1)//youtu.be/dQw4w9WgXcQ' }), 'PROFILE_PAGE.INVALID_VIDEO'],
  ['a video from elsewhere', item({ itemType: 0, url: 'https://evil.example/watch?v=dQw4w9WgXcQ' }), 'PROFILE_PAGE.INVALID_VIDEO'],
  ['an outside photo', item({ itemType: 2, url: 'https://evil.example/a.png' }), 'PROFILE_PAGE.INVALID_PHOTO'],
  ["another doctor's photo", item({ itemType: 2, url: photoUrl.replace(/portfolio\/\d+/, 'portfolio/999999') }), 'PROFILE_PAGE.INVALID_PHOTO'],
  ['a review without consent', item({ itemType: 3, title: 'منى', text: 'ممتاز' }), 'PROFILE_PAGE.CONSENT_REQUIRED'],
  ['a question without an answer', item({ itemType: 4, title: 'سؤال' }), 'PROFILE_PAGE.ITEM_INCOMPLETE'],
  ['21 questions', { portfolioItems: Array.from({ length: 21 }, () => ({ itemType: 4, title: 'س', text: 'ج' })) }, 'PROFILE_PAGE.TOO_MANY_ITEMS'],
]) check(`the page refuses ${name}`, (r => r.status === 400 && r.key === key)(await saveDraft(A, extra)));
const published = await call('POST', 'page-editor/publish', { token: A, body: content });
const live = await publicPage();
check('publishing puts it online and ends the draft', published.data && !published.data.hasDraft && live.pageTemplate === 2 && live.pageSections[0].sectionKey === 'booking'
  && !live.pageSections.find(s => s.sectionKey === 'about').isEnabled && live.pageTextAr.bio === 'عنوان' && live.portfolioItems.length === 5
  && live.portfolioItems.find(i => i.itemType === 1).text === '+500', live);
await call('POST', 'page-editor/publish', { token: A, body: content });
check('publishing twice repeats nothing', (await publicPage()).portfolioItems.length === 5);
check('the public page tells how booking works, and nothing private', live.bookingWindowDays === 14 && live.autoConfirmOnline === false && live.acceptCash === true
  && !JSON.stringify(live).match(/email|password|"id":\d+,"displayName"/i), live);

// ── Uploads and payment ──
const html = await call('PUT', 'doctors/photo', { token: A, form: upload('<script>alert(1)</script>', 'x.html', 'image/png') });
check('refuses HTML sent as an image', html.key === 'FILE.INVALID_TYPE', html.json);
const photo = await call('PUT', 'doctors/photo', { token: A, form: upload(png, 'x.html', 'image/png') });
check('names the photo by its content', /^\/uploads\/doctors\/.+\.png$/.test(photo.data), photo.json);
const openUpload = path => fetch(`${base}/uploads/${path}`);
const openedPhoto = await fetch(`${base}${photo.data}`);
check('anyone can open the photo', openedPhoto.status === 200 && openedPhoto.headers.get('content-type') === 'image/png'
  && Buffer.from(await openedPhoto.arrayBuffer()).equals(Buffer.from(png)), openedPhoto.status);
check('a missing photo is not found', (await openUpload('doctors/1/none.png')).status === 404);
check('serves the photo', (await fetch(base + photo.data)).status === 200);
const large = new Uint8Array(4 * 1024 * 1024 + 1); large.set(png);
check('refuses a photo over 4 MB', (await call('PUT', 'doctors/photo', { token: A, form: upload(large, 'x.png', 'image/png') })).key === 'FILE.TOO_LARGE');

check('plans come from the database', (await call('GET', 'subscriptions/plans')).data.map(p => p.price).join().includes('499,999,2499'));
const receipt = fields => call('POST', 'subscriptions/upload-receipt', { token: A, form: upload(png, 'r.png', 'image/png', fields) });
check('refuses a receipt without a plan', (await receipt({})).status === 400);
for (const [name, fields, key] of [
  ['the trial as a plan', { plan: 0, paymentMethod: 'instapay' }, 'PLAN.INVALID_CHOICE'],
  ['a plan that doesn’t exist', { plan: 999, paymentMethod: 'instapay' }, 'PLAN.INVALID_CHOICE'],
  ['a payment method that isn’t set up', { plan: 2, paymentMethod: 'vodafone_cash' }, 'PLAN.METHOD_NOT_AVAILABLE'],
]) check(`refuses ${name}`, (await receipt(fields)).key === key);
check('refuses a receipt that isn’t an image', (await call('POST', 'subscriptions/upload-receipt', { token: A, form: upload('<b>x</b>', 'r.png', 'image/png', { plan: 2, paymentMethod: 'instapay' }) })).key === 'FILE.INVALID_TYPE');
check('lists the accounts that are set up', (await call('GET', 'subscriptions/payment-accounts', { token: A })).data.map(x => x.method).join() === 'instapay');
const paid = await receipt({ plan: 2, paymentMethod: 'instapay' });
check('accepts a receipt for Pro', paid.status === 200, paid.json);
check('a second receipt waits for the first', (await receipt({ plan: 1, paymentMethod: 'instapay' })).key === 'PLAN.ALREADY_PENDING');
const usage = (await call('GET', 'subscriptions/plan-limits', { token: A })).data;
check('the trial limits stay until the review', usage.plan === 0 && usage.branches.limit === 1, usage);

const adminLogin = await call('POST', 'auth/login-admin', { body: { email: process.env.ADMIN_EMAIL, password: process.env.ADMIN_PASSWORD } });
const ADMIN = adminLogin.data?.token;
check('admin signs in', ADMIN, adminLogin.json);
const review = (await call('POST', 'admin/subscriptions/GetWithPaging', { token: ADMIN, body: { pageNumber: 1, pageSize: 50 } })).data.list.find(s => s.doctorEmail === a.body.email);
check('the admin sees what was asked for', review.requestedPlan === 2 && review.paymentMethod === 'instapay', review);
check('the admin opens the receipt', (await call('GET', `admin/subscriptions/${review.id}/receipt`, { token: ADMIN })).status === 200);
check('a doctor can’t open it', (await call('GET', `admin/subscriptions/${review.id}/receipt`, { token: A })).status === 403);
await call('POST', `admin/subscriptions/${review.id}/reject`, { token: ADMIN });
const rejected = (await call('GET', 'subscriptions/current', { token: A })).data;
check('the doctor learns that the receipt was rejected', rejected.status === 0 && !!rejected.receiptRejectedAt, rejected);
await receipt({ plan: 2, paymentMethod: 'instapay' });
check('a new receipt clears the rejection', (await call('GET', 'subscriptions/current', { token: A })).data.receiptRejectedAt == null);
// ── Length of the trial ──
const setTrial = (path, days, token = ADMIN) => call('PUT', `admin/subscriptions/${path}trial-days`, { token, body: { days } });
const trialOfA = async () => (await call('GET', 'subscriptions/current', { token: A })).data;
const daysOf = trial => Math.round((Date.parse(trial.expiresAt) - Date.parse(trial.activatedAt)) / 864e5);
const defaultDays = (await call('GET', 'subscriptions/trial-days')).data;
check('a new doctor gets the default trial', daysOf(await trialOfA()) === defaultDays, [defaultDays, await trialOfA()]);
await setTrial(`${review.id}/`, 45);
check('the admin makes one trial longer', daysOf(await trialOfA()) === 45 && (await call('GET', 'doctors/me', { token: A })).data.trialEndDate === (await trialOfA()).expiresAt, await trialOfA());
await setTrial(`${review.id}/`, 10);
check('and shorter', daysOf(await trialOfA()) === 10);
check('a doctor can’t change it', (await setTrial(`${review.id}/`, 90, A)).status === 403 && (await setTrial('', 90, A)).status === 403);
check('refuses a trial without a length, of 0 days, or over a year', (await Promise.all([undefined, 0, 366].map(days => setTrial('', days)))).every(r => r.status === 400));
await setTrial('', 14);
const later14 = await register('trial14');
check('the default counts for new doctors only', daysOf((await call('GET', 'subscriptions/current', { token: later14.result.data.token })).data) === 14 && daysOf(await trialOfA()) === 10);
await setTrial('', defaultDays);
await call('POST', `admin/subscriptions/${review.id}/activate`, { token: ADMIN, body: { plan: 2 } });
check('a paid plan has no trial to change', (await setTrial(`${review.id}/`, 45)).key === 'ADMIN.NOT_ON_TRIAL');
check('after activation a second branch is allowed', (await call('POST', 'branches', { token: A, body: newBranch })).status === 200);

// ── Plans that the admin adds and edits ──
const plans = async () => (await call('GET', 'admin/plans', { token: ADMIN })).data;
const savePlan = (method, body, token = ADMIN) => call(method, 'admin/plans', { token, body });
const usageOf = async token => (await call('GET', 'subscriptions/plan-limits', { token })).data;
const originalPlans = await plans();
const [trialPlan, proPlan] = [0, 2].map(id => originalPlans.find(p => p.id === id));
const planDraft = { name: `Plan ${run}`, nameAr: `باقة ${run}`, price: 750.5, durationValue: 3, durationUnit: 0, isActive: true,
  branchesLimit: 2, assistantsLimit: 1, patientsLimit: null, whatsAppMessagesLimit: 100, automationsLimit: 2 };
check('a doctor and a visitor can’t open or change the plans', (await call('GET', 'admin/plans', { token: A })).status === 403
  && (await savePlan('POST', planDraft, A)).status === 403 && (await savePlan('PUT', proPlan, A)).status === 403 && (await call('PUT', 'admin/plans', { body: proPlan })).status === 401);
for (const [name, change, key] of [
  ['an empty name', { nameAr: ' ' }, 'PLAN.NAME_REQUIRED'], ['a free plan', { price: 0 }, 'PLAN.INVALID_PRICE'],
  ['a length of 0', { durationValue: 0 }, 'PLAN.INVALID_DURATION'], ['11 years', { durationValue: 11, durationUnit: 2 }, 'PLAN.INVALID_DURATION'],
  ['an unknown unit', { durationUnit: 9 }, 'PLAN.INVALID_DURATION'], ['no branches', { branchesLimit: 0 }, 'PLAN.INVALID_LIMIT'],
  ['a limit below 0', { whatsAppMessagesLimit: -1 }, 'PLAN.INVALID_LIMIT'], ['101 automations', { automationsLimit: 101 }, 'PLAN.INVALID_LIMIT'],
]) check(`plans: refuses ${name}`, (await savePlan('POST', { ...planDraft, ...change })).key === key);

const [planOne, planTwo] = (await Promise.all([1, 2].map(n => savePlan('POST', { ...planDraft, name: `${planDraft.name} ${n}` })))).map(r => r.data);
check('two plans that are added together get their own ids', planOne?.id > 3 && planTwo?.id > 3 && planOne.id !== planTwo.id, [planOne, planTwo]);
check('doctors see a new plan at once', (await call('GET', 'subscriptions/plans')).data.some(p => p.id === planOne.id && p.price === 750.5 && p.durationValue === 3));
await savePlan('PUT', { ...planTwo, isActive: false });
check('doctors don’t see a hidden plan', !(await call('GET', 'subscriptions/plans')).data.some(p => p.id === planTwo.id));
check('and can’t pay for it', (await receipt({ plan: planTwo.id, paymentMethod: 'instapay' })).key === 'PLAN.INVALID_CHOICE');

await savePlan('PUT', { ...proPlan, branchesLimit: 1, whatsAppMessagesLimit: 7 });
const lowered = await usageOf(A);
check('an edit counts at once for a doctor on the plan', lowered.branches.limit === 1 && lowered.whatsAppMessages.limit === 7, lowered);
check('a lowered limit keeps what the doctor has', lowered.branches.used === 2 && (await call('GET', 'branches', { token: A })).data.filter(x => x.isActive).length === 2, lowered);
check('and stops adding more', (await call('POST', 'branches', { token: A, body: newBranch })).key === 'PLAN.LIMIT_REACHED');
await savePlan('PUT', { ...proPlan, branchesLimit: null });
check('no limit means no limit', (await usageOf(A)).branches.limit == null);
await savePlan('PUT', proPlan);

// A new doctor starts with 9 rules
await savePlan('PUT', { ...trialPlan, automationsLimit: 4 });
const ruled = (await register('rules')).result.data.token;
const rules = async () => (await call('GET', 'automation-rules', { token: ruled })).data;
const turn = (id, isActive) => call('PUT', `automation-rules/${id}/active`, { token: ruled, body: { isActive } });
const firstRules = await rules();
const [on, off] = [true, false].map(state => firstRules.filter(r => r.isActive === state));
check('a new doctor gets the starting rules, and only what the plan allows is on', firstRules.length === 9 && on.length === 4, firstRules.map(r => r.isActive));
check('another rule can’t be turned on', (await turn(off[0].id, true)).key === 'PLAN.LIMIT_REACHED');
const newRule = isActive => call('POST', 'automation-rules', { token: ruled, body: { name: 'قاعدة', visitType: 0, trigger: 3, body: 'أهلاً {patient}\nشكرًا لزيارتك.', isActive } });
check('or added on, but it can be added off', (await newRule(true)).key === 'PLAN.LIMIT_REACHED' && (await newRule(false)).status === 200);
await turn(on[0].id, false);
const together = await Promise.all(off.slice(0, 3).map(r => turn(r.id, true)));
check('one free place goes to one of 3 simultaneous requests', together.filter(r => r.status === 200).length === 1, together.map(r => r.key));
await savePlan('PUT', { ...trialPlan, automationsLimit: 1 });
const kept = (await rules()).find(r => r.isActive);
check('rules above a lowered limit stay on and can be edited', (await usageOf(ruled)).automations.used === 4
  && (await call('PUT', 'automation-rules', { token: ruled, body: { ...kept, name: 'اسم جديد' } })).data?.isActive === true);
await savePlan('PUT', trialPlan);

const subscriptionOf = async token => (await call('GET', 'subscriptions/current', { token })).data;
const { id: ruledId } = await subscriptionOf(ruled);
const activate = plan => call('POST', `admin/subscriptions/${ruledId}/activate`, { token: ADMIN, body: { plan } });
const lengthOf = s => Math.round((Date.parse(s.expiresAt) - Date.now()) / 864e5);
check('refuses to activate the trial or an unknown plan', (await activate(0)).key === 'PLAN.INVALID_CHOICE' && (await activate(999)).key === 'PLAN.INVALID_CHOICE');
await activate(planOne.id);
const threeWeeks = await subscriptionOf(ruled);
check('a plan of 3 weeks ends after 21 days', threeWeeks.plan === planOne.id && lengthOf(threeWeeks) === 21, threeWeeks);
await savePlan('PUT', { ...planOne, durationValue: 1 });
check('a new length doesn’t move the end of a running subscription', (await subscriptionOf(ruled)).expiresAt === threeWeeks.expiresAt);
await activate(planOne.id);
check('a renewal takes the new length after the time left', lengthOf(await subscriptionOf(ruled)) === 28);
check('the admin sees how many doctors are on a plan', (await plans()).find(p => p.id === planOne.id).doctorsCount === 1);
await savePlan('PUT', { ...planOne, isActive: false });
check('the plans are back as they were', JSON.stringify((await plans()).filter(p => p.id < 4).map(({ doctorsCount, ...p }) => p)) === JSON.stringify(originalPlans.filter(p => p.id < 4).map(({ doctorsCount, ...p }) => p)));

// ── Drug list ──
const importDrugs = (csv, token = ADMIN) => {
  const form = new FormData();
  form.append('file', new Blob([csv], { type: 'text/csv' }), 'drugs.csv');
  return call('POST', 'admin/drugs/import', { token, form });
};
const drugNames = [`Zz${run} 500 mg tabs`, `Zz${run} syrup`];
const drugCsv = arabic => `trade_name_en,trade_name_ar,generic_name,form,strength,manufacturer\n${drugNames[0]},${arabic},paracetamol,,,Test\n${drugNames[1]},,,,,Test\n,,only generic,,,\n${drugNames[1]},,,,,Test\n`;
const imported = (await importDrugs(drugCsv('بانادول'))).data;
check('an import adds the good rows and names the bad ones', imported?.added === 2 && imported.rejected === 2
  && imported.errors.map(e => `${e.row}:${e.reason}`).join() === '4:DRUG.ROW_NO_NAME,5:DRUG.ROW_REPEATED', imported);
const importedAgain = (await importDrugs(drugCsv('أوجمنتين'))).data;
check('importing again updates and adds nothing twice', importedAgain.added === 0 && importedAgain.updated === 1, importedAgain);
check('refuses a file without drug names', (await importDrugs('a,b\n1,2\n')).key === 'DRUG.FILE_NO_NAMES');
check('a doctor can’t import or list for the admin', (await importDrugs(drugCsv(''), A)).status === 403
  && (await call('POST', 'admin/drugs/GetWithPaging', { token: A, body: {} })).status === 403);
const search = async (q, token = A) => (await call('GET', `drugs/search?q=${encodeURIComponent(q)}`, { token })).data;
const foundDrugs = (await search(`zz${run}`)).filter(d => !d.fkDoctorId);
check('the search finds the shared drugs, with their form', foundDrugs.map(d => d.form).sort().join() === '1,3', foundDrugs);
check('one letter searches nothing, and 20 is the most', (await search('z')).length === 0 && (await search('ta')).length <= 20);
check('the search ignores the way the alef is written', (await search('اوجمنتين')).some(d => d.tradeNameEn === drugNames[0]));
const tablet = foundDrugs.find(d => d.form === 1);
await call('PUT', `admin/drugs/${tablet.id}/active`, { token: ADMIN, body: { isActive: false } });
check('a stopped drug is not suggested', !(await search(`zz${run}`)).some(d => d.id === tablet.id));
await call('PUT', `admin/drugs/${tablet.id}/active`, { token: ADMIN, body: { isActive: true } });

// ── Medical documents ──
const documentFile = async (token, content = png) => call('POST', 'medical-documents/files', { token, form: upload(content, 'x.png', 'image/png') });
const documentPatient = (await call('GET', 'appointments', { token: A })).data[0];
const paper = { fkPatientId: documentPatient.fkPatientId, fkAppointmentId: documentPatient.id, documentType: 1, title: ' CBC ', documentDate: cairo(), files: [(await documentFile(A)).data] };
const addPaper = (fields = {}, token = A) => call('POST', 'medical-documents', { token, body: { ...paper, ...fields } });
const papersOf = async token => (await call('GET', `medical-documents/by-patient/${paper.fkPatientId}`, { token })).data;
const openPaper = async (name, token) => (await call('GET', `medical-documents/files?name=${name}`, { token })).status;
const savedPaper = await addPaper();
check('a document is saved with its files', savedPaper.data?.title === 'CBC' && (await papersOf(A))[0]?.files[0] === paper.files[0], savedPaper.json);
check('another doctor sees no document and opens no file', (await papersOf(B)).length === 0 && (await openPaper(paper.files[0], B)) === 404 && (await openPaper(paper.files[0], A)) === 200);
const ownerId = (await call('GET', 'doctors/me', { token: A })).data.id;
const medicalPath = `documents/${ownerId}/${paper.files[0]}`;
const publicTries = await Promise.all([medicalPath, `private/${medicalPath}`, `..%2Fprivate%2F${medicalPath}`, `%2E%2E%2Fprivate%2F${medicalPath}`,
  `..%2F..%2Fprivate-uploads%2F${medicalPath}`, `..%5C..%5Cprivate-uploads%5C${medicalPath}`].map(async path => (await openUpload(path)).status));
check('the public address can’t reach a medical file', ownerId > 0 && publicTries.every(status => status === 404), publicTries);
check('another doctor can’t add to this patient', (await addPaper({ fkAppointmentId: null, files: [(await documentFile(B)).data] }, B)).status === 404);
check('another doctor’s file can’t be saved', (await addPaper({ files: [(await documentFile(B)).data] })).key === 'FILE.NOT_FOUND');
check('a document needs a file, a title and a day that has come', (await addPaper({ files: [] })).key === 'DOCUMENT.FILES_COUNT'
  && (await addPaper({ title: ' ' })).key === 'DOCUMENT.INVALID_TEXT' && (await addPaper({ documentDate: cairo(1) })).key === 'COMMON.INVALID_DATE');
check('a booking of another patient is refused', (await addPaper({ fkAppointmentId: 999999 })).status === 404);
const renamedPaper = await call('PUT', `medical-documents/${savedPaper.data.id}`, { token: A, body: { ...paper, title: 'CBC 2' } });
check('the doctor corrects a document, another doctor can’t', renamedPaper.status === 200 && (await papersOf(A))[0]?.title === 'CBC 2'
  && (await call('PUT', `medical-documents/${savedPaper.data.id}`, { token: B, body: paper })).status === 404);
check('another doctor can’t delete it', (await call('DELETE', `medical-documents/${savedPaper.data.id}`, { token: B })).status === 404);
await call('DELETE', `medical-documents/${savedPaper.data.id}`, { token: A });
check('a deleted document is gone from the list', (await papersOf(A)).length === 0);

// ── Prescription ──
const waitingNow = (await call('GET', 'appointments/queue/today', { token: A })).data.waiting[0];
if (!waitingNow) console.log('skip prescription checks: nobody is waiting today');
else {
  const id = waitingNow.id;
  await step('start-exam', id);
  const line = { fkDrugId: tablet.id, drugName: drugNames[0], dose: 'قرص', frequency: '3 مرات يوميًا', instructions: 'قرص 3 مرات يوميًا' };
  const typedName = `دواء مكتوب ${run}`;
  const prescribe = (items, extra = {}, token = A) => saveVisit(token, { fkAppointmentId: id, prescription: { items, brandingType: 1 }, ...extra });
  check('a prescription needs a drug, and a drug needs a name', (await prescribe([])).key === 'PRESCRIPTION.EMPTY'
    && (await prescribe([{ drugName: ' ' }])).key === 'PRESCRIPTION.DRUG_REQUIRED');
  const first = await prescribe([line, { drugName: typedName }], { requests: [{ requestType: 0, name: ' CBC ' }, { requestType: 1, name: 'أشعة صدر' }, { requestType: 0, name: '' }] });
  const visitId = first.data?.id;
  check('saves the drugs in order, and the requests', first.data?.prescription.items.map(i => i.drugName).join() === `${drugNames[0]},${typedName}`
    && first.data.requests.map(r => r.name).join() === 'CBC,أشعة صدر', first.json);
  const own = (await search(typedName))[0];
  check('a typed drug joins the doctor’s own drugs, once', own?.tradeNameAr === typedName && own.fkDoctorId && first.data.prescription.items[1].fkDrugId === own.id, own);
  await prescribe([line, { drugName: `  ${typedName}` }]);
  check('typing it again uses the same one', (await search(typedName)).filter(d => d.tradeNameAr === typedName).length === 1);
  check('another doctor doesn’t see it, and can’t prescribe it by its number', !(await search(typedName, B)).some(d => d.id === own.id));
  check('nor does the admin’s list have it', (await call('POST', `admin/drugs/GetWithPaging?name=${encodeURIComponent(typedName)}`, { token: ADMIN, body: {} })).data.list.length === 0);
  check('another doctor can’t write here', (await prescribe([line], {}, B)).status === 404);
  const reading = async () => (await call('GET', `visits/${visitId}`, { token: A })).data;
  await importDrugs(`trade_name_en,trade_name_ar,generic_name,manufacturer\n${drugNames[0].toUpperCase()},تاني,x,Test\n`);
  check('a change in the list leaves the written prescription', (await search(`zz${run}`)).some(d => d.tradeNameEn === drugNames[0].toUpperCase())
    && (await reading()).prescription.items[0].drugName === drugNames[0]);
  check('before the end it can be removed', !(await saveVisit(A, { fkAppointmentId: id, notes: 'x' })).data.prescription && !(await reading()).prescription);

  const addPhoto = async (token = A, content = png) => call('POST', 'prescriptions/photos', { token, form: upload(content, 'x.png', 'image/png') });
  const photo = (await addPhoto()).data;
  const withPhotos = (photos, items = []) => saveVisit(A, { fkAppointmentId: id, prescription: { items, photos, brandingType: 1 } });
  const openPhoto = async (name, token) => (await call('GET', `prescriptions/photos?name=${encodeURIComponent(name)}`, { token })).status;
  check('a photo alone is a prescription', (await withPhotos([photo])).data?.prescription.photos.join() === photo && (await reading()).prescription.photos.join() === photo);
  check('the doctor opens the photo, another doctor and a visitor can’t', (await openPhoto(photo, A)) === 200 && (await openPhoto(photo, B)) === 404 && (await openPhoto(photo)) === 401);
  check('a photo name can’t lead to another folder', (await openPhoto(`../${photo}`, B)) === 404 && (await withPhotos([`../medical/${photo}`])).key === 'FILE.NOT_FOUND');
  check('another doctor’s photo can’t be saved here', (await withPhotos([(await addPhoto(B)).data])).key === 'FILE.NOT_FOUND');
  check('refuses a file that isn’t a picture or a PDF', (await addPhoto(A, '<b>x</b>')).key === 'FILE.INVALID_IMAGE_OR_PDF');
  check('refuses too many photos', (await withPhotos(Array(11).fill(photo))).key === 'PRESCRIPTION.TOO_MANY_PHOTOS');
  const second = (await addPhoto()).data;
  await withPhotos([second], [line]);
  check('during the visit a removed photo is deleted, and drugs and photos go together', (await openPhoto(photo, A)) === 404
    && (await reading()).prescription.items.length === 1 && (await reading()).prescription.photos.join() === second);
  await saveVisit(A, { fkAppointmentId: id, notes: 'x' });

  const rewritten = (await prescribe([line], { notes: 'x' })).data.prescription;
  const changes = async token => (await call('GET', `prescriptions/${rewritten.id}/changes`, { token })).data;
  await prescribe([{ ...line, dose: 'قرصين' }]);
  check('edits during the visit are not logged', (await changes(A)).length === 0);
  await step('complete', id);
  check('after the end it can’t be removed', (await saveVisit(A, { fkAppointmentId: id, notes: 'x' })).key === 'PRESCRIPTION.CANNOT_REMOVE');
  await prescribe([line, { drugName: 'x' }]);
  await prescribe((await reading()).prescription.items);
  const logged = await changes(A);
  check('an edit after the end keeps the version before it, and an equal save logs nothing', logged.length === 1 && logged[0].items.length === 1 && logged[0].items[0].dose === 'قرصين', logged);
  const late = (await addPhoto()).data;
  await withPhotos([late], [line]);
  await withPhotos([], [line]);
  check('a photo removed after the end stays in the log', (await changes(A))[0].photos.join() === late && (await openPhoto(late, A)) === 200);
  check('another doctor can’t read the log', (await changes(B)).length === 0);

  // The record that a patient has with other doctors. One of B's patients gets the same mobile.
  await withPhotos([late], [line]);
  const paperOfA = await addPaper({ fkPatientId: waitingNow.fkPatientId, fkAppointmentId: id });
  const sameMobile = (await call('GET', `patients/${waitingNow.fkPatientId}`, { token: A })).data.mobile;
  // B is at the limit of the trial, so two of their patients are used
  const [{ id: mine }, { id: stranger }] = (await call('GET', 'patients', { token: B })).data;
  await call('PUT', 'patients', { token: B, body: { ...(await call('GET', `patients/${mine}`, { token: B })).data, mobile: sameMobile } });
  const shared = (method = 'GET', path = '', body, token = B, patient = mine) => call(method, `patients/${patient}/shared-record${path}`, { token, body });
  const people = (await shared('GET', '/people')).data;
  if (!people.length) console.log('skip shared record checks: SharedRecords:Enabled is off');
  else {
    const fileStatus = async (kind, name, token = B, patient = mine) => (await shared('GET', `/${kind}?name=${name}`, undefined, token, patient)).status;
    const other = people.find(p => p.patientId === waitingNow.fkPatientId);
    check('the same mobile is suggested, with nothing medical', other && !other.isConfirmed
      && Object.keys(other).every(k => ['patientId', 'name', 'gender', 'birthDate', 'isConfirmed'].includes(k)), people);
    const closed = (await shared()).data;
    check('nothing shows before the doctor confirms', closed.visits.length === 0 && closed.documents.length === 0 && closed.ownSpecialty.id === 1
      && (await fileStatus('photos', late)) === 404 && (await fileStatus('documents', paperOfA.data.files[0])) === 404, closed);
    check('a patient with another mobile can’t be confirmed', (await shared('PUT', '/people', [other.patientId], B, stranger)).key === 'PATIENT.NOT_SAME_MOBILE');
    await shared('PUT', '/people', [other.patientId]);
    const opened = (await shared()).data;
    check('then the ended visit and its papers show', opened.visits.some(v => v.fkAppointmentId === id && v.prescription.items[0].drugName && v.specialty.nameAr)
      && opened.documents.some(d => d.id === paperOfA.data.id), opened);
    check('without the name of the doctor, the clinic or the assistant', !/doctor|branch|assistant|clinic|creation/i.test(JSON.stringify(opened).replaceAll('"doctorNumber"', '')) && !JSON.stringify(opened).includes(a.body.displayName));
    check('and a number that tells the other doctors apart', [...opened.visits, ...opened.documents].every(x => x.doctorNumber === 1));
    const toPrint = (await shared('GET', '/print')).data;
    check('the printed file has the names', toPrint.doctorNames.length === 1 && toPrint.doctorNames[0] === a.body.displayName && toPrint.visits.length === opened.visits.length, toPrint);
    check('but not of a patient of another doctor', (await shared('GET', '/print', undefined, A)).status === 404);
    check('its files open here only', (await fileStatus('photos', late)) === 200 && (await fileStatus('documents', paperOfA.data.files[0])) === 200
      && (await fileStatus('photos', late, B, stranger)) === 404 && (await openPhoto(late, B)) === 404 && (await openPaper(paperOfA.data.files[0], B)) === 404);
    check('it can only be read', (await saveVisit(B, { fkAppointmentId: id, notes: 'x' })).status === 404 && (await call('DELETE', `medical-documents/${paperOfA.data.id}`, { token: B })).status === 404);
    check('a doctor can’t open it through a patient of another doctor', (await shared('GET', '', undefined, A)).status === 404 && (await shared('GET', '/people', undefined, A)).status === 404);

    // The QR code of B's patient. Nobody is signed in on its page.
    const linkOf = (patient, token, path = '') => call(path ? 'POST' : 'GET', `patients/${patient}/access-link${path}`, { token });
    const openLink = (token, path = '') => call('GET', `public/patient-records/${token}${path}`);
    const token1 = (await linkOf(mine, B)).data;
    check('the doctor gets the same link each time, another doctor gets none', /^[0-9a-f]{32}$/.test(token1) && (await linkOf(mine, B)).data === token1 && (await linkOf(mine, A)).status === 404);
    const page = (await openLink(token1)).data;
    check('the link opens the record, with the doctor who printed it first', page?.doctors[0].name === (await call('GET', 'doctors/me', { token: B })).data.displayName && page.doctors[1]?.name === a.body.displayName
      && page.doctors[1].visits.some(v => v.fkAppointmentId === id), page);
    // The random file names are left out, because one can have "fee" in it
    check('without a diagnosis, notes, a mobile or money', page.doctors.every(d => d.visits.every(v => !('notes' in v)) && d.documents.every(x => !('notes' in x)))
      && !/mobile|fee|amount|assistant|chronic/i.test(JSON.stringify(page).replace(/[0-9a-f]{32}/g, '')) && !JSON.stringify(page).includes(sameMobile));
    check('its files open with the link only', (await openLink(token1, `/photos?name=${late}`)).status === 200 && (await openLink(token1, `/documents?name=${paperOfA.data.files[0]}`)).status === 200);
    const strangerLink = (await linkOf(stranger, B)).data;
    const strangerPage = (await openLink(strangerLink)).data;
    check('the link of another patient shows only them', strangerPage.doctors.length === 1 && strangerPage.doctors[0].visits.length === 0 && (await openLink(strangerLink, `/photos?name=${late}`)).status === 404);
    const token2 = (await linkOf(mine, B, '/regenerate')).data;
    check('a new link stops the old one', token2 !== token1 && (await openLink(token1)).status === 404 && (await openLink(token1, `/photos?name=${late}`)).status === 404 && (await openLink(token2)).status === 200);
    check('a made-up link opens nothing', (await openLink('0'.repeat(32))).status === 404 && (await openLink('x')).status === 404);

    // Sensitive specialties. A already has an ended visit that B confirmed.
    const addSpecialty = async (name, isSensitive) => {
      const names = { name: `${name} ${run}`, nameAr: `${name} ${run}`, isActive: true };
      return (await call('POST', 'admin/specialties', { token: ADMIN, body: { ...names, isSensitive } })).data;
    };
    const setSensitive = (specialty, isSensitive) => call('PUT', 'admin/specialties', { token: ADMIN, body: { ...specialty, isSensitive } });
    const moveTo = async (token, fkSpecialtyId) => call('PUT', 'doctors', { token, body: { ...(await call('GET', 'doctors/me', { token })).data, fkSpecialtyId } });
    const specialtyA = await addSpecialty('حساس أ', false);
    const specialtyB = await addSpecialty('حساس ب', false);
    check('a specialty is ordinary unless marked', specialtyA?.id && specialtyA.isSensitive === false, specialtyA);
    check('a request must say if it is sensitive', (await setSensitive(specialtyA, undefined)).status === 400);
    check('a doctor can’t mark a specialty', (await call('PUT', 'admin/specialties', { token: A, body: { ...specialtyA, isSensitive: true } })).status === 403);
    await moveTo(A, specialtyA.id);
    await moveTo(B, specialtyB.id);
    const aIsVisible = async () => (await shared()).data.visits.length > 0;
    check('two ordinary specialties still share', await aIsVisible());

    // A gets something of B to read too
    const paperOfB = await addPaper({ fkPatientId: mine, fkAppointmentId: null, files: [(await documentFile(B)).data] }, B);
    await call('PUT', `patients/${waitingNow.fkPatientId}/shared-record/people`, { token: A, body: [mine] });
    const linkOfA = (await linkOf(waitingNow.fkPatientId, A)).data;
    check('the link of A shows B as well before the mark', (await openLink(linkOfA)).data.doctors.length === 2);
    await setSensitive(specialtyA, true);
    const never = JSON.stringify([(await shared()).data, (await shared('GET', '/print')).data, (await shared('GET', '/people')).data, (await openLink(token2)).data]);
    check('marked: nothing of the old visits, no name, no specialty and no question is left', !never.includes(a.body.displayName) && !never.includes(specialtyA.name)
      && !never.includes(`"fkAppointmentId":${id}`) && (await shared('GET', '/people')).data.length === 0 && (await shared('GET', '/print')).data.doctorNames.length === 0, never);
    check('its files are closed to the other doctor and to their link', (await fileStatus('photos', late)) === 404 && (await fileStatus('documents', paperOfA.data.files[0])) === 404
      && (await openLink(token2, `/photos?name=${late}`)).status === 404 && (await openLink(token2, `/documents?name=${paperOfA.data.files[0]}`)).status === 404);
    const guess = await shared('PUT', '/people', [other.patientId]);
    const madeUp = await shared('PUT', '/people', [999999]);
    check('confirming it by its number answers the same as a made-up number', guess.status === 400 && JSON.stringify(guess.json) === JSON.stringify(madeUp.json), [guess.json, madeUp.json]);
    const ofSensitive = (await openLink(linkOfA)).data;
    check('the link of a sensitive doctor shows only their own visits', ofSensitive.doctors.length === 1 && ofSensitive.doctors[0].visits.some(v => v.fkAppointmentId === id), ofSensitive);
    check('and opens their files', (await openLink(linkOfA, `/photos?name=${late}`)).status === 200);
    const peopleOfA = async () => (await call('GET', `patients/${waitingNow.fkPatientId}/shared-record/people`, { token: A })).data;
    const readByA = async () => (await call('GET', `patients/${waitingNow.fkPatientId}/shared-record`, { token: A })).data.documents.some(d => d.id === paperOfB.data.id);
    check('a sensitive doctor still reads the ordinary specialties', (await peopleOfA()).some(p => p.patientId === mine && p.isConfirmed) && await readByA());
    check('a doctor can’t leave a sensitive specialty', (await moveTo(A, 1)).key === 'SETTINGS.SENSITIVE_SPECIALTY');
    check('but can save the rest of the profile', (await moveTo(A, specialtyA.id)).status === 200);
    await setSensitive(specialtyB, true);
    check('two sensitive doctors see nothing of each other', (await peopleOfA()).length === 0 && !(await readByA()) && !(await aIsVisible()));
    await setSensitive(specialtyB, false);
    await moveTo(B, specialtyA.id);
    check('not even in the same specialty', (await peopleOfA()).length === 0 && !(await readByA()) && !(await aIsVisible()));
    await setSensitive(specialtyA, false);
    await moveTo(A, 1);
    await moveTo(B, 1);
    await shared('PUT', '/people', [other.patientId]);
    check('without the mark the visits show again', await aIsVisible() && (await openLink(token2)).data.doctors.length === 2);

    await call('DELETE', `medical-documents/${paperOfA.data.id}`, { token: A });
    check('a deleted document stops showing', !(await shared()).data.documents.some(d => d.id === paperOfA.data.id) && (await fileStatus('documents', paperOfA.data.files[0])) === 404);
    await shared('PUT', '/people', []);
    check('the doctor can take the confirmation back', (await shared()).data.visits.length === 0
      && (await openLink(token2)).data.doctors.length === 1 && (await openLink(token2, `/photos?name=${late}`)).status === 404);
  }
}

// ── Demo requests of the company pages ──
const demo = { clinicType: 0, name: 'د. منى', mobile: '٠١٠٥٥٥٥' + String(Date.now()).slice(-4), contactTime: 2 };
const sendDemo = fields => call('POST', 'public/demo-requests', { body: { ...demo, ...fields } });
check('accepts a demo request', (await sendDemo({})).status === 200);
check('refuses one without a name', (await sendDemo({ name: ' ' })).status === 400);
check('refuses a wrong mobile', (await sendDemo({ mobile: '123' })).status === 400);
check('refuses an unknown clinic type', (await sendDemo({ clinicType: 9 })).status === 400);
await sendDemo({ note: 'فرعين' });
const demos = (query, token = ADMIN) => call('POST', `admin/demo-requests/GetWithPaging?${query}`, { token, body: { pageNumber: 1, pageSize: 50 } });
const waiting = (await demos(`search=${demo.mobile.slice(-4)}&isContacted=false`)).data.list;
check('sending it twice keeps one request, with the last answers', waiting.length === 1 && waiting[0].note === 'فرعين' && waiting[0].mobile.startsWith('010'), waiting);
check('a doctor can’t read them', (await demos('', A)).status === 403);
await call('PUT', `admin/demo-requests/${waiting[0].id}/contacted?value=true`, { token: ADMIN });
check('the admin closes it', (await demos(`search=${demo.mobile.slice(-4)}&isContacted=false`)).data.list.length === 0);

// ── Assistant ──
const assistantBody = { name: 'مساعد', email: `assistant-${run}@example.com`, password: PASSWORD, isActive: true };
const created = await call('POST', 'assistants', { token: A, body: assistantBody });
check('the doctor adds an assistant', created.status === 200, created.json);
const signIn = await call('POST', 'auth/login-assistant', { body: { email: assistantBody.email, password: PASSWORD } });
const S = signIn.data.token;
check('assistant signs in', S && signIn.data.role === 1, signIn.json);
for (const path of ['appointments', 'appointments/queue/today', 'patients', 'branches', 'doctor-settings/payment-methods'])
  check(`assistant can read ${path}`, (await call('GET', path, { token: S })).status === 200);
check('assistant can book', (await clinic(S, { timeSlot: '20:00:00', patientMobile: '01155550009' })).status === 200);
for (const path of ['visits', 'prescriptions', 'assistants', 'doctors', 'doctor-settings/booking', 'doctor-settings/prescription', 'doctor-settings/domain', 'doctors/me', 'visits/by-patient/1', 'drugs/search?q=pan', 'prescriptions/1/changes', 'prescriptions/photos?name=x.jpg', 'admin/drugs/status', 'subscriptions/current',
  'page-sections/by-doctor', 'page-texts/by-language', 'portfolio-items/by-type?type=0', 'page-editor', 'referrals', 'whatsapp-messages', 'whatsapp-messages/counts', 'whatsapp-account', 'dashboard/overview', 'branches/1'])
  check(`assistant is refused ${path}`, (await call('GET', path, { token: S })).status === 403);
check('assistant can’t change a branch', (await call('PUT', 'branches', { token: S, body: branch })).status === 403);
const assistantPaper = await addPaper({ files: [(await documentFile(S)).data] }, S);
check('assistant adds a document in their name, sees it, and can’t delete it', (await papersOf(S))[0]?.assistantName === assistantBody.name
  && (await openPaper((await papersOf(S))[0].files[0], S)) === 200 && (await call('DELETE', `medical-documents/${assistantPaper.data.id}`, { token: S })).status === 403
  && (await call('PUT', `medical-documents/${assistantPaper.data.id}`, { token: S, body: paper })).status === 403);
check('assistant is refused the QR link', (await call('GET', `patients/${paper.fkPatientId}/access-link`, { token: S })).status === 403);
check('assistant is refused the shared record', (await call('GET', `patients/${paper.fkPatientId}/shared-record`, { token: S })).status === 403
  && (await call('GET', `patients/${paper.fkPatientId}/shared-record/people`, { token: S })).status === 403);
check('assistant can’t delete a patient', (await call('DELETE', 'patients/1', { token: S })).status === 403);

// ── Sessions ──
const refresh = refreshToken => call('POST', 'auth/refresh', { body: { refreshToken } });
check('a made-up refresh token is refused', (await refresh('made-up')).status === 401);
const renewed = await refresh(signIn.data.refreshToken);
check('a real one renews the assistant as the assistant', renewed.data?.role === 1 && renewed.data.displayName === 'مساعد', renewed.json);
check('it works only once', (await refresh(signIn.data.refreshToken)).status === 401);
check('reusing it ends the newer session too', (await refresh(renewed.data.refreshToken)).status === 401);
await call('PUT', 'assistants', { token: A, body: { ...created.data, isActive: false } });
check('a deactivated assistant is stopped at once', (await call('GET', 'appointments', { token: S })).status === 401);
check('no token gives 401 with an error body', (r => r.status === 401 && r.key === 'AUTH.UNAUTHORIZED')(await call('GET', 'patients')));

console.log('waiting a minute: sign-in and online booking requests are limited');
await new Promise(resolve => setTimeout(resolve, 61_000));

// ── Online booking with a registered mobile and another name ──
const bookedAs = async (patientName, extra = {}) => {
  const answer = await online(familyMobile, openDate, null, { patientName, ...extra });
  const rows = (await page(A, `fromDate=${openDate}&toDate=${openDate}&search=${familyMobile}`)).list;
  return { answer, row: rows.sort((x, y) => y.id - x.id)[0] };
};
const choose = (id, patientId, token = A) => call('POST', `appointments/choose-patient/${id}`, { token, body: { patientId } });
const spaced = await bookedAs('احمدعلي ');
check('online: spaces and spellings go to the same patient', spaced.row.fkPatientId === child.fkPatientId, spaced.row);
const typo = await bookedAs('ااحمد');
check('online: another name waits for the clinic, under the name that was typed', typo.row.fkPatientId === 0
  && typo.row.patientName === 'ااحمد' && typo.row.patientMobile === familyMobile, typo.row);
check('the visitor gets the same answer in both cases', JSON.stringify(typo.answer.json) === JSON.stringify(spaced.answer.json), typo.answer.json);
check('no new file yet, and nothing in the old ones', (await byMobile(A, familyMobile)).length === 2
  && !(await page(A, `patientId=${mother.fkPatientId}`)).list.some(x => x.id === typo.row.id));
check('it can be accepted before that', (await call('POST', `appointments/confirm/${typo.row.id}`, { token: A })).status === 200);
check('but it can’t be paid', (await call('POST', `appointments/collect-fee/${typo.row.id}`, { token: A })).key === 'BOOKING.PATIENT_NOT_CHOSEN'
  && (await call('PUT', 'appointments', { token: A, body: { ...typo.row, paymentStatus: 1 } })).key === 'BOOKING.PATIENT_NOT_CHOSEN');
check('another doctor can’t answer', (await choose(typo.row.id, null, B)).status === 404);
check('a patient of another doctor can’t be chosen', (await choose(typo.row.id, 999999)).status === 404);
check('same patient: the booking goes into their file', (await choose(typo.row.id, child.fkPatientId)).status === 200
  && (await page(A, `patientId=${child.fkPatientId}`)).list.find(x => x.id === typo.row.id)?.patientName === 'أحمد علي');
check('it is answered once', (await choose(typo.row.id, null)).key === 'BOOKING.PATIENT_ALREADY_CHOSEN');
const stranger1 = await bookedAs('منى', { whatsappOptIn: true });
const twice = await Promise.all([choose(stranger1.row.id, null), choose(stranger1.row.id, null)]);
const files = await byMobile(A, familyMobile);
check('new patient: one new file, even when two people answer together', twice.filter(r => r.status === 200).length === 1 && files.length === 3
  && files[2].name === 'منى' && files[2].whatsappOptIn === true, [twice.map(r => r.json), files]);
check('their next online booking goes straight to that file', (await bookedAs('مني')).row.fkPatientId === files[2].id);

// ── Password ──
const changePassword = (token, currentPassword, newPassword) => call('PUT', 'auth/password', { token, body: { currentPassword, newPassword } });
check('the current password has to be right', (await changePassword(A, 'wrong-one', 'Another-123')).key === 'AUTH.WRONG_PASSWORD');
check('the new password has to be new', (await changePassword(A, PASSWORD, PASSWORD)).key === 'AUTH.SAME_PASSWORD');
check('and 8 characters long', (await changePassword(A, PASSWORD, 'short')).status === 400);
const changed = await changePassword(A, PASSWORD, 'Another-123');
check('the password changes', changed.data?.token, changed.json);
check('the old sign-in ends at once', (await call('GET', 'patients', { token: A })).status === 401 && (await refresh(a.result.data.refreshToken)).status === 401);
check('this device stays signed in', (await call('GET', 'patients', { token: changed.data.token })).status === 200);
check('only the new password signs in', !(await call('POST', 'auth/login', { body: { email: a.body.email, password: PASSWORD } })).data?.token
  && (await call('POST', 'auth/login', { body: { email: a.body.email, password: 'Another-123' } })).data?.token);

let limited = false;
for (let i = 0; i < 12 && !limited; i++) limited = (await call('POST', 'auth/login', { body: { email: a.body.email, password: 'wrong' } })).status === 429;
check('repeated wrong passwords are slowed down', limited);

console.log(`\n${passed} passed, ${failures.length} failed`);
process.exitCode = failures.length ? 1 : 0;
