(function () {
    'use strict';

    function pad(value) {
        return value < 10 ? '0' + value : String(value);
    }

    function readTime(text) {
        var match = /^(\d{1,2}):(\d{2})$/.exec((text || '').trim());

        if (!match) {
            return null;
        }

        var hours = parseInt(match[1], 10);
        var minutes = parseInt(match[2], 10);

        if (hours > 23 || minutes > 59) {
            return null;
        }

        return { hours: hours, minutes: minutes };
    }

    function formatTime(time) {
        return pad(time.hours) + ':' + pad(time.minutes);
    }
    function setTimeField(name, time) {
        var field = document.querySelector('[data-time-field][data-time-for="' + name + '"]');

        if (!field) {
            return false;
        }

        var hour = field.querySelector('[data-time-part="hour"]');
        var minute = field.querySelector('[data-time-part="minute"]');
        var meridiem = field.querySelector('[data-time-part="meridiem"]');

        if (!hour || !minute || !meridiem) {
            return false;
        }

        var hour12 = time.hours % 12;
        hour.value = String(hour12 === 0 ? 12 : hour12);
        minute.value = pad(time.minutes);
        meridiem.value = time.hours >= 12 ? 'pm' : 'am';

        // time-field.js listens for the change and writes the hidden value the form posts.
        hour.dispatchEvent(new Event('change', { bubbles: true }));

        return true;
    }

    function show(messageNode, text, isError) {
        if (!messageNode) {
            return;
        }

        messageNode.textContent = text;
        messageNode.classList.toggle('text-danger', !!isError);
        messageNode.classList.toggle('text-success', !isError);
    }

    function wire(button) {
        var url = button.getAttribute('data-url');
        var messageNode = document.querySelector('[data-fill-schedule-message]');
        var form = button.closest('form') || document;
        var employee = form.querySelector('input[name="EmployeeId"]');

        button.addEventListener('click', function () {
            if (!url) {
                return;
            }

            if (!employee || !employee.value) {
                show(messageNode, 'اختر الموظف الأول.', true);
                return;
            }

            button.disabled = true;
            show(messageNode, 'جارٍ قراءة ميعاد الموظف...', false);

            fetch(url + '?employeeId=' + encodeURIComponent(employee.value), {
                credentials: 'same-origin',
                headers: { 'Accept': 'application/json' }
            })
                .then(function (response) {
                    if (!response.ok) {
                        throw new Error('status ' + response.status);
                    }

                    return response.json();
                })
                .then(function (data) {
                    var arrival = data && data.success ? readTime(data.arrivalTime) : null;
                    var departure = data && data.success ? readTime(data.departureTime) : null;

                    if (!arrival || !departure) {
                        show(messageNode, (data && data.message) || 'تعذر قراءة ميعاد الموظف.', true);
                        return;
                    }


                    if (!setTimeField('ArrivalTime', arrival) || !setTimeField('DepartureTime', departure)) {
                        show(messageNode, 'تعذر ضبط مواعيد الحضور والانصراف.', true);
                        return;
                    }

                    show(
                        messageNode,
                        'تم ضبط موعد الحضور والانصراف على ' + formatTime(arrival) + ' و ' + formatTime(departure) + '.',
                        false);
                })
                .catch(function () {
                    show(messageNode, 'تعذر قراءة ميعاد الموظف.', true);
                })
                .then(function () {
                    button.disabled = false;
                });
        });
    }

    var buttons = document.querySelectorAll('[data-fill-schedule]');

    for (var i = 0; i < buttons.length; i++) {
        wire(buttons[i]);
    }
})();