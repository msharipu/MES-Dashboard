(function () {
    // Make HTML5 DnD work reliably in WebView by ensuring dataTransfer has payload
    document.addEventListener("dragstart", function (e) {
        const card = e.target.closest?.(".kanban-card");
        if (!card) return;

        const id = card.getAttribute("data-taskid");
        if (!id) return;

        // This is the crucial part many WebViews require
        e.dataTransfer.setData("text/plain", id);
        e.dataTransfer.effectAllowed = "move";
        e.dataTransfer.dropEffect = "move";
    }, true);
})();