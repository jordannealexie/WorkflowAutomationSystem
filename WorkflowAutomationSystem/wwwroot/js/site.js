// FlowForge global site script (Phase 1)
(function () {
    "use strict";

    document.addEventListener("DOMContentLoaded", function () {
        const toggle = document.getElementById("sidebarToggle");
        const sidebar = document.getElementById("appSidebar");
        if (toggle && sidebar) {
            toggle.addEventListener("click", function () {
                sidebar.classList.toggle("show");
            });
        }
    });

    window.flowForge = {
        toast: function (message, type) {
            const container = document.getElementById("toastContainer");
            if (!container) return;

            const icons = {
                success: "bi-check-circle-fill",
                danger: "bi-x-circle-fill",
                warning: "bi-exclamation-triangle-fill",
                info: "bi-info-circle-fill"
            };
            const typeClass = type || "info";
            const el = document.createElement("div");
            el.className = "toast align-items-center text-bg-" + typeClass + " border-0";
            el.setAttribute("role", "alert");
            el.innerHTML =
                '<div class="d-flex">' +
                '  <div class="toast-body">' +
                '    <i class="bi ' + (icons[typeClass] || icons.info) + ' me-2"></i>' +
                '    ' + message +
                '  </div>' +
                '  <button type="button" class="btn-close btn-close-white me-2 m-auto" data-bs-dismiss="toast"></button>' +
                '</div>';
            container.appendChild(el);

            const toast = new bootstrap.Toast(el, { delay: 4000 });
            toast.show();
            el.addEventListener("hidden.bs.toast", function () { el.remove(); });
        }
    };
})();