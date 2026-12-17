// The settings form: the save button is not activated while a field is still empty
// (SRS 3.1.5 rule 2). The messages under the fields and the server side validation stay
// as they are; this only keeps an incomplete form from being submitted.
(function () {
    'use strict';

    var form = document.querySelector('[data-requires-values]');

    if (!form) {
        return;
    }

    var button = form.querySelector('[type="submit"]');
    var fields = Array.prototype.slice.call(form.querySelectorAll('[data-value-required]'));

    if (!button || !fields.length) {
        return;
    }

    function filled(field) {
        return field.value.trim() !== '';
    }

    function sync() {
        button.disabled = !fields.every(filled);
    }

    fields.forEach(function (field) {
        field.addEventListener('input', sync);
        field.addEventListener('change', sync);
    });

    sync();
})();
