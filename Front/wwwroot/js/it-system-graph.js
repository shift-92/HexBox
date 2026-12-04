import cytoscape from "../lib/cytoscape/3.33.1/cytoscape.esm.min.js";

function serverIcon(color) {
    const svg = `<svg xmlns="http://www.w3.org/2000/svg" width="32" height="32" viewBox="0 0 32 32" fill="none" stroke="${color}" stroke-width="2">
        <rect x="3" y="4" width="26" height="10" rx="3"/><rect x="3" y="18" width="26" height="10" rx="3"/>
        <path d="M7 9h3m-3 14h3m4-14h10m-10 14h10"/></svg>`;
    return "data:image/svg+xml;charset=utf-8," + encodeURIComponent(svg);
}

function graphStyle(host) {
    const css = getComputedStyle(host);
    const color = key => css.getPropertyValue("--mud-palette-" + key).trim();
    const accent = color("primary");
    const text = color("text-primary");
    return [
        { selector: "node", style: {
            "width": 46, "height": 46, "background-color": color("surface"),
            "border-width": 2, "border-color": accent, "background-image": serverIcon(text),
            "background-width": "54%", "background-height": "54%", "label": "data(name)",
            "font-family": css.fontFamily, "font-size": 13, "color": text,
            "text-valign": "bottom", "text-margin-y": 6, "text-wrap": "ellipsis", "text-max-width": 148,
            "text-background-color": color("background"), "text-background-opacity": 0.94, "text-background-padding": 2
        } },
        { selector: ".focus", style: {
            "width": 72, "height": 72, "background-color": accent, "background-image": serverIcon(color("primary-text")),
            "border-width": 4, "border-color": color("primary-darken"), "font-size": 15, "font-weight": "bold"
        } },
        { selector: "edge", style: {
            "width": 2, "curve-style": "straight", "line-color": accent, "target-arrow-shape": "triangle",
            "target-arrow-color": accent, "arrow-scale": 1.15
        } },
        { selector: ".incoming", style: {
            "line-style": "dashed", "line-color": color("text-secondary"), "target-arrow-color": color("text-secondary")
        } },
        { selector: "node.active", style: { "underlay-color": accent, "underlay-opacity": 0.3, "underlay-padding": 6 } }
    ];
}

// Canvas does not inherit CSS colors. Observe MudThemeProvider's generated stylesheet,
// including its replacement when the user changes the accent or the system changes mode.
function observePalette(host, cy) {
    const observer = new MutationObserver(() => {
        watch();
        cy.style(graphStyle(host));
    });
    function watch() {
        observer.disconnect();
        const theme = Array.from(document.querySelectorAll("style")).find(style => /--mud-palette-primary\s*:/.test(style.textContent));
        if (theme) {
            observer.observe(theme, { childList: true, characterData: true, subtree: true });
            observer.observe(theme.parentNode, { childList: true });
        } else {
            observer.observe(document.head, { childList: true, subtree: true });
            observer.observe(document.body, { childList: true });
        }
        observer.observe(document.documentElement, { attributes: true, attributeFilter: ["class", "style"] });
    }
    watch();
    return observer;
}

function elements(focus, neighbors) {
    if (!focus) return [];
    const result = [{ data: focus, classes: "focus", position: { x: 0, y: 0 } }];
    // Keep a small neighborhood on one ring. Extra rings leave room for labels on busy systems.
    let offset = 0;
    for (let ring = 1; offset < neighbors.length; ring++) {
        const count = Math.min(7 * ring, neighbors.length - offset);
        for (let i = 0; i < count; i++) {
            const node = neighbors[offset + i];
            const angle = 2 * Math.PI * (i + (ring % 2 ? 0 : 0.5)) / count;
            result.push({ data: { id: node.id, name: node.name }, position: {
                x: 192 * ring * Math.cos(angle), y: 143 * ring * Math.sin(angle)
            } });
            result.push({ data: {
                id: "edge-" + node.id, source: node.incoming ? node.id : focus.id, target: node.incoming ? focus.id : node.id
            }, classes: node.incoming ? "incoming" : "" });
        }
        offset += count;
    }
    return result;
}

