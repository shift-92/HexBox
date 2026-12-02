export function positionTooltipAt(tooltip, pointer) {
    if (!tooltip || !pointer) return;
    const view = window.visualViewport;
    const left = (view?.offsetLeft ?? 0) + 8;
    const top = (view?.offsetTop ?? 0) + 8;
    const right = left + (view?.width ?? document.documentElement.clientWidth) - 16;
    const bottom = top + (view?.height ?? document.documentElement.clientHeight) - 16;
    tooltip.style.maxWidth = `${Math.max(0, Math.min(400, right - left))}px`;
    tooltip.style.maxHeight = `${Math.max(0, Math.min(240, bottom - top))}px`;
    const rect = tooltip.getBoundingClientRect();
    let x = pointer.x + 14, y = pointer.y + 18;
    if (y + rect.height > bottom) y = pointer.y - rect.height - 12;
    tooltip.style.left = `${Math.max(left, Math.min(x, right - rect.width))}px`;
    tooltip.style.top = `${Math.max(top, Math.min(y, bottom - rect.height))}px`;
}

export function attachTooltip(root, selector = '[data-ut-tooltip]') {
    if (!root?.isConnected) return null;
    const abort = new AbortController();
    const signal = abort.signal;
    const tooltip = document.createElement('div');
    tooltip.className = 'ut-tooltip ut-reference-tooltip';
    tooltip.setAttribute('role', 'tooltip');
    tooltip.setAttribute('popover', 'manual');
    const text = document.createElement('div');
    text.className = 'ut-tooltip-text';
    const description = document.createElement('div');
    description.className = 'ut-tooltip-description';
    text.append(description);
    tooltip.append(text);
    let active = null, pointer = null;
    const hide = () => {
        active = null;
        pointer = null;
        if (tooltip.matches(':popover-open')) tooltip.hidePopover();
        tooltip.remove();
    };
    const position = () => positionTooltipAt(tooltip, pointer);
    const show = (e, keyboard = false) => {
        const item = e.target.closest?.(selector);
        if (!item || !root.contains(item) || !item.dataset.utTooltip) { hide(); return; }
        active = item;
        if (keyboard) {
            const rect = item.getBoundingClientRect();
            pointer = { x: rect.left, y: rect.bottom };
        } else {
            pointer = { x: e.clientX, y: e.clientY };
        }
        if (description.textContent !== item.dataset.utTooltip) description.textContent = item.dataset.utTooltip;
        if (!tooltip.isConnected) document.body.append(tooltip);
        if (!tooltip.matches(':popover-open')) tooltip.showPopover();
        position();
    };
    root.addEventListener('pointerover', show, { signal });
    root.addEventListener('pointermove', show, { signal });
    root.addEventListener('pointerout', e => { if (active && !active.contains(e.relatedTarget)) hide(); }, { signal });
    root.addEventListener('focusin', e => { if (e.target.matches(':focus-visible')) show(e, true); }, { signal });
    root.addEventListener('pointerleave', hide, { signal });
    root.addEventListener('pointerdown', hide, { signal });
    root.addEventListener('keydown', hide, { signal });
    root.addEventListener('input', hide, { signal });
    root.addEventListener('focusout', hide, { signal });
    document.addEventListener('scroll', hide, { capture: true, signal });
    window.addEventListener('resize', position, { signal });
    window.visualViewport?.addEventListener('resize', position, { signal });
    window.visualViewport?.addEventListener('scroll', hide, { signal });
    const observer = new MutationObserver(() => {
        if (active && (!root.contains(active) || !active.matches(selector) || active.dataset.utTooltip !== description.textContent)) hide();
    });
    observer.observe(root, { subtree: true, childList: true, attributes: true, attributeFilter: ['data-ut-tooltip'] });
    const resize = new ResizeObserver(position);
    resize.observe(tooltip);
    return { hide, dispose() { abort.abort(); observer.disconnect(); resize.disconnect(); hide(); } };
}
