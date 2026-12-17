// Searchable employee picker. It asks the server for matches while the user types,
// so the list stays short even when the company has many employees.
(function () {
    function create(root) {
        var url = root.getAttribute('data-url');
        var hidden = root.querySelector('input[type="hidden"]');
        var input = root.querySelector('.employee-select-input');
        var menu = root.querySelector('.employee-select-menu');

        if (!url || !hidden || !input || !menu) {
            return;
        }

        var timer = null;
        var requestNumber = 0;
        var options = [];
        var active = -1;

        function close() {
            menu.classList.remove('show');
            input.setAttribute('aria-expanded', 'false');
            active = -1;
        }

        function markActive() {
            var nodes = menu.querySelectorAll('.employee-select-option');

            for (var i = 0; i < nodes.length; i++) {
                nodes[i].classList.toggle('active', i === active);
            }

            if (active >= 0 && nodes[active]) {
                nodes[active].scrollIntoView({ block: 'nearest' });
            }
        }

        function choose(option) {
            hidden.value = option.id;
            input.value = option.text;
            close();
        }

        function showMessage(text) {
            menu.innerHTML = '';
            var message = document.createElement('div');
            message.className = 'employee-select-empty';
            message.textContent = text;
            menu.appendChild(message);
            menu.classList.add('show');
            input.setAttribute('aria-expanded', 'true');
        }

        function render(items) {
            options = items || [];
            active = -1;
            menu.innerHTML = '';

            if (!options.length) {
                showMessage('لا توجد نتائج مطابقة');
                return;
            }

            options.forEach(function (option) {
                var row = document.createElement('div');
                row.className = 'employee-select-option';
                row.textContent = option.text;
                row.addEventListener('mousedown', function (event) {
                    event.preventDefault();
                    choose(option);
                });
                menu.appendChild(row);
            });

            menu.classList.add('show');
            input.setAttribute('aria-expanded', 'true');
        }

        function search(term) {
            requestNumber++;
            var currentRequest = requestNumber;

            fetch(url + '?term=' + encodeURIComponent(term), {
                credentials: 'same-origin',
                headers: { 'Accept': 'application/json' }
            })
                .then(function (response) {
                    if (!response.ok) {
                        throw new Error('status ' + response.status);
                    }

                    return response.json();
                })
                .then(function (items) {
                    if (currentRequest === requestNumber) {
                        render(items);
                    }
                })
                .catch(function () {
                    if (currentRequest === requestNumber) {
                        showMessage('تعذر تحميل الموظفين');
                    }
                });
        }

        input.addEventListener('input', function () {
            hidden.value = '';
            clearTimeout(timer);
            timer = setTimeout(function () {
                search(input.value.trim());
            }, 250);
        });

        input.addEventListener('focus', function () {
            search(input.value.trim());
        });

        input.addEventListener('keydown', function (event) {
            if (event.key === 'ArrowDown') {
                event.preventDefault();
                if (active < options.length - 1) { active++; }
                markActive();
            } else if (event.key === 'ArrowUp') {
                event.preventDefault();
                if (active > 0) { active--; }
                markActive();
            } else if (event.key === 'Enter') {
                if (active >= 0 && options[active]) {
                    event.preventDefault();
                    choose(options[active]);
                }
            } else if (event.key === 'Escape') {
                close();
            }
        });

        document.addEventListener('click', function (event) {
            if (!root.contains(event.target)) {
                close();
            }
        });

        // A preselected employee (the edit screen) keeps its name in the box.
        var selected = root.getAttribute('data-selected-text');

        if (selected) {
            input.value = selected;
        }
    }

    var roots = document.querySelectorAll('.employee-select');

    for (var i = 0; i < roots.length; i++) {
        create(roots[i]);
    }
})();
