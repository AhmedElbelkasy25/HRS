// The 12 hour clock fields: the selects carry the hour, the minute and the Arabic
// morning/evening marker, and the hidden input keeps the 24 hour value that the
// form posts, so nothing changes on the server.
(function () {
    'use strict';

    function pad(value) {
        return value < 10 ? '0' + value : String(value);
    }

    function wire(field) {
        var name = field.getAttribute('data-time-for');
        var value = document.querySelector('input[data-time-value][name="' + name + '"]');
        var hour = field.querySelector('[data-time-part="hour"]');
        var minute = field.querySelector('[data-time-part="minute"]');
        var meridiem = field.querySelector('[data-time-part="meridiem"]');

        if (!value || !hour || !minute || !meridiem) {
            return;
        }

        function sync() {
            if (!hour.value) {
                value.value = '';
                return;
            }

            var hours = parseInt(hour.value, 10) % 12;

            if (meridiem.value === 'pm') {
                hours += 12;
            }

            value.value = pad(hours) + ':' + minute.value;
        }

        [hour, minute, meridiem].forEach(function (part) {
            part.addEventListener('change', sync);
        });

        sync();
    }

    function init() {
        Array.prototype.forEach.call(document.querySelectorAll('[data-time-field]'), wire);

        // The value sits in a hidden input, which the client side validation skips
        // by default, so keep validating the time fields and nothing else.
        if (window.jQuery && window.jQuery.validator) {
            window.jQuery.validator.setDefaults({ ignore: ':hidden:not([data-time-value])' });
        }
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', init);
    } else {
        init();
    }
})();
