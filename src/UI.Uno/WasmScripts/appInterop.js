(function () {
    let activeRecognition = null;
    let observerStarted = false;

    function syncTextNode(node) {
        if (!node || node.nodeType !== 1) return;
        if (node.getAttribute("elementtype") === "TextBlock" && node.childElementCount === 0) {
            const label = node.getAttribute("aria-label");
            if (label && node.textContent !== label) {
                node.textContent = label;
            }
        }
        if (node.children) {
            for (const child of node.children) syncTextNode(child);
        }
    }

    function startSemanticsTextMirror() {
        if (observerStarted) return;
        const root = document.getElementById("uno-semantics-root");
        if (!root) { setTimeout(startSemanticsTextMirror, 250); return; }
        observerStarted = true;
        syncTextNode(root);
        new MutationObserver((mutations) => {
            for (const m of mutations) {
                if (m.type === "attributes" && m.attributeName === "aria-label") syncTextNode(m.target);
                for (const added of m.addedNodes) syncTextNode(added);
            }
        }).observe(root, { childList: true, subtree: true, attributes: true, attributeFilter: ["aria-label"] });
    }

    window.unoWorkOrders = {
        getOrigin: () => window.location.origin,
        getRelativeUrl: () => window.location.pathname + window.location.search,
        setUrl: (url, replace) => {
            const target = url.startsWith("/") ? url : "/" + url;
            if (replace) {
                window.history.replaceState(null, "", target);
            } else if (window.location.pathname + window.location.search !== target) {
                window.history.pushState(null, "", target);
            }
        },
        setTitle: (title) => { document.title = title; },
        getStorage: (key) => { try { return window.localStorage.getItem(key); } catch { return null; } },
        setStorage: (key, value) => { try { window.localStorage.setItem(key, value); } catch { } },
        removeStorage: (key) => { try { window.localStorage.removeItem(key); } catch { } },
        getCulture: () => (navigator.languages && navigator.languages[0]) || navigator.language || "en-US",
        copyText: (text) => { try { navigator.clipboard?.writeText(text); } catch { } },
        printPage: () => window.print(),
        downloadCsv: (fileName, content) => {
            const blob = new Blob([content], { type: "text/csv;charset=utf-8;" });
            const url = URL.createObjectURL(blob);
            const a = document.createElement("a");
            a.href = url;
            a.download = fileName;
            document.body.appendChild(a);
            a.click();
            document.body.removeChild(a);
            URL.revokeObjectURL(url);
        },
        speakText: (text, lang) => {
            if (!window.speechSynthesis || !text) return;
            window.speechSynthesis.cancel();
            const u = new SpeechSynthesisUtterance(text);
            u.lang = lang || "en-US";
            window.speechSynthesis.speak(u);
        },
        stopDictation: () => { if (activeRecognition) { activeRecognition.stop(); activeRecognition = null; } },
        enableAccessibility: () => {
            try { Uno?.UI?.Runtime?.Accessibility?.managedEnableAccessibility?.(); } catch { }
            startSemanticsTextMirror();
        }
    };
})();
