window.timeZoneOffset = () => {
    return new Date().getTimezoneOffset();
};

window.cmdbFavoriteLocation = () => ({ url: location.href, title: document.title });

// При переходе по якорю Blazor обновляет историю без вызова LocationChanged.
window.watchFavoriteFragment = receiver => {
    const listeners = new AbortController();
    const options = { signal: listeners.signal };
    const changed = from => {
        if (!from || listeners.signal.aborted) return;
        const previous = new URL(from);
        const current = new URL(location.href);
        if (previous.pathname === current.pathname && previous.search === current.search && previous.hash !== current.hash)
            receiver.invokeMethodAsync("FavoriteFragmentChanged", current.href).catch(() => {});
    };
    if (window.navigation) {
        window.navigation.addEventListener("currententrychange", event => changed(event.from?.url), options);
    } else {
        window.addEventListener("hashchange", event => changed(event.oldURL), options);
        document.addEventListener("click", event => {
            const from = location.href;
            if (event.target.closest?.("a[href]")) setTimeout(() => changed(from), 0);
        }, { ...options, capture: true });
    }
    return { dispose: () => listeners.abort() };
};

const dateInputStates = new WeakMap();
Blazor.registerCustomEventType("cmdbdateinput", {
    browserEventName: "input",
    createEventArgs: event => {
        const input = event.target;
        const incomplete = input.validity.badInput;
        dateInputStates.set(input, incomplete);
        return { value: input.value, incomplete };
    }
});

// При вводе первого сегмента и его очистке value может остаться пустым.
// Браузер тогда меняет badInput без события input.
function syncPartialDate(input) {
    if (!input?.matches?.("input[data-cmdb-date]")) return;
    if (input.validity.badInput !== (dateInputStates.get(input) ?? false))
        input.dispatchEvent(new Event("input", { bubbles: true }));
}
document.addEventListener("keyup", event => syncPartialDate(event.target), true);
document.addEventListener("focusout", event => syncPartialDate(event.target), true);
document.addEventListener("keydown", event => {
    if (event.key === "Enter") syncPartialDate(event.target);
}, true);
document.addEventListener("click", () => syncPartialDate(document.activeElement), true);

function focusValidationField(error) {
    const field = error.closest(".ut4-field, .ut-editor");
    const input = field?.querySelector("input:not(:disabled), textarea:not(:disabled), select:not(:disabled), .ut-input:not(:disabled), fieldset button:not(:disabled)");
    (input ?? error).focus();
}

// Маска действует при вводе с клавиатуры. Вставленный адрес проверяется целиком.
document.addEventListener("beforeinput", event => {
    const mask = event.target.dataset?.networkMask;
    if (!mask || event.isComposing || event.inputType !== "insertText" || event.data?.length !== 1) return;
    const input = event.target;
    const allowed = mask === "ipv4" ? /^[0-9.]$/ : /^[0-9./ –-]$/;
    if (!allowed.test(event.data)) {
        event.preventDefault();
        return;
    }
    // Цифры остаются видимыми даже в ошибочном октете. При наборе ограничиваем разделители.
    const next = input.value.slice(0, input.selectionStart) + event.data + input.value.slice(input.selectionEnd);
    if (event.data === "/" && next.indexOf("/") !== next.lastIndexOf("/")) event.preventDefault();
    if (event.data === "." && next.split(/[/ –-]/).some(part => part.startsWith(".") || part.includes("..") || part.split(".").length > 4))
        event.preventDefault();
});

function saveAsFile(fileName, bytesBase64) {
    var link = document.createElement('a');
    link.download = fileName;
    link.href = "data:application/octet-stream;base64," + bytesBase64;
    document.body.appendChild(link);
    link.click();
    document.body.removeChild(link);
}

window.clipboardCopy = {
    copyText: function (text) {
        return navigator.clipboard.writeText(text);
    }
};

function setLocalStorage(key, value) {
    localStorage.setItem(key, value);
}

function getLocalStorage(key) {
    return localStorage.getItem(key);
}

function removeLocalStorage(key) {
    localStorage.removeItem(key);
}

function checkSystemTheme() {
    return window.matchMedia('(prefers-color-scheme: dark)').matches;
}

function changeFavicon(url) {
    var link = document.querySelector("link[rel~='icon']");
    if (!link) {
        link = document.createElement('link');
        link.rel = 'icon';
        document.head.appendChild(link);
    }
    link.href = url;
}

function clearHtml(str) {
    var container = document.createElement('div');
    container.innerHTML = str;
    container.querySelectorAll('script').forEach(script => script.remove());
    container.querySelectorAll('a').forEach(link => link.remove());
    for (let element of container.querySelectorAll('*')) {
        for (let attribute of element.attributes) {
            if (attribute.name.startsWith("on") || attribute.name == "href" || attribute.name == "src") {
                element.removeAttribute(attribute.name)
            }
        }
    }
    return container.innerHTML;
}
