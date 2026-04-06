

const API_BASE = '/api';
class ApiClient {
    constructor() {
        this._token = localStorage.getItem('ma_token') || null;
        this._role = localStorage.getItem('ma_role') || null;
        this._userId = localStorage.getItem('ma_userId') || null;
        this._fullName = localStorage.getItem('ma_fullName') || null;
        this._expertise = localStorage.getItem('ma_expertise') || null;
    }

    setAuth(data) {
        const expMap = { 'Elevator': 1, 'Boiler': 2, 'WaterPurifier': 3 };
        const normalizedExp = expMap[data.expertise] || data.expertise;

        this._token = data.token;
        this._role = data.role;
        this._userId = data.userId;
        this._fullName = data.fullName;
        this._expertise = normalizedExp;

        localStorage.setItem('ma_token', data.token);
        localStorage.setItem('ma_role', data.role);
        localStorage.setItem('ma_userId', data.userId);
        localStorage.setItem('ma_fullName', data.fullName);
        localStorage.setItem('ma_expertise', normalizedExp || '');
    }
    clearToken() {
        this._token = null; this._role = null; this._userId = null; this._fullName = null; this._expertise = null;
        localStorage.removeItem('ma_token');
        localStorage.removeItem('ma_role');
        localStorage.removeItem('ma_userId');
        localStorage.removeItem('ma_fullName');
        localStorage.removeItem('ma_expertise');
    }
    get isAuthenticated() { return !!this._token; }
    get role() { return this._role; }
    get userId() { return this._userId; }
    get fullName() { return this._fullName; }
    get expertise() { return this._expertise; }

    async _req(method, path, body) {
        const headers = { 'Content-Type': 'application/json' };
        if (this._token) headers['Authorization'] = `Bearer ${this._token}`;
        const res = await fetch(`${API_BASE}${path}`, {
            method, headers,
            body: body !== undefined ? JSON.stringify(body) : undefined
        });
        if (res.status === 401) { this.clearToken(); location.reload(); }
        if (res.status === 204) return null;
        const data = await res.json().catch(() => null);
        if (!res.ok) {
            const msg = data?.errors
                ? (Array.isArray(data.errors)
                    ? data.errors.map(e => e.errorMessage || e.message || JSON.stringify(e)).join(', ')
                    : (typeof data.errors === 'string' ? data.errors : JSON.stringify(data.errors)))
                : (data?.message || `Hata: HTTP ${res.status}`);
            throw new Error(msg);
        }
        return data;
    }

    _qs(params) {
        const p = new URLSearchParams();
        for (const [k, v] of Object.entries(params)) {
            if (v !== null && v !== undefined && v !== '') p.append(k, v);
        }
        const s = p.toString();
        return s ? '?' + s : '';
    }

    
    async login(email, password) {
        const r = await this._req('POST', '/auth/login', { email, password });
        if (r?.token) this.setAuth(r);
        return r;
    }

    
    getUsers(roleFilter) { return this._req('GET', `/users${this._qs({ role: roleFilter || undefined })}`); }
    getUserDetail(id) { return this._req('GET', `/users/${id}`); }
    createUser(d) { return this._req('POST', '/users', d); }
    updateUser(id, d) { return this._req('PUT', `/users/${id}`, d); }
    updateUserPassword(id, pw) { return this._req('PUT', `/users/${id}/password`, { newPassword: pw }); }
    toggleUserActive(id) { return this._req('PATCH', `/users/${id}/toggle-active`); }
    deleteUser(id) { return this._req('DELETE', `/users/${id}`); }

    
    getCustomers(search) { return this._req('GET', `/customers${search ? '?search=' + encodeURIComponent(search) : ''}`); }
    getCustomer(id) { return this._req('GET', `/customers/${id}`); }
    createCustomer(d) { return this._req('POST', '/customers', d); }
    updateCustomer(id, d) { return this._req('PUT', `/customers/${id}`, d); }
    deleteCustomer(id) { return this._req('DELETE', `/customers/${id}`); }

    
    getDevices(customerId) { return this._req('GET', `/devices${this._qs({ customerId: customerId || undefined })}`); }
    getDevice(id) { return this._req('GET', `/devices/${id}`); }
    createDevice(customerId, d) { return this._req('POST', `/customers/${customerId}/devices`, d); }
    updateDevice(id, d) { return this._req('PUT', `/devices/${id}`, d); }
    deleteDevice(id) { return this._req('DELETE', `/devices/${id}`); }

    
    getMaintenanceRecords(p) { return this._req('GET', `/maintenance${this._qs(p || {})}`); }
    markMaintenanceDone(deviceId, d) { return this._req('POST', `/devices/${deviceId}/mark-maintenance-done`, d); }
    completeMaintenance(deviceId, d) { return this._req('POST', `/devices/${deviceId}/complete-maintenance`, d); }

    
    getTasks(p) { return this._req('GET', `/tasks${this._qs(p || {})}`); }
    getTaskDetail(id) { return this._req('GET', `/tasks/${id}`); }
    createTask(d) { return this._req('POST', '/tasks', d); }
    assignTechnician(taskId, techId) { return this._req('POST', `/tasks/${taskId}/assign`, { technicianUserId: techId }); }
    completeTask(taskId, d) { return this._req('POST', `/tasks/${taskId}/complete`, d); }
    cancelTask(taskId) { return this._req('POST', `/tasks/${taskId}/cancel`); }
    clearCompletedTasks() { return this._req('POST', `/tasks/clear-completed`); }

    
    getMonthlyProfit(y, m) { return this._req('GET', `/reports/monthly-profit?year=${y}&month=${m}`); }

    
    getNotificationLogs(p) { return this._req('GET', `/notifications/logs${this._qs(p || {})}`); }
    triggerScan() { return this._req('POST', '/notifications/trigger-scan'); }
}

window.api = new ApiClient();
