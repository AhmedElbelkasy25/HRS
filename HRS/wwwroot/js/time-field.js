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
