(() => {
  const curtain = document.getElementById("lo-boot-curtain");
  if (!curtain) return;

  const appRoot = document.getElementById("app");
  const statusEl = curtain.querySelector("[data-boot-status]");
  const fillEl = curtain.querySelector("[data-boot-fill]");
  const reducedMotion = window.matchMedia?.("(prefers-reduced-motion: reduce)")?.matches ?? false;

  let phase = 0;
  let finished = false;
  let observer = null;
  let creepTimer = 0;
  let safetyTimer = 0;

  function setProgress(pct, label) {
    if (fillEl) {
      fillEl.style.transform = `scaleX(${Math.max(0.04, Math.min(1, pct))})`;
    }
    if (statusEl && label) {
      statusEl.textContent = label;
    }
  }

  function advanceToSnapshotPhase() {
    if (finished || phase >= 1) return;
    phase = 1;
    setProgress(0.72, "Hydrating patch meta & matchups…");
  }

  function finishBoot() {
    if (finished) return;
    finished = true;

    if (observer) {
      observer.disconnect();
      observer = null;
    }
    if (creepTimer) window.clearInterval(creepTimer);
    if (safetyTimer) window.clearTimeout(safetyTimer);

    setProgress(1, "Draft Desk locked");

    if (reducedMotion) {
      curtain.classList.add("is-exiting");
      window.setTimeout(() => curtain.remove(), 140);
      return;
    }

    // Brief 90ms lock-in beat on 100% gold gauge before parting the twin broadcast gates
    window.setTimeout(() => {
      curtain.classList.add("is-exiting");
      window.setTimeout(() => curtain.remove(), 460);
    }, 90);
  }

  function checkDomState() {
    if (!appRoot || finished) return;

    if (
      appRoot.querySelector('[data-testid="draft-arena"]') ||
      appRoot.querySelector('[data-testid="load-error"]')
    ) {
      finishBoot();
      return;
    }

    if (appRoot.querySelector('[data-testid="loading-state"]')) {
      advanceToSnapshotPhase();
    }
  }

  setProgress(0.18, "Initializing draft engine…");

  let creepValue = 0.18;
  creepTimer = window.setInterval(() => {
    if (finished) return;
    const cap = phase === 0 ? 0.62 : 0.9;
    creepValue = creepValue + (cap - creepValue) * 0.16;
    setProgress(creepValue);
  }, 90);

  if (appRoot) {
    observer = new MutationObserver(checkDomState);
    observer.observe(appRoot, { childList: true, subtree: true });
    checkDomState();
  }

  // Failsafe in case Blazor boot stalls or runs in an unusual environment
  safetyTimer = window.setTimeout(finishBoot, 12000);
})();
