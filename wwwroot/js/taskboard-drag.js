window.taskboardDrag = (function () {
    let boardRoot = null;
    let dotNetRef = null;
    let pointerDownHandler = null;
    let pointerMoveHandler = null;
    let pointerUpHandler = null;
    let activeDrag = null;

    const DRAG_THRESHOLD = 8;

    function init(root, dotNet) {
        dispose();

        boardRoot = root;
        dotNetRef = dotNet;

        if (!boardRoot) {
            return;
        }

        pointerDownHandler = onPointerDown;
        boardRoot.addEventListener("pointerdown", pointerDownHandler, true);
    }

    function refresh(root) {
        if (root) {
            boardRoot = root;
        }
    }

    function dispose() {
        if (boardRoot && pointerDownHandler) {
            boardRoot.removeEventListener("pointerdown", pointerDownHandler, true);
        }

        detachDocumentHandlers();
        clearActiveDrag(false);
        boardRoot = null;
        dotNetRef = null;
        pointerDownHandler = null;
    }

    function onPointerDown(event) {
        if (event.button !== 0) {
            return;
        }

        const interactive = event.target.closest("button, a, input, textarea, select, label");
        if (interactive) {
            return;
        }

        const card = event.target.closest(".kanban-card");
        if (!card || !boardRoot || !boardRoot.contains(card)) {
            return;
        }

        const taskId = card.getAttribute("data-taskid");
        if (!taskId) {
            return;
        }

        activeDrag = {
            taskId,
            card,
            startX: event.clientX,
            startY: event.clientY,
            hasMoved: false,
            ghost: null,
            offsetX: 0,
            offsetY: 0,
            activeColumn: null,
            pointerId: event.pointerId
        };

        const rect = card.getBoundingClientRect();
        activeDrag.offsetX = event.clientX - rect.left;
        activeDrag.offsetY = event.clientY - rect.top;

        pointerMoveHandler = onPointerMove;
        pointerUpHandler = onPointerUp;
        document.addEventListener("pointermove", pointerMoveHandler, true);
        document.addEventListener("pointerup", pointerUpHandler, true);
        document.addEventListener("pointercancel", pointerUpHandler, true);
    }

    function onPointerMove(event) {
        if (!activeDrag) {
            return;
        }

        const deltaX = event.clientX - activeDrag.startX;
        const deltaY = event.clientY - activeDrag.startY;

        if (!activeDrag.hasMoved) {
            if (Math.abs(deltaX) < DRAG_THRESHOLD && Math.abs(deltaY) < DRAG_THRESHOLD) {
                return;
            }

            beginDrag(event);
        }

        event.preventDefault();
        updateGhostPosition(event.clientX, event.clientY);
        updateHoveredColumn(event.clientX, event.clientY);
    }

    function beginDrag(event) {
        if (!activeDrag || !dotNetRef) {
            return;
        }

        activeDrag.hasMoved = true;
        activeDrag.card.classList.add("js-dragging");

        const ghost = activeDrag.card.cloneNode(true);
        ghost.classList.add("kanban-card-drag-ghost");
        ghost.style.width = `${activeDrag.card.getBoundingClientRect().width}px`;
        ghost.style.pointerEvents = "none";
        document.body.appendChild(ghost);
        activeDrag.ghost = ghost;

        updateGhostPosition(event.clientX, event.clientY);
        dotNetRef.invokeMethodAsync("OnTaskDragStateChanged", activeDrag.taskId, true);
    }

    function updateGhostPosition(clientX, clientY) {
        if (!activeDrag || !activeDrag.ghost) {
            return;
        }

        const x = clientX - activeDrag.offsetX;
        const y = clientY - activeDrag.offsetY;
        activeDrag.ghost.style.transform = `translate(${x}px, ${y}px) rotate(1.5deg)`;
    }

    function updateHoveredColumn(clientX, clientY) {
        if (!boardRoot || !activeDrag) {
            return;
        }

        const element = document.elementFromPoint(clientX, clientY);
        const column = element ? element.closest(".kanban-col") : null;

        if (activeDrag.activeColumn === column) {
            return;
        }

        if (activeDrag.activeColumn) {
            activeDrag.activeColumn.classList.remove("drop-hover");
        }

        activeDrag.activeColumn = column && boardRoot.contains(column) ? column : null;

        if (activeDrag.activeColumn) {
            activeDrag.activeColumn.classList.add("drop-hover");
        }
    }

    function onPointerUp(event) {
        if (!activeDrag) {
            return;
        }

        const dropColumn = activeDrag.activeColumn;
        const taskId = activeDrag.taskId;
        const didDrag = activeDrag.hasMoved;

        detachDocumentHandlers();

        if (didDrag && dropColumn && dotNetRef) {
            const columnKey = dropColumn.getAttribute("data-column-key");
            if (columnKey) {
                dotNetRef.invokeMethodAsync("OnTaskDroppedFromJs", taskId, columnKey);
            } else {
                dotNetRef.invokeMethodAsync("OnTaskDragStateChanged", taskId, false);
            }
        } else if (didDrag && dotNetRef) {
            dotNetRef.invokeMethodAsync("OnTaskDragStateChanged", taskId, false);
        }

        clearActiveDrag(true);
    }

    function detachDocumentHandlers() {
        if (pointerMoveHandler) {
            document.removeEventListener("pointermove", pointerMoveHandler, true);
            pointerMoveHandler = null;
        }

        if (pointerUpHandler) {
            document.removeEventListener("pointerup", pointerUpHandler, true);
            document.removeEventListener("pointercancel", pointerUpHandler, true);
            pointerUpHandler = null;
        }
    }

    function clearActiveDrag(removeGhost) {
        if (!activeDrag) {
            return;
        }

        if (activeDrag.card) {
            activeDrag.card.classList.remove("js-dragging");
        }

        if (activeDrag.activeColumn) {
            activeDrag.activeColumn.classList.remove("drop-hover");
        }

        if (removeGhost && activeDrag.ghost && activeDrag.ghost.parentNode) {
            activeDrag.ghost.parentNode.removeChild(activeDrag.ghost);
        }

        activeDrag = null;
    }

    return {
        init,
        refresh,
        dispose
    };
})();
