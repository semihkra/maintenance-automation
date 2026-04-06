

const $ = id => document.getElementById(id);
const cur = n => '₺' + (n ?? 0).toLocaleString('tr-TR', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
const dt = s => s ? new Date(s).toLocaleDateString('tr-TR') : '—';
const today = () => new Date().toISOString().split('T')[0];

function toast(msg, type = 'inf') {
    const el = document.createElement('div');
    el.className = `toast ${type}`;
    el.textContent = msg;
    $('toast-box').appendChild(el);
    setTimeout(() => { el.style.opacity = '0'; el.style.transition = 'opacity .3s'; setTimeout(() => el.remove(), 300); }, 3200);
}
function showErr(id, msg) { const e = $(id); e.textContent = msg; e.classList.remove('hidden'); }
function hideErr(id) { $(id).classList.add('hidden'); }

function dueCls(s) {
    if (!s) return 'ok';
    const d = Math.ceil((new Date(s) - Date.now()) / 86400000);
    return d < 0 ? 'over' : d <= 14 ? 'soon' : 'ok';
}
function dueLabel(s) {
    if (!s) return '—';
    const d = Math.ceil((new Date(s) - Date.now()) / 86400000);
    if (d < 0) return `${Math.abs(d)}g geçti`;
    if (d === 0) return 'Bugün!';
    return `${d}g kaldı`;
}

const chip = (label, cls) => `<span class="chip chip-${cls}">${label}</span>`;

const CATEGORY = {
    1: { label: 'Asansör', cls: 'blue' },
    2: { label: 'Kombi', cls: 'amber' },
    3: { label: 'Su Arıtıcı', cls: 'cyan' },
    'Elevator': { label: 'Asansör', cls: 'blue' },
    'Boiler': { label: 'Kombi', cls: 'amber' },
    'WaterPurifier': { label: 'Su Arıtıcı', cls: 'cyan' }
};
const catChip = c => { const t = CATEGORY[c] || { label: '—', cls: 'gray' }; return chip(t.label, t.cls); };
function setCategoryUI(val) {
    const v = parseInt(val);
    document.getElementById('elevator-fields').classList.toggle('hidden', v !== 1);
    document.getElementById('boiler-fields').classList.toggle('hidden', v !== 2);
    document.getElementById('waterpurifier-fields').classList.toggle('hidden', v !== 3);
}

const STATUS_MAP = {
    'Planned': { label: 'Planlandı', cls: 'blue' },
    'Assigned': { label: 'Atandı', cls: 'amber' },
    'Completed': { label: 'Tamamlandı', cls: 'green' },
    'Incomplete': { label: 'Tamamlanamadı', cls: 'red' },
    'Cancelled': { label: 'İptal', cls: 'gray' }
};
const statusChip = s => { const t = STATUS_MAP[s] || { label: s, cls: 'gray' }; return chip(t.label, t.cls); };

const ROLE_MAP = {
    'Admin': { label: 'Yönetici', cls: 'red' },
    'ShopOwner': { label: 'İşletme Sahibi', cls: 'blue' },
    'Technician': { label: 'Teknisyen', cls: 'green' }
};
const roleChip = r => { const t = ROLE_MAP[r] || { label: r, cls: 'gray' }; return chip(t.label, t.cls); };

let customers = [];
let devices = [];
let users = [];
let currentPage = 'dashboard';
let activeCatFilter = '';

function isAdmin() { return api.role === 'Admin'; }
function isShopOwner() { return api.role === 'ShopOwner'; }
function isTechnician() { return api.role === 'Technician'; }
function isAdminOrShop() { return isAdmin() || isShopOwner(); }

function startClock() {
    const el = $('nclock');
    const t = () => el.textContent = new Date().toLocaleString('tr-TR');
    t(); setInterval(t, 1000);
}

function applyRoleUI() {
    const role = api.role;
    $('nav-user-info').textContent = `${api.fullName} (${(ROLE_MAP[role] || {}).label || role})`;
    document.querySelectorAll('[data-roles]').forEach(el => {
        const roles = el.dataset.roles.split(',');
        el.classList.toggle('hidden', !roles.includes(role));
    });
}

const titles = {
    dashboard: 'Gösterge', customers: 'Müşteriler', devices: 'Cihazlar',
    tasks: 'Görevler', maintenance: 'Bakım Merkezi',
    users: 'Kullanıcılar',
    reports: 'Raporlar', notifications: 'Bildirimler'
};

function go(page) {
    document.querySelectorAll('.view').forEach(v => {
        v.classList.remove('active');
        v.classList.add('hidden');
    });
    document.querySelectorAll('.ntab').forEach(t => t.classList.remove('active'));

    const v = $(`page-${page}`);
    if (v) { v.classList.remove('hidden'); v.classList.add('active'); }
    document.querySelector(`.ntab[data-page="${page}"]`)?.classList.add('active');
    currentPage = page;

    const map = {
        dashboard, customers: loadCustomers, devices: loadDevices,
        tasks: loadTasks, maintenance: loadMaintenance,
        users: loadUsers,
        reports: initReports, notifications: loadNotifs
    };
    map[page]?.();
}

document.querySelectorAll('.ntab[data-page]').forEach(el =>
    el.addEventListener('click', e => { e.preventDefault(); go(el.dataset.page); })
);

const open = id => $(id).classList.remove('hidden');
const close = id => $(id).classList.add('hidden');

document.querySelectorAll('[data-close]').forEach(btn =>
    btn.addEventListener('click', () => close(btn.dataset.close))
);
document.querySelectorAll('.dov').forEach(ov =>
    ov.addEventListener('click', e => { if (e.target === ov) close(ov.id); })
);

$('login-form').addEventListener('submit', async e => {
    e.preventDefault(); hideErr('login-err');
    const btn = $('login-btn');
    btn.disabled = true; btn.textContent = '…';
    try {
        await api.login($('lu').value.trim(), $('lp').value);
        $('login-page').classList.add('hidden');
        $('app').classList.remove('hidden');
        startClock();
        applyRoleUI();
        await loadBase();
        go(isTechnician() ? 'tasks' : 'dashboard');
    } catch (err) { showErr('login-err', err.message); }
    finally { btn.disabled = false; btn.textContent = 'Giriş →'; }
});

$('logout-btn').addEventListener('click', () => {
    api.clearToken();
    $('app').classList.add('hidden');
    $('login-page').classList.remove('hidden');
});

async function loadBase() {
    if (!isTechnician()) {
        try { customers = await api.getCustomers() || []; } catch { }
        try { devices = await api.getDevices() || []; } catch { }
        syncCustDrops();
    }
}

function syncCustDrops() {
    ['df-cust', 'dev-cust-filter'].forEach(sid => {
        const el = $(sid); if (!el) return;
        const first = el.options[0].cloneNode(true);
        el.innerHTML = ''; el.appendChild(first);
        customers.forEach(c => {
            const o = document.createElement('option');
            o.value = c.id; o.textContent = `${c.fullName} — ${c.companyName}`;
            el.appendChild(o);
        });
    });
}

async function dashboard() {
    $('s-customers').textContent = customers.length;
    $('s-devices').textContent = devices.length;

    const now = new Date();
    const yy = now.getFullYear(), mm = String(now.getMonth() + 1).padStart(2, '0');
    const start = `${yy}-${mm}-01`;

    api.getMaintenanceRecords({ from: start }).then(r => { $('s-maint').textContent = (r || []).length; }).catch(() => { });

    if (isAdminOrShop()) {
        api.getMonthlyProfit(now.getFullYear(), now.getMonth() + 1).then(r => {
            const el = $('s-profit');
            el.textContent = cur(r.netProfitLoss);
            el.className = 'metric-val mono ' + (r.netProfitLoss >= 0 ? 'pos' : 'neg');

            if (isAdmin() && r.breakdown && r.breakdown.length) {
                $('d-admin-breakdown').classList.remove('hidden');
                $('d-breakdown-tbody').innerHTML = r.breakdown.map(b => `
                  <tr>
                    <td><div class="td-main">${b.ownerName} <small style="color:var(--muted)">(${b.ownerUserId.split('-')[0]})</small></div></td>
                    <td style="text-align:right" class="mono">${cur(b.revenue)}</td>
                    <td style="text-align:right" class="mono ${b.profit >= 0 ? 'pos' : 'neg'}">${cur(b.profit)}</td>
                  </tr>`).join('');
            } else {
                $('d-admin-breakdown').classList.add('hidden');
            }
        }).catch(() => { });
    }

    const uf = $('upcoming-feed');
    const up = [...devices].filter(d => d.nextMaintenanceDueDate)
        .sort((a, b) => new Date(a.nextMaintenanceDueDate) - new Date(b.nextMaintenanceDueDate))
        .slice(0, 7);
    uf.innerHTML = !up.length
        ? '<div class="fi-empty">Yaklaşan bakım yok.</div>'
        : up.map(d => `
      <div class="fi">
        <div class="fi-left">
          <div class="fi-name">${catChip(d.category)} ${d.model}</div>
          <div class="fi-sub">${d.customerName}</div>
        </div>
        <div class="fi-right due ${dueCls(d.nextMaintenanceDueDate)}">${dueLabel(d.nextMaintenanceDueDate)}</div>
      </div>`).join('');

    const wpDevices = devices.filter(d => d.category === 3 && d.waterPurifierDetail?.nextFilterChangeDueDate);
    if (wpDevices.length) {
        const wpHtml = wpDevices
            .sort((a, b) => new Date(a.waterPurifierDetail.nextFilterChangeDueDate) - new Date(b.waterPurifierDetail.nextFilterChangeDueDate))
            .slice(0, 5)
            .map(d => `
          <div class="fi">
            <div class="fi-left">
              <div class="fi-name">${catChip(3)} ${d.model}</div>
              <div class="fi-sub">${d.customerName} · Filtre değişimi</div>
            </div>
            <div class="fi-right due ${dueCls(d.waterPurifierDetail.nextFilterChangeDueDate)}">${dueLabel(d.waterPurifierDetail.nextFilterChangeDueDate)}</div>
          </div>`).join('');
        uf.innerHTML += wpHtml;
    }

    const vf = $('recent-visits-feed');
    api.getMaintenanceRecords({ from: start }).then(recs => {
        vf.innerHTML = !(recs || []).length
            ? '<div class="fi-empty">Bu ay ziyaret kaydı yok.</div>'
            : recs.slice(0, 6).map(r => `
          <div class="fi">
            <div class="fi-left">
              <div class="fi-name">${r.deviceModel} ${r.hasBilling ? '<span class="chip chip-green" style="font-size:10px">₺</span>' : ''}</div>
              <div class="fi-sub">${r.customerName} · ${dt(r.maintenanceDate)}</div>
            </div>
            <div class="fi-right mono ${(r.profitLoss ?? 0) >= 0 ? 'pos' : 'neg'}">${r.profitLoss != null ? cur(r.profitLoss) : '—'}</div>
          </div>`).join('');
    }).catch(() => { vf.innerHTML = '<div class="fi-empty">Yüklenemedi.</div>'; });
}

async function loadUsers() {
    const tb = $('users-tbody');
    tb.innerHTML = `<tr><td colspan="8" class="tbl-empty">Yükleniyor…</td></tr>`;
    try {
        const roleFilter = $('user-role-filter')?.value || undefined;
        users = await api.getUsers(roleFilter) || [];
        if (!users.length) { tb.innerHTML = `<tr><td colspan="8" class="tbl-empty">Kullanıcı bulunamadı.</td></tr>`; return; }
        tb.innerHTML = users.map((u, i) => `
      <tr>
        <td class="rn">${i + 1}</td>
        <td class="td-main">${u.fullName}</td>
        <td>${u.email}</td>
        <td>${roleChip(u.role)}</td>
        <td>${u.expertise ? catChip(u.expertise) : '—'}</td>
        <td>${u.ownerUserName ? `<span style="font-size:12px;color:var(--muted)">${u.ownerUserName}</span>` : '—'}</td>
        <td>${u.isActive ? chip('Aktif', 'green') : chip('Pasif', 'gray')}</td>
        <td><div class="ra">
          ${isAdmin() ? `<button class="rtb" onclick="openEditUser('${u.id}')">Düzenle</button>` : ''}
          ${isAdmin() ? `<button class="rtb ${u.isActive ? 'del' : 'ok'}" onclick="toggleUser('${u.id}')">${u.isActive ? 'Devre Dışı' : 'Aktifleştir'}</button>` : ''}
          ${isAdminOrShop() && (isAdmin() || (isShopOwner() && u.role === 'Technician')) ? `<button class="rtb del" onclick="deleteUsr('${u.id}','${u.fullName.replace(/'/g, "\\'")}')">Sil</button>` : ''}
        </div></td>
      </tr>`).join('');
    } catch (err) { tb.innerHTML = `<tr><td colspan="8" class="tbl-empty" style="color:var(--red)">${err.message}</td></tr>`; }
}

$('user-role-filter')?.addEventListener('change', loadUsers);

window.toggleUser = async id => {
    try {
        await api.toggleUserActive(id);
        toast('Kullanıcı durumu güncellendi.', 'ok');
        loadUsers();
    } catch (err) { toast(err.message, 'err'); }
};

window.deleteUsr = async (id, name) => {
    if (!confirm(`${name} kullanıcısını silmek istediğinize emin misiniz? Bu işlem bağlantılı tüm verileri silebilir.`)) return;
    try {
        await api.deleteUser(id);
        toast('Kullanıcı başarıyla silindi.', 'ok');
        loadUsers();
    } catch (err) { toast(err.message, 'err'); }
};

$('btn-new-user')?.addEventListener('click', async () => {
    $('user-form').reset();
    $('dr-user-title').textContent = isShopOwner() ? 'Yeni Teknisyen Ekle' : 'Yeni Kullanıcı';
    $('uf-pass-wrap').classList.remove('hidden');
    $('uf-owner-wrap').classList.add('hidden');
    $('uf-edit-fields').classList.add('hidden');
    $('uf-mode').value = 'create';
    $('uf-user-id').value = '';

    hideErr('user-err');

    setupRoleDropdown();
    if (isShopOwner()) {
        $('uf-role').value = 'Technician';
        $('uf-role-wrap').classList.add('hidden'); 
        $('uf-role-wrap').classList.remove('hidden');
    }

    if (isAdmin()) {
        await populateOwnerDropdown();
    }
    checkOwnerVisibility();
    $('uf-expertise').value = '';
    $('uf-expertise-wrap').classList.add('hidden');
    open('dr-user');
});

async function populateOwnerDropdown() {
    const sel = $('uf-owner');
    sel.innerHTML = '<option value="">İşletme Sahibi Seçin</option>';
    try {
        const allUsers = await api.getUsers('ShopOwner') || [];
        allUsers.forEach(u => {
            const o = document.createElement('option');
            o.value = u.id;
            o.textContent = u.fullName;
            sel.appendChild(o);
        });
    } catch { }
}

function setupRoleDropdown() {
    const sel = $('uf-role');
    const currentVal = sel.value;
    sel.innerHTML = '';

    if (isAdmin()) {
        const roles = [
            { val: 'Admin', text: 'Yönetici' },
            { val: 'ShopOwner', text: 'İşletme Sahibi' },
            { val: 'Technician', text: 'Teknisyen' }
        ];
        roles.forEach(r => {
            const o = document.createElement('option');
            o.value = r.val;
            o.textContent = r.text;
            sel.appendChild(o);
        });
    } else if (isShopOwner()) {
        const o = document.createElement('option');
        o.value = 'Technician';
        o.textContent = 'Teknisyen';
        sel.appendChild(o);
    }

    if (currentVal) {
        sel.value = currentVal;
    }
}

function checkOwnerVisibility() {
    const role = $('uf-role').value;
    const ownerWrap = $('uf-owner-wrap');
    const expWrap = $('uf-expertise-wrap');

    if (role === 'Technician' && isAdmin()) {
        ownerWrap.classList.remove('hidden');
    } else {
        ownerWrap.classList.add('hidden');
    }

    if (role === 'ShopOwner' && isAdmin()) {
        expWrap.classList.remove('hidden');
    } else {
        expWrap.classList.add('hidden');
    }
}
$('uf-role')?.addEventListener('change', checkOwnerVisibility);

window.openEditUser = async id => {
    try {
        const u = await api.getUserDetail(id);
        $('dr-user-title').textContent = 'Kullanıcı Düzenle';
        $('uf-mode').value = 'edit';
        $('uf-user-id').value = u.id;
        $('uf-name').value = u.fullName;
        $('uf-email').value = u.email;
        $('uf-role').value = u.role;
        $('uf-edit-fields').classList.remove('hidden');
        $('uf-new-pass').value = '';
        $('uf-expertise').value = u.expertise || '';

        if (isAdmin()) {
            await populateOwnerDropdown();
            if (u.ownerUserId) $('uf-owner').value = u.ownerUserId;
        }

        setupRoleDropdown();
        $('uf-role').value = u.role;
        if (isShopOwner()) {
            $('uf-role-wrap').classList.add('hidden');
        } else {
            $('uf-role-wrap').classList.remove('hidden');
        }

        checkOwnerVisibility();
        hideErr('user-err');
        open('dr-user');
    } catch (err) { toast(err.message, 'err'); }
};

$('user-save')?.addEventListener('click', async () => {
    hideErr('user-err');
    const mode = $('uf-mode').value;

    if (mode === 'create') {
        const data = {
            fullName: $('uf-name').value.trim(),
            email: $('uf-email').value.trim(),
            password: $('uf-pass').value,
            role: $('uf-role').value,
            expertise: parseInt($('uf-expertise').value) || null
        };
        if (!data.fullName || !data.email || !data.password) { showErr('user-err', 'Tüm alanları doldurun.'); return; }
        if (data.role === 'Technician' && isAdmin()) {
            data.ownerUserId = $('uf-owner').value || null;
        }
        try {
            await api.createUser(data);
            close('dr-user');
            toast('Kullanıcı oluşturuldu.', 'ok');
            loadUsers();
        } catch (err) { showErr('user-err', err.message); }
    } else {
        const userId = $('uf-user-id').value;
        const data = {
            fullName: $('uf-name').value.trim(),
            email: $('uf-email').value.trim(),
            role: $('uf-role').value,
            expertise: parseInt($('uf-expertise').value) || null
        };
        if (!data.fullName || !data.email) { showErr('user-err', 'Tüm alanları doldurun.'); return; }
        if (data.role === 'Technician' && isAdmin()) {
            data.ownerUserId = $('uf-owner').value || null;
        }
        try {
            await api.updateUser(userId, data);

            const newPass = $('uf-new-pass').value;
            if (newPass) {
                await api.updateUserPassword(userId, newPass);
            }

            close('dr-user');
            toast('Kullanıcı güncellendi.', 'ok');
            loadUsers();
        } catch (err) { showErr('user-err', err.message); }
    }
});

async function loadTasks() {
    const tb = $('tasks-tbody');
    tb.innerHTML = `<tr><td colspan="8" class="tbl-empty">Yükleniyor…</td></tr>`;
    try {
        const statusFilter = $('task-status-filter')?.value || undefined;
        const tasks = await api.getTasks({ status: statusFilter }) || [];
        if (!tasks.length) { tb.innerHTML = `<tr><td colspan="8" class="tbl-empty">Görev bulunamadı.</td></tr>`; return; }
        tb.innerHTML = tasks.map((t, i) => `
      <tr>
        <td class="rn">${i + 1}</td>
        <td class="td-main">${t.deviceModel}</td>
        <td>${t.customerName || ''}</td>
        <td>${statusChip(t.status)}</td>
        <td>${t.type === 'PreventiveMaintenance' ? chip('Periyodik', 'blue') : t.type === 'FilterChange' ? chip('Filtre', 'cyan') : chip('Arıza', 'amber')}</td>
        <td class="mono">${dt(t.plannedDate)}</td>
        <td>${t.assignedTechnicianName || '<span style="color:var(--muted)">—</span>'}</td>
        <td><div class="ra">
          ${isAdminOrShop() && (t.status === 'Planned' || t.status === 'Assigned')
                ? `<button class="rtb" onclick="openAssignDrawer('${t.id}')">Ata</button>` : ''}
          ${(t.status === 'Assigned' || t.status === 'Planned') && (isTechnician() || isAdmin() || isShopOwner())
                ? `<button class="rtb ok" onclick="openCompleteDrawer('${t.id}')">Tamamla</button>` : ''}
          ${isAdminOrShop() && t.status !== 'Completed' && t.status !== 'Cancelled'
                ? `<button class="rtb del" onclick="cancelTaskAction('${t.id}')">İptal</button>` : ''}
        </div></td>
      </tr>`).join('');
    } catch (err) { tb.innerHTML = `<tr><td colspan="8" class="tbl-empty" style="color:var(--red)">${err.message}</td></tr>`; }
}

$('task-filter-btn')?.addEventListener('click', loadTasks);

$('btn-new-task')?.addEventListener('click', async () => {
    if (!devices.length) {
        try { devices = await api.getDevices() || []; } catch { }
    }
    const sel = $('tf-device');
    sel.innerHTML = '<option value="">Cihaz seçin</option>';
    devices.forEach(d => {
        const o = document.createElement('option');
        o.value = d.id;
        o.textContent = `${d.model} — ${d.customerName}`;
        sel.appendChild(o);
    });
    $('task-create-form').reset();
    $('tf-date').value = today();
    hideErr('task-create-err');
    const opt = $('tf-type').querySelector('option[value="3"]');
    if (opt) opt.style.display = 'none';
    open('dr-task-create');
});

$('tf-device')?.addEventListener('change', (e) => {
    const d = devices.find(x => x.id === e.target.value);
    const isWater = d && (d.category == 3 || d.category == 'WaterPurifier');
    const opt = $('tf-type').querySelector('option[value="3"]');
    if (opt) opt.style.display = isWater ? '' : 'none';
    if (!isWater && $('tf-type').value == '3') $('tf-type').value = '1';
});

$('task-create-save')?.addEventListener('click', async () => {
    hideErr('task-create-err');
    const deviceId = $('tf-device').value;
    if (!deviceId) { showErr('task-create-err', 'Cihaz seçin.'); return; }
    try {
        await api.createTask({
            deviceId,
            plannedDate: $('tf-date').value || null,
            description: $('tf-desc').value.trim() || null,
            type: parseInt($('tf-type').value)
        });
        close('dr-task-create');
        toast('Görev oluşturuldu.', 'ok');
        loadTasks();
    } catch (err) { showErr('task-create-err', err.message); }
});

window.openAssignDrawer = async taskId => {
    $('af-task-id').value = taskId;
    const sel = $('af-technician');
    sel.innerHTML = '<option value="">Teknisyen seçin</option>';
    try {
        const allUsers = await api.getUsers('Technician') || [];
        allUsers.filter(u => u.isActive).forEach(u => {
            const o = document.createElement('option');
            o.value = u.id;
            o.textContent = u.fullName;
            sel.appendChild(o);
        });
    } catch { }
    hideErr('assign-err');
    open('dr-assign');
};

$('assign-save')?.addEventListener('click', async () => {
    hideErr('assign-err');
    const taskId = $('af-task-id').value;
    const techId = $('af-technician').value;
    if (!techId) { showErr('assign-err', 'Teknisyen seçin.'); return; }
    try {
        await api.assignTechnician(taskId, techId);
        close('dr-assign');
        toast('Teknisyen atandı.', 'ok');
        loadTasks();
    } catch (err) { showErr('assign-err', err.message); }
});

window.openCompleteDrawer = async taskId => {
    $('cf-task-id').value = taskId;
    $('cf-date').value = today();
    $('cf-desc').value = '';
    $('cf-type').value = '1';
    $('cf-personnel').value = '0';
    $('cf-fee').value = '0';
    $('cf-ci-container').innerHTML = '';
    $('cf-status').value = 'Completed';
    calcCfProfit();
    hideErr('complete-err');

    try {
        const t = await api.getTaskDetail(taskId);
        if(t && t.description) {
            $('cf-owner-notes-wrapper')?.classList.remove('hidden');
            if($('cf-owner-notes-text')) $('cf-owner-notes-text').textContent = t.description;
        } else {
            $('cf-owner-notes-wrapper')?.classList.add('hidden');
            if($('cf-owner-notes-text')) $('cf-owner-notes-text').textContent = '';
        }

        const isWater = t && (t.deviceCategory == 3 || t.deviceCategory == 'WaterPurifier');
        const opt = $('cf-type').querySelector('option[value="3"]');
        if (opt) opt.style.display = isWater ? '' : 'none';
        if (!isWater && $('cf-type').value == '3') $('cf-type').value = '1';

    } catch(e) {}

    open('dr-complete');
};

$('cf-add-ci')?.addEventListener('click', () => {
    const row = document.createElement('div');
    row.className = 'ci-row';
    row.innerHTML = `<input type="text" class="cid" placeholder="Açıklama"/>
    <input type="number" class="cia" step="0.01" min="0" value="0"/>
    <button type="button" class="ci-del" onclick="this.closest('.ci-row').remove();calcCfProfit()">×</button>`;
    $('cf-ci-container').appendChild(row);
    row.querySelector('.cia').addEventListener('input', calcCfProfit);
});

[$('cf-personnel'), $('cf-fee')].forEach(el => el?.addEventListener('input', calcCfProfit));

function calcCfProfit() {
    const fee = parseFloat($('cf-fee')?.value) || 0;
    const per = parseFloat($('cf-personnel')?.value) || 0;
    let ext = 0;
    $('cf-ci-container')?.querySelectorAll('.cia').forEach(e => ext += parseFloat(e.value) || 0);
    const p = fee - per - ext, el = $('cf-profit-preview');
    if (el) {
        el.textContent = cur(p);
        el.className = 'profit-val mono ' + (p >= 0 ? 'pos' : 'neg');
    }
}

$('complete-save')?.addEventListener('click', async () => {
    hideErr('complete-err');
    const taskId = $('cf-task-id').value;
    const costItems = [...($('cf-ci-container')?.querySelectorAll('.ci-row') || [])].map(r => ({
        description: r.querySelector('.cid').value.trim(),
        amount: parseFloat(r.querySelector('.cia').value) || 0
    })).filter(c => c.description);

    try {
        await api.completeTask(taskId, {
            maintenanceDate: $('cf-date').value,
            description: $('cf-desc').value.trim() || null,
            type: parseInt($('cf-type').value),
            personnelCost: parseFloat($('cf-personnel').value) || 0,
            chargedServiceFee: parseFloat($('cf-fee').value) || 0,
            costItems: costItems.length ? costItems : null,
            finalStatus: $('cf-status').value
        });
        close('dr-complete');
        toast('Görev sonuçlandırıldı.', 'ok');
        if (currentPage === 'tasks') loadTasks();
        if (currentPage === 'dashboard') dashboard();
    } catch (err) { showErr('complete-err', err.message); }
});

window.cancelTaskAction = async taskId => {
    if (!confirm('Bu görevi iptal etmek istediğinize emin misiniz?')) return;
    try {
        await api.cancelTask(taskId);
        toast('Görev iptal edildi.', 'ok');
        loadTasks();
    } catch (err) { toast(err.message, 'err'); }
};

$('btn-clear-tasks')?.addEventListener('click', async () => {
    if(!confirm('Tamamlanan ve Tamamlanamayan tüm görevler listeden gizlenecektir. Onaylıyor musunuz?')) return;
    try {
        await api.clearCompletedTasks(); toast('Görevler temizlendi.', 'ok'); loadTasks();
    } catch (e) { toast(e.message, 'err'); }
});

async function loadCustomers(search = '') {
    const tb = $('custs-tbody');
    tb.innerHTML = `<tr><td colspan="7" class="tbl-empty">Yükleniyor…</td></tr>`;
    try {
        customers = await api.getCustomers(search) || [];
        syncCustDrops();
        $('customer-count').textContent = `${customers.length} kayıt`;
        if (!customers.length) { tb.innerHTML = `<tr><td colspan="7" class="tbl-empty">Müşteri bulunamadı.</td></tr>`; return; }
        tb.innerHTML = customers.map((c, i) => `
      <tr>
        <td class="rn">${i + 1}</td>
        <td><div class="td-main">${c.fullName}</div></td>
        <td>${c.companyName}</td>
        <td class="mono">${c.phone}</td>
        <td>${c.email}</td>
        <td>${c.isActive ? chip('Aktif', 'green') : chip('Pasif', 'gray')}</td>
        <td><div class="ra">
          <button class="rtb" onclick="editCust('${c.id}')">Düzenle</button>
          <button class="rtb ${c.isActive ? 'del' : 'ok'}" onclick="toggleCust('${c.id}')">${c.isActive ? 'Devre Dışı' : 'Aktifleştir'}</button>
          <button class="rtb del" onclick="deleteCust('${c.id}','${c.fullName.replace(/'/g, "\\'")}')">Sil</button>
        </div></td>
      </tr>`).join('');
    } catch (err) { tb.innerHTML = `<tr><td colspan="7" class="tbl-empty" style="color:var(--red)">${err.message}</td></tr>`; }
}

$('cust-search').addEventListener('input', () => loadCustomers($('cust-search').value));

$('btn-new-cust').addEventListener('click', () => {
    $('dr-cust-title').textContent = 'Yeni Müşteri';
    $('cust-id').value = ''; $('cust-form').reset();
    $('cf-active-wrap').classList.add('hidden');
    hideErr('cust-err'); open('dr-customer');
});

window.editCust = async id => {
    try {
        const c = await api.getCustomer(id);
        $('dr-cust-title').textContent = 'Müşteri Düzenle';
        $('cust-id').value = c.id; $('cf-name').value = c.fullName;
        $('cf-company').value = c.companyName; $('cf-phone').value = c.phone;
        $('cf-email').value = c.email; $('cf-addr').value = c.address || '';
        $('cf-active').checked = c.isActive;
        $('cf-active-wrap').classList.remove('hidden');
        hideErr('cust-err'); open('dr-customer');
    } catch (err) { toast(err.message, 'err'); }
};

window.toggleCust = async id => {
    try {
        const c = await api.getCustomer(id);
        c.isActive = !c.isActive;
        await api.updateCustomer(id, c);
        toast(c.isActive ? 'Müşteri aktifleştirildi.' : 'Müşteri devre dışı bırakıldı.', 'ok');
        loadCustomers($('cust-search').value);
    } catch (err) { toast(err.message, 'err'); }
};

window.deleteCust = async (id, name) => {
    if (!confirm(`${name} müşterisini silmek istediğinize emin misiniz? Bu işlem müşteri cihazlarını ve planlı bakımları da silecektir.`)) return;
    try {
        await api.deleteCustomer(id);
        toast('Müşteri başarıyla silindi.', 'ok');
        loadCustomers($('cust-search').value);
    } catch (err) { toast(err.message, 'err'); }
};

$('cust-save').addEventListener('click', async () => {
    hideErr('cust-err');
    const id = $('cust-id').value;
    const data = {
        fullName: $('cf-name').value.trim(), companyName: $('cf-company').value.trim(),
        phone: $('cf-phone').value.trim(), email: $('cf-email').value.trim(),
        address: $('cf-addr').value.trim() || null, isActive: $('cf-active').checked
    };
    if (!data.fullName || !data.companyName || !data.phone || !data.email) { showErr('cust-err', 'Zorunlu alanları doldurun.'); return; }
    try {
        id ? await api.updateCustomer(id, data) : await api.createCustomer(data);
        close('dr-customer');
        toast(id ? 'Güncellendi.' : 'Müşteri eklendi.', 'ok');
        loadCustomers($('cust-search').value);
    } catch (err) { showErr('cust-err', err.message); }
});

document.querySelectorAll('.cat-tab[data-cat]').forEach(btn => {
    btn.addEventListener('click', () => {
        document.querySelectorAll('.cat-tab[data-cat]').forEach(b => b.classList.remove('active'));
        btn.classList.add('active');
        activeCatFilter = btn.dataset.cat;
        loadDevices($('dev-cust-filter').value);
    });
});

async function loadDevices(custId = '') {
    const tb = $('devs-tbody');
    tb.innerHTML = `<tr><td colspan="9" class="tbl-empty">Yükleniyor…</td></tr>`;
    try {
        devices = await api.getDevices(custId) || [];
        syncCustDrops();
        let filtered = devices;
        if (activeCatFilter) filtered = devices.filter(d => String(d.category) === activeCatFilter);
        $('device-count').textContent = `${filtered.length} kayıt`;
        if (!filtered.length) { tb.innerHTML = `<tr><td colspan="9" class="tbl-empty">Cihaz bulunamadı.</td></tr>`; return; }
        tb.innerHTML = filtered.map((d, i) => {
            const dc = dueCls(d.nextMaintenanceDueDate);
            let filterInfo = '';
            if (d.category === 3 && d.waterPurifierDetail?.nextFilterChangeDueDate) {
                const fdc = dueCls(d.waterPurifierDetail.nextFilterChangeDueDate);
                filterInfo = `<br><span style="font-size:11px;color:var(--muted)">Filtre: ${dt(d.waterPurifierDetail.nextFilterChangeDueDate)} <span class="due ${fdc}">${dueLabel(d.waterPurifierDetail.nextFilterChangeDueDate)}</span></span>`;
            }
            return `<tr>
        <td class="rn">${i + 1}</td>
        <td>${catChip(d.category)}</td>
        <td class="td-main">${d.model}</td>
        <td class="mono" style="font-size:12px">${d.serialNumber}</td>
        <td>${d.customerName}</td>
        <td class="mono">${dt(d.installDate)}</td>
        <td>${d.lastMaintenanceDate ? dt(d.lastMaintenanceDate) : chip('Yok', 'gray')}</td>
        <td>${d.nextMaintenanceDueDate
                    ? `${dt(d.nextMaintenanceDueDate)} <span class="due ${dc}">${dueLabel(d.nextMaintenanceDueDate)}</span>`
                    : '—'}${filterInfo}</td>
        <td><div class="ra">
          <button class="rtb ok" onclick="openMaint('${d.id}','${d.model.replace(/'/g, "\\'")}','${d.customerName.replace(/'/g, "\\'")}')"  >✓ Bakım</button>
          <button class="rtb" onclick="editDev('${d.id}')">Düzenle</button>
          <button class="rtb del" onclick="delDev('${d.id}','${d.model.replace(/'/g, "\\'")}')"  >Sil</button>
        </div></td>
      </tr>`;
        }).join('');
    } catch (err) { tb.innerHTML = `<tr><td colspan="9" class="tbl-empty" style="color:var(--red)">${err.message}</td></tr>`; }
}

$('dev-cust-filter').addEventListener('change', () => loadDevices($('dev-cust-filter').value));

$('btn-new-dev').addEventListener('click', () => {
    $('dr-dev-title').textContent = 'Yeni Cihaz';
    $('dev-id').value = ''; $('dev-form').reset();
    $('df-interval').value = 365; $('df-install').value = today();
    $('df-cust').disabled = false;
    $('df-category').value = activeCatFilter || '1';

    if (!isAdmin()) {
        const exp = localStorage.getItem('ma_expertise');
        if (exp) {
            $('df-category').value = exp;
            $('df-category').disabled = true;
            $('df-category').classList.add('hidden');
            const catInfo = CATEGORY[exp] || { label: 'Bilinmiyor' };
            $('df-category-locked').innerHTML = `🔒 Uzmanlık Alanınız: <b style="color:var(--dark)">${catInfo.label}</b>`;
            $('df-category-locked').classList.remove('hidden');
        }
    } else {
        $('df-category').disabled = false;
        $('df-category').classList.remove('hidden');
        $('df-category-locked').classList.add('hidden');
    }

    setCategoryUI($('df-category').value);
    hideErr('dev-err'); open('dr-device');
});

$('df-category').addEventListener('change', () => setCategoryUI($('df-category').value));

window.editDev = async id => {
    try {
        const d = await api.getDevice(id);
        $('dr-dev-title').textContent = 'Cihaz Düzenle';
        $('dev-id').value = d.id; $('df-cust').value = d.customerId; $('df-cust').disabled = true;
        $('df-model').value = d.model; $('df-serial').value = d.serialNumber;
        $('df-install').value = d.installDate?.split('T')[0] || today();
        $('df-interval').value = d.maintenanceIntervalDays; $('df-notes').value = d.notes || '';
        const cat = d.category ?? 1;
        $('df-category').value = String(cat);
        $('df-category').disabled = true;

        if (!isAdmin()) {
            $('df-category').classList.add('hidden');
            const catInfo = CATEGORY[cat] ?? { label: 'Bilinmiyor' };
            $('df-category-locked').innerHTML = `🔒 Uzmanlık Alanı: <b>${catInfo.label}</b>`;
            $('df-category-locked').classList.remove('hidden');
        } else {
            $('df-category').classList.remove('hidden');
            $('df-category-locked').classList.add('hidden');
        }
        setCategoryUI(cat);
        if (cat === 1 && d.elevatorDetail) {
            $('df-floors').value = d.elevatorDetail.floorCount ?? 4;
            $('df-capacity').value = d.elevatorDetail.capacityKg ?? 450;
            $('df-emergency').checked = !!d.elevatorDetail.hasEmergencySystem;
        } else if (cat === 2 && d.boilerDetail) {
            $('df-brand').value = d.boilerDetail.brand || '';
            $('df-fuel').value = String(d.boilerDetail.fuelType ?? 1);
            $('df-hermetic').checked = d.boilerDetail.isHermetic !== false;
        } else if (cat === 3 && d.waterPurifierDetail) {
            $('df-wp-interval').value = d.waterPurifierDetail.filterChangeIntervalDays ?? '';
            $('df-wp-lastchange').value = d.waterPurifierDetail.lastFilterChangeDate?.split('T')[0] || '';
        }
        hideErr('dev-err'); open('dr-device');
    } catch (err) { toast(err.message, 'err'); }
};

window.delDev = async (id, model) => {
    if (!confirm(`"${model}" silinsin mi?`)) return;
    try { await api.deleteDevice(id); toast('Silindi.', 'ok'); loadDevices($('dev-cust-filter').value); }
    catch (err) { toast(err.message, 'err'); }
};

$('dev-save').addEventListener('click', async () => {
    hideErr('dev-err');
    const id = $('dev-id').value, cid = $('df-cust').value;
    if (!cid) { showErr('dev-err', 'Müşteri seçin.'); return; }
    const cat = parseInt($('df-category').value);
    const data = {
        model: $('df-model').value.trim(), serialNumber: $('df-serial').value.trim(),
        installDate: $('df-install').value, maintenanceIntervalDays: parseInt($('df-interval').value),
        notes: $('df-notes').value.trim() || null, category: cat
    };
    if (cat === 1) {
        data.elevatorDetail = {
            floorCount: parseInt($('df-floors').value) || 4,
            capacityKg: parseFloat($('df-capacity').value) || 450,
            hasEmergencySystem: $('df-emergency').checked
        };
    } else if (cat === 2) {
        data.boilerDetail = {
            brand: $('df-brand').value.trim() || null,
            fuelType: parseInt($('df-fuel').value),
            isHermetic: $('df-hermetic').checked
        };
    } else if (cat === 3) {
        data.waterPurifierDetail = {
            filterChangeIntervalDays: parseInt($('df-wp-interval').value) || null,
            lastFilterChangeDate: $('df-wp-lastchange').value || null
        };
    }
    try {
        id ? await api.updateDevice(id, data) : await api.createDevice(cid, data);
        $('df-category').disabled = false;
        close('dr-device');
        toast(id ? 'Güncellendi.' : 'Cihaz eklendi.', 'ok');
        devices = await api.getDevices() || [];
        syncCustDrops();
        loadDevices($('dev-cust-filter').value);
    } catch (err) { showErr('dev-err', err.message); }
});

window.openMaint = (did, model, cust) => {
    $('mf-device-id').value = did;
    $('mf-device-info').textContent = `${model} — ${cust}`;
    $('mf-date').value = today(); $('mf-desc').value = '';
    $('mf-type').value = '1';
    $('mf-wo-toggle').checked = false;
    $('mf-wo-fields').classList.add('hidden');
    $('mf-wo-personnel').value = '0'; $('mf-wo-fee').value = '0';
    $('mf-ci-container').innerHTML = '';
    calcMfProfit();
    hideErr('maint-err'); open('dr-maint');
};

$('mf-wo-toggle').addEventListener('change', () => {
    $('mf-wo-fields').classList.toggle('hidden', !$('mf-wo-toggle').checked);
});

$('mf-add-ci').addEventListener('click', () => {
    const row = document.createElement('div');
    row.className = 'ci-row';
    row.innerHTML = `<input type="text" class="cid" placeholder="Açıklama"/>
    <input type="number" class="cia" step="0.01" min="0" value="0"/>
    <button type="button" class="ci-del" onclick="this.closest('.ci-row').remove();calcMfProfit()">×</button>`;
    $('mf-ci-container').appendChild(row);
    row.querySelector('.cia').addEventListener('input', calcMfProfit);
});

[$('mf-wo-personnel'), $('mf-wo-fee')].forEach(el => el.addEventListener('input', calcMfProfit));

function calcMfProfit() {
    const fee = parseFloat($('mf-wo-fee').value) || 0;
    const per = parseFloat($('mf-wo-personnel').value) || 0;
    let ext = 0; $('mf-ci-container').querySelectorAll('.cia').forEach(e => ext += parseFloat(e.value) || 0);
    const p = fee - per - ext, el = $('mf-profit-preview');
    el.textContent = cur(p);
    el.className = 'profit-val mono ' + (p >= 0 ? 'pos' : 'neg');
}

$('maint-save').addEventListener('click', async () => {
    hideErr('maint-err');
    const deviceId = $('mf-device-id').value;
    const payload = {
        maintenanceDate: $('mf-date').value,
        description: $('mf-desc').value.trim() || null,
        type: parseInt($('mf-type').value)
    };

    if ($('mf-wo-toggle').checked) {
        const costItems = [...$('mf-ci-container').querySelectorAll('.ci-row')].map(r => ({
            description: r.querySelector('.cid').value.trim(),
            amount: parseFloat(r.querySelector('.cia').value) || 0
        })).filter(c => c.description);

        payload.billing = {
            personnelCost: parseFloat($('mf-wo-personnel').value) || 0,
            chargedServiceFee: parseFloat($('mf-wo-fee').value) || 0,
            costItems
        };
    }

    try {
        const result = await api.completeMaintenance(deviceId, payload);
        close('dr-maint');
        const msg = result.hasBilling
            ? 'Ziyaret ve finansman kaydedildi.'
            : 'Ziyaret kaydedildi.';
        toast(msg, 'ok');
        devices = await api.getDevices() || [];
        if (currentPage === 'devices') loadDevices($('dev-cust-filter').value);
        if (currentPage === 'maintenance') loadMaintenance();
        if (currentPage === 'dashboard') dashboard();
    } catch (err) { showErr('maint-err', err.message); }
});

async function loadMaintenance() {
    const tb = $('maint-tbody');
    tb.innerHTML = `<tr><td colspan="9" class="tbl-empty">Yükleniyor…</td></tr>`;
    try {
        const p = {};
        if ($('m-from').value) p.from = $('m-from').value;
        if ($('m-to').value) p.to = $('m-to').value;
        const r = await api.getMaintenanceRecords(p) || [];
        if (!r.length) { tb.innerHTML = `<tr><td colspan="9" class="tbl-empty">Kayıt bulunamadı.</td></tr>`; return; }
        tb.innerHTML = r.map((rec, i) => `
      <tr>
        <td class="rn">${i + 1}</td>
        <td class="td-main">${rec.deviceModel}</td>
        <td>${rec.customerName || ''}</td>
        <td>${rec.type === 'PreventiveMaintenance' ? chip('Periyodik', 'blue') : chip('Arıza', 'amber')}</td>
        <td class="mono">${dt(rec.maintenanceDate)}</td>
        <td>${rec.description || `<span style="color:var(--muted)">—</span>`}</td>
        <td>${rec.hasBilling ? chip('₺ Finans', 'green') : `<span style="color:var(--muted)">—</span>`}</td>
        <td class="mono ${rec.profitLoss >= 0 ? 'pos' : 'neg'}">${rec.profitLoss != null ? cur(rec.profitLoss) : '—'}</td>
        <td class="mono">${rec.nextDueDateAfterThis ? dt(rec.nextDueDateAfterThis) : '—'}</td>
      </tr>`).join('');
    } catch (err) { tb.innerHTML = `<tr><td colspan="9" class="tbl-empty" style="color:var(--red)">${err.message}</td></tr>`; }
}
$('m-filter-btn').addEventListener('click', loadMaintenance);

$('maint-open').addEventListener('click', async () => {
    if (!devices.length) {
        try { devices = await api.getDevices() || []; } catch { }
    }
    const cs = $('dp-cust');
    cs.innerHTML = '<option value="">Tüm müşteriler</option>';
    const seen = new Set();
    devices.forEach(d => {
        if (seen.has(d.customerId)) return;
        seen.add(d.customerId);
        const o = document.createElement('option');
        o.value = d.customerId; o.textContent = d.customerName;
        cs.appendChild(o);
    });
    populateDevPicker('');
    open('dr-devpick');
});

function populateDevPicker(custId) {
    const sel = $('dp-device');
    sel.innerHTML = '<option value="">Cihaz seçin</option>';
    const list = custId ? devices.filter(d => d.customerId === custId) : devices;
    list.forEach(d => {
        const o = document.createElement('option');
        o.value = d.id;
        o.textContent = `${d.model} — ${d.customerName}`;
        o.dataset.model = d.model;
        o.dataset.cust = d.customerName;
        sel.appendChild(o);
    });
}

$('dp-cust').addEventListener('change', () => populateDevPicker($('dp-cust').value));

$('dp-select').addEventListener('click', () => {
    const sel = $('dp-device');
    const opt = sel.selectedOptions[0];
    if (!sel.value) { toast('Lütfen bir cihaz seçin.', 'err'); return; }
    close('dr-devpick');
    openMaint(sel.value, opt.dataset.model, opt.dataset.cust);
});

function initReports() {
    const sel = $('r-year'), now = new Date();
    if (sel.options.length > 1) return;
    sel.innerHTML = '';
    for (let y = now.getFullYear(); y >= now.getFullYear() - 3; y--) {
        const o = document.createElement('option'); o.value = y; o.textContent = y; sel.appendChild(o);
    }
    $('r-month').value = now.getMonth() + 1;
}

$('r-load').addEventListener('click', async () => {
    try {
        const r = await api.getMonthlyProfit(+$('r-year').value, +$('r-month').value);
        $('r-rev').textContent = cur(r.totalRevenue);
        $('r-cost').textContent = cur(r.totalCost);
        $('r-cnt').textContent = r.orderCount;
        const p = r.netProfitLoss, el = $('r-profit');
        el.textContent = cur(p); el.className = 'rc-value mono ' + (p >= 0 ? 'pos' : 'neg');
        const m = r.totalRevenue > 0 ? Math.max(0, (p / r.totalRevenue) * 100) : 0;
        $('r-bar').style.width = `${Math.min(100, m)}%`;
        $('r-bar').style.background = p >= 0 ? 'var(--rose)' : 'var(--red)';
        $('r-pct').textContent = `%${m.toFixed(1)}`;
        $('r-result').classList.remove('hidden');
        $('r-print-btn').classList.remove('hidden');

        if (isAdmin() && r.breakdown && r.breakdown.length) {
            $('r-breakdown').classList.remove('hidden');
            $('r-breakdown-tbody').innerHTML = r.breakdown.map(b => `
              <tr>
                <td><div class="td-main">${b.ownerName} <small style="color:var(--muted)">(${b.ownerUserId.split('-')[0]})</small></div></td>
                <td style="text-align:right" class="mono">${cur(b.revenue)}</td>
                <td style="text-align:right" class="mono ${b.profit >= 0 ? 'pos' : 'neg'}">${cur(b.profit)}</td>
              </tr>`).join('');
        } else {
            $('r-breakdown').classList.add('hidden');
        }
    } catch (err) { toast(err.message, 'err'); }
});

$('r-print-btn').addEventListener('click', () => window.print());

async function loadNotifs() {
    const tb = $('notif-tbody');
    tb.innerHTML = `<tr><td colspan="8" class="tbl-empty">Yükleniyor…</td></tr>`;
    try {
        const p = {};
        if ($('n-from').value) p.from = $('n-from').value;
        if ($('n-to').value) p.to = $('n-to').value;
        const r = await api.getNotificationLogs(p) || [];
        if (!r.length) { tb.innerHTML = `<tr><td colspan="8" class="tbl-empty">Log bulunamadı.</td></tr>`; return; }
        tb.innerHTML = r.map((l, i) => `
      <tr>
        <td class="rn">${i + 1}</td>
        <td><div class="td-main">${l.ownerName || '—'}</div></td>
        <td>${l.customerName}</td>
        <td>${l.deviceModel}</td>
        <td>${chip('E-posta', 'blue')}</td>
        <td class="mono" style="font-size:12px">${new Date(l.sentAt).toLocaleString('tr-TR')}</td>
        <td>${l.status === 'Success' ? chip('Gönderildi', 'green') : l.status === 'Fail' ? chip('Hata', 'red') : chip('Beklemede', 'amber')}</td>
        <td style="font-size:12px;color:var(--muted)">${l.errorMessage || '—'}</td>
      </tr>`).join('');
    } catch (err) { tb.innerHTML = `<tr><td colspan="8" class="tbl-empty" style="color:var(--red)">${err.message}</td></tr>`; }
}
$('n-filter-btn').addEventListener('click', loadNotifs);

async function runScan() {
    try { await api.triggerScan(); toast('Tarama tamamlandı.', 'ok'); if (currentPage === 'notifications') loadNotifs(); }
    catch (err) { toast(err.message, 'err'); }
}
$('n-trigger-btn').addEventListener('click', () => { $('n-trigger-btn').disabled = true; runScan().finally(() => $('n-trigger-btn').disabled = false); });
$('scan-btn').addEventListener('click', () => { $('scan-btn').disabled = true; runScan().finally(() => $('scan-btn').disabled = false); });

window.addEventListener('DOMContentLoaded', async () => {
    if (api.isAuthenticated) {
        const rawExp = localStorage.getItem('ma_expertise');
        const expMap = { 'Elevator': 1, 'Boiler': 2, 'WaterPurifier': 3 };
        if (rawExp && expMap[rawExp]) {
            localStorage.setItem('ma_expertise', expMap[rawExp]);
        }

        $('login-page').classList.add('hidden');
        $('app').classList.remove('hidden');
        startClock();
        applyRoleUI();
        await loadBase();
        go(isTechnician() ? 'tasks' : 'dashboard');
    }
});
