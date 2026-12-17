// Action feedback toasts: they slide in at the corner, stay a few seconds, then leave.
// The markup comes from _Messages.cshtml (TempData), so every add, edit, delete, import
// and save reports its result here without the page jumping.
(function () {
    'use strict';

    var container = document.getElementById('hrs-toasts');

    if (!container) {
        return;
    }

    var toasts = Array.prototype.slice.call(container.querySelectorAll('.hrs-toast'));

    if (!toasts.length) {
        return;
    }

    var reduceMotion = window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches;
    var useBootstrap = !!(window.bootstrap && window.bootstrap.Toast);

    function remove(element) {
        element.remove();

        if (!container.querySelector('.hrs-toast')) {
            container.remove();
        }
    }

    toasts.forEach(function (element) {
        // Moving the node after load makes the live region announce the message once.
        container.appendChild(element);

        var toast = null;

        if (useBootstrap) {
            toast = new window.bootstrap.Toast(element, { animation: !reduceMotion, autohide: false });
            toast.show();
            element.addEventListener('hidden.bs.toast', function () {
                remove(element);
            });
        } else {
            element.classList.add('show');
        }

        function hide() {
            stopTimer();

            if (toast) {
                toast.hide();
                return;
            }

            element.classList.remove('show');
            window.setTimeout(function () {
                remove(element);
            }, 150);
        }

        // Reading a toast with the mouse or the keyboard keeps it on screen.
        var isError = element.getAttribute('role') === 'alert';
        var remaining = isError ? 7000 : 4500;
        var startedAt = Date.now();
        var timer = window.setTimeout(hide, remaining);

        function stopTimer() {
            if (timer) {
                window.clearTimeout(timer);
                timer = null;
            }
        }

        function pause() {
            if (!timer) {
                return;
            }

            stopTimer();
            remaining -= Date.now() - startedAt;
        }

        function resume() {
            if (timer || remaining <= 0) {
                return;
            }

            startedAt = Date.now();
            timer = window.setTimeout(hide, remaining);
        }

        element.addEventListener('mouseenter', pause);
        element.addEventListener('focusin', pause);
        element.addEventListener('mouseleave', resume);
        element.addEventListener('focusout', resume);

        if (!useBootstrap) {
            element.addEventListener('click', function (event) {
                if (event.target.closest('[data-bs-dismiss="toast"]')) {
                    hide();
                }
            });
        }
    });
})();
