const observers = new WeakMap();

export function observe(container) {
    disconnect(container);
    let frameId = null;
    let disposed = false;

    function update() {
        const probe = container.cloneNode(true);
        probe.classList.remove("icon-only");
        probe.removeAttribute("id");
        probe.querySelectorAll("[id]").forEach(el => el.removeAttribute("id"));
        probe.setAttribute("aria-hidden", "true");
        probe.inert = true;
        Object.assign(probe.style, {
            position: "fixed",
            visibility: "hidden",
            pointerEvents: "none",
            width: "max-content",
            minWidth: "0",
            transition: "none",
            left: "-10000px",
            top: "0"
        });
        container.parentElement.appendChild(probe);
        const requiredWidth = probe.getBoundingClientRect().width;
        const availableWidth = container.getBoundingClientRect().width;
        probe.remove();
        container.classList.toggle("icon-only", requiredWidth > availableWidth + 0.5);
    }

    function scheduleUpdate() {
        if (disposed || frameId != null) return;
        frameId = requestAnimationFrame(() => {
            frameId = null;
            if (!disposed) {
                update();
            }
        })
    }

    const resizeObserver = new ResizeObserver(scheduleUpdate);
    resizeObserver.observe(container);
    const mutationObserver = new MutationObserver(scheduleUpdate);
    mutationObserver.observe(container, {
        childList: true,
        subtree: true,
        characterData: true
    });

    observers.set(container, {
        dispose() {
            disposed = true;
            resizeObserver.disconnect();
            mutationObserver.disconnect();
            if (frameId !== null) {
                cancelAnimationFrame(frameId);
            }
        }
    });
    scheduleUpdate();
    document.fonts.ready.then(scheduleUpdate);
}

export function disconnect(container) {
    observers.get(container)?.dispose();
    observers.delete(container);
}