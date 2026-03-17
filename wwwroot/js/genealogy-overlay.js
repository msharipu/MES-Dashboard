window.genealogyOverlay = (function () {
    let escapeHandler = null;

    function unregisterEscape() {
        if (escapeHandler) {
            document.removeEventListener("keydown", escapeHandler, true);
            escapeHandler = null;
        }
    }

    function registerEscape(element, dotNetRef) {
        unregisterEscape();

        escapeHandler = function (event) {
            if (event.key !== "Escape") {
                return;
            }

            event.preventDefault();
            dotNetRef.invokeMethodAsync("CloseDetailOverlayFromJs");
        };

        document.addEventListener("keydown", escapeHandler, true);

        if (element && typeof element.focus === "function") {
            window.setTimeout(function () {
                element.focus();
            }, 0);
        }
    }

    return {
        registerEscape,
        unregisterEscape
    };
})();
