// Global client-side helpers for Clinic Management System
(function () {
    'use strict';

    document.addEventListener('DOMContentLoaded', function () {
        // Auto-dismiss transient success alerts after 6 seconds
        document.querySelectorAll('.alert-auto-dismiss').forEach(function (alertEl) {
            setTimeout(function () {
                const alert = bootstrap.Alert.getOrCreateInstance(alertEl);
                alert.close();
            }, 6000);
        });

        // Reusable live table row filter via data-table-filter="<css-selector>"
        document.querySelectorAll('[data-table-filter]').forEach(function (input) {
            const targetSelector = input.getAttribute('data-table-filter');
            input.addEventListener('input', function () {
                const query = input.value.trim().toLowerCase();
                document.querySelectorAll(targetSelector).forEach(function (row) {
                    const text = row.textContent.toLowerCase();
                    row.classList.toggle('d-none', query.length > 0 && !text.includes(query));
                });
            });
        });
    });
})();
