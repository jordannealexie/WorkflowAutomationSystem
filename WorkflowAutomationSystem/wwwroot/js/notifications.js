(function () {
    "use strict";

    const badge = document.getElementById("notificationUnreadBadge");
    const list = document.getElementById("notificationDropdownList");
    const markAllBtn = document.getElementById("markAllReadButton");
    const markAllPageBtn = document.getElementById("markAllReadPageButton");
    let connection = null;

    function getAntiForgeryToken() {
        const el = document.querySelector('input[name="__RequestVerificationToken"]');
        if (el) return el.value;
        const match = document.cookie.match(/\.AspNetCore\.Antiforgery\.[^=]*=([^;]+)/);
        return match ? decodeURIComponent(match[1]) : "";
    }

    function updateBadge(count) {
        if (!badge) return;
        if (count > 0) {
            badge.textContent = count > 99 ? "99+" : count;
            badge.classList.remove("d-none");
        } else {
            badge.classList.add("d-none");
        }
    }

    function escapeHtml(text) {
        if (!text) return "";
        const div = document.createElement("div");
        div.textContent = text;
        return div.innerHTML;
    }

    function renderList(items) {
        if (!list) return;
        if (!items || items.length === 0) {
            list.innerHTML = '<div class="text-center text-muted small py-4">No notifications</div>';
            return;
        }

        list.innerHTML = items.map(function (n) {
            const link = n.linkUrl ? '<a class="small text-decoration-none" href="' + n.linkUrl + '" data-mark-read="' + n.id + '">Open</a>' : "";
            const unreadMark = n.isRead ? "" : '<span class="badge bg-primary ms-1">New</span>';
            return (
                '<div class="dropdown-item-text border-bottom py-2 px-3' + (n.isRead ? "" : " bg-light") + '">' +
                '  <div class="fw-semibold small">' + escapeHtml(n.title) + unreadMark + '</div>' +
                '  <div class="small text-muted">' + escapeHtml(n.message) + '</div>' +
                '  <div class="small mt-1">' + link + '</div>' +
                '</div>'
            );
        }).join("");
    }

    async function loadNotifications() {
        try {
            const res = await fetch("/Notifications/GetRecent?count=8", { headers: { "X-Requested-With": "XMLHttpRequest" } });
            if (!res.ok) return;
            const data = await res.json();
            updateBadge(data.unreadCount || 0);
            renderList(data.recent || []);
        } catch (e) {
            console.warn("loadNotifications failed", e);
        }
    }

    async function markAsRead(id) {
        try {
            const res = await fetch("/Notifications/MarkAsRead", {
                method: "POST",
                headers: {
                    "Content-Type": "application/x-www-form-urlencoded",
                    "RequestVerificationToken": getAntiForgeryToken(),
                    "X-Requested-With": "XMLHttpRequest"
                },
                body: "id=" + encodeURIComponent(id)
            });
            if (res.ok) {
                const data = await res.json();
                updateBadge(data.unreadCount || 0);
                await loadNotifications();
            }
        } catch (e) {
            console.warn("markAsRead failed", e);
        }
    }

    async function markAllAsRead() {
        try {
            const res = await fetch("/Notifications/MarkAllAsRead", {
                method: "POST",
                headers: {
                    "RequestVerificationToken": getAntiForgeryToken(),
                    "X-Requested-With": "XMLHttpRequest"
                }
            });
            if (res.ok) {
                updateBadge(0);
                await loadNotifications();
                document.querySelectorAll("#notificationHistoryList .js-mark-read").forEach(function (b) { b.remove(); });
                document.querySelectorAll("#notificationHistoryList .badge").forEach(function (b) { b.remove(); });
                document.querySelectorAll("#notificationHistoryList .notification-row").forEach(function (r) { r.classList.remove("unread"); });
            }
        } catch (e) {
            console.warn("markAllAsRead failed", e);
        }
    }

    function bindEvents() {
        if (list) {
            list.addEventListener("click", function (ev) {
                const link = ev.target.closest("[data-mark-read]");
                if (link) {
                    const id = link.getAttribute("data-mark-read");
                    markAsRead(id);
                }
            });
        }

        document.addEventListener("click", function (ev) {
            const link = ev.target.closest("[data-mark-read]");
            if (link) {
                const id = link.getAttribute("data-mark-read");
                markAsRead(id);
            }
            const btn = ev.target.closest(".js-mark-read");
            if (btn) {
                const id = btn.getAttribute("data-id");
                markAsRead(id);
                btn.remove();
            }
        });

        if (markAllBtn) markAllBtn.addEventListener("click", markAllAsRead);
        if (markAllPageBtn) markAllPageBtn.addEventListener("click", markAllAsRead);
    }

    async function startSignalR() {
        if (typeof signalR === "undefined") return;

        try {
            connection = new signalR.HubConnectionBuilder()
                .withUrl("/hubs/notifications")
                .withAutomaticReconnect()
                .build();

            connection.on("ReceiveNotification", function (payload) {
                updateBadge(payload.unreadCount || 0);
                loadNotifications();
                if (window.flowForge && window.flowForge.toast) {
                    window.flowForge.toast(escapeHtml(payload.title) + ": " + escapeHtml(payload.message), "info");
                }
            });

            await connection.start();
        } catch (e) {
            console.warn("SignalR connection failed", e);
        }
    }

    document.addEventListener("DOMContentLoaded", function () {
        bindEvents();
        loadNotifications();
        startSignalR();
    });
})();
