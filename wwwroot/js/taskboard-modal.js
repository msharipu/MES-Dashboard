window.taskboardModal = (function () {
    let escapeHandler = null;

    function unregisterEscape() {
        if (escapeHandler) {
            document.removeEventListener("keydown", escapeHandler, true);
            escapeHandler = null;
        }
    }

    function registerEscape(dotNetRef) {
        unregisterEscape();

        escapeHandler = function (event) {
            if (event.key !== "Escape") {
                return;
            }

            event.preventDefault();
            dotNetRef.invokeMethodAsync("RequestCloseTaskModalFromJs");
        };

        document.addEventListener("keydown", escapeHandler, true);
    }

    return {
        registerEscape,
        unregisterEscape
    };
})();
