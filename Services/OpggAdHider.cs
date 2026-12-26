namespace LeagueHelpoWithDotnet.Services;

// injectOpggCSS from index.html: hides OP.GG's own ad slots.
public static class OpggAdHider
{
    public const string Script = """
(() => {
    if (window !== window.top || !/(^|\.)op\.gg$/.test(location.hostname)) return;

    const start = () => {
        const style = document.createElement('style');
        style.textContent = `
        [class*="ad-container"],
        [class*="AdContainer"],
        [class*="advertisement"],
        [class*="Advertisement"],
        [class*="SashTextBanner-module_responsive"],
        div:has(.opgg-kit-sash-text-banner) {
            display: none !important;
        }
        .ac-player-ph { display: none; }
    
        `;
        document.head.appendChild(style);

        (function hideAdLabels() {
            function run() {
                document.querySelectorAll('div').forEach(el => {
                    if (el.childNodes.length === 1 &&
                        el.childNodes[0].nodeType === Node.TEXT_NODE &&
                        el.childNodes[0].textContent.trim() === 'ADVERTISEMENT') {
                        const grandparent = el.parentElement?.parentElement;
                        if (grandparent) grandparent.style.display = 'none';
                    }
                });
            }
            run();
            new MutationObserver(run).observe(document.body, { childList: true, subtree: true });
        })();
    
    };

    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', start, { once: true });
    else start();
})();
""";
}