export function create(host, receiver, announcement) {
    const cy = cytoscape({ container: host, elements: [], layout: { name: "preset" }, style: graphStyle(host),
        autoungrabify: true, autounselectify: true, boxSelectionEnabled: false, minZoom: 0.035, maxZoom: 4 });
    const palette = observePalette(host, cy);
    const savedViews = new Map();
    let frame, direction, depth = 0;
    let active = -1;
    let ordered = [];
    function fit() {
        if (!cy.nodes().length) return;
        const bounds = cy.elements().boundingBox();
        const radiusX = Math.max(1, -bounds.x1, bounds.x2);
        const radiusY = Math.max(1, -bounds.y1, bounds.y2);
        const zoom = Math.max(cy.minZoom(), Math.min(1.35,
            (cy.width() - 64) / (2 * radiusX), (cy.height() - 64) / (2 * radiusY)));
        cy.viewport({ zoom, pan: { x: cy.width() / 2, y: cy.height() / 2 } });
    }
    function open(node) {
        if (node && !node.hasClass("focus")) receiver.invokeMethodAsync("OpenNeighbor", node.id(), frame);
    }
    cy.on("tap", "node", event => open(event.target));
    cy.on("mouseover", "node", event => {
        if (!event.target.hasClass("focus")) { host.style.cursor = "pointer"; event.target.addClass("active"); }
    });
    cy.on("mouseout", "node", event => { host.style.cursor = ""; event.target.removeClass("active"); });
    function keydown(event) {
        if (!ordered.length) return;
        const backward = event.key === "ArrowLeft" || event.key === "ArrowUp";
        if (backward || event.key === "ArrowRight" || event.key === "ArrowDown") {
            event.preventDefault();
            active = (active < 0 ? (backward ? ordered.length - 1 : 0) : (active + (backward ? -1 : 1) + ordered.length) % ordered.length);
            cy.nodes().removeClass("active");
            const node = cy.getElementById(ordered[active].id);
            node.addClass("active");
            announcement.textContent = node.data("name");
        } else if (event.key === "Enter" && active >= 0) {
            event.preventDefault();
            open(cy.getElementById(ordered[active].id));
        }
    }
    host.addEventListener("keydown", keydown);
    const resize = new ResizeObserver(() => {
        const dx = (host.clientWidth - cy.width()) / 2, dy = (host.clientHeight - cy.height()) / 2;
        cy.resize();
        if (dx || dy) cy.panBy({ x: dx, y: dy });
    });
    resize.observe(host);
    return {
        show(nextFrame, focus, neighbors, nextDirection, nextDepth) {
            if (nextDepth > depth) savedViews.set(frame, { pan: { ...cy.pan() }, zoom: cy.zoom() });
            const previous = nextDepth < depth ? savedViews.get(nextFrame) : null;
            if (nextDepth < depth) for (const key of savedViews.keys()) if (key >= nextFrame) savedViews.delete(key);
            const reset = frame !== nextFrame || direction !== nextDirection;
            frame = nextFrame;
            direction = nextDirection;
            depth = nextDepth;
            active = -1;
            ordered = neighbors;
            announcement.textContent = focus?.name ?? "";
            cy.batch(() => {
                cy.elements().remove();
                cy.add(elements(focus, neighbors));
            });
            if (previous) cy.viewport(previous);
            else if (reset) fit();
        },
        viewport(action) {
            if (action === "fit") fit();
            else cy.zoom({ level: cy.zoom() * (action === "in" ? 1.3 : 1 / 1.3),
                renderedPosition: { x: cy.width() / 2, y: cy.height() / 2 } });
        },
        destroy() {
            palette.disconnect();
            resize.disconnect();
            host.removeEventListener("keydown", keydown);
            cy.destroy();
        }
    };
}
