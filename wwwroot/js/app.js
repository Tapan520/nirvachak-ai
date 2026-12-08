// Sidebar toggle
//  - Phones (<= 768px): off-canvas drawer. Opens with the hamburger, closes with the
//    backdrop, Esc, a link tap, the hamburger, or when the page is restored from back/forward cache.
//  - Larger screens: collapsible icon rail. The choice is remembered across page loads.
document.addEventListener('DOMContentLoaded', function () {
    const toggle   = document.getElementById('sidebarToggle');
    const sidebar  = document.getElementById('sidebar');
    const backdrop = document.getElementById('sidebarBackdrop');

    if (toggle && sidebar) {
        const mq  = window.matchMedia('(max-width: 768px)');
        const KEY = 'sidebarCollapsed';

        const readCollapsed = function () {
            try { return localStorage.getItem(KEY) === '1'; } catch (e) { return false; }
        };
        const saveCollapsed = function (v) {
            try { localStorage.setItem(KEY, v ? '1' : '0'); } catch (e) { /* private mode etc. */ }
        };

        const setMobileOpen = function (open) {
            sidebar.classList.toggle('mobile-open', open);
            if (backdrop) backdrop.classList.toggle('show', open);
            document.body.classList.toggle('sidebar-open', open);
            toggle.setAttribute('aria-expanded', open ? 'true' : 'false');
        };

        // Bring the sidebar into a valid state for the current screen size.
        const applyMode = function () {
            setMobileOpen(false);
            const wantCollapsed = !mq.matches && readCollapsed();
            if (sidebar.classList.contains('collapsed') !== wantCollapsed) {
                sidebar.style.transition = 'none';          // no animation on load / resize
                sidebar.classList.toggle('collapsed', wantCollapsed);
                void sidebar.offsetWidth;                   // flush styles
                sidebar.style.transition = '';
            }
        };

        toggle.addEventListener('click', function () {
            if (mq.matches) {
                setMobileOpen(!sidebar.classList.contains('mobile-open'));
            } else {
                const collapsed = sidebar.classList.toggle('collapsed');
                saveCollapsed(collapsed);
            }
        });

        if (backdrop) backdrop.addEventListener('click', function () { setMobileOpen(false); });

        // Close the drawer when a menu link is tapped (section headers are <button>s, so they keep it open)
        sidebar.addEventListener('click', function (e) {
            if (mq.matches && e.target.closest('a[href]')) setMobileOpen(false);
        });

        document.addEventListener('keydown', function (e) {
            if (e.key === 'Escape' && mq.matches) setMobileOpen(false);
        });

        // Rotate / resize / switch between phone and desktop layout
        if (mq.addEventListener) mq.addEventListener('change', applyMode);
        else if (mq.addListener) mq.addListener(applyMode);

        // Back/forward cache restores the page exactly as it was left (drawer open) - reset it
        window.addEventListener('pageshow', function (e) { if (e.persisted) applyMode(); });

        applyMode();
    }

    // Auto-dismiss alerts
    setTimeout(function () {
        document.querySelectorAll('.alert-auto-dismiss').forEach(el => {
            el.classList.add('fade');
            setTimeout(() => el.remove(), 300);
        });
    }, 4000);
});
