//window.taskboardPaste = {
//    init: function (dotnetRef) {
//        document.addEventListener("paste", async (ev) => {
//            if (!ev.clipboardData) return;

//            // Find an image in clipboard items
//            const items = ev.clipboardData.items;
//            for (let i = 0; i < items.length; i++) {
//                const item = items[i];
//                if (item.type && item.type.startsWith("image/")) {
//                    const file = item.getAsFile();
//                    if (!file) continue;

//                    // Convert image blob to base64 data URL
//                    const dataUrl = await new Promise((resolve) => {
//                        const r = new FileReader();
//                        r.onload = () => resolve(r.result);
//                        r.readAsDataURL(file);
//                    });

//                    // Notify .NET (Blazor)
//                    await dotnetRef.invokeMethodAsync("OnPastedImage", dataUrl, file.type);

//                    // Prevent default paste (optional)
//                    ev.preventDefault();
//                    break;
//                }
//            }
//        });
//    }
//};

window.taskboardPaste = {
    initForElement: function (elementId, dotnetRef) {
        const el = document.getElementById(elementId);
        if (!el) return;

        // Avoid double-binding
        if (el.__pasteBound) return;
        el.__pasteBound = true;

        el.addEventListener("paste", async (ev) => {
            if (!ev.clipboardData) return;

            const items = ev.clipboardData.items;
            for (let i = 0; i < items.length; i++) {
                const item = items[i];

                if (item.type && item.type.startsWith("image/")) {
                    const file = item.getAsFile();
                    if (!file) continue;

                    const dataUrl = await new Promise((resolve) => {
                        const r = new FileReader();
                        r.onload = () => resolve(r.result);
                        r.readAsDataURL(file);
                    });

                    await dotnetRef.invokeMethodAsync("OnPastedImage", dataUrl, file.type);
                    ev.preventDefault();
                    break;
                }
            }
        });
    }
};

