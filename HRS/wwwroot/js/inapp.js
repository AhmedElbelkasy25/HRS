// Collapsible sidebar and the mobile drawer of the InApp layout.
(function () {
    var sidebar = document.getElementById('sidebar');
    var content = document.getElementById('content');
    var topbar = document.getElementById('topbar');
    var toggle = document.getElementById('toggleBtn');
    var mobile = document.getElementById('mobileBtn');
    var overlay = document.getElementById('overlay');

    if (toggle) {
        toggle.addEventListener('click', function () {
            if (sidebar) { sidebar.classList.toggle('collapsed'); }
            if (content) { content.classList.toggle('full'); }
            if (topbar) { topbar.classList.toggle('full'); }
        });
    }

    function hideDrawer() {
        if (sidebar) { sidebar.classList.remove('mobile-show'); }
        if (overlay) { overlay.classList.remove('show'); }
    }

    if (mobile) {
        mobile.addEventListener('click', function () {
            if (sidebar) { sidebar.classList.add('mobile-show'); }
            if (overlay) { overlay.classList.add('show'); }
        });
    }

    if (overlay) {
        overlay.addEventListener('click', hideDrawer);
    }

    window.addEventListener('keydown', function (event) {
        if (event.key === 'Escape') {
            hideDrawer();
        }
    });
})();
