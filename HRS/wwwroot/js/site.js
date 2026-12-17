// Confirmation popups for edit and delete actions.
document.addEventListener('submit', function (event) {
    var form = event.target;
    var message = form.getAttribute('data-confirm');

    if (message && !window.confirm(message)) {
        event.preventDefault();
    }
});

// Printing the salary slip.
document.addEventListener('click', function (event) {
    var button = event.target.closest('[data-print]');

    if (button) {
        window.print();
    }
});
