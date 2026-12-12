(() => {
    const appEl = document.getElementById("app");
    let openNewDelivery = false;

    const state = {
        user: null,
        route: "",
        flash: null,
        search: ""
    };

    // ---------- Helpers ----------
    function esc(v) {
        return String(v ?? "")
            .replace(/&/g, "&amp;")
            .replace(/</g, "&lt;")
            .replace(/>/g, "&gt;")
            .replace(/"/g, "&quot;");
    }

    function fmtDate(d) {
        if (!d) return "—";
        const dt = new Date(d);
        return isNaN(dt) ? String(d) : dt.toLocaleDateString("en-GB", { day: "2-digit", month: "short", year: "numeric" });
    }

    function fmtDateTimeInput(d) {
        if (!d) {
            const now = new Date();
            now.setMinutes(now.getMinutes() - now.getTimezoneOffset());
            return now.toISOString().slice(0, 16);
        }
        const dt = new Date(d);
        if (isNaN(dt)) return "";
        dt.setMinutes(dt.getMinutes() - dt.getTimezoneOffset());
        return dt.toISOString().slice(0, 16);
    }

    function fmtMoney(n) {
        if (n === null || n === undefined || n === "") return "—";
        return Number(n).toLocaleString("en-US", { minimumFractionDigits: 2, maximumFractionDigits: 2 }) + " EGP";
    }

    function statusClass(s) {
        const v = String(s || "").toLowerCase();
        if (["delivered", "active", "completed", "resolved", "paid", "available"].includes(v)) return "done";
        if (["intransit", "inprogress", "inreview", "assigned", "onleave", "scheduled"].includes(v)) return "progress";
        return "pending";
    }

    function icons() {
        if (window.lucide && typeof window.lucide.createIcons === "function") {
            window.lucide.createIcons();
        }
    }

    async function api(url, opts = {}) {
        const res = await fetch(url, {
            credentials: "include",
            headers: {
                ...(opts.body ? { "Content-Type": "application/json" } : {}),
                ...(opts.headers || {})
            },
            ...opts
        });
        if (res.status === 204) return null;
        const text = await res.text();
        let data = null;
        try { data = text ? JSON.parse(text) : null; } catch { data = text; }
        if (!res.ok) {
            if (res.status === 401 && !url.includes("/api/account/")) {
                state.user = null;
                render();
            }
            if (res.status === 403 && !data) throw new Error("You do not have access to this page.");
            const msg = extractError(data, res.status === 403 ? "You do not have access to this page." : (res.statusText || `HTTP ${res.status}`));
            throw new Error(msg);
        }
        return data;
    }

    function extractError(data, fallback) {
        if (!data) return fallback;
        if (typeof data === "string") return data;
        if (data.message) return data.message;
        if (data.title && !data.errors) return data.title;
        if (data.errors) {
            const list = [];
            for (const k of Object.keys(data.errors)) {
                const vals = data.errors[k];
                if (Array.isArray(vals)) list.push(...vals);
            }
            if (list.length) return list.join(" ");
        }
        return data.title || fallback;
    }

    function setFlash(type, text) {
        state.flash = { type, text };
    }

    function rolesOf() { return state.user?.roles || []; }
    function hasRole(r) { return rolesOf().includes(r); }
    function isStaff() { return hasRole("Admin") || hasRole("FleetManager") || hasRole("Dispatcher"); }
    function canManageFleet() { return hasRole("Admin") || hasRole("FleetManager"); }

    // Fixed price list: one flat price per governorate, loaded once per session.
    let priceCache = null;
    async function governoratePrices() {
        if (!priceCache) priceCache = await api("/api/pricing/governorates");
        return priceCache;
    }
    function priceOf(prices, name) {
        const row = (prices || []).find(p => p.governorate === name);
        return row ? row.price : null;
    }
    function governorateOptions(prices, selected) {
        return (prices || []).map(p =>
            `<option value="${esc(p.governorate)}" ${p.governorate === selected ? "selected" : ""}>${esc(p.governorate)} · ${fmtMoney(p.price)}</option>`
        ).join("");
    }

    function defaultRoute() {
        if (!state.user?.isAuthenticated) return "/login";
        if (state.user.mustChangePassword) return "/change-password";
        if (isStaff()) return "/dashboard";
        if (hasRole("Driver")) return "/driver";
        if (hasRole("Customer")) return "/customer";
        return "/profile";
    }

    function navItems() {
        if (!state.user?.isAuthenticated) return [];
        if (hasRole("Customer") && !isStaff()) {
            return [
                { grp: "My account", route: "/customer", icon: "layout-dashboard", label: "Dashboard" },
                { grp: "My account", route: "/customer/deliveries", icon: "package", label: "My deliveries" },
                { grp: "My account", route: "/customer/payments", icon: "wallet", label: "Payment History" }
            ];
        }
        if (hasRole("Driver") && !isStaff()) {
            return [
                { grp: "My work", route: "/driver", icon: "layout-dashboard", label: "Dashboard" },
                { grp: "My work", route: "/driver/deliveries", icon: "package", label: "My deliveries" },
                { grp: "My work", route: "/driver/shifts", icon: "calendar-clock", label: "My shifts" },
                { grp: "My work", route: "/driver/issues", icon: "alert-triangle", label: "Report an issue" }
            ];
        }
        const items = [{ grp: "Workspace", route: "/dashboard", icon: "layout-dashboard", label: "Overview" }];
        if (canManageFleet()) {
            items.push(
                { grp: "Fleet management", route: "/vehicles", icon: "truck", label: "Vehicles" },
                { grp: "Fleet management", route: "/drivers", icon: "users", label: "Drivers" }
            );
        }
        items.push({ grp: "Fleet management", route: "/customers", icon: "contact-round", label: "Customers" });
        items.push(
            { grp: "Delivery operations", route: "/deliveries", icon: "package", label: "Deliveries" },
            { grp: "Delivery operations", route: "/assignments", icon: "container", label: "Cargo loading" }
        );
        if (canManageFleet()) {
            items.push({ grp: "Delivery operations", route: "/shifts", icon: "calendar-clock", label: "Driver shifts" });
            items.push(
                { grp: "Cost & care", route: "/maintenance", icon: "wrench", label: "Maintenance" },
                { grp: "Cost & care", route: "/maintenance-providers", icon: "user-round", label: "Maintenance providers" },
                { grp: "Cost & care", route: "/fuel-records", icon: "fuel", label: "Fuel records" }
            );
        }
        items.push(
            { grp: "Cost & care", route: "/complaints", icon: "alert-triangle", label: "Vehicle issues" },
            { grp: "Cost & care", route: "/payments", icon: "credit-card", label: "Payments" }
        );
        if (canManageFleet()) {
            items.push(
                { grp: "Cost & care", route: "/expenses", icon: "wallet", label: "Expenses" },
                { grp: "Cost & care", route: "/reports", icon: "chart-no-axes-column", label: "Reports" }
            );
        }
        if (hasRole("Admin")) {
            items.push({ grp: "Administration", route: "/users", icon: "users-round", label: "Users" });
        }
        return items;
    }

    function navigate(route) {
        state.search = "";
        location.hash = "#" + route;
    }

    // ---------- Modals ----------
    function openModal(title, bodyHtml, onMount) {
        closeModal();
        const wrap = document.createElement("div");
        wrap.className = "modal-backdrop";
        wrap.id = "spa-modal";
        wrap.innerHTML = `
            <div class="card modal-card">
                <div class="card-head">
                    <h3>${esc(title)}</h3>
                    <button type="button" class="icon-btn sm" id="modal-close" aria-label="Close"><i data-lucide="x"></i></button>
                </div>
                <div id="modal-body">${bodyHtml}</div>
            </div>`;
        document.body.appendChild(wrap);
        wrap.querySelector("#modal-close").onclick = closeModal;
        wrap.addEventListener("click", (e) => { if (e.target === wrap) closeModal(); });
        icons();
        if (onMount) onMount(wrap);
    }

    function closeModal() {
        const m = document.getElementById("spa-modal");
        if (m) m.remove();
    }

    function confirmModal(title, message, confirmLabel, onConfirm) {
        openModal(title, `
            <div id="conf-err"></div>
            <p style="color:var(--ink-2);margin-bottom:18px">${esc(message)}</p>
            <div class="row-actions" style="justify-content:flex-end">
                <button type="button" class="btn" id="conf-cancel">Cancel</button>
                <button type="button" class="btn primary" id="conf-ok">${esc(confirmLabel || "Confirm")}</button>
            </div>`, (m) => {
            m.querySelector("#conf-cancel").onclick = closeModal;
            m.querySelector("#conf-ok").onclick = async () => {
                try {
                    await onConfirm();
                    closeModal();
                } catch (err) {
                    m.querySelector("#conf-err").innerHTML = `<div class="alert err">${esc(err.message)}</div>`;
                }
            };
        });
    }

    // ---------- Auth Views (matches _AccountLayout.cshtml) ----------
    function authShell(title, subtitle, bodyHtml, footerLinksHtml = "") {
        const flashHtml = state.flash
            ? `<div class="alert ${state.flash.type === "err" ? "err" : "ok"}">${esc(state.flash.text)}</div>`
            : "";
        state.flash = null;
        document.body.className = "auth-body";
        appEl.innerHTML = `
            <main class="auth-shell">
                <a class="brand auth-brand" href="#/login" aria-label="FleetOps home">
                    <img src="/img/logo-mark.svg" alt="" />
                    <span class="wordmark">Fleet<b>Ops</b></span>
                </a>
                <section class="card auth-card">
                    <h1>${esc(title)}</h1>
                    <p class="auth-subtitle">${esc(subtitle)}</p>
                    ${flashHtml}
                    ${bodyHtml}
                    ${footerLinksHtml}
                </section>
                <p class="auth-footer">© 2026 FleetOps · Move smarter. Deliver better.</p>
            </main>`;
        icons();
    }

    function renderLogin() {
        authShell(
            "Sign in",
            "Sign in with your FleetOps account to continue.",
            `<div id="auth-err"></div>
            <form id="login-form" class="spa-form">
                <div class="spa-field">
                    <label for="login-email">Email</label>
                    <input id="login-email" type="email" required autocomplete="username" placeholder="name@company.com" />
                </div>
                <div class="spa-field">
                    <label for="login-password">Password</label>
                    <input id="login-password" type="password" required autocomplete="current-password" />
                </div>
                <div style="display:flex;justify-content:space-between;align-items:center;gap:8px">
                    <label style="display:flex;align-items:center;gap:8px;font-size:13px;font-weight:600;color:var(--ink-2)">
                        <input id="login-remember" type="checkbox" style="width:auto;min-height:auto" /> Remember me
                    </label>
                    <p class="auth-help"><a href="#/forgot-password">Forgot password?</a></p>
                </div>
                <button class="btn primary full" type="submit">Sign in</button>
            </form>`,
            `<p class="auth-switch">New customer? <a href="#/register">Create account</a></p>`
        );
        document.getElementById("login-form").onsubmit = async (e) => {
            e.preventDefault();
            const errEl = document.getElementById("auth-err");
            errEl.innerHTML = "";
            try {
                const status = await api("/api/account/login", {
                    method: "POST",
                    body: JSON.stringify({
                        email: document.getElementById("login-email").value,
                        password: document.getElementById("login-password").value,
                        rememberMe: document.getElementById("login-remember").checked
                    })
                });
                state.user = status;
                navigate(defaultRoute());
            } catch (err) {
                errEl.innerHTML = `<div class="alert err">${esc(err.message)}</div>`;
            }
        };
    }

    function renderRegister() {
        authShell(
            "Create account",
            "Join FleetOps to request and track deliveries.",
            `<div id="reg-err"></div>
            <form id="reg-form" class="spa-form">
                <div class="spa-field"><label>Full name</label><input name="fullName" required /></div>
                <div class="spa-field"><label>Email</label><input name="email" type="email" required /></div>
                <div class="spa-field"><label>Phone number</label><input name="phoneNumber" required /></div>
                <div class="spa-field"><label>Address</label><input name="address" required /></div>
                <div class="spa-field"><label>Password</label><input name="password" type="password" minlength="6" required /></div>
                <div class="spa-field"><label>Confirm password</label><input name="confirmPassword" type="password" minlength="6" required /></div>
                <button class="btn primary full" type="submit">Create account</button>
            </form>`,
            `<p class="auth-switch">Already have an account? <a href="#/login">Login</a></p>`
        );
        document.getElementById("reg-form").onsubmit = async (e) => {
            e.preventDefault();
            const errEl = document.getElementById("reg-err");
            errEl.innerHTML = "";
            try {
                await api("/api/account/register", {
                    method: "POST",
                    body: JSON.stringify(Object.fromEntries(new FormData(e.target).entries()))
                });
                setFlash("ok", "Your account has been created. You can now log in.");
                navigate("/login");
            } catch (err) {
                errEl.innerHTML = `<div class="alert err">${esc(err.message)}</div>`;
            }
        };
    }

    function renderForgotPassword() {
        authShell(
            "Forgot password",
            "Enter your email to receive a password reset link.",
            `<div id="fp-msg"></div>
            <form id="fp-form" class="spa-form">
                <div class="spa-field"><label>Email</label><input name="email" type="email" required /></div>
                <button class="btn primary full" type="submit">Send reset link</button>
            </form>`,
            `<p class="auth-switch"><a href="#/login">Back to login</a></p>`
        );
        document.getElementById("fp-form").onsubmit = async (e) => {
            e.preventDefault();
            const msgEl = document.getElementById("fp-msg");
            try {
                const res = await api("/api/account/forgot-password", {
                    method: "POST",
                    body: JSON.stringify(Object.fromEntries(new FormData(e.target).entries()))
                });
                const linkHtml = res.resetLink
                    ? `<div style="margin-top:10px"><a class="btn sm primary" href="${esc(res.resetLink.replace(/^https?:\/\/[^/]+/, ""))}">Open reset password page</a></div>`
                    : "";
                msgEl.innerHTML = `<div class="alert ok">${esc(res.message)}${linkHtml}</div>`;
            } catch (err) {
                msgEl.innerHTML = `<div class="alert err">${esc(err.message)}</div>`;
            }
        };
    }

    function renderResetPassword(queryStr) {
        const params = new URLSearchParams(queryStr || "");
        authShell(
            "Reset password",
            "Choose a new password for your account.",
            `<div id="rp-err"></div>
            <form id="rp-form" class="spa-form">
                <div class="spa-field"><label>Email</label><input name="email" type="email" value="${esc(params.get("email") || "")}" required /></div>
                <div class="spa-field"><label>Reset token</label><input name="token" value="${esc(params.get("token") || "")}" required /></div>
                <div class="spa-field"><label>New password</label><input name="newPassword" type="password" minlength="6" required /></div>
                <div class="spa-field"><label>Confirm new password</label><input name="confirmPassword" type="password" minlength="6" required /></div>
                <button class="btn primary full" type="submit">Reset password</button>
            </form>`,
            `<p class="auth-switch"><a href="#/login">Back to login</a></p>`
        );
        document.getElementById("rp-form").onsubmit = async (e) => {
            e.preventDefault();
            const errEl = document.getElementById("rp-err");
            errEl.innerHTML = "";
            const payload = Object.fromEntries(new FormData(e.target).entries());
            if (payload.newPassword !== payload.confirmPassword) {
                errEl.innerHTML = `<div class="alert err">Passwords do not match.</div>`;
                return;
            }
            try {
                await api("/api/account/reset-password", {
                    method: "POST",
                    body: JSON.stringify({ email: payload.email, token: payload.token, newPassword: payload.newPassword })
                });
                setFlash("ok", "Your password has been reset. You can now log in.");
                navigate("/login");
            } catch (err) {
                errEl.innerHTML = `<div class="alert err">${esc(err.message)}</div>`;
            }
        };
    }

    function renderChangePassword() {
        authShell(
            "Change password",
            "You must update your temporary password before continuing.",
            `<div id="cp-err"></div>
            <form id="cp-form" class="spa-form">
                <div class="spa-field"><label>Current password</label><input id="cp-cur" type="password" required /></div>
                <div class="spa-field"><label>New password</label><input id="cp-new" type="password" minlength="6" required /></div>
                <div class="spa-field"><label>Confirm new password</label><input id="cp-conf" type="password" minlength="6" required /></div>
                <button class="btn primary full" type="submit">Update password</button>
                <button class="btn full" type="button" id="cp-logout">Sign out</button>
            </form>`
        );
        document.getElementById("cp-logout").onclick = logout;
        document.getElementById("cp-form").onsubmit = async (e) => {
            e.preventDefault();
            const errEl = document.getElementById("cp-err");
            errEl.innerHTML = "";
            try {
                await api("/api/account/change-password", {
                    method: "POST",
                    body: JSON.stringify({
                        currentPassword: document.getElementById("cp-cur").value,
                        newPassword: document.getElementById("cp-new").value,
                        confirmPassword: document.getElementById("cp-conf").value
                    })
                });
                state.user = await api("/api/account/me");
                setFlash("ok", "Password updated.");
                navigate(defaultRoute());
            } catch (err) {
                errEl.innerHTML = `<div class="alert err">${esc(err.message)}</div>`;
            }
        };
    }

    async function logout() {
        try { await api("/api/account/logout", { method: "POST" }); } catch {}
        state.user = null;
        navigate("/login");
    }

    // ---------- Shell ----------
    function renderShell(route, title, section, bodyHtml) {
        document.body.className = "";
        const items = navItems();
        let lastGrp = "";
        const navHtml = items.map(it => {
            const grpHtml = it.grp !== lastGrp ? `<div class="nav-label">${esc(it.grp)}</div>` : "";
            lastGrp = it.grp;
            const active = route === it.route ? "active" : "";
            return `${grpHtml}<a class="nav-link ${active}" href="#${esc(it.route)}"><i data-lucide="${esc(it.icon)}"></i><span>${esc(it.label)}</span></a>`;
        }).join("");

        const fullName = state.user.fullName || state.user.email || "User";
        const initials = fullName.split(/\s+/).filter(Boolean).slice(0, 2).map(p => p[0].toUpperCase()).join("") || "U";
        const roleLabel = rolesOf()[0] || "User";
        // A page renders twice (a "Loading..." placeholder, then the data). Only the second render
        // may consume the message, otherwise the confirmation is wiped before the user sees it.
        const isLoadingRender = /Loading/i.test(bodyHtml);
        const flashHtml = state.flash && !isLoadingRender
            ? `<div class="alert ${state.flash.type === "err" ? "err" : "ok"}">${esc(state.flash.text)}</div>`
            : "";
        if (!isLoadingRender) state.flash = null;

        appEl.innerHTML = `
            <div class="shell">
                <aside class="rail" id="rail">
                    <a class="brand" href="#${esc(defaultRoute())}">
                        <img src="/img/logo-mark.svg" alt="" />
                        <span class="wordmark">Fleet<b>Ops</b></span>
                    </a>
                    <nav aria-label="Main">${navHtml}</nav>
                    <a class="rail-user" href="#/profile" title="Profile">
                        <div class="avatar">${esc(initials)}</div>
                        <div><b>${esc(fullName)}</b><small>${esc(roleLabel)}</small></div>
                    </a>
                </aside>
                <div class="main">
                    <header class="topbar">
                        <div class="crumb">
                            <button type="button" class="icon-btn sm mobile-menu" id="rail-toggle"><i data-lucide="menu"></i></button>
                            <span>${esc(section)}</span>
                            <i data-lucide="chevron-right"></i>
                            <b>${esc(title)}</b>
                        </div>
                        <div class="top-actions">
                            <div class="search">
                                <i data-lucide="search"></i>
                                <input id="global-search" type="search" placeholder="Filter table..." value="${esc(state.search)}" />
                            </div>
                            <a class="icon-btn" href="#/profile" title="Profile"><i data-lucide="user"></i></a>
                            <button type="button" class="icon-btn" id="btn-logout" title="Sign out"><i data-lucide="log-out"></i></button>
                        </div>
                    </header>
                    <main class="content">
                        ${flashHtml}
                        ${bodyHtml}
                    </main>
                </div>
            </div>`;
        document.getElementById("btn-logout").onclick = logout;
        const toggle = document.getElementById("rail-toggle");
        if (toggle) toggle.onclick = () => document.getElementById("rail").classList.toggle("open");
        const searchEl = document.getElementById("global-search");
        if (searchEl) {
            searchEl.oninput = () => {
                state.search = searchEl.value.trim().toLowerCase();
                document.querySelectorAll("table.data-table tbody tr").forEach(tr => {
                    tr.style.display = !state.search || tr.textContent.toLowerCase().includes(state.search) ? "" : "none";
                });
            };
        }
        icons();
    }

    // ---------- Pages ----------
    async function pageDashboard() {
        const roleTitle = hasRole("Admin") ? "Fleet Admin" : hasRole("FleetManager") ? "Fleet Manager" : "Dispatcher";
        const todayStr = new Date().toLocaleDateString("en-US", { weekday: "long", month: "long", day: "numeric", year: "numeric" });
        renderShell("/dashboard", roleTitle, roleTitle, `<div class="card">Loading dashboard...</div>`);
        const [summary, activity, recent, rec] = await Promise.all([
            api("/api/dashboard/summary"),
            api("/api/dashboard/activity"),
            api("/api/dashboard/recent-deliveries?take=6"),
            api("/api/dashboard/recommendations?take=2")
        ]);

        // Smart recommendations: a suggestion for the next delivery that can be assigned.
        // The dispatcher still picks and confirms on the Cargo loading page.
        const recVehicle = (v, i) => `<div class="option">
                <span class="tile ${i > 0 ? "cyan" : ""}"><i data-lucide="truck"></i></span>
                <div>
                    <b>${esc(v.plateNumber)} · ${esc(v.vehicleName)}</b>
                    <small>Capacity ${v.capacity} kg · ${esc(v.status)}</small>
                    ${v.reason ? `<small class="${i === 0 ? "good" : ""}">${esc(v.reason)}</small>` : ""}
                </div>
                <strong class="${i > 0 ? "score" : ""}">${Math.round(v.score)}<small>match</small></strong>
            </div>`;
        const recBody = rec.deliveryId
            ? `<div class="rec-intro">
                    <b>${esc(rec.number)}</b>
                    <small>${esc(rec.pickupAddress)} → ${esc(rec.deliveryAddress)}</small>
                    <span class="chip">${esc(rec.priority)}</span>
                </div>
                <p class="muted" style="margin:0 0 10px">${rec.availableDrivers === 1 ? "1 driver" : rec.availableDrivers + " drivers"} free for this window</p>
                ${rec.vehicles.length
                    ? rec.vehicles.map(recVehicle).join("")
                    : `<div class="empty-state">No eligible vehicles available for this delivery right now.</div>`}
                <div class="disclaimer"><i data-lucide="info"></i>Recommendations are suggestions. The dispatcher makes the final assignment.</div>
                <a class="btn dark full" href="#/assignments">Review recommendations<i data-lucide="arrow-right"></i></a>`
            : `<div class="empty-state">No paid pending delivery is waiting for a vehicle right now.</div>`;
        const maxAct = Math.max(1, ...activity.map(a => a.deliveredCount + a.inProgressCount));
        const barsHtml = activity.map(a => {
            const delH = Math.round((a.deliveredCount / maxAct) * 160);
            const progH = Math.round((a.inProgressCount / maxAct) * 160);
            return `<div class="bars-col">
                <i style="height:${delH}px" title="Delivered: ${a.deliveredCount}"></i>
                <i class="lightbar" style="height:${progH}px" title="In progress: ${a.inProgressCount}"></i>
                <small>${esc(a.dayLabel)}</small>
            </div>`;
        }).join("");

        const totV = Math.max(1, summary.totalVehicles);
        const availPct = Math.round((summary.availableVehicles / totV) * 100);
        const recentRows = recent.length
            ? recent.map(r => `<tr>
                <td><b>#${r.deliveryId}</b><small>${fmtDate(r.scheduledDate)}</small></td>
                <td>${esc(r.customerName || "—")}</td>
                <td>${esc(r.deliveryAddress || "—")}</td>
                <td>${esc(r.driverName || "Unassigned")}</td>
                <td>${esc(r.vehiclePlate || "—")}</td>
                <td><span class="status ${statusClass(r.status)}">${esc(r.status)}</span></td>
            </tr>`).join("")
            : `<tr><td colspan="6" class="empty-state">No recent deliveries.</td></tr>`;

        renderShell("/dashboard", roleTitle, roleTitle, `
            <section class="page-head">
                <div>
                    <h1>${esc(roleTitle)}</h1>
                    <p>${esc(todayStr)} · Live operations summary from FleetOps.</p>
                </div>
                <div class="actions">
                    ${hasRole("Admin") ? `<a class="btn" href="#/users"><i data-lucide="user-plus"></i>Users</a>` : ""}
                    <a class="btn primary" href="#/deliveries?new=1"><i data-lucide="plus"></i>New delivery</a>
                </div>
            </section>
            <section class="stats">
                <article class="card stat">
                    <div class="stat-top"><span>Total deliveries</span><div class="tile"><i data-lucide="package"></i></div></div>
                    <strong>${summary.totalDeliveries}</strong>
                    <div class="stat-foot"><b>${summary.completionRatePercent}%</b> completion rate</div>
                </article>
                <article class="card stat">
                    <div class="stat-top"><span>Active deliveries</span><div class="tile cyan"><i data-lucide="package-check"></i></div></div>
                    <strong>${summary.activeDeliveries} <small>in progress</small></strong>
                    <div class="stat-foot"><b>${summary.pendingDeliveries}</b> pending assignment</div>
                </article>
                <article class="card stat">
                    <div class="stat-top"><span>Fleet readiness</span><div class="tile yellow"><i data-lucide="truck"></i></div></div>
                    <strong>${summary.availableVehicles}<small>/ ${summary.totalVehicles}</small></strong>
                    <div class="stat-foot"><b>${summary.activeDrivers}</b> / ${summary.totalDrivers} active drivers</div>
                </article>
                <article class="card stat">
                    <div class="stat-top"><span>Maintenance due</span><div class="tile grey"><i data-lucide="wrench"></i></div></div>
                    <strong>${summary.maintenanceDueNext7Days} <small>jobs</small></strong>
                    <div class="stat-foot">${summary.overdueMaintenance > 0 ? `<b class="warn">${summary.overdueMaintenance} overdue</b><span>· next 7 days</span>` : `<span>Scheduled within 7 days</span>`}</div>
                </article>
            </section>
            <div class="grid">
                <article class="card">
                    <div class="card-head"><div><h3>7-day delivery activity</h3><p>Delivered vs. active scheduled deliveries</p></div></div>
                    <div class="legend"><span>Delivered</span><span class="l-cyan">In progress</span><b>${summary.totalDeliveries}<small> total</small></b></div>
                    <div class="chart">
                        <div class="ylabels"><span>${maxAct}</span><span>${Math.round(maxAct / 2)}</span><span>0</span></div>
                        <div class="plot"><div class="gridlines"></div>${barsHtml}</div>
                    </div>
                </article>
                <article class="card">
                    <div class="card-head"><div><h3>Fleet availability</h3><p>Vehicle readiness</p></div></div>
                    <div class="availability">
                        <div class="donut" style="background:conic-gradient(var(--violet) 0 ${availPct}%, var(--grey-50) 0 100%)"><div><b>${availPct}%</b><small>available</small></div></div>
                        <div class="key">
                            <p><span>Available vehicles</span><b>${summary.availableVehicles}</b></p>
                            <p><span class="k-cyan">Total vehicles</span><b>${summary.totalVehicles}</b></p>
                            <p><span class="k-yellow">Customers</span><b>${summary.totalCustomers}</b></p>
                            <p><span>Open issues</span><b>${summary.openComplaints}</b></p>
                        </div>
                    </div>
                </article>
            </div>
            <article class="card" style="margin-top:16px">
                <div class="card-head">
                    <div><h3>Smart recommendations</h3><p>Decision support for dispatch</p></div>
                    <span class="smart"><i data-lucide="sparkles"></i>Smart</span>
                </div>
                ${recBody}
            </article>
            <article class="card" style="margin-top:16px">
                <div class="card-head"><div><h3>Recent deliveries</h3></div><a class="link" href="#/deliveries">View all <i data-lucide="arrow-up-right"></i></a></div>
                <div class="table-scroll">
                    <table class="data-table">
                        <thead><tr><th>Delivery</th><th>Customer</th><th>Address</th><th>Driver</th><th>Vehicle</th><th>Status</th></tr></thead>
                        <tbody>${recentRows}</tbody>
                    </table>
                </div>
            </article>`);
    }

    // One page for every account: staff, drivers and customers. The filter is client side because
    // the list is small and the API already returns every account with its roles.
    let userFilter = "all";

    function accountTypes(roles) {
        const r = (roles || []).map(x => String(x).toLowerCase());
        const types = [];
        if (r.includes("customer")) types.push("Customer");
        if (r.includes("driver")) types.push("Driver");
        if (r.some(x => x === "admin" || x === "fleetmanager" || x === "dispatcher")) types.push("Staff");
        return types;
    }

    async function pageUsers() {
        renderShell("/users", "Users", "Administration", `<div class="card">Loading accounts...</div>`);
        const list = await api("/api/admin/employees");

        const counts = { all: list.length, staff: 0, driver: 0, customer: 0 };
        const accounts = list.map(u => {
            const types = accountTypes(u.roles);
            const keys = types.map(t => t.toLowerCase());
            if (keys.includes("staff")) counts.staff += 1;
            if (keys.includes("driver")) counts.driver += 1;
            if (keys.includes("customer")) counts.customer += 1;
            return { u, types, keys };
        });
        const shown = userFilter === "all" ? accounts : accounts.filter(a => a.keys.includes(userFilter));

        const tabs = [["all", "All"], ["staff", "Staff"], ["driver", "Drivers"], ["customer", "Customers"]]
            .map(([key, label]) => `<button type="button" class="btn sm ${userFilter === key ? "primary" : ""}" data-filter="${key}">${label} (${counts[key]})</button>`)
            .join("");

        const rows = shown.length ? shown.map(({ u, types }) => `<tr>
            <td><b>${esc(u.fullName)}</b>${u.phoneNumber ? `<small>${esc(u.phoneNumber)}</small>` : ""}</td>
            <td>${esc(u.email)}</td>
            <td>${types.length ? esc(types.join(", ")) : "None"}</td>
            <td>${(u.roles || []).map(r => `<span class="chip violet">${esc(r)}</span>`).join(" ")}</td>
            <td><span class="status ${u.isActive ? "done" : "pending"}">${u.isActive ? "Active" : "Inactive"}</span></td>
            <td><div class="row-actions">
                <button class="btn sm" data-edit="${esc(u.id)}">Edit</button>
                <button class="btn sm ${u.isActive ? "" : "primary"}" data-toggle="${esc(u.id)}" data-active="${u.isActive}">
                    ${u.isActive ? "Deactivate" : "Activate"}
                </button>
            </div></td>
        </tr>`).join("") : `<tr><td colspan="6" class="empty-state">No accounts in this filter.</td></tr>`;

        renderShell("/users", "Users", "Administration", `
            <section class="page-head">
                <div><h1>Users</h1><p>Every account in the system: staff, drivers and customers. Filter by type, or create a new one.</p></div>
                <div class="actions"><button class="btn primary" id="btn-new-emp"><i data-lucide="user-plus"></i>Create account</button></div>
            </section>
            <article class="card">
                <div class="card-head">
                    <div><h3>Accounts</h3><small>Showing ${shown.length} of ${list.length}</small></div>
                    <div class="actions">${tabs}</div>
                </div>
                <div class="table-scroll"><table class="data-table">
                    <thead><tr><th>Full name</th><th>Email</th><th>Type</th><th>Roles</th><th>Status</th><th></th></tr></thead>
                    <tbody>${rows}</tbody>
                </table></div>
            </article>`);

        document.querySelectorAll("[data-filter]").forEach(btn => {
            btn.onclick = () => { userFilter = btn.dataset.filter; pageUsers(); };
        });

        document.getElementById("btn-new-emp").onclick = () => {
            openModal("Create account", `
                <div id="emp-err"></div>
                <form id="emp-form" class="spa-form">
                    <div class="spa-field"><label>Full name</label><input name="fullName" placeholder="e.g. Omar Hassan" required /></div>
                    <div class="spa-field"><label>Email</label><input name="email" type="email" placeholder="name@fleetops.local" required /></div>
                    <div class="spa-field"><label>Temporary password</label><input name="password" type="password" minlength="6" placeholder="Min 6 characters (user changes on 1st login)" required /></div>
                    <div class="spa-field"><label>Account role</label>
                        <select name="selectedRole" id="emp-role" required>
                            <option value="FleetManager">Fleet Manager</option>
                            <option value="Dispatcher">Dispatcher</option>
                            <option value="Driver">Driver</option>
                            <option value="Customer">Customer</option>
                        </select>
                    </div>
                    <div class="spa-field"><label>Phone number</label><input name="phoneNumber" placeholder="e.g. 01012345678" required /></div>
                    <div id="driver-fields" class="spa-form cols-2" style="display:none;padding-top:12px;border-top:1px solid var(--line)">
                        <div class="spa-field"><label>Licence number</label><input name="licenseNumber" placeholder="e.g. LIC-1042" /></div>
                        <div class="spa-field"><label>Licence expiry</label><input name="licenseExpiryDate" type="date" /></div>
                    </div>
                    <div id="customer-fields" class="spa-field" style="display:none"><label>Address</label><input name="address" placeholder="e.g. Nasr City, Cairo" /></div>
                    <button class="btn primary full" type="submit">Create account</button>
                </form>`, (m) => {
                const roleSel = m.querySelector("#emp-role");
                const drvBox = m.querySelector("#driver-fields");
                const custBox = m.querySelector("#customer-fields");
                roleSel.onchange = () => {
                    const r = roleSel.value;
                    drvBox.style.display = r === "Driver" ? "grid" : "none";
                    drvBox.querySelectorAll("input").forEach(i => i.required = (r === "Driver"));
                    custBox.style.display = r === "Customer" ? "flex" : "none";
                    custBox.querySelector("input").required = (r === "Customer");
                };
                m.querySelector("#emp-form").onsubmit = async (e) => {
                    e.preventDefault();
                    const payload = Object.fromEntries(new FormData(e.target).entries());
                    if (!payload.licenseExpiryDate) delete payload.licenseExpiryDate;
                    try {
                        const res = await api("/api/admin/employees", { method: "POST", body: JSON.stringify(payload) });
                        openModal("Account created", `
                            <div class="alert ok">Share this temporary password with the user. They will be required to change it after logging in.</div>
                            <div class="spa-form">
                                <div class="spa-field"><label>Email</label><input value="${esc(res.email)}" readonly /></div>
                                <div class="spa-field"><label>Role</label><input value="${esc(res.role)}" readonly /></div>
                                <div class="spa-field"><label>Temporary password</label><input class="mono" value="${esc(res.temporaryPassword)}" readonly /></div>
                                <button class="btn primary full" type="button" id="emp-done">Done</button>
                            </div>`, (cm) => {
                            cm.querySelector("#emp-done").onclick = () => { closeModal(); pageUsers(); };
                        });
                    } catch (err) {
                        m.querySelector("#emp-err").innerHTML = `<div class="alert err">${esc(err.message)}</div>`;
                    }
                };
            });
        };

        document.querySelectorAll("[data-toggle]").forEach(btn => {
            btn.onclick = () => {
                const id = btn.dataset.toggle;
                const nextActive = btn.dataset.active !== "true";
                confirmModal(
                    nextActive ? "Activate account" : "Deactivate account",
                    `Are you sure you want to ${nextActive ? "activate" : "deactivate"} this account?`,
                    nextActive ? "Activate" : "Deactivate",
                    async () => {
                        await api(`/api/admin/employees/${encodeURIComponent(id)}/status`, {
                            method: "PATCH",
                            body: JSON.stringify({ isActive: nextActive })
                        });
                        setFlash("ok", `Account ${nextActive ? "activated" : "deactivated"}.`);
                        pageUsers();
                    }
                );
            };
        });

        document.querySelectorAll("[data-edit]").forEach(btn => {
            btn.onclick = () => {
                const u = list.find(x => x.id === btn.dataset.edit);
                if (!u) return;
                openModal("Edit account", `
                    <div id="emp-ed-err"></div>
                    <form id="emp-ed-form" class="spa-form">
                        <div class="spa-field"><label>Full name</label><input name="fullName" value="${esc(u.fullName)}" required /></div>
                        <div class="spa-field"><label>Phone number</label><input name="phoneNumber" value="${esc(u.phoneNumber || "")}" /></div>
                        <button class="btn primary full" type="submit">Save</button>
                    </form>`, (m) => {
                    m.querySelector("#emp-ed-form").onsubmit = async (e) => {
                        e.preventDefault();
                        try {
                            await api(`/api/admin/employees/${encodeURIComponent(u.id)}`, {
                                method: "PUT",
                                body: JSON.stringify(Object.fromEntries(new FormData(e.target).entries()))
                            });
                            closeModal();
                            setFlash("ok", "Account updated.");
                            pageUsers();
                        } catch (err) {
                            m.querySelector("#emp-ed-err").innerHTML = `<div class="alert err">${esc(err.message)}</div>`;
                        }
                    };
                });
            };
        });
    }

    async function pageVehicles() {
        renderShell("/vehicles", "Vehicles", "Fleet management", `<div class="card">Loading vehicles...</div>`);
        const list = await api("/api/vehicles");
        const rows = list.length ? list.map(v => `<tr>
            <td><b>${esc(v.plateNumber)}</b><small>${esc(v.make)} ${esc(v.model)} (${v.year})</small></td>
            <td>${esc(v.fuelType)}</td>
            <td>${v.capacity} kg</td>
            <td>${v.currentMileage} km</td>
            <td><span class="status ${statusClass(v.status)}">${esc(v.status)}</span></td>
            <td><div class="row-actions">
                <button class="btn sm" data-docs="${v.vehicleId}">Documents</button>
                <button class="btn sm" data-edit="${v.vehicleId}">Edit</button>
                <button class="btn sm" data-del="${v.vehicleId}">Delete</button>
            </div></td>
        </tr>`).join("") : `<tr><td colspan="6" class="empty-state">No vehicles found.</td></tr>`;

        renderShell("/vehicles", "Vehicles", "Fleet management", `
            <section class="page-head">
                <div><h1>Vehicles</h1><p>Manage fleet vehicles and availability.</p></div>
                <div class="actions"><button class="btn primary" id="btn-add-veh"><i data-lucide="plus"></i>Add vehicle</button></div>
            </section>
            <article class="card"><div class="table-scroll"><table class="data-table">
                <thead><tr><th>Vehicle</th><th>Fuel</th><th>Capacity</th><th>Mileage</th><th>Status</th><th></th></tr></thead>
                <tbody>${rows}</tbody>
            </table></div></article>`);

        function openVehModal(v = null) {
            openModal(v ? "Edit vehicle" : "Add vehicle", `
                <div id="veh-err"></div>
                <form id="veh-form" class="spa-form cols-2">
                    <div class="spa-field"><label>Plate number</label><input name="plateNumber" value="${esc(v?.plateNumber || "")}" required /></div>
                    <div class="spa-field"><label>Fuel type</label>
                        <select name="fuelType">
                            ${["Diesel", "Petrol", "Electric", "Hybrid", "NaturalGas"].map(f => `<option value="${f}" ${v?.fuelType === f ? "selected" : ""}>${f}</option>`).join("")}
                        </select>
                    </div>
                    <div class="spa-field"><label>Make</label><input name="make" value="${esc(v?.make || "")}" required /></div>
                    <div class="spa-field"><label>Model</label><input name="model" value="${esc(v?.model || "")}" required /></div>
                    <div class="spa-field"><label>Year</label><input name="year" type="number" value="${v?.year || new Date().getFullYear()}" required /></div>
                    <div class="spa-field"><label>Capacity (kg)</label><input name="capacity" type="number" step="0.1" value="${v?.capacity || 1000}" required /></div>
                    <div class="spa-field"><label>Current mileage (km)</label><input name="currentMileage" type="number" step="0.1" value="${v?.currentMileage ?? 0}" required /></div>
                    <div class="spa-field"><label>Status</label>
                        <select name="status">
                            ${["Available", "Assigned", "UnderMaintenance", "OutOfService"].map(s => `<option value="${s}" ${v?.status === s ? "selected" : ""}>${s}</option>`).join("")}
                        </select>
                    </div>
                    <div style="grid-column:1/-1"><button class="btn primary full" type="submit">${v ? "Save" : "Create"}</button></div>
                </form>`, (m) => {
                m.querySelector("#veh-form").onsubmit = async (e) => {
                    e.preventDefault();
                    const p = Object.fromEntries(new FormData(e.target).entries());
                    p.year = Number(p.year);
                    p.capacity = Number(p.capacity);
                    p.currentMileage = Number(p.currentMileage);
                    if (v) p.vehicleId = v.vehicleId;
                    try {
                        await api(v ? `/api/vehicles/${v.vehicleId}` : "/api/vehicles", { method: v ? "PUT" : "POST", body: JSON.stringify(p) });
                        closeModal();
                        setFlash("ok", v ? "Vehicle updated." : "Vehicle created.");
                        pageVehicles();
                    } catch (err) {
                        m.querySelector("#veh-err").innerHTML = `<div class="alert err">${esc(err.message)}</div>`;
                    }
                };
            });
        }
        document.getElementById("btn-add-veh").onclick = () => openVehModal();
        document.querySelectorAll("[data-edit]").forEach(b => b.onclick = () => openVehModal(list.find(x => x.vehicleId == b.dataset.edit)));
        document.querySelectorAll("[data-del]").forEach(b => b.onclick = () => {
            confirmModal("Delete vehicle", "Are you sure you want to delete this vehicle?", "Delete", async () => {
                await api(`/api/vehicles/${b.dataset.del}`, { method: "DELETE" });
                setFlash("ok", "Vehicle deleted.");
                pageVehicles();
            });
        });
        document.querySelectorAll("[data-docs]").forEach(b => b.onclick = async () => {
            const v = list.find(x => x.vehicleId == b.dataset.docs);
            if (!v) return;
            async function showDocs() {
                const docs = await api(`/api/vehicle-documents?vehicleId=${v.vehicleId}`);
                const docRows = docs.length ? docs.map(d => `<tr>
                    <td><b>${esc(d.documentType)}</b><small>${esc(d.documentNumber)}</small></td>
                    <td>${fmtDate(d.issueDate)} → ${fmtDate(d.expiryDate)}</td>
                    <td><button class="btn sm" data-del-doc="${d.documentId}">Delete</button></td>
                </tr>`).join("") : `<tr><td colspan="3" class="empty-state">No documents yet.</td></tr>`;
                openModal(`Documents · ${v.plateNumber}`, `
                    <div id="vdoc-err"></div>
                    <div class="table-scroll" style="margin-bottom:16px"><table class="data-table">
                        <thead><tr><th>Document</th><th>Validity</th><th></th></tr></thead>
                        <tbody>${docRows}</tbody>
                    </table></div>
                    <form id="vdoc-form" class="spa-form cols-2" style="padding-top:14px;border-top:1px solid var(--line)">
                        <div class="spa-field"><label>Type</label><select name="documentType">${["Registration", "Insurance", "Inspection", "Permit", "Other"].map(t => `<option value="${t}">${t}</option>`).join("")}</select></div>
                        <div class="spa-field"><label>Document #</label><input name="documentNumber" required /></div>
                        <div class="spa-field"><label>Issue date</label><input name="issueDate" type="date" value="${new Date().toISOString().slice(0, 10)}" required /></div>
                        <div class="spa-field"><label>Expiry date</label><input name="expiryDate" type="date" required /></div>
                        <div class="spa-field" style="grid-column:1/-1"><label>Reference (optional)</label><input name="documentReference" /></div>
                        <div style="grid-column:1/-1"><button class="btn primary full" type="submit">Add document</button></div>
                    </form>`, (m) => {
                    m.querySelector("#vdoc-form").onsubmit = async (e) => {
                        e.preventDefault();
                        const f = Object.fromEntries(new FormData(e.target).entries());
                        try {
                            await api("/api/vehicle-documents", { method: "POST", body: JSON.stringify({ vehicleId: v.vehicleId, ...f }) });
                            showDocs();
                        } catch (err) { m.querySelector("#vdoc-err").innerHTML = `<div class="alert err">${esc(err.message)}</div>`; }
                    };
                    m.querySelectorAll("[data-del-doc]").forEach(db => db.onclick = async () => {
                        try { await api(`/api/vehicle-documents/${db.dataset.delDoc}`, { method: "DELETE" }); showDocs(); }
                        catch (err) { m.querySelector("#vdoc-err").innerHTML = `<div class="alert err">${esc(err.message)}</div>`; }
                    });
                });
            }
            showDocs();
        });
    }

    async function pageDrivers() {
        renderShell("/drivers", "Drivers", "Fleet management", `<div class="card">Loading drivers...</div>`);
        const list = await api("/api/drivers");
        const rows = list.length ? list.map(d => `<tr>
            <td><b>${esc(d.fullName)}</b><small>${esc(d.phoneNumber || "")}</small></td>
            <td>${esc(d.licenseNumber)}</td>
            <td>${fmtDate(d.licenseExpiryDate)}</td>
            <td><span class="status ${statusClass(d.employmentStatus)}">${esc(d.employmentStatus)}</span></td>
            <td><div class="row-actions">
                <button class="btn sm" data-edit="${d.driverId}">Edit</button>
                <button class="btn sm" data-del="${d.driverId}">Delete</button>
            </div></td>
        </tr>`).join("") : `<tr><td colspan="5" class="empty-state">No drivers found.</td></tr>`;

        renderShell("/drivers", "Drivers", "Fleet management", `
            <section class="page-head">
                <div><h1>Drivers</h1><p>Manage driver profiles and license expiry dates.</p></div>
                <div class="actions"><button class="btn primary" id="btn-add-drv"><i data-lucide="plus"></i>Add driver</button></div>
            </section>
            <article class="card"><div class="table-scroll"><table class="data-table">
                <thead><tr><th>Driver</th><th>License #</th><th>Expiry</th><th>Status</th><th></th></tr></thead>
                <tbody>${rows}</tbody>
            </table></div></article>`);

        async function openDrvModal(d = null) {
            const expVal = d?.licenseExpiryDate ? String(d.licenseExpiryDate).slice(0, 10) : "";
            let userSelectHtml = "";
            if (d) {
                const url = d.applicationUserId
                    ? `/api/drivers/unlinked-users?includeUserId=${encodeURIComponent(d.applicationUserId)}`
                    : "/api/drivers/unlinked-users";
                const users = await api(url);
                userSelectHtml = `<div class="spa-field" style="grid-column:1/-1"><label>User account</label>
                    <select name="applicationUserId" required>
                        <option value="">Choose a user account</option>
                        ${users.map(u => `<option value="${esc(u.id)}" ${d.applicationUserId === u.id ? "selected" : ""}>${esc(u.fullName)} (${esc(u.email)})</option>`).join("")}
                    </select>
                </div>`;
            }
            openModal(d ? "Edit driver" : "Add driver", `
                <div id="drv-err"></div>
                <form id="drv-form" class="spa-form cols-2">
                    ${userSelectHtml}
                    <div class="spa-field"><label>Full name</label><input name="fullName" value="${esc(d?.fullName || "")}" required /></div>
                    <div class="spa-field"><label>Phone number</label><input name="phoneNumber" value="${esc(d?.phoneNumber || "")}" required /></div>
                    <div class="spa-field"><label>Email</label><input name="email" type="email" value="${esc(d?.email || "")}" ${d ? "" : "required"} /></div>
                    ${d ? "" : `<div class="spa-field"><label>Temporary password</label><input name="password" type="password" minlength="6" placeholder="Min 6 chars (changes on 1st login)" required /></div>`}
                    <div class="spa-field"><label>License number</label><input name="licenseNumber" value="${esc(d?.licenseNumber || "")}" required /></div>
                    <div class="spa-field"><label>License expiry</label><input name="licenseExpiryDate" type="date" value="${esc(expVal)}" required /></div>
                    <div class="spa-field" ${d ? "" : `style="grid-column:1/-1"`}><label>Status</label>
                        <select name="employmentStatus">
                            ${["Active", "OnLeave", "Suspended", "Terminated"].map(s => `<option value="${s}" ${d?.employmentStatus === s ? "selected" : ""}>${s}</option>`).join("")}
                        </select>
                    </div>
                    <div style="grid-column:1/-1"><button class="btn primary full" type="submit">${d ? "Save" : "Create"}</button></div>
                </form>`, (m) => {
                m.querySelector("#drv-form").onsubmit = async (e) => {
                    e.preventDefault();
                    const p = Object.fromEntries(new FormData(e.target).entries());
                    if (d) p.driverId = d.driverId;
                    try {
                        await api(d ? `/api/drivers/${d.driverId}` : "/api/drivers", { method: d ? "PUT" : "POST", body: JSON.stringify(p) });
                        closeModal();
                        setFlash("ok", d ? "Driver updated." : "Driver created.");
                        pageDrivers();
                    } catch (err) {
                        m.querySelector("#drv-err").innerHTML = `<div class="alert err">${esc(err.message)}</div>`;
                    }
                };
            });
        }
        document.getElementById("btn-add-drv").onclick = () => openDrvModal();
        document.querySelectorAll("[data-edit]").forEach(b => b.onclick = () => openDrvModal(list.find(x => x.driverId == b.dataset.edit)));
        document.querySelectorAll("[data-del]").forEach(b => b.onclick = () => {
            confirmModal("Delete driver", "Are you sure you want to delete this driver?", "Delete", async () => {
                await api(`/api/drivers/${b.dataset.del}`, { method: "DELETE" });
                setFlash("ok", "Driver deleted.");
                pageDrivers();
            });
        });
    }

    async function pageCustomers() {
        renderShell("/customers", "Customers", "Fleet management", `<div class="card">Loading customers...</div>`);
        const list = await api("/api/customers");
        const rows = list.length ? list.map(c => `<tr>
            <td><b>${esc(c.fullName)}</b><small>${esc(c.email || "")}</small></td>
            <td>${esc(c.phoneNumber || "—")}</td>
            <td>${esc(c.address || "—")}</td>
            <td><div class="row-actions">
                <button class="btn sm" data-edit="${c.customerId}">Edit</button>
                <button class="btn sm" data-del="${c.customerId}">Delete</button>
            </div></td>
        </tr>`).join("") : `<tr><td colspan="4" class="empty-state">No customers found.</td></tr>`;

        renderShell("/customers", "Customers", "Fleet management", `
            <section class="page-head">
                <div><h1>Customers</h1><p>Customer directory and contact details.</p></div>
                <div class="actions"><button class="btn primary" id="btn-add-cust"><i data-lucide="plus"></i>Add customer</button></div>
            </section>
            <article class="card"><div class="table-scroll"><table class="data-table">
                <thead><tr><th>Customer</th><th>Phone</th><th>Address</th><th></th></tr></thead>
                <tbody>${rows}</tbody>
            </table></div></article>`);

        function openCustModal(c = null) {
            openModal(c ? "Edit customer" : "Add customer", `
                <div id="cust-err"></div>
                <form id="cust-form" class="spa-form">
                    <div class="spa-field"><label>Full name</label><input name="fullName" value="${esc(c?.fullName || "")}" required /></div>
                    <div class="spa-field"><label>Email</label><input name="email" type="email" value="${esc(c?.email || "")}" required /></div>
                    ${c ? "" : `<div class="spa-field"><label>Temporary password</label><input name="password" type="password" minlength="6" placeholder="Min 6 chars (changes on 1st login)" required /></div>`}
                    <div class="spa-field"><label>Phone number</label><input name="phoneNumber" value="${esc(c?.phoneNumber || "")}" required /></div>
                    <div class="spa-field"><label>Address</label><input name="address" value="${esc(c?.address || "")}" required /></div>
                    <button class="btn primary full" type="submit">${c ? "Save" : "Create"}</button>
                </form>`, (m) => {
                m.querySelector("#cust-form").onsubmit = async (e) => {
                    e.preventDefault();
                    const p = Object.fromEntries(new FormData(e.target).entries());
                    try {
                        await api(c ? `/api/customers/${c.customerId}` : "/api/customers", { method: c ? "PUT" : "POST", body: JSON.stringify(p) });
                        closeModal();
                        setFlash("ok", c ? "Customer updated." : "Customer created.");
                        pageCustomers();
                    } catch (err) {
                        m.querySelector("#cust-err").innerHTML = `<div class="alert err">${esc(err.message)}</div>`;
                    }
                };
            });
        }
        document.getElementById("btn-add-cust").onclick = () => openCustModal();
        document.querySelectorAll("[data-edit]").forEach(b => b.onclick = () => openCustModal(list.find(x => x.customerId == b.dataset.edit)));
        document.querySelectorAll("[data-del]").forEach(b => b.onclick = () => {
            confirmModal("Delete customer", "Are you sure you want to delete this customer?", "Delete", async () => {
                await api(`/api/customers/${b.dataset.del}`, { method: "DELETE" });
                setFlash("ok", "Customer deleted.");
                pageCustomers();
            });
        });
    }

    async function pageDeliveries() {
        renderShell("/deliveries", "Deliveries", "Delivery operations", `<div class="card">Loading deliveries...</div>`);
        const [list, customers] = await Promise.all([api("/api/deliveries"), api("/api/customers")]);
        const rows = list.length ? list.map(d => `<tr>
            <td><b>#${d.deliveryId}</b><small>${fmtDate(d.scheduledDate)}</small></td>
            <td>${esc(d.customerName || "—")}</td>
            <td>${esc(d.pickupAddress)} → ${esc(d.deliveryAddress)}</td>
            <td>${esc(d.governorate || "—")}</td>
            <td>${fmtMoney(d.totalPrice)}</td>
            <td>${esc(d.priority)}</td>
            <td><span class="status ${statusClass(d.status)}">${esc(d.status)}</span></td>
            <td><div class="row-actions">
                <button class="btn sm" data-det="${d.deliveryId}">Details</button>
                ${d.status !== "Delivered" && d.status !== "Cancelled" ? `<button class="btn sm" data-status="${d.deliveryId}">Status</button><button class="btn sm" data-cancel="${d.deliveryId}">Cancel</button>` : ""}
            </div></td>
        </tr>`).join("") : `<tr><td colspan="8" class="empty-state">No deliveries found.</td></tr>`;

        renderShell("/deliveries", "Deliveries", "Delivery operations", `
            <section class="page-head">
                <div><h1>Deliveries</h1><p>Track and manage all delivery orders.</p></div>
                <div class="actions"><button class="btn primary" id="btn-add-del"><i data-lucide="plus"></i>New delivery</button></div>
            </section>
            <article class="card"><div class="table-scroll"><table class="data-table">
                <thead><tr><th>ID</th><th>Customer</th><th>Route</th><th>Governorate</th><th>Price</th><th>Priority</th><th>Status</th><th></th></tr></thead>
                <tbody>${rows}</tbody>
            </table></div></article>`);

        const openCreateDelivery = async () => {
            const prices = await governoratePrices();
            const defaultGov = prices.length ? prices[0].governorate : "";

            openModal("Create delivery", `
                <div id="del-err"></div>
                <form id="del-form" class="spa-form cols-2">
                    <div class="spa-field" style="grid-column:1/-1"><label>Customer</label>
                        <select name="customerId" required>
                            ${customers.map(c => `<option value="${c.customerId}">${esc(c.fullName)} (${esc(c.phoneNumber)})</option>`).join("")}
                        </select>
                    </div>
                    <div class="spa-field"><label>Pickup address</label><input name="pickupAddress" required /></div>
                    <div class="spa-field"><label>Delivery address</label><input name="deliveryAddress" required /></div>
                    <div class="spa-field"><label>Scheduled date</label><input name="scheduledDate" type="datetime-local" value="${fmtDateTimeInput()}" required /></div>
                    <div class="spa-field"><label>Governorate (sets the price)</label>
                        <select name="governorate" required>${governorateOptions(prices, defaultGov)}</select>
                    </div>
                    <div class="spa-field"><label>Required capacity (kg)</label><input name="requiredCapacity" type="number" step="0.1" value="100" required /></div>
                    <div class="spa-field"><label>Duration (hours)</label><input name="durationHours" type="number" step="0.5" value="2" required /></div>
                    <div class="spa-field"><label>Priority</label>
                        <select name="priority"><option value="Low">Low</option><option value="Normal" selected>Normal</option><option value="High">High</option><option value="Urgent">Urgent</option></select>
                    </div>
                    <div class="spa-field"><label>Item name</label><input name="itemName" value="General Cargo" required /></div>
                    <div class="spa-field"><label>Item quantity</label><input name="quantity" type="number" min="1" value="1" required /></div>
                    <div class="spa-field"><label>Item unit weight (kg)</label><input name="unitWeight" type="number" step="0.1" min="0" value="5" required /></div>
                    <div class="spa-field" style="grid-column:1/-1"><label>Delivery price (fixed per governorate)</label>
                        <div id="del-price" style="font-weight:800;color:var(--violet);font-size:18px">${fmtMoney(priceOf(prices, defaultGov))}</div>
                        <small>The customer pays this before the order is confirmed.</small>
                    </div>
                    <div style="grid-column:1/-1"><button class="btn primary full" type="submit">Create delivery</button></div>
                </form>`, (m) => {
                const govSelect = m.querySelector('[name=governorate]');
                govSelect.onchange = () => {
                    m.querySelector("#del-price").textContent = fmtMoney(priceOf(prices, govSelect.value));
                };
                m.querySelector("#del-form").onsubmit = async (e) => {
                    e.preventDefault();
                    const f = Object.fromEntries(new FormData(e.target).entries());
                    try {
                        await api("/api/deliveries", {
                            method: "POST",
                            body: JSON.stringify({
                                customerId: Number(f.customerId),
                                pickupAddress: f.pickupAddress,
                                deliveryAddress: f.deliveryAddress,
                                scheduledDate: f.scheduledDate,
                                governorate: f.governorate,
                                durationHours: Number(f.durationHours),
                                requiredCapacity: Number(f.requiredCapacity),
                                priority: f.priority,
                                items: [{ itemName: f.itemName, quantity: Number(f.quantity), unitWeight: Number(f.unitWeight) }]
                            })
                        });
                        closeModal();
                        setFlash("ok", "Delivery created and priced. The customer pays it before it can be assigned.");
                        pageDeliveries();
                    } catch (err) {
                        m.querySelector("#del-err").innerHTML = `<div class="alert err">${esc(err.message)}</div>`;
                    }
                };
            });
        };

        document.getElementById("btn-add-del").onclick = openCreateDelivery;

        if (openNewDelivery) {
            openNewDelivery = false;
            await openCreateDelivery();
        }

        document.querySelectorAll("[data-det]").forEach(b => b.onclick = async () => {
            const det = await api(`/api/deliveries/${b.dataset.det}`);
            const itemRows = (det.items || []).map(i => `<tr><td>${esc(i.itemName)}</td><td>${i.quantity}</td><td>${i.unitWeight} kg</td></tr>`).join("") || `<tr><td colspan="3" class="empty-state">No items</td></tr>`;
            const histRows = (det.statusHistory || []).map(h => `<tr><td><span class="status ${statusClass(h.newStatus)}">${esc(h.newStatus)}</span></td><td>${fmtDate(h.changedAt)}</td><td>${esc(h.notes || "—")}</td></tr>`).join("") || `<tr><td colspan="3" class="empty-state">No history</td></tr>`;
            openModal(`Delivery #${det.deliveryId}`, `
                <dl class="kv" style="margin-bottom:16px">
                    <div><dt>Customer</dt><dd>${esc(det.customerName || "—")}</dd></div>
                    <div><dt>Status</dt><dd><span class="status ${statusClass(det.status)}">${esc(det.status)}</span></dd></div>
                    <div><dt>Pickup</dt><dd>${esc(det.pickupAddress)}</dd></div>
                    <div><dt>Drop-off</dt><dd>${esc(det.deliveryAddress)}</dd></div>
                    <div><dt>Scheduled</dt><dd>${fmtDate(det.scheduledDate)}</dd></div>
                    <div><dt>Priority</dt><dd>${esc(det.priority)}</dd></div>
                </dl>
                <h4 style="margin-bottom:8px">Items</h4>
                <div class="table-scroll" style="margin-bottom:16px"><table class="data-table"><thead><tr><th>Item</th><th>Qty</th><th>Unit weight</th></tr></thead><tbody>${itemRows}</tbody></table></div>
                <h4 style="margin-bottom:8px">Status history</h4>
                <div class="table-scroll"><table class="data-table"><thead><tr><th>Status</th><th>At</th><th>Notes</th></tr></thead><tbody>${histRows}</tbody></table></div>
            `);
        });

        document.querySelectorAll("[data-status]").forEach(b => b.onclick = () => {
            const d = list.find(x => x.deliveryId == b.dataset.status);
            openModal(`Update delivery #${d.deliveryId} status`, `
                <div id="dst-err"></div>
                <form id="dst-form" class="spa-form">
                    <div class="spa-field"><label>Status</label>
                        <select name="status">
                            ${["Pending", "Assigned", "InTransit", "Delivered", "Failed"].map(s => `<option value="${s}" ${d.status === s ? "selected" : ""}>${s}</option>`).join("")}
                        </select>
                    </div>
                    <div class="spa-field"><label>Notes</label><input name="notes" /></div>
                    <button class="btn primary full" type="submit">Update status</button>
                </form>`, (m) => {
                m.querySelector("#dst-form").onsubmit = async (e) => {
                    e.preventDefault();
                    try {
                        await api(`/api/deliveries/${d.deliveryId}/status`, { method: "POST", body: JSON.stringify(Object.fromEntries(new FormData(e.target).entries())) });
                        closeModal();
                        setFlash("ok", "Delivery status updated.");
                        pageDeliveries();
                    } catch (err) {
                        m.querySelector("#dst-err").innerHTML = `<div class="alert err">${esc(err.message)}</div>`;
                    }
                };
            });
        });

        document.querySelectorAll("[data-cancel]").forEach(b => b.onclick = () => {
            openModal(`Cancel delivery #${b.dataset.cancel}`, `
                <div id="dcan-err"></div>
                <form id="dcan-form" class="spa-form">
                    <div class="spa-field"><label>Reason</label><input name="reason" value="Cancelled by staff" required /></div>
                    <button class="btn primary full" type="submit">Cancel delivery</button>
                </form>`, (m) => {
                m.querySelector("#dcan-form").onsubmit = async (e) => {
                    e.preventDefault();
                    try {
                        await api(`/api/deliveries/${b.dataset.cancel}/cancel`, { method: "POST", body: JSON.stringify(Object.fromEntries(new FormData(e.target).entries())) });
                        closeModal();
                        setFlash("ok", "Delivery cancelled.");
                        pageDeliveries();
                    } catch (err) {
                        m.querySelector("#dcan-err").innerHTML = `<div class="alert err">${esc(err.message)}</div>`;
                    }
                };
            });
        });
    }

    async function pageAssignments() {
        renderShell("/assignments", "Cargo loading", "Delivery operations", `<div class="card">Loading assignments...</div>`);
        const [list, deliveries] = await Promise.all([
            api("/api/assignments"),
            api("/api/deliveries")
        ]);
        const rows = list.length ? list.map(a => `<tr>
            <td>#${a.assignmentId}</td>
            <td>#${a.deliveryId}</td>
            <td>${esc(a.driverName || a.driverId)}</td>
            <td>${esc(a.vehiclePlateNumber || a.vehicleId)}</td>
            <td><span class="status ${statusClass(a.status)}">${esc(a.status)}</span></td>
            <td>${esc(a.reason || "—")}</td>
            <td><div class="row-actions">
                ${a.status === "Assigned" ? `<button class="btn sm" data-edit="${a.assignmentId}">Reassign</button>
                <button class="btn sm" data-del="${a.assignmentId}">Cancel</button>` : `<span class="muted">—</span>`}
            </div></td>
        </tr>`).join("") : `<tr><td colspan="7" class="empty-state">No assignments found.</td></tr>`;

        renderShell("/assignments", "Cargo loading", "Delivery operations", `
            <section class="page-head">
                <div><h1>Cargo loading</h1><p>Assign drivers and vehicles to deliveries.</p></div>
                <div class="actions"><button class="btn primary" id="btn-add-asg"><i data-lucide="plus"></i>New assignment</button></div>
            </section>
            <article class="card"><div class="table-scroll"><table class="data-table">
                <thead><tr><th>ID</th><th>Delivery</th><th>Driver</th><th>Vehicle</th><th>Status</th><th>Reason</th><th></th></tr></thead>
                <tbody>${rows}</tbody>
            </table></div></article>`);

        function openAsgModal(a = null) {
            openModal(a ? `Reassign #${a.assignmentId}` : "Create assignment", `
                <div id="asg-err"></div>
                <form id="asg-form" class="spa-form">
                    ${a ? "" : `<div class="spa-field"><label>Delivery</label><select name="deliveryId" required>${deliveries.map(d => `<option value="${d.deliveryId}">#${d.deliveryId} · ${esc(d.deliveryAddress)}</option>`).join("")}</select></div>`}
                    <div class="spa-field"><label>Vehicle</label><select name="vehicleId" required><option value="">Loading...</option></select></div>
                    <div class="spa-field"><label>Driver</label><select name="driverId" required><option value="">Loading...</option></select></div>
                    <div class="spa-field"><label>Reason</label><input name="reason" maxlength="300" value="${esc(a?.reason || "")}" placeholder="Why this vehicle and driver?" /></div>
                    <button class="btn primary full" type="submit">${a ? "Save" : "Assign"}</button>
                </form>`, (m) => {
                // The list of vehicles and drivers that can take this delivery comes from the server,
                // so every staff role sees the same options the assignment itself will accept.
                const vSel = m.querySelector('[name=vehicleId]');
                const dSel = m.querySelector('[name=driverId]');
                const ddl = m.querySelector('[name=deliveryId]');
                async function loadOptions(deliveryId, keepVehicle, keepDriver) {
                    vSel.innerHTML = `<option value="">Loading...</option>`;
                    dSel.innerHTML = `<option value="">Loading...</option>`;
                    try {
                        const o = await api(`/api/assignments/options/${deliveryId}`);
                        vSel.innerHTML = o.vehicles.length
                            ? o.vehicles.map(v => `<option value="${v.vehicleId}" ${keepVehicle == v.vehicleId ? "selected" : ""}>${esc(v.plateNumber)} (${esc(v.status)})</option>`).join("")
                            : `<option value="">No available vehicle</option>`;
                        dSel.innerHTML = o.drivers.length
                            ? o.drivers.map(d => `<option value="${d.driverId}" ${keepDriver == d.driverId ? "selected" : ""}>${esc(d.fullName)}</option>`).join("")
                            : `<option value="">No available driver</option>`;
                    } catch (err) {
                        vSel.innerHTML = `<option value="">Not available</option>`;
                        dSel.innerHTML = `<option value="">Not available</option>`;
                        m.querySelector("#asg-err").innerHTML = `<div class="alert err">${esc(err.message)}</div>`;
                    }
                }
                const startId = a ? a.deliveryId : (deliveries[0]?.deliveryId);
                if (startId) loadOptions(startId, a?.vehicleId, a?.driverId);
                if (ddl) ddl.onchange = () => loadOptions(ddl.value);

                m.querySelector("#asg-form").onsubmit = async (e) => {
                    e.preventDefault();
                    const f = Object.fromEntries(new FormData(e.target).entries());
                    const payload = a
                        ? { vehicleId: Number(f.vehicleId), driverId: Number(f.driverId), reason: f.reason || null }
                        : { deliveryId: Number(f.deliveryId), vehicleId: Number(f.vehicleId), driverId: Number(f.driverId), reason: f.reason || null };
                    try {
                        await api(a ? `/api/assignments/${a.assignmentId}` : "/api/assignments", { method: a ? "PUT" : "POST", body: JSON.stringify(payload) });
                        closeModal();
                        setFlash("ok", a ? "Assignment updated." : "Assignment created.");
                        pageAssignments();
                    } catch (err) {
                        m.querySelector("#asg-err").innerHTML = `<div class="alert err">${esc(err.message)}</div>`;
                    }
                };
            });
        }
        document.getElementById("btn-add-asg").onclick = () => openAsgModal();
        document.querySelectorAll("[data-edit]").forEach(b => b.onclick = () => openAsgModal(list.find(x => x.assignmentId == b.dataset.edit)));
        document.querySelectorAll("[data-del]").forEach(b => b.onclick = () => {
            openModal("Cancel assignment", `
                <div id="unasg-err"></div>
                <form id="unasg-form" class="spa-form">
                    <div class="spa-field"><label>Reason</label><input name="reason" maxlength="300" placeholder="Why is this assignment being cancelled?" required /></div>
                    <p class="muted" style="font-size:13px">The delivery goes back to Pending and the vehicle and driver are freed.</p>
                    <button class="btn primary full" type="submit">Cancel assignment</button>
                </form>`, (m) => {
                m.querySelector("#unasg-form").onsubmit = async (e) => {
                    e.preventDefault();
                    const reason = new FormData(e.target).get("reason");
                    try {
                        await api(`/api/assignments/${b.dataset.del}?reason=${encodeURIComponent(reason)}`, { method: "DELETE" });
                        closeModal();
                        setFlash("ok", "Assignment cancelled.");
                        pageAssignments();
                    } catch (err) {
                        m.querySelector("#unasg-err").innerHTML = `<div class="alert err">${esc(err.message)}</div>`;
                    }
                };
            });
        });
    }


    async function pageShifts() {
        renderShell("/shifts", "Driver shifts", "Delivery operations", `<div class="card">Loading shifts...</div>`);
        const [list, drivers] = await Promise.all([api("/api/shifts"), api("/api/drivers")]);
        const rows = list.length ? list.map(s => `<tr>
            <td>${esc(s.driver?.fullName || drivers.find(d => d.driverId === s.driverId)?.fullName || s.driverId)}</td>
            <td>${fmtDate(s.startTime)}</td>
            <td>${fmtDate(s.endTime)}</td>
            <td><span class="status ${statusClass(s.status)}">${esc(s.status)}</span></td>
            <td><div class="row-actions">
                <button class="btn sm" data-edit="${s.shiftId}">Edit</button>
                <button class="btn sm" data-del="${s.shiftId}">Delete</button>
            </div></td>
        </tr>`).join("") : `<tr><td colspan="5" class="empty-state">No shifts found.</td></tr>`;

        renderShell("/shifts", "Driver shifts", "Delivery operations", `
            <section class="page-head">
                <div><h1>Driver shifts</h1><p>Schedule and manage driver shifts.</p></div>
                <div class="actions"><button class="btn primary" id="btn-add-sh"><i data-lucide="plus"></i>Add shift</button></div>
            </section>
            <article class="card"><div class="table-scroll"><table class="data-table">
                <thead><tr><th>Driver</th><th>Start</th><th>End</th><th>Status</th><th></th></tr></thead>
                <tbody>${rows}</tbody>
            </table></div></article>`);

        function openShiftModal(s = null) {
            openModal(s ? "Edit shift" : "Add shift", `
                <div id="sh-err"></div>
                <form id="sh-form" class="spa-form">
                    <div class="spa-field"><label>Driver</label><select name="driverId" required>${drivers.map(d => `<option value="${d.driverId}" ${s?.driverId == d.driverId ? "selected" : ""}>${esc(d.fullName)}</option>`).join("")}</select></div>
                    <div class="spa-field"><label>Start time</label><input name="startTime" type="datetime-local" value="${fmtDateTimeInput(s?.startTime)}" required /></div>
                    <div class="spa-field"><label>End time</label><input name="endTime" type="datetime-local" value="${fmtDateTimeInput(s?.endTime)}" required /></div>
                    <div class="spa-field"><label>Status</label><select name="status">${["Scheduled", "InProgress", "Completed", "Cancelled"].map(st => `<option value="${st}" ${s?.status === st ? "selected" : ""}>${st}</option>`).join("")}</select></div>
                    <button class="btn primary full" type="submit">${s ? "Save" : "Create"}</button>
                </form>`, (m) => {
                m.querySelector("#sh-form").onsubmit = async (e) => {
                    e.preventDefault();
                    const f = Object.fromEntries(new FormData(e.target).entries());
                    const payload = { driverId: Number(f.driverId), startTime: f.startTime, endTime: f.endTime, status: f.status };
                    if (s) payload.shiftId = s.shiftId;
                    try {
                        await api(s ? `/api/shifts/${s.shiftId}` : "/api/shifts", { method: s ? "PUT" : "POST", body: JSON.stringify(payload) });
                        closeModal();
                        setFlash("ok", s ? "Shift updated." : "Shift created.");
                        pageShifts();
                    } catch (err) {
                        m.querySelector("#sh-err").innerHTML = `<div class="alert err">${esc(err.message)}</div>`;
                    }
                };
            });
        }
        document.getElementById("btn-add-sh").onclick = () => openShiftModal();
        document.querySelectorAll("[data-edit]").forEach(b => b.onclick = () => openShiftModal(list.find(x => x.shiftId == b.dataset.edit)));
        document.querySelectorAll("[data-del]").forEach(b => b.onclick = () => {
            confirmModal("Delete shift", "Are you sure you want to delete this shift?", "Delete", async () => {
                await api(`/api/shifts/${b.dataset.del}`, { method: "DELETE" });
                setFlash("ok", "Shift deleted.");
                pageShifts();
            });
        });
    }

    async function pageMaintenance() {
        renderShell("/maintenance", "Maintenance", "Cost & care", `<div class="card">Loading maintenance...</div>`);
        const [list, vehicles, providers] = await Promise.all([
            api("/api/maintenance"),
            api("/api/vehicles"),
            api("/api/maintenance/providers")
        ]);
        const rows = list.length ? list.map(m => `<tr>
            <td>${esc(m.vehicle?.plateNumber || vehicles.find(v => v.vehicleId === m.vehicleId)?.plateNumber || m.vehicleId)}</td>
            <td>${esc(m.maintenanceType)}</td>
            <td>${fmtDate(m.scheduledDate)}</td>
            <td>${fmtMoney(m.cost)}</td>
            <td><span class="status ${statusClass(m.status)}">${esc(m.status)}</span></td>
            <td><div class="row-actions">
                <button class="btn sm" data-edit="${m.maintenanceId}">Edit</button>
                <button class="btn sm" data-del="${m.maintenanceId}">Delete</button>
            </div></td>
        </tr>`).join("") : `<tr><td colspan="6" class="empty-state">No maintenance records.</td></tr>`;

        renderShell("/maintenance", "Maintenance", "Cost & care", `
            <section class="page-head">
                <div><h1>Maintenance</h1><p>Schedule and track vehicle maintenance.</p></div>
                <div class="actions"><button class="btn primary" id="btn-add-mnt"><i data-lucide="plus"></i>Add maintenance</button></div>
            </section>
            <article class="card"><div class="table-scroll"><table class="data-table">
                <thead><tr><th>Vehicle</th><th>Type</th><th>Scheduled</th><th>Cost</th><th>Status</th><th></th></tr></thead>
                <tbody>${rows}</tbody>
            </table></div></article>`);

        function openMntModal(mRec = null) {
            const compVal = mRec?.completionDate ? String(mRec.completionDate).slice(0, 10) : "";
            openModal(mRec ? "Edit maintenance" : "Add maintenance", `
                <div id="mnt-err"></div>
                <form id="mnt-form" class="spa-form cols-2">
                    <div class="spa-field"><label>Vehicle</label><select name="vehicleId" required>${vehicles.map(v => `<option value="${v.vehicleId}" ${mRec?.vehicleId == v.vehicleId ? "selected" : ""}>${esc(v.plateNumber)}</option>`).join("")}</select></div>
                    <div class="spa-field"><label>Provider</label><select name="providerId" required>${providers.map(p => `<option value="${p.providerId}" ${mRec?.providerId == p.providerId ? "selected" : ""}>${esc(p.name)}</option>`).join("")}</select></div>
                    <div class="spa-field"><label>Type</label>
                        <select name="maintenanceType">
                            ${["RoutineService", "OilChange", "Tires", "Brakes", "Battery", "Inspection", "Repair", "Other"].map(t => `<option value="${t}" ${mRec?.maintenanceType === t ? "selected" : ""}>${t}</option>`).join("")}
                        </select>
                    </div>
                    <div class="spa-field"><label>Status</label><select name="status">${["Scheduled", "InProgress", "Completed", "Cancelled"].map(s => `<option value="${s}" ${mRec?.status === s ? "selected" : ""}>${s}</option>`).join("")}</select></div>
                    <div class="spa-field"><label>Scheduled date</label><input name="scheduledDate" type="date" value="${(mRec?.scheduledDate || new Date().toISOString()).slice(0, 10)}" required /></div>
                    <div class="spa-field"><label>Completion date</label><input name="completionDate" type="date" value="${esc(compVal)}" /></div>
                    <div class="spa-field" style="grid-column:1/-1"><label>Cost</label><input name="cost" type="number" step="0.01" value="${mRec?.cost || 0}" required /></div>
                    <div class="spa-field" style="grid-column:1/-1"><label>Description</label><input name="description" value="${esc(mRec?.description || "")}" /></div>
                    <div style="grid-column:1/-1"><button class="btn primary full" type="submit">${mRec ? "Save" : "Create"}</button></div>
                </form>`, (m) => {
                m.querySelector("#mnt-form").onsubmit = async (e) => {
                    e.preventDefault();
                    const f = Object.fromEntries(new FormData(e.target).entries());
                    const payload = {
                        vehicleId: Number(f.vehicleId),
                        providerId: Number(f.providerId),
                        maintenanceType: f.maintenanceType,
                        scheduledDate: f.scheduledDate,
                        completionDate: f.completionDate || null,
                        cost: Number(f.cost),
                        status: f.status,
                        description: f.description
                    };
                    if (mRec) payload.maintenanceId = mRec.maintenanceId;
                    try {
                        await api(mRec ? `/api/maintenance/${mRec.maintenanceId}` : "/api/maintenance", { method: mRec ? "PUT" : "POST", body: JSON.stringify(payload) });
                        closeModal();
                        setFlash("ok", mRec ? "Maintenance updated." : "Maintenance created.");
                        pageMaintenance();
                    } catch (err) {
                        m.querySelector("#mnt-err").innerHTML = `<div class="alert err">${esc(err.message)}</div>`;
                    }
                };
            });
        }
        document.getElementById("btn-add-mnt").onclick = () => openMntModal();
        document.querySelectorAll("[data-edit]").forEach(b => b.onclick = () => openMntModal(list.find(x => x.maintenanceId == b.dataset.edit)));
        document.querySelectorAll("[data-del]").forEach(b => b.onclick = () => {
            confirmModal("Delete maintenance", "Are you sure you want to delete this maintenance record?", "Delete", async () => {
                await api(`/api/maintenance/${b.dataset.del}`, { method: "DELETE" });
                setFlash("ok", "Maintenance deleted.");
                pageMaintenance();
            });
        });
    }

    async function pageMaintenanceProviders() {
        renderShell("/maintenance-providers", "Maintenance providers", "Cost & care", `<div class="card">Loading providers...</div>`);
        const list = await api("/api/maintenance-providers");
        const rows = list.length ? list.map(p => `<tr>
            <td><b>${esc(p.name)}</b><small>${esc(p.contactPerson || "")}</small></td>
            <td>${esc(p.phoneNumber || "—")}</td>
            <td>${esc(p.email || "—")}</td>
            <td>${esc(p.address || "—")}</td>
            <td><div class="row-actions">
                <button class="btn sm" data-edit="${p.providerId}">Edit</button>
                <button class="btn sm" data-del="${p.providerId}">Delete</button>
            </div></td>
        </tr>`).join("") : `<tr><td colspan="5" class="empty-state">No providers found.</td></tr>`;

        renderShell("/maintenance-providers", "Maintenance providers", "Cost & care", `
            <section class="page-head">
                <div><h1>Maintenance providers</h1><p>Manage service workshops and vendors.</p></div>
                <div class="actions"><button class="btn primary" id="btn-add-mp"><i data-lucide="plus"></i>Add provider</button></div>
            </section>
            <article class="card"><div class="table-scroll"><table class="data-table">
                <thead><tr><th>Provider</th><th>Phone</th><th>Email</th><th>Address</th><th></th></tr></thead>
                <tbody>${rows}</tbody>
            </table></div></article>`);

        function openMpModal(p = null) {
            openModal(p ? "Edit provider" : "Add provider", `
                <div id="mp-err"></div>
                <form id="mp-form" class="spa-form">
                    <div class="spa-field"><label>Name</label><input name="name" value="${esc(p?.name || "")}" required /></div>
                    <div class="spa-field"><label>Contact person</label><input name="contactPerson" value="${esc(p?.contactPerson || "")}" /></div>
                    <div class="spa-field"><label>Phone number</label><input name="phoneNumber" value="${esc(p?.phoneNumber || "")}" required /></div>
                    <div class="spa-field"><label>Email</label><input name="email" type="email" value="${esc(p?.email || "")}" /></div>
                    <div class="spa-field"><label>Address</label><input name="address" value="${esc(p?.address || "")}" /></div>
                    <label style="display:flex;align-items:center;gap:8px;font-size:13px;font-weight:600;color:var(--ink-2)">
                        <input name="isActive" type="checkbox" ${p ? (p.isActive ? "checked" : "") : "checked"} style="width:auto;min-height:auto" /> Active provider
                    </label>
                    <button class="btn primary full" type="submit">${p ? "Save" : "Create"}</button>
                </form>`, (m) => {
                m.querySelector("#mp-form").onsubmit = async (e) => {
                    e.preventDefault();
                    const payload = Object.fromEntries(new FormData(e.target).entries());
                    payload.isActive = m.querySelector('[name="isActive"]').checked;
                    try {
                        await api(p ? `/api/maintenance-providers/${p.providerId}` : "/api/maintenance-providers", { method: p ? "PUT" : "POST", body: JSON.stringify(payload) });
                        closeModal();
                        setFlash("ok", p ? "Provider updated." : "Provider created.");
                        pageMaintenanceProviders();
                    } catch (err) {
                        m.querySelector("#mp-err").innerHTML = `<div class="alert err">${esc(err.message)}</div>`;
                    }
                };
            });
        }
        document.getElementById("btn-add-mp").onclick = () => openMpModal();
        document.querySelectorAll("[data-edit]").forEach(b => b.onclick = () => openMpModal(list.find(x => x.providerId == b.dataset.edit)));
        document.querySelectorAll("[data-del]").forEach(b => b.onclick = () => {
            confirmModal("Delete provider", "Are you sure you want to delete this provider?", "Delete", async () => {
                await api(`/api/maintenance-providers/${b.dataset.del}`, { method: "DELETE" });
                setFlash("ok", "Provider deleted.");
                pageMaintenanceProviders();
            });
        });
    }

    async function pageComplaints() {
        renderShell("/complaints", "Vehicle issues", "Cost & care", `<div class="card">Loading issues...</div>`);
        const list = await api("/api/complaints");
        const rows = list.length ? list.map(c => `<tr>
            <td><b>#${c.complaintId} · ${esc(c.issueType)} · ${esc(c.severity)}</b><small>${esc(c.description || "")}</small></td>
            <td>${esc(c.driverName || "—")}</td>
            <td>${esc(c.vehiclePlate || "—")}</td>
            <td><span class="status ${statusClass(c.status)}">${esc(c.status)}</span></td>
            <td>${esc(c.resolutionNotes || "—")}</td>
            <td>${c.status !== "Resolved" ? `<button class="btn sm primary" data-resolve="${c.complaintId}">Update status</button>` : `<button class="btn sm" data-resolve="${c.complaintId}">Edit notes</button>`}</td>
        </tr>`).join("") : `<tr><td colspan="6" class="empty-state">No vehicle issues reported.</td></tr>`;

        renderShell("/complaints", "Vehicle issues", "Cost & care", `
            <section class="page-head"><div><h1>Vehicle issues</h1><p>Driver-reported issues and complaints.</p></div></section>
            <article class="card"><div class="table-scroll"><table class="data-table">
                <thead><tr><th>Issue</th><th>Driver</th><th>Vehicle</th><th>Status</th><th>Resolution notes</th><th></th></tr></thead>
                <tbody>${rows}</tbody>
            </table></div></article>`);

        document.querySelectorAll("[data-resolve]").forEach(b => b.onclick = () => {
            const issue = list.find(x => x.complaintId == b.dataset.resolve) || {};
            openModal(`Issue #${b.dataset.resolve}`, `
                <div id="cmp-err"></div>
                <form id="cmp-form" class="spa-form">
                    <div class="spa-field"><label>Status</label>
                        <select name="status">${["Open", "InReview", "Resolved", "Dismissed"].map(s => `<option value="${s}" ${issue.status === s ? "selected" : ""}>${s}</option>`).join("")}</select>
                    </div>
                    <div class="spa-field"><label>Resolution notes</label><textarea name="resolutionNotes" rows="3" placeholder="What was done about it?">${esc(issue.resolutionNotes || "")}</textarea></div>
                    <button class="btn primary full" type="submit">Save</button>
                </form>`, (m) => {
                m.querySelector("#cmp-form").onsubmit = async (e) => {
                    e.preventDefault();
                    try {
                        await api(`/api/complaints/${b.dataset.resolve}/status`, { method: "PUT", body: JSON.stringify(Object.fromEntries(new FormData(e.target).entries())) });
                        closeModal();
                        setFlash("ok", "Issue updated.");
                        pageComplaints();
                    } catch (err) {
                        m.querySelector("#cmp-err").innerHTML = `<div class="alert err">${esc(err.message)}</div>`;
                    }
                };
            });
        });
    }

    async function pageFuelRecords() {
        renderShell("/fuel-records", "Fuel records", "Cost & care", `<div class="card">Loading fuel records...</div>`);
        const [list, vehicles, drivers, deliveries] = await Promise.all([
            api("/api/fuel-records"),
            api("/api/vehicles"),
            api("/api/drivers"),
            api("/api/deliveries")
        ]);
        const rows = list.length ? list.map(f => `<tr>
            <td>${esc(f.vehiclePlate || f.vehicleId)}</td>
            <td>${esc(f.driverName || f.driverId)}</td>
            <td>${fmtDate(f.fuelDate)}</td>
            <td>${f.quantity} L</td>
            <td>${fmtMoney(f.cost)}</td>
            <td><div class="row-actions">
                <button class="btn sm" data-edit="${f.fuelRecordId}">Edit</button>
                <button class="btn sm" data-del="${f.fuelRecordId}">Delete</button>
            </div></td>
        </tr>`).join("") : `<tr><td colspan="6" class="empty-state">No fuel records found.</td></tr>`;

        renderShell("/fuel-records", "Fuel records", "Cost & care", `
            <section class="page-head">
                <div><h1>Fuel records</h1><p>Track vehicle refuels and fuel costs.</p></div>
                <div class="actions"><button class="btn primary" id="btn-add-fuel"><i data-lucide="plus"></i>Add fuel record</button></div>
            </section>
            <article class="card"><div class="table-scroll"><table class="data-table">
                <thead><tr><th>Vehicle</th><th>Driver</th><th>Date</th><th>Liters</th><th>Cost</th><th></th></tr></thead>
                <tbody>${rows}</tbody>
            </table></div></article>`);

        function openFuelModal(fRec = null) {
            openModal(fRec ? "Edit fuel record" : "Add fuel record", `
                <div id="fuel-err"></div>
                <form id="fuel-form" class="spa-form cols-2">
                    <div class="spa-field"><label>Vehicle</label><select name="vehicleId" required>${vehicles.map(v => `<option value="${v.vehicleId}" ${fRec?.vehicleId == v.vehicleId ? "selected" : ""}>${esc(v.plateNumber)}</option>`).join("")}</select></div>
                    <div class="spa-field"><label>Driver</label><select name="driverId" required>${drivers.map(d => `<option value="${d.driverId}" ${fRec?.driverId == d.driverId ? "selected" : ""}>${esc(d.fullName)}</option>`).join("")}</select></div>
                    <div class="spa-field"><label>Delivery</label><select name="deliveryId" required>${deliveries.map(d => `<option value="${d.deliveryId}" ${fRec?.deliveryId == d.deliveryId ? "selected" : ""}>#${d.deliveryId}</option>`).join("")}</select></div>
                    <div class="spa-field"><label>Date</label><input name="fuelDate" type="date" value="${(fRec?.fuelDate || new Date().toISOString()).slice(0, 10)}" required /></div>
                    <div class="spa-field"><label>Quantity (L)</label><input name="quantity" type="number" step="0.01" value="${fRec?.quantity || 40}" required /></div>
                    <div class="spa-field"><label>Cost</label><input name="cost" type="number" step="0.01" value="${fRec?.cost || 500}" required /></div>
                    <div class="spa-field"><label>Mileage at refuel</label><input name="mileageAtRefuel" type="number" value="${fRec?.mileageAtRefuel || 0}" required /></div>
                    <div class="spa-field"><label>Fuel station</label><input name="fuelStation" value="${esc(fRec?.fuelStation || "Total")}" required /></div>
                    <div style="grid-column:1/-1"><button class="btn primary full" type="submit">${fRec ? "Save" : "Create"}</button></div>
                </form>`, (m) => {
                m.querySelector("#fuel-form").onsubmit = async (e) => {
                    e.preventDefault();
                    const f = Object.fromEntries(new FormData(e.target).entries());
                    try {
                        await api(fRec ? `/api/fuel-records/${fRec.fuelRecordId}` : "/api/fuel-records", {
                            method: fRec ? "PUT" : "POST",
                            body: JSON.stringify({
                                vehicleId: Number(f.vehicleId),
                                driverId: Number(f.driverId),
                                deliveryId: Number(f.deliveryId),
                                fuelDate: f.fuelDate,
                                quantity: Number(f.quantity),
                                cost: Number(f.cost),
                                mileageAtRefuel: Number(f.mileageAtRefuel),
                                fuelStation: f.fuelStation
                            })
                        });
                        closeModal();
                        setFlash("ok", fRec ? "Fuel record updated." : "Fuel record created.");
                        pageFuelRecords();
                    } catch (err) {
                        m.querySelector("#fuel-err").innerHTML = `<div class="alert err">${esc(err.message)}</div>`;
                    }
                };
            });
        }
        document.getElementById("btn-add-fuel").onclick = () => openFuelModal();
        document.querySelectorAll("[data-edit]").forEach(b => b.onclick = () => openFuelModal(list.find(x => x.fuelRecordId == b.dataset.edit)));
        document.querySelectorAll("[data-del]").forEach(b => b.onclick = () => {
            confirmModal("Delete fuel record", "Are you sure you want to delete this fuel record?", "Delete", async () => {
                await api(`/api/fuel-records/${b.dataset.del}`, { method: "DELETE" });
                setFlash("ok", "Fuel record deleted.");
                pageFuelRecords();
            });
        });
    }

    async function pageExpenses() {
        renderShell("/expenses", "Expenses", "Cost & care", `<div class="card">Loading expenses...</div>`);
        const [list, vehicles, drivers, deliveries] = await Promise.all([
            api("/api/expenses"),
            canManageFleet() ? api("/api/vehicles") : Promise.resolve([]),
            canManageFleet() ? api("/api/drivers") : Promise.resolve([]),
            api("/api/deliveries")
        ]);
        const rows = list.length ? list.map(x => `<tr>
            <td><b>${esc(x.expenseType)}</b><small>${esc(x.description || "")}</small></td>
            <td>#${x.vehicleID} / #${x.deliveryID}</td>
            <td>${fmtDate(x.expenseDate)}</td>
            <td>${fmtMoney(x.amount)}</td>
            <td>${canManageFleet() ? `<div class="row-actions">
                <button class="btn sm" data-edit="${x.expenseID}">Edit</button>
                <button class="btn sm" data-del="${x.expenseID}">Delete</button>
            </div>` : ""}</td>
        </tr>`).join("") : `<tr><td colspan="5" class="empty-state">No expenses found.</td></tr>`;

        renderShell("/expenses", "Expenses", "Cost & care", `
            <section class="page-head">
                <div><h1>Expenses</h1><p>Operational expenses across deliveries and vehicles.</p></div>
                <div class="actions"><button class="btn primary" id="btn-add-exp"><i data-lucide="plus"></i>Add expense</button></div>
            </section>
            <article class="card"><div class="table-scroll"><table class="data-table">
                <thead><tr><th>Type</th><th>Vehicle / Delivery</th><th>Date</th><th>Amount</th><th></th></tr></thead>
                <tbody>${rows}</tbody>
            </table></div></article>`);

        function openExpModal(x = null) {
            openModal(x ? "Edit expense" : "Add expense", `
                <div id="exp-err"></div>
                <form id="exp-form" class="spa-form cols-2">
                    ${x ? "" : `
                    <div class="spa-field"><label>Vehicle</label><select name="vehicleID" required>${vehicles.map(v => `<option value="${v.vehicleId}">${esc(v.plateNumber)}</option>`).join("")}</select></div>
                    <div class="spa-field"><label>Driver</label><select name="driverID" required>${drivers.map(d => `<option value="${d.driverId}">${esc(d.fullName)}</option>`).join("")}</select></div>
                    <div class="spa-field" style="grid-column:1/-1"><label>Delivery</label><select name="deliveryID" required>${deliveries.map(d => `<option value="${d.deliveryId}">#${d.deliveryId}</option>`).join("")}</select></div>`}
                    <div class="spa-field"><label>Expense type</label><input name="expenseType" value="${esc(x?.expenseType || "Toll")}" required /></div>
                    <div class="spa-field"><label>Amount</label><input name="amount" type="number" step="0.01" value="${x?.amount || 100}" required /></div>
                    <div class="spa-field" style="grid-column:1/-1"><label>Date</label><input name="expenseDate" type="date" value="${(x?.expenseDate || new Date().toISOString()).slice(0, 10)}" required /></div>
                    <div class="spa-field" style="grid-column:1/-1"><label>Description</label><input name="description" value="${esc(x?.description || "")}" /></div>
                    <div style="grid-column:1/-1"><button class="btn primary full" type="submit">${x ? "Save" : "Create"}</button></div>
                </form>`, (m) => {
                m.querySelector("#exp-form").onsubmit = async (e) => {
                    e.preventDefault();
                    const f = Object.fromEntries(new FormData(e.target).entries());
                    const payload = x
                        ? { expenseType: f.expenseType, amount: Number(f.amount), expenseDate: f.expenseDate, description: f.description }
                        : { vehicleID: Number(f.vehicleID), driverID: Number(f.driverID), deliveryID: Number(f.deliveryID), expenseType: f.expenseType, amount: Number(f.amount), expenseDate: f.expenseDate, description: f.description };
                    try {
                        await api(x ? `/api/expenses/${x.expenseID}` : "/api/expenses", { method: x ? "PUT" : "POST", body: JSON.stringify(payload) });
                        closeModal();
                        setFlash("ok", x ? "Expense updated." : "Expense created.");
                        pageExpenses();
                    } catch (err) {
                        m.querySelector("#exp-err").innerHTML = `<div class="alert err">${esc(err.message)}</div>`;
                    }
                };
            });
        }
        document.getElementById("btn-add-exp").onclick = () => openExpModal();
        document.querySelectorAll("[data-edit]").forEach(b => b.onclick = () => openExpModal(list.find(x => x.expenseID == b.dataset.edit)));
        document.querySelectorAll("[data-del]").forEach(b => b.onclick = () => {
            confirmModal("Delete expense", "Are you sure you want to delete this expense?", "Delete", async () => {
                await api(`/api/expenses/${b.dataset.del}`, { method: "DELETE" });
                setFlash("ok", "Expense deleted.");
                pageExpenses();
            });
        });
    }

    async function pageReports() {
        renderShell("/reports", "Reports", "Cost & care", `<div class="card">Loading fleet report...</div>`);
        const r = await api("/api/reports/fleet");

        const money = (v) => fmtMoney(v);
        const utilization = (r.utilization || []).map(u => `<tr>
            <td><b>${esc(u.plateNumber)}</b><small>${esc(u.vehicleName || "")}</small></td>
            <td><span class="status ${statusClass(u.status)}">${esc(u.status)}</span></td>
            <td>${u.deliveries} / ${u.completed} done</td>
            <td>${u.utilizationPercent}%</td>
            <td>${money(u.fuelCost)}</td>
            <td>${money(u.maintenanceCost)}</td>
            <td><b>${money(u.totalCost)}</b></td>
        </tr>`).join("") || `<tr><td colspan="7" class="empty-state">No vehicles.</td></tr>`;

        const drivers = (r.driverPerformance || []).map(d => `<tr>
            <td><b>${esc(d.fullName)}</b><small>${esc(d.employmentStatus)}</small></td>
            <td>${d.assigned}</td>
            <td>${d.completed}</td>
            <td>${d.failed}</td>
            <td>${d.onTimePercent}%</td>
            <td>${d.openComplaints}</td>
        </tr>`).join("") || `<tr><td colspan="6" class="empty-state">No drivers.</td></tr>`;

        const fuel = (r.fuel || []).map(f => `<tr>
            <td><b>${esc(f.plateNumber)}</b></td>
            <td>${f.refuels}</td>
            <td>${Number(f.litres).toLocaleString("en-US")} L</td>
            <td>${money(f.cost)}</td>
            <td>${money(f.averagePrice)}</td>
        </tr>`).join("") || `<tr><td colspan="5" class="empty-state">No fuel records in this range.</td></tr>`;

        const byType = (r.maintenanceByType || []).map(m => `<tr>
            <td><b>${esc(m.type)}</b></td>
            <td>${m.jobs}</td>
            <td>${money(m.cost)}</td>
        </tr>`).join("") || `<tr><td colspan="3" class="empty-state">No maintenance in this range.</td></tr>`;

        renderShell("/reports", "Reports", "Cost & care", `
            <section class="page-head">
                <div><h1>Fleet reports</h1><p>${fmtDate(r.from)} to ${fmtDate(r.to)} · ${r.daysInRange} days · ${r.totalVehicles} vehicles, ${r.totalDrivers} drivers</p></div>
            </section>
            <section class="stats">
                <article class="card stat"><div class="stat-top"><span>Total deliveries</span></div><strong>${r.totalDeliveries ?? 0}</strong><div class="stat-sub">Scheduled in this range</div></article>
                <article class="card stat"><div class="stat-top"><span>Fuel cost</span></div><strong>${money(r.fuelCost)}</strong><div class="stat-sub">${Number(r.fuelLitres || 0).toLocaleString("en-US")} litres</div></article>
                <article class="card stat"><div class="stat-top"><span>Maintenance cost</span></div><strong>${money(r.maintenanceCost)}</strong><div class="stat-sub">${r.maintenanceJobs ?? 0} jobs</div></article>
                <article class="card stat"><div class="stat-top"><span>Other expenses</span></div><strong>${money(r.otherExpenseCost)}</strong><div class="stat-sub">Tolls, allowances, washing</div></article>
                <article class="card stat" style="grid-column:1/-1"><div class="stat-top"><span>Grand total</span></div><strong>${money(r.grandTotal)}</strong><div class="stat-sub">Fuel + maintenance + expenses</div></article>
            </section>
            <article class="card">
                <div class="card-head"><div><h3>Vehicles</h3><p>Deliveries, utilization and cost per vehicle</p></div></div>
                <div class="table-scroll"><table class="data-table">
                    <thead><tr><th>Vehicle</th><th>Status</th><th>Deliveries</th><th>Utilization</th><th>Fuel</th><th>Maintenance</th><th>Total</th></tr></thead>
                    <tbody>${utilization}</tbody>
                </table></div>
            </article>
            <article class="card">
                <div class="card-head"><div><h3>Drivers</h3><p>Workload, punctuality and open issues</p></div></div>
                <div class="table-scroll"><table class="data-table">
                    <thead><tr><th>Driver</th><th>Assigned</th><th>Completed</th><th>Failed</th><th>On time</th><th>Open issues</th></tr></thead>
                    <tbody>${drivers}</tbody>
                </table></div>
            </article>
            <article class="card">
                <div class="card-head"><div><h3>Fuel</h3><p>Refuels and cost per vehicle</p></div></div>
                <div class="table-scroll"><table class="data-table">
                    <thead><tr><th>Vehicle</th><th>Refuels</th><th>Litres</th><th>Cost</th><th>Average price</th></tr></thead>
                    <tbody>${fuel}</tbody>
                </table></div>
            </article>
            <article class="card">
                <div class="card-head"><div><h3>Maintenance</h3><p>Jobs and cost by type</p></div></div>
                <div class="table-scroll"><table class="data-table">
                    <thead><tr><th>Type</th><th>Jobs</th><th>Cost</th></tr></thead>
                    <tbody>${byType}</tbody>
                </table></div>
            </article>`);
    }


    // ---------- Customer Portal (matches CustomerPortal/Index.cshtml) ----------
    async function pageCustomerDashboard() {
        renderShell("/customer", "My dashboard", "Dashboard", `<div class="card">Loading dashboard...</div>`);
        const d = await api("/api/customer/dashboard");
        const steps = ["Pending", "Assigned", "In transit", "Delivered"];
        const cur = d.current;
        const step = cur ? cur.progressStep : 0;

        const curHtml = !cur
            ? `<div class="empty-state">You have no active delivery right now.</div>`
            : `<ol class="steps" aria-label="Delivery progress">
                ${steps.map((s, i) => `<li class="${i < step ? "done" : i === step ? "now" : ""}">${s}</li>`).join("")}
              </ol>
              <div class="route-line">
                <div><span class="tile"><i data-lucide="map-pin"></i></span><span><small>Pickup</small><b>${esc(cur.delivery.pickupAddress)}</b></span></div>
                <div><span class="tile cyan"><i data-lucide="flag"></i></span><span><small>Drop-off</small><b>${esc(cur.delivery.deliveryAddress)}</b></span></div>
              </div>
              <dl class="kv">
                <div><dt>Delivery</dt><dd>${esc(cur.delivery.number)}</dd></div>
                <div><dt>Scheduled</dt><dd>${fmtDate(cur.delivery.scheduledDate)}</dd></div>
                <div><dt>Driver</dt><dd>${esc(cur.driverName || "Not assigned yet")}</dd></div>
                <div><dt>Vehicle</dt><dd>${esc(cur.vehicle || "Not assigned yet")}</dd></div>
              </dl>`;

        const rows = (d.recent || []).map(x => `<tr>
            <td><b>${esc(x.number || "#" + x.deliveryId)}</b></td>
            <td>${esc(x.pickupAddress)} → ${esc(x.deliveryAddress)}</td>
            <td>${fmtDate(x.scheduledDate)}</td>
            <td><span class="status ${statusClass(x.status)}">${esc(x.status)}</span></td>
        </tr>`).join("") || `<tr><td colspan="4" class="empty-state">No deliveries yet.</td></tr>`;

        renderShell("/customer", "My dashboard", "Dashboard", `
            <section class="page-head">
                <div><h1>Welcome, ${esc(d.customerName)}</h1><p>Here is what is happening with your deliveries.</p></div>
                <div class="actions"><a class="btn primary" href="#/customer/deliveries"><i data-lucide="plus"></i>Request a delivery</a></div>
            </section>
            ${d.total === 0 ? `<article class="card"><div class="empty-state"><span class="tile"><i data-lucide="package"></i></span><h3>No deliveries yet</h3><p>When you request your first delivery, you can follow it here.</p><a class="btn primary" href="#/customer/deliveries"><i data-lucide="plus"></i>Request a delivery</a></div></article>` : `
            <section class="stats">
                <article class="card stat"><div class="stat-top">Active deliveries <span class="tile cyan"><i data-lucide="truck"></i></span></div><strong>${d.active}</strong><div class="stat-sub">Pending, assigned or on the road</div></article>
                <article class="card stat"><div class="stat-top">Delivered <span class="tile"><i data-lucide="package-check"></i></span></div><strong>${d.delivered}</strong><div class="stat-sub">Completed deliveries</div></article>
                <article class="card stat"><div class="stat-top">Cancelled <span class="tile grey"><i data-lucide="package-x"></i></span></div><strong>${d.cancelled}</strong><div class="stat-sub">Cancelled or failed</div></article>
                <article class="card stat"><div class="stat-top">Total deliveries <span class="tile yellow"><i data-lucide="layers"></i></span></div><strong>${d.total}</strong><div class="stat-sub">All time</div></article>
            </section>
            <section class="portal-grid">
                <div class="portal-stack">
                    <article class="card">
                        <div class="card-head"><div><h3>Current delivery</h3><p>Your latest active delivery</p></div></div>
                        ${curHtml}
                    </article>
                    <article class="card">
                        <div class="card-head"><div><h3>Recent deliveries</h3><p>Your last 10 deliveries</p></div><a class="link" href="#/customer/deliveries">View all<i data-lucide="arrow-up-right"></i></a></div>
                        <div class="table-scroll"><table class="data-table">
                            <thead><tr><th>Delivery</th><th>Pickup to drop-off</th><th>Date</th><th>Status</th></tr></thead>
                            <tbody>${rows}</tbody>
                        </table></div>
                    </article>
                </div>
            </section>`}`);
    }

    async function pageCustomerDeliveries() {
        renderShell("/customer/deliveries", "My deliveries", "My account", `<div class="card">Loading deliveries...</div>`);
        const list = await api("/api/customer/deliveries");
        const prices = await governoratePrices();
        const rows = list.length ? list.map(d => `<tr>
            <td><b>${esc(d.number || "#" + d.deliveryId)}</b><small>${fmtDate(d.scheduledDate)}</small></td>
            <td>${esc(d.pickupAddress)} → ${esc(d.deliveryAddress)}</td>
            <td>${esc(d.governorate || "—")}</td>
            <td>${fmtMoney(d.totalPrice)}</td>
            <td><span class="status ${statusClass(d.status)}">${esc(d.status)}</span></td>
            <td><div class="row-actions">
                <button class="btn sm" data-cdet="${d.deliveryId}">Details</button>
                ${!d.hasPayment && d.totalPrice > 0 && d.status !== "Cancelled" ? `<button class="btn sm primary" data-cpay="${d.deliveryId}">Pay</button>` : ""}
                ${d.status === "Pending" ? `<button class="btn sm" data-cedit="${d.deliveryId}" ${d.hasPayment ? "disabled title=\"Paid already, so it can no longer be edited\"" : ""}>Edit</button><button class="btn sm" data-ccancel="${d.deliveryId}">Cancel</button>` : ""}
            </div></td>
        </tr>`).join("") : `<tr><td colspan="6" class="empty-state">No deliveries yet.</td></tr>`;

        renderShell("/customer/deliveries", "My deliveries", "My account", `
            <section class="page-head">
                <div><h1>My deliveries</h1><p>Request a delivery, pay it, then follow it here.</p></div>
                <div class="actions"><button class="btn primary" id="btn-req-del"><i data-lucide="plus"></i>Request delivery</button></div>
            </section>
            <article class="card"><div class="table-scroll"><table class="data-table">
                <thead><tr><th>Delivery</th><th>Route</th><th>Governorate</th><th>Price</th><th>Status</th><th></th></tr></thead>
                <tbody>${rows}</tbody>
            </table></div></article>`);

        document.querySelectorAll("[data-cdet]").forEach(b => b.onclick = async () => {
            const det = await api(`/api/customer/deliveries/${b.dataset.cdet}`);
            const itemRows = (det.items || []).map(i => `<tr><td>${esc(i.name)}</td><td>${i.quantity}</td><td>${i.weightKg} kg</td></tr>`).join("") || `<tr><td colspan="3" class="empty-state">No items</td></tr>`;
            const histRows = (det.history || []).map(h => `<tr><td><span class="status ${statusClass(h.status)}">${esc(h.status)}</span></td><td>${fmtDate(h.at)}</td><td>${esc(h.notes || "—")}</td></tr>`).join("") || `<tr><td colspan="3" class="empty-state">No history</td></tr>`;
            openModal(`Delivery ${det.delivery.number}`, `
                <dl class="kv" style="margin-bottom:16px">
                    <div><dt>Status</dt><dd><span class="status ${statusClass(det.delivery.status)}">${esc(det.delivery.status)}</span></dd></div>
                    <div><dt>Scheduled</dt><dd>${fmtDate(det.delivery.scheduledDate)}</dd></div>
                    <div><dt>Governorate</dt><dd>${esc(det.delivery.governorate || "—")}</dd></div>
                    <div><dt>Price</dt><dd>${fmtMoney(det.delivery.totalPrice)}</dd></div>
                    <div><dt>Driver</dt><dd>${esc(det.driverName || "Not assigned yet")}</dd></div>
                    <div><dt>Vehicle</dt><dd>${esc(det.vehicle || "Not assigned yet")}</dd></div>
                </dl>
                <h4 style="margin-bottom:8px">Items</h4>
                <div class="table-scroll" style="margin-bottom:16px"><table class="data-table"><thead><tr><th>Item</th><th>Qty</th><th>Weight</th></tr></thead><tbody>${itemRows}</tbody></table></div>
                <h4 style="margin-bottom:8px">Status history</h4>
                <div class="table-scroll"><table class="data-table"><thead><tr><th>Status</th><th>At</th><th>Notes</th></tr></thead><tbody>${histRows}</tbody></table></div>
            `);
        });

        document.querySelectorAll("[data-cedit]").forEach(b => b.onclick = async () => {
            const det = await api(`/api/customer/deliveries/${b.dataset.cedit}`);
            const item = (det.items && det.items[0]) || { name: "", quantity: 1, weightKg: 5 };
            const currentGov = det.delivery.governorate || (prices.length ? prices[0].governorate : "");
            openModal(`Edit ${det.delivery.number}`, `
                <div id="ced-err"></div>
                <form id="ced-form" class="spa-form cols-2">
                    <div class="spa-field"><label>Pickup address</label><input name="pickupAddress" value="${esc(det.delivery.pickupAddress)}" required /></div>
                    <div class="spa-field"><label>Drop-off address</label><input name="deliveryAddress" value="${esc(det.delivery.deliveryAddress)}" required /></div>
                    <div class="spa-field"><label>Pickup date & time</label><input name="scheduledDate" type="datetime-local" value="${fmtDateTimeInput(det.delivery.scheduledDate)}" required /></div>
                    <div class="spa-field"><label>Governorate (sets the price)</label>
                        <select name="governorate" required>${governorateOptions(prices, currentGov)}</select>
                    </div>
                    <div class="spa-field"><label>Priority</label><select name="priority">${["Low", "Normal", "High", "Urgent"].map(p => `<option value="${p}" ${det.delivery.priority === p ? "selected" : ""}>${p}</option>`).join("")}</select></div>
                    <div class="spa-field"><label>Item name</label><input name="itemName" value="${esc(item.name)}" required /></div>
                    <div class="spa-field"><label>Quantity</label><input name="quantity" type="number" min="1" value="${item.quantity || 1}" required /></div>
                    <div class="spa-field"><label>Total weight (kg)</label><input name="totalWeight" type="number" step="0.1" min="0.1" value="${item.weightKg || 5}" required /></div>
                    <div class="spa-field" style="grid-column:1/-1"><label>New price</label>
                        <div id="ced-price" style="font-weight:800;color:var(--violet);font-size:18px">${fmtMoney(priceOf(prices, currentGov))}</div>
                    </div>
                    <div style="grid-column:1/-1"><button class="btn primary full" type="submit">Save changes</button></div>
                </form>`, (m) => {
                const govSelect = m.querySelector('[name=governorate]');
                govSelect.onchange = () => {
                    m.querySelector("#ced-price").textContent = fmtMoney(priceOf(prices, govSelect.value));
                };
                m.querySelector("#ced-form").onsubmit = async (e) => {
                    e.preventDefault();
                    const f = Object.fromEntries(new FormData(e.target).entries());
                    try {
                        await api(`/api/customer/deliveries/${det.delivery.deliveryId}`, {
                            method: "PUT",
                            body: JSON.stringify({
                                pickupAddress: f.pickupAddress,
                                deliveryAddress: f.deliveryAddress,
                                scheduledDate: f.scheduledDate,
                                governorate: f.governorate,
                                priority: f.priority,
                                itemName: f.itemName,
                                quantity: Number(f.quantity),
                                totalWeight: Number(f.totalWeight)
                            })
                        });
                        closeModal();
                        setFlash("ok", "Delivery updated.");
                        pageCustomerDeliveries();
                    } catch (err) { m.querySelector("#ced-err").innerHTML = `<div class="alert err">${esc(err.message)}</div>`; }
                };
            });
        });

        document.querySelectorAll("[data-ccancel]").forEach(b => b.onclick = () => {
            const deliv = list.find(x => x.deliveryId == b.dataset.ccancel);
            const paid = deliv?.hasPayment
                ? ` This delivery is already paid (${fmtMoney(deliv?.totalPrice)}), so the office will refund it.`
                : "";
            confirmModal("Cancel delivery", `Cancel ${deliv?.number || "this delivery"}?${paid} You can only cancel while the delivery is still Pending.`, "Cancel delivery", async () => {
                try {
                    const res = await api(`/api/customer/deliveries/${b.dataset.ccancel}/cancel`, { method: "POST" });
                    setFlash("ok", res?.message || "Delivery cancelled.");
                } catch (err) {
                    setFlash("err", err.message);
                }
                pageCustomerDeliveries();
            });
        });

        document.querySelectorAll("[data-cpay]").forEach(b => b.onclick = () => {
            const deliv = list.find(x => x.deliveryId == b.dataset.cpay);
            openModal(`Pay ${deliv?.number || "#" + b.dataset.cpay}`, `
                <div id="cpay-err"></div>
                <div style="padding:12px 14px;border-radius:var(--r-sm);background:var(--violet-50);margin-bottom:14px">
                    <small style="color:var(--muted);display:block">Fixed price for ${esc(deliv?.governorate || "this governorate")}</small>
                    <strong style="font-size:20px;color:var(--violet)">${fmtMoney(deliv?.totalPrice)}</strong>
                </div>
                <p style="color:var(--muted);margin-bottom:12px">The price is fixed by governorate and does not change with weight. Your payment is recorded as paid immediately, and the order goes to the team.</p>
                <form id="cpay-form" class="spa-form">
                    <div class="spa-field"><label>Payment method</label>
                        <select name="method"><option value="Cash">Cash</option><option value="BankTransfer">Bank transfer</option></select>
                    </div>
                    <button class="btn primary full" type="submit">Pay ${fmtMoney(deliv?.totalPrice)}</button>
                </form>`, (m) => {
                m.querySelector("#cpay-form").onsubmit = async (e) => {
                    e.preventDefault();
                    try {
                        await api(`/api/customer/deliveries/${b.dataset.cpay}/pay`, {
                            method: "POST",
                            body: JSON.stringify(Object.fromEntries(new FormData(e.target).entries()))
                        });
                        closeModal();
                        setFlash("ok", "Payment recorded. Your order is confirmed.");
                        pageCustomerDeliveries();
                    } catch (err) { m.querySelector("#cpay-err").innerHTML = `<div class="alert err">${esc(err.message)}</div>`; }
                };
            });
        });

        document.getElementById("btn-req-del").onclick = () => {
            const defaultGov = prices.length ? prices[0].governorate : "";
            openModal("Request a delivery", `
                <div id="creq-err"></div>
                <form id="creq-form" class="spa-form cols-2">
                    <div class="spa-field"><label>Pickup address</label><input name="pickupAddress" required /></div>
                    <div class="spa-field"><label>Drop-off address</label><input name="deliveryAddress" required /></div>
                    <div class="spa-field"><label>Pickup date & time</label><input name="scheduledDate" type="datetime-local" value="${fmtDateTimeInput()}" required /></div>
                    <div class="spa-field"><label>Governorate (sets the price)</label>
                        <select name="governorate" required>${governorateOptions(prices, defaultGov)}</select>
                    </div>
                    <div class="spa-field"><label>Priority</label><select name="priority"><option value="Low">Low</option><option value="Normal" selected>Normal</option><option value="High">High</option><option value="Urgent">Urgent</option></select></div>
                    <div class="spa-field"><label>Item name</label><input name="itemName" required /></div>
                    <div class="spa-field"><label>Quantity</label><input name="quantity" type="number" min="1" value="1" required /></div>
                    <div class="spa-field"><label>Total weight (kg)</label><input name="totalWeight" type="number" step="0.1" min="0.1" value="5" required /></div>
                    <div class="spa-field" style="grid-column:1/-1"><label>Delivery price</label>
                        <div id="creq-price" style="font-weight:800;color:var(--violet);font-size:20px">${fmtMoney(priceOf(prices, defaultGov))}</div>
                        <small>Fixed per governorate. You pay it on the next step, before the order is confirmed.</small>
                    </div>
                    <div style="grid-column:1/-1"><button class="btn primary full" type="submit">Continue to payment</button></div>
                </form>`, (m) => {
                const govSelect = m.querySelector('[name=governorate]');
                govSelect.onchange = () => {
                    m.querySelector("#creq-price").textContent = fmtMoney(priceOf(prices, govSelect.value));
                };

                m.querySelector("#creq-form").onsubmit = (e) => {
                    e.preventDefault();
                    const f = Object.fromEntries(new FormData(e.target).entries());
                    const total = priceOf(prices, f.governorate);

                    m.querySelector("#modal-body").innerHTML = `
                        <div id="creq2-err"></div>
                        <div style="padding:14px 16px;border-radius:var(--r-sm);background:var(--violet-50);margin-bottom:14px">
                            <small style="color:var(--muted);display:block">Total to pay now · ${esc(f.governorate)}</small>
                            <strong style="font-size:24px;color:var(--violet)">${fmtMoney(total)}</strong>
                        </div>
                        <dl class="kv" style="margin-bottom:16px">
                            <div><dt>From</dt><dd>${esc(f.pickupAddress)}</dd></div>
                            <div><dt>To</dt><dd>${esc(f.deliveryAddress)}</dd></div>
                            <div><dt>Pickup</dt><dd>${esc(f.scheduledDate)}</dd></div>
                            <div><dt>Item</dt><dd>${esc(f.itemName)} x ${esc(f.quantity)} · ${esc(f.totalWeight)} kg</dd></div>
                        </dl>
                        <form id="creq2-form" class="spa-form">
                            <div class="spa-field"><label>Payment method</label>
                                <select name="method"><option value="Cash">Cash</option><option value="BankTransfer">Bank transfer</option></select>
                            </div>
                            <button class="btn primary full" type="submit">Pay ${fmtMoney(total)} and confirm order</button>
                        </form>`;

                    m.querySelector("#creq2-form").onsubmit = async (ev) => {
                        ev.preventDefault();
                        const method = new FormData(ev.target).get("method");
                        try {
                            await api(`/api/customer/deliveries?method=${encodeURIComponent(method)}`, {
                                method: "POST",
                                body: JSON.stringify({
                                    pickupAddress: f.pickupAddress,
                                    deliveryAddress: f.deliveryAddress,
                                    scheduledDate: f.scheduledDate,
                                    governorate: f.governorate,
                                    priority: f.priority,
                                    itemName: f.itemName,
                                    quantity: Number(f.quantity),
                                    totalWeight: Number(f.totalWeight)
                                })
                            });
                            closeModal();
                            setFlash("ok", "Paid. Your delivery is confirmed and with the team.");
                            pageCustomerDeliveries();
                        } catch (err) {
                            m.querySelector("#creq2-err").innerHTML = `<div class="alert err">${esc(err.message)}</div>`;
                        }
                    };
                };
            });
        };
    }

    // ---------- Driver Portal (matches DriverPortal/Index.cshtml) ----------
    async function pageDriverDashboard() {
        renderShell("/driver", "My dashboard", "Dashboard", `<div class="card">Loading dashboard...</div>`);
        const d = await api("/api/driver/dashboard");
        const todayStr = new Date().toLocaleDateString("en-US", { weekday: "long", day: "numeric", month: "long", year: "numeric" });
        const licBanner = d.licenseWarning === "Expired"
            ? `<div class="banner bad" role="alert"><i data-lucide="octagon-alert"></i><span>Your licence expired on ${fmtDate(d.licenseExpiry)}. You cannot start deliveries until it is renewed.</span></div>`
            : d.licenseWarning === "ExpiringSoon"
                ? `<div class="banner warn" role="alert"><i data-lucide="alert-triangle"></i><span>Your licence expires in ${d.licenseDaysLeft} day(s) (${fmtDate(d.licenseExpiry)}). Please renew it soon.</span></div>`
                : "";
        const shiftText = d.todayShift && d.todayShift.start && d.todayShift.end
            ? `${new Date(d.todayShift.start).toLocaleTimeString([], { hour: "2-digit", minute: "2-digit" })} - ${new Date(d.todayShift.end).toLocaleTimeString([], { hour: "2-digit", minute: "2-digit" })}`
            : "No shift";
        const rows = (d.todayDeliveries || []).map(x => `<tr>
            <td><b>#${x.deliveryId}</b><small>${esc(x.customerName || "")}</small></td>
            <td>${esc(x.pickupAddress)} → ${esc(x.deliveryAddress)}</td>
            <td><span class="status ${statusClass(x.status)}">${esc(x.status)}</span></td>
        </tr>`).join("") || `<tr><td colspan="3" class="empty-state">No deliveries today.</td></tr>`;

        renderShell("/driver", "My dashboard", "Dashboard", `
            <section class="page-head">
                <div>
                    <h1>Welcome, ${esc(d.driverName)}</h1>
                    <div class="sub"><span>${esc(todayStr)}</span> <span class="status ${statusClass(d.employmentStatus)}">${esc(d.employmentStatus)}</span></div>
                </div>
                <div class="actions"><a class="btn primary" href="#/driver/issues"><i data-lucide="alert-triangle"></i>Report an issue</a></div>
            </section>
            ${licBanner}
            <section class="stats">
                <article class="card stat"><div class="stat-top">Today's deliveries <span class="tile"><i data-lucide="package"></i></span></div><strong>${d.todayCount}</strong></article>
                <article class="card stat"><div class="stat-top">Completed today <span class="tile cyan"><i data-lucide="package-check"></i></span></div><strong>${d.completedToday}</strong></article>
                <article class="card stat"><div class="stat-top">Remaining <span class="tile yellow"><i data-lucide="timer"></i></span></div><strong>${d.remaining}</strong></article>
                <article class="card stat"><div class="stat-top">Today's shift <span class="tile grey"><i data-lucide="calendar-clock"></i></span></div><strong style="font-size:24px">${esc(shiftText)}</strong></article>
            </section>
            <section class="portal-grid">
                <div class="portal-stack">
                    <article class="card">
                        <div class="card-head"><div><h3>Today's deliveries</h3></div><a class="link" href="#/driver/deliveries">Manage <i data-lucide="arrow-up-right"></i></a></div>
                        <div class="table-scroll"><table class="data-table">
                            <thead><tr><th>Delivery</th><th>Route</th><th>Status</th></tr></thead>
                            <tbody>${rows}</tbody>
                        </table></div>
                    </article>
                </div>
                <div class="portal-stack">
                    <article class="card">
                        <div class="card-head"><div><h3>Assigned vehicle</h3></div></div>
                        ${d.vehicle ? `<dl class="kv">
                            <div><dt>Plate</dt><dd>${esc(d.vehicle.plate)}</dd></div>
                            <div><dt>Type</dt><dd>${esc(d.vehicle.type)}</dd></div>
                            <div><dt>Capacity</dt><dd>${d.vehicle.capacityKg} kg</dd></div>
                            <div><dt>Status</dt><dd>${esc(d.vehicle.status)}</dd></div>
                        </dl>` : `<div class="empty-state">No vehicle assigned.</div>`}
                    </article>
                    <article class="card">
                        <div class="card-head"><div><h3>Licence</h3></div></div>
                        <dl class="kv">
                            <div><dt>Number</dt><dd>${esc(d.licenseNumber)}</dd></div>
                            <div><dt>Expires</dt><dd>${fmtDate(d.licenseExpiry)}</dd></div>
                        </dl>
                    </article>
                </div>
            </section>`);
    }

    async function pageDriverDeliveries() {
        renderShell("/driver/deliveries", "My deliveries", "My work", `<div class="card">Loading deliveries...</div>`);
        const list = await api("/api/driver/deliveries");
        const rows = list.length ? list.map(d => `<tr>
            <td><b>#${d.deliveryId}</b><small>${esc(d.customerName || "")}</small></td>
            <td>${esc(d.pickupAddress)} → ${esc(d.deliveryAddress)}</td>
            <td><span class="status ${statusClass(d.status)}">${esc(d.status)}</span></td>
            <td><div class="row-actions">
                ${d.status === "Assigned" ? `<button class="btn sm primary" data-act="start" data-id="${d.deliveryId}">Start</button>` : ""}
                ${d.status === "InTransit" ? `<button class="btn sm primary" data-act="deliver" data-id="${d.deliveryId}">Mark delivered</button><button class="btn sm" data-act="fail" data-id="${d.deliveryId}">Fail</button>` : ""}
            </div></td>
        </tr>`).join("") : `<tr><td colspan="4" class="empty-state">No assigned deliveries.</td></tr>`;
        renderShell("/driver/deliveries", "My deliveries", "My work", `
            <section class="page-head"><div><h1>My deliveries</h1></div></section>
            <article class="card"><div class="table-scroll"><table class="data-table">
                <thead><tr><th>Delivery</th><th>Route</th><th>Status</th><th></th></tr></thead>
                <tbody>${rows}</tbody>
            </table></div></article>`);
        document.querySelectorAll("[data-act]").forEach(b => {
            b.onclick = () => {
                const act = b.dataset.act;
                const id = b.dataset.id;
                if (act === "fail") {
                    openModal(`Fail delivery #${id}`, `
                        <div id="dfail-err"></div>
                        <form id="dfail-form" class="spa-form">
                            <div class="spa-field"><label>Failure reason</label><input name="reason" value="Customer unavailable" required /></div>
                            <button class="btn primary full" type="submit">Submit</button>
                        </form>`, (m) => {
                        m.querySelector("#dfail-form").onsubmit = async (e) => {
                            e.preventDefault();
                            try {
                                await api(`/api/driver/deliveries/${id}/fail`, { method: "POST", body: JSON.stringify(Object.fromEntries(new FormData(e.target).entries())) });
                                closeModal();
                                setFlash("ok", "Delivery marked as failed.");
                                pageDriverDeliveries();
                            } catch (err) {
                                m.querySelector("#dfail-err").innerHTML = `<div class="alert err">${esc(err.message)}</div>`;
                            }
                        };
                    });
                } else {
                    confirmModal(
                        act === "start" ? "Start delivery" : "Complete delivery",
                        `Mark delivery #${id} as ${act === "start" ? "In Transit" : "Delivered"}?`,
                        "Confirm",
                        async () => {
                            await api(`/api/driver/deliveries/${id}/${act}`, { method: "POST" });
                            setFlash("ok", "Delivery updated.");
                            pageDriverDeliveries();
                        }
                    );
                }
            };
        });
    }

    async function pageDriverIssues() {
        renderShell("/driver/issues", "Report an issue", "My work", `<div class="card">Loading...</div>`);
        const [list, myDeliveries] = await Promise.all([api("/api/driver/issues"), api("/api/driver/deliveries")]);

        // The vehicles this driver has actually been given, taken from their own deliveries.
        const vehicleMap = new Map();
        (myDeliveries || []).forEach(d => {
            if (d.vehicleId && !vehicleMap.has(d.vehicleId)) vehicleMap.set(d.vehicleId, d.vehiclePlate || `Vehicle ${d.vehicleId}`);
        });
        const myVehicles = [...vehicleMap.entries()].map(([id, plate]) => ({ id, plate }));
        const rows = list.length ? list.map(i => `<tr>
            <td><b>${esc(i.issueType)} · ${esc(i.severity)}</b><small>${esc(i.description || "")}</small></td>
            <td>${esc(i.vehiclePlate || "—")}</td>
            <td><span class="status ${statusClass(i.status)}">${esc(i.status)}</span></td>
            <td>${esc(i.resolutionNotes || "—")}</td>
            <td>${fmtDate(i.createdAt)}</td>
        </tr>`).join("") : `<tr><td colspan="5" class="empty-state">No issues reported yet.</td></tr>`;
        renderShell("/driver/issues", "Report an issue", "My work", `
            <section class="page-head">
                <div><h1>Report an issue</h1></div>
                <div class="actions"><button class="btn primary" id="btn-rep-issue"><i data-lucide="alert-triangle"></i>New issue</button></div>
            </section>
            <article class="card"><div class="table-scroll"><table class="data-table">
                <thead><tr><th>Issue</th><th>Vehicle</th><th>Status</th><th>Resolution</th><th>Reported</th></tr></thead>
                <tbody>${rows}</tbody>
            </table></div></article>`);
        document.getElementById("btn-rep-issue").onclick = () => {
            openModal("Report vehicle issue", `
                <div id="iss-err"></div>
                <form id="iss-form" class="spa-form cols-2">
                    <div class="spa-field"><label>Vehicle</label>
                        <select name="vehiclePick" ${myVehicles.length ? "required" : ""}>
                            ${myVehicles.length
                                ? myVehicles.map(v => `<option value="${v.id}">${esc(v.plate)}</option>`).join("")
                                : `<option value="">No vehicle assigned to you yet</option>`}
                        </select>
                    </div>
                    <div class="spa-field"><label>Delivery (optional)</label>
                        <select name="deliveryPick">
                            <option value="">No delivery</option>
                            ${(myDeliveries || []).map(d => `<option value="${d.deliveryId}">${esc(d.number)} · ${esc(d.deliveryAddress)}</option>`).join("")}
                        </select>
                    </div>
                    <div class="spa-field"><label>Issue type</label><select name="issueType">${["Engine", "Brakes", "Tyres", "Electrical", "BodyDamage", "Cleanliness", "Other"].map(t => `<option value="${t}">${t}</option>`).join("")}</select></div>
                    <div class="spa-field"><label>Severity</label><select name="severity">${["Low", "Medium", "High", "Critical"].map(s => `<option value="${s}" ${s === "Medium" ? "selected" : ""}>${s}</option>`).join("")}</select></div>
                    <div class="spa-field" style="grid-column:1/-1"><label>Description (min 10 chars)</label><textarea name="description" rows="3" minlength="10" required></textarea></div>
                    <div style="grid-column:1/-1"><button class="btn primary full" type="submit">Submit</button></div>
                </form>`, (m) => {
                m.querySelector("#iss-form").onsubmit = async (e) => {
                    e.preventDefault();
                    const f = Object.fromEntries(new FormData(e.target).entries());
                    // The ids are taken from what was picked in the two dropdowns.
                    if (!f.vehiclePick) {
                        m.querySelector("#iss-err").innerHTML = `<div class="alert err">Choose a vehicle.</div>`;
                        return;
                    }
                    const payload = {
                        vehicleId: Number(f.vehiclePick),
                        deliveryId: f.deliveryPick ? Number(f.deliveryPick) : null,
                        issueType: f.issueType,
                        severity: f.severity,
                        description: f.description
                    };
                    try {
                        await api("/api/driver/issues", { method: "POST", body: JSON.stringify(payload) });
                        closeModal();
                        setFlash("ok", "Issue reported.");
                        pageDriverIssues();
                    } catch (err) {
                        m.querySelector("#iss-err").innerHTML = `<div class="alert err">${esc(err.message)}</div>`;
                    }
                };
            });
        };
    }

    async function pageProfile() {
        renderShell("/profile", "My Profile", "My Profile", `<div class="card">Loading profile...</div>`);
        const p = await api("/api/profile");
        const initials = (p.fullName || p.email || "U").split(/\s+/).filter(Boolean).slice(0, 2).map(x => x[0].toUpperCase()).join("") || "U";
        const roleDisplay = (p.roles && p.roles[0]) || "User";
        renderShell("/profile", "My Profile", "My Profile", `
            <section class="page-head">
                <div><h1>My Profile</h1><p>Your FleetOps account details and role information.</p></div>
                <div class="actions"><button class="btn primary" id="btn-open-pw"><i data-lucide="key-round"></i>Change password</button></div>
            </section>
            <article class="card" style="margin-bottom:16px">
                <div style="display:flex;align-items:center;gap:16px;flex-wrap:wrap;padding-bottom:18px;border-bottom:1px solid var(--line);margin-bottom:20px">
                    <span class="avatar" style="width:56px;height:56px;font-size:18px">${esc(initials)}</span>
                    <div style="flex:1;min-width:180px">
                        <h2 style="font-size:20px;font-weight:800">${esc(p.fullName || p.email)}</h2>
                        <p style="color:var(--muted)">${esc(p.email)}</p>
                    </div>
                    <div style="display:flex;gap:8px;align-items:center">
                        <span class="chip violet">${esc(roleDisplay)}</span>
                        <span class="status ${p.isActive ? "done" : "pending"}">${p.isActive ? "Active" : "Inactive"}</span>
                    </div>
                </div>
                <div class="card-head"><div><h3>Account information</h3><p>Login and profile details</p></div></div>
                <dl class="facts-grid">
                    <div><dt>Full name</dt><dd>${esc(p.fullName || "—")}</dd></div>
                    <div><dt>Email address</dt><dd>${esc(p.email || "—")}</dd></div>
                    <div><dt>Phone number</dt><dd>${esc(p.phoneNumber || "Not provided")}</dd></div>
                    <div><dt>Assigned role</dt><dd>${esc(roleDisplay)}</dd></div>
                    <div><dt>Account created</dt><dd>${fmtDate(p.createdAt)}</dd></div>
                </dl>
            </article>
            <article class="card">
                <div class="card-head"><div><h3>Edit profile</h3><p>Update your name or phone number</p></div></div>
                <form id="prof-form" class="spa-form cols-2">
                    <div class="spa-field"><label>Full name</label><input name="fullName" value="${esc(p.fullName || "")}" required /></div>
                    <div class="spa-field"><label>Phone number</label><input name="phoneNumber" value="${esc(p.phoneNumber || "")}" /></div>
                    <div style="grid-column:1/-1"><button class="btn primary" type="submit">Save changes</button></div>
                </form>
            </article>`);
        document.getElementById("prof-form").onsubmit = async (e) => {
            e.preventDefault();
            try {
                await api("/api/profile", { method: "PUT", body: JSON.stringify(Object.fromEntries(new FormData(e.target).entries())) });
                state.user = await api("/api/account/me");
                setFlash("ok", "Profile updated.");
                pageProfile();
            } catch (err) { setFlash("err", err.message); pageProfile(); }
        };
        document.getElementById("btn-open-pw").onclick = () => {
            openModal("Change password", `
                <div id="mpw-err"></div>
                <form id="mpw-form" class="spa-form">
                    <div class="spa-field"><label>Current password</label><input name="currentPassword" type="password" required /></div>
                    <div class="spa-field"><label>New password</label><input name="newPassword" type="password" minlength="6" required /></div>
                    <div class="spa-field"><label>Confirm new password</label><input name="confirmPassword" type="password" minlength="6" required /></div>
                    <button class="btn primary full" type="submit">Update password</button>
                </form>`, (m) => {
                m.querySelector("#mpw-form").onsubmit = async (e) => {
                    e.preventDefault();
                    try {
                        await api("/api/account/change-password", { method: "POST", body: JSON.stringify(Object.fromEntries(new FormData(e.target).entries())) });
                        closeModal();
                        setFlash("ok", "Password changed.");
                        pageProfile();
                    } catch (err) { m.querySelector("#mpw-err").innerHTML = `<div class="alert err">${esc(err.message)}</div>`; }
                };
            });
        };
    }

    async function pageCustomerPayments() {
        renderShell("/customer/payments", "Payment History", "My account", `<div class="card">Loading payments...</div>`);
        const list = await api("/api/customer/payments");
        const rows = list.length ? list.map(p => `<tr>
            <td>#${p.paymentId}</td>
            <td>#${p.deliveryId}</td>
            <td>${fmtMoney(p.amount)}</td>
            <td>${esc(p.method)}</td>
            <td><span class="status ${statusClass(p.status)}">${esc(p.status)}</span></td>
            <td>${fmtDate(p.paymentDate)}</td>
            <td><button class="btn sm" data-pdet="${p.paymentId}">Details</button></td>
        </tr>`).join("") : `<tr><td colspan="7" class="empty-state">No payments yet.</td></tr>`;

        renderShell("/customer/payments", "Payment History", "My account", `
            <section class="page-head"><div><h1>Payment History</h1><p>View all your delivery payments and their statuses.</p></div></section>
            <article class="card"><div class="table-scroll"><table class="data-table">
                <thead><tr><th>Payment</th><th>Delivery</th><th>Amount</th><th>Method</th><th>Status</th><th>Date</th><th></th></tr></thead>
                <tbody>${rows}</tbody>
            </table></div></article>`);

        document.querySelectorAll("[data-pdet]").forEach(b => b.onclick = () => {
            const p = list.find(x => x.paymentId == b.dataset.pdet);
            if (!p) return;
            openModal(`Payment #${p.paymentId}`, `
                <dl class="kv">
                    <div><dt>Delivery</dt><dd>#${p.deliveryId}</dd></div>
                    <div><dt>Amount</dt><dd>${fmtMoney(p.amount)}</dd></div>
                    <div><dt>Method</dt><dd>${esc(p.method)}</dd></div>
                    <div><dt>Status</dt><dd><span class="status ${statusClass(p.status)}">${esc(p.status)}</span></dd></div>
                    <div><dt>Date</dt><dd>${fmtDate(p.paymentDate)}</dd></div>
                    <div><dt>Reference</dt><dd>${esc(p.transactionReference || "—")}</dd></div>
                    <div class="wide"><dt>Notes</dt><dd>${esc(p.notes || "—")}</dd></div>
                </dl>`);
        });
    }

    async function pagePayments() {
        renderShell("/payments", "Payments", "Cost & care", `<div class="card">Loading payments...</div>`);
        const [list, deliveries] = await Promise.all([api("/api/payments"), api("/api/deliveries")]);
        const isAdmin = hasRole("Admin");
        const deliveryOf = (p) => deliveries.find(d => d.deliveryId === p.deliveryId);
        const rows = list.length ? list.map(p => `<tr>
            <td>#${p.paymentId}</td>
            <td>#${p.deliveryId}</td>
            <td>${esc(p.customerName || "—")}</td>
            <td>${fmtMoney(p.amount)}</td>
            <td>${esc(p.method)}</td>
            <td><span class="status ${statusClass(p.status)}">${esc(p.status)}</span></td>
            <td>${fmtDate(p.paymentDate)}</td>
            <td><div class="row-actions">
                <button class="btn sm" data-pview="${p.paymentId}">View</button>
                ${isAdmin ? `<button class="btn sm" data-pedit="${p.paymentId}">Edit</button>${deliveryOf(p)?.status === "Pending" ? `<button class="btn sm" data-pdel="${p.paymentId}">Delete</button>` : ""}` : ""}
            </div></td>
        </tr>`).join("") : `<tr><td colspan="8" class="empty-state">No payment records found.</td></tr>`;

        renderShell("/payments", "Payments", "Cost & care", `
            <section class="page-head">
                <div><h1>Payments</h1><p>Manage delivery payments and payment records.</p></div>
                <div class="actions">${isAdmin ? `<button class="btn primary" id="btn-add-pay"><i data-lucide="plus"></i>Record Payment</button>` : ""}</div>
            </section>
            <article class="card"><div class="table-scroll"><table class="data-table">
                <thead><tr><th>Payment ID</th><th>Delivery</th><th>Customer</th><th>Amount</th><th>Method</th><th>Status</th><th>Date</th><th>Actions</th></tr></thead>
                <tbody>${rows}</tbody>
            </table></div></article>`);

        function openPayModal(p = null) {
            openModal(p ? `Edit Payment #${p.paymentId}` : "Record Payment", `
                <div id="pay-err"></div>
                <form id="pay-form" class="spa-form cols-2">
                    <div class="spa-field" style="grid-column:1/-1"><label>Delivery</label>
                        <select name="deliveryId" required>${deliveries.map(d => `<option value="${d.deliveryId}" ${p?.deliveryId == d.deliveryId ? "selected" : ""}>#${d.deliveryId} · ${esc(d.customerName || d.deliveryAddress)}</option>`).join("")}</select>
                    </div>
                    <div class="spa-field"><label>Amount (EGP)</label><input name="amount" type="number" step="0.01" min="0.01" value="${p?.amount || 100}" required /></div>
                    <div class="spa-field"><label>Date</label><input name="paymentDate" type="date" value="${(p?.paymentDate || new Date().toISOString()).slice(0, 10)}" /></div>
                    <div class="spa-field"><label>Method</label><select name="method">${["Cash", "BankTransfer", "Card"].map(m => `<option value="${m}" ${p?.method === m ? "selected" : ""}>${m}</option>`).join("")}</select></div>
                    <div class="spa-field"><label>Status</label><select name="status">${["Pending", "Paid", "Failed", "Refunded"].map(s => `<option value="${s}" ${p?.status === s ? "selected" : ""}>${s}</option>`).join("")}</select></div>
                    <div class="spa-field" style="grid-column:1/-1"><label>Transaction reference</label><input name="transactionReference" value="${esc(p?.transactionReference || "")}" /></div>
                    <div class="spa-field" style="grid-column:1/-1"><label>Notes</label><textarea name="notes" rows="2">${esc(p?.notes || "")}</textarea></div>
                    <div style="grid-column:1/-1"><button class="btn primary full" type="submit">${p ? "Save" : "Record Payment"}</button></div>
                </form>`, (m) => {
                m.querySelector("#pay-form").onsubmit = async (e) => {
                    e.preventDefault();
                    const f = Object.fromEntries(new FormData(e.target).entries());
                    try {
                        await api(p ? `/api/payments/${p.paymentId}` : "/api/payments", {
                            method: p ? "PUT" : "POST",
                            body: JSON.stringify({
                                deliveryId: Number(f.deliveryId),
                                amount: Number(f.amount),
                                paymentDate: f.paymentDate || null,
                                method: f.method,
                                status: f.status,
                                transactionReference: f.transactionReference || null,
                                notes: f.notes || null
                            })
                        });
                        closeModal();
                        setFlash("ok", p ? "Payment updated." : "Payment recorded.");
                        pagePayments();
                    } catch (err) { m.querySelector("#pay-err").innerHTML = `<div class="alert err">${esc(err.message)}</div>`; }
                };
            });
        }

        const addBtn = document.getElementById("btn-add-pay");
        if (addBtn) addBtn.onclick = () => openPayModal();
        document.querySelectorAll("[data-pview]").forEach(b => b.onclick = () => {
            const p = list.find(x => x.paymentId == b.dataset.pview);
            if (!p) return;
            openModal(`Payment #${p.paymentId}`, `
                <dl class="kv">
                    <div><dt>Delivery</dt><dd>#${p.deliveryId}</dd></div>
                    <div><dt>Customer</dt><dd>${esc(p.customerName || "—")}</dd></div>
                    <div><dt>Amount</dt><dd>${fmtMoney(p.amount)}</dd></div>
                    <div><dt>Method</dt><dd>${esc(p.method)}</dd></div>
                    <div><dt>Status</dt><dd><span class="status ${statusClass(p.status)}">${esc(p.status)}</span></dd></div>
                    <div><dt>Date</dt><dd>${fmtDate(p.paymentDate)}</dd></div>
                    <div><dt>Reference</dt><dd>${esc(p.transactionReference || "—")}</dd></div>
                    <div class="wide"><dt>Notes</dt><dd>${esc(p.notes || "—")}</dd></div>
                </dl>`);
        });
        document.querySelectorAll("[data-pedit]").forEach(b => b.onclick = () => openPayModal(list.find(x => x.paymentId == b.dataset.pedit)));
        document.querySelectorAll("[data-pdel]").forEach(b => b.onclick = () => {
            confirmModal("Delete payment", "Are you sure you want to delete this payment record?", "Delete", async () => {
                await api(`/api/payments/${b.dataset.pdel}`, { method: "DELETE" });
                setFlash("ok", "Payment deleted.");
                pagePayments();
            });
        });
    }

    async function pageGenericList(route, title, section, endpoint, columns, rowFn) {
        renderShell(route, title, section, `<div class="card">Loading ${esc(title.toLowerCase())}...</div>`);
        const list = await api(endpoint);
        const rows = Array.isArray(list) && list.length
            ? list.map(rowFn).join("")
            : `<tr><td colspan="${columns.length}" class="empty-state">No records found.</td></tr>`;
        renderShell(route, title, section, `
            <section class="page-head"><div><h1>${esc(title)}</h1></div></section>
            <article class="card"><div class="table-scroll"><table class="data-table">
                <thead><tr>${columns.map(c => `<th>${esc(c)}</th>`).join("")}</tr></thead>
                <tbody>${rows}</tbody>
            </table></div></article>`);
    }

    // ---------- Router ----------
    async function render() {
        const raw = location.hash.replace(/^#/, "") || defaultRoute();
        const [route, queryStr] = raw.split("?");
        if (route === "/reset-password") return renderResetPassword(queryStr);
        if (!state.user?.isAuthenticated) {
            if (route === "/register") return renderRegister();
            if (route === "/forgot-password") return renderForgotPassword();
            return renderLogin();
        }
        if (state.user.mustChangePassword) { renderChangePassword(); return; }
        try {
            switch (route) {
                case "/dashboard": return await pageDashboard();
                case "/users": return await pageUsers();
                case "/employees": return await pageUsers();   // old link, same page
                case "/vehicles": return await pageVehicles();
                case "/drivers": return await pageDrivers();
                case "/customers": return await pageCustomers();
                case "/deliveries":
                    openNewDelivery = /(?:^|&)new=1/.test(queryStr || "");
                    return await pageDeliveries();
                case "/assignments": return await pageAssignments();
                case "/shifts": return await pageShifts();
                case "/maintenance": return await pageMaintenance();
                case "/maintenance-providers": return await pageMaintenanceProviders();
                case "/complaints": return await pageComplaints();
                case "/fuel-records": return await pageFuelRecords();
                case "/expenses": return await pageExpenses();
                case "/payments": return await pagePayments();
                case "/reports": return await pageReports();
                case "/customer": return await pageCustomerDashboard();
                case "/customer/deliveries": return await pageCustomerDeliveries();
                case "/customer/payments": return await pageCustomerPayments();
                case "/driver": return await pageDriverDashboard();
                case "/driver/deliveries": return await pageDriverDeliveries();
                case "/driver/shifts": return await pageGenericList("/driver/shifts", "My shifts", "My work", "/api/driver/shifts",
                    ["Start", "End", "Status"],
                    s => `<tr><td>${fmtDate(s.start)}</td><td>${fmtDate(s.end)}</td><td><span class="status ${statusClass(s.status)}">${esc(s.status)}</span></td></tr>`);
                case "/driver/issues": return await pageDriverIssues();
                case "/profile": return await pageProfile();
                default: return navigate(defaultRoute());
            }
        } catch (err) {
            renderShell(route, "Error", "FleetOps", `<div class="alert err">${esc(err.message)}</div>`);
        }
    }

    async function init() {
        try { state.user = await api("/api/account/me"); }
        catch { state.user = { isAuthenticated: false }; }
        window.addEventListener("hashchange", render);
        render();
    }

    init();
})();
