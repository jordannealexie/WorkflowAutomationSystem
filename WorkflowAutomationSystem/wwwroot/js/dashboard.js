(function () {
    "use strict";

    function initCharts() {
        const data = window.flowForgeDashboardData;
        if (!data || typeof Chart === "undefined") return;

        const palette = ["#2563EB", "#16A34A", "#F59E0B", "#DC2626", "#7C3AED", "#0891B2", "#64748B", "#DB2777"];

        // 1. Requests by Status (Doughnut)
        const statusCtx = document.getElementById("statusChart");
        if (statusCtx) {
            new Chart(statusCtx, {
                type: "doughnut",
                data: {
                    labels: data.requestsByStatus.map(x => x.label),
                    datasets: [{
                        data: data.requestsByStatus.map(x => x.value),
                        backgroundColor: palette
                    }]
                },
                options: {
                    plugins: { legend: { position: "bottom" } },
                    cutout: "55%"
                }
            });
        }

        // 2. Requests by Department (Bar)
        const deptCtx = document.getElementById("departmentChart");
        if (deptCtx) {
            new Chart(deptCtx, {
                type: "bar",
                data: {
                    labels: data.requestsByDepartment.map(x => x.label),
                    datasets: [{
                        label: "Requests",
                        data: data.requestsByDepartment.map(x => x.value),
                        backgroundColor: "#2563EB",
                        borderRadius: 6
                    }]
                },
                options: {
                    plugins: { legend: { display: false } },
                    scales: { y: { beginAtZero: true, ticks: { precision: 0 } } }
                }
            });
        }

        // 3. Monthly Trend (Line)
        const trendCtx = document.getElementById("trendChart");
        if (trendCtx) {
            new Chart(trendCtx, {
                type: "line",
                data: {
                    labels: data.monthlyTrend.map(x => x.label),
                    datasets: [{
                        label: "Requests",
                        data: data.monthlyTrend.map(x => x.value),
                        borderColor: "#2563EB",
                        backgroundColor: "rgba(37,99,235,.12)",
                        fill: true,
                        tension: .35,
                        pointRadius: 4
                    }]
                },
                options: {
                    plugins: { legend: { display: false } },
                    scales: { y: { beginAtZero: true, ticks: { precision: 0 } } }
                }
            });
        }

        // 4. Workflow Completion (Pie)
        const compCtx = document.getElementById("completionChart");
        if (compCtx) {
            new Chart(compCtx, {
                type: "pie",
                data: {
                    labels: data.workflowCompletionStats.map(x => x.label),
                    datasets: [{
                        data: data.workflowCompletionStats.map(x => x.value),
                        backgroundColor: palette
                    }]
                },
                options: {
                    plugins: { legend: { position: "bottom" } }
                }
            });
        }
    }

    document.addEventListener("DOMContentLoaded", initCharts);
})();