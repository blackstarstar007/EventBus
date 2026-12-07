(function () {
    var button = document.getElementById('curlExampleBtn');
    var modalElement = document.getElementById('curlModal');
    if (!button || !modalElement) {
        return;
    }

    var urlInput = document.getElementById('curlUrl');
    var curlCode = document.getElementById('curlCode');
    var bodyCode = document.getElementById('curlBody');
    var dataInput = document.getElementById('eventDataInput');
    var signInput = document.getElementById('curlSign');
    var signHint = document.getElementById('curlSignHint');

    function getValue(selector) {
        var element = document.querySelector(selector);
        return element ? String(element.value || '').trim() : '';
    }

    function getEventCode() {
        if (button.dataset.eventCode) {
            return button.dataset.eventCode;
        }
        var selectId = button.dataset.eventCodeSelect;
        if (!selectId) {
            return '';
        }
        var select = document.getElementById(selectId);
        if (!select) {
            return '';
        }
        var option = select.options[select.selectedIndex];
        return option ? (option.getAttribute('data-event-code') || '') : '';
    }

    function getEventName() {
        if (button.dataset.eventName) {
            return button.dataset.eventName;
        }
        var selectId = button.dataset.eventNameSelect;
        if (!selectId) {
            return '';
        }
        var select = document.getElementById(selectId);
        if (!select) {
            return '';
        }
        var option = select.options[select.selectedIndex];
        return option ? (option.value || option.getAttribute('data-event-name') || '') : '';
    }

    function shellQuote(value) {
        return "'" + String(value).replace(/'/g, "'\\''") + "'";
    }

    function getSign(clientId, eventData) {
        var signUrl = button.dataset.signUrl;
        if (!signUrl || !clientId || !eventData) {
            return Promise.resolve(null);
        }
        var form = new URLSearchParams();
        form.append('clientId', clientId);
        form.append('eventData', eventData);
        return fetch(signUrl, {
            method: 'POST',
            credentials: 'same-origin',
            headers: { 'Content-Type': 'application/x-www-form-urlencoded' },
            body: form.toString()
        }).then(function (response) {
            return response.ok ? response.json() : null;
        }).catch(function () {
            return null;
        });
    }

    function buildExample() {
        var clientId = getValue('[name="ClientId"]');
        var eventId = getValue('[name="EventId"]');
        var eventCode = getEventCode();
        var eventName = getEventName();
        var eventData = dataInput ? dataInput.value : '';
        var bizNo = getValue('[name="BizNo"]');

        if (signHint) {
            signHint.textContent = '正在根据发布应用密钥自动计算签名...';
        }

        getSign(clientId, eventData).then(function (result) {
            var sign = '';
            if (result && result.success && result.sign) {
                sign = result.sign;
                if (signInput) {
                    signInput.value = sign;
                }
                if (signHint) {
                    signHint.textContent = '已根据发布应用密钥自动计算签名';
                }
            } else {
                if (signInput) {
                    signInput.value = '';
                }
                if (signHint) {
                    signHint.textContent = (result && result.message)
                        ? ('未计算签名：' + result.message)
                        : '未计算签名，请确认发布应用是否存在且已启用';
                }
            }

            var body = {
                clientId: clientId,
                eventId: eventId,
                eventCode: eventCode,
                event_name: eventName,
                eventData: eventData,
                bizNo: bizNo
            };
            if (sign) {
                body.sign = sign;
            }

            var json = JSON.stringify(body, null, 2);
            var url = button.dataset.apiUrl || '';

            urlInput.value = url;
            bodyCode.textContent = json;
            curlCode.textContent = 'curl -X POST "' + url + '" \\\n'
                + '  -H "Content-Type: application/json" \\\n'
                + '  -d ' + shellQuote(json);

            if (window.bootstrap && window.bootstrap.Modal) {
                window.bootstrap.Modal.getOrCreateInstance(modalElement).show();
            }
        });
    }

    function copyText(text, trigger) {
        if (!text) {
            return;
        }
        var original = trigger.innerHTML;
        function done() {
            trigger.innerHTML = '<i class="bi bi-check2"></i> 已复制';
            setTimeout(function () {
                trigger.innerHTML = original;
            }, 1500);
        }
        if (navigator.clipboard && navigator.clipboard.writeText) {
            navigator.clipboard.writeText(text).then(done, function () { });
            return;
        }
        var area = document.createElement('textarea');
        area.value = text;
        document.body.appendChild(area);
        area.select();
        try {
            document.execCommand('copy');
            done();
        } catch (e) {
        }
        document.body.removeChild(area);
    }

    button.addEventListener('click', buildExample);
    document.getElementById('copyUrlBtn').addEventListener('click', function () {
        copyText(urlInput.value, this);
    });
    document.getElementById('copyCurlBtn').addEventListener('click', function () {
        copyText(curlCode.textContent, this);
    });
    document.getElementById('copyBodyBtn').addEventListener('click', function () {
        copyText(bodyCode.textContent, this);
    });
})();
