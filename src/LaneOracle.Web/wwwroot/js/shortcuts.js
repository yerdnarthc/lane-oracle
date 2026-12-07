let cleanupListener = null;

function isEditableElement(element) {
  if (!element) {
    return false;
  }

  const tag = element.tagName;
  return (
    tag === "INPUT" || tag === "TEXTAREA" || tag === "SELECT" || Boolean(element.isContentEditable)
  );
}

export function registerDraftShortcuts(dotNetRef, inputId) {
  unregisterDraftShortcuts();

  const onKeyDown = (event) => {
    const isSlash = event.key === "/" && !event.ctrlKey && !event.metaKey && !event.altKey;
    const isCmdK = (event.ctrlKey || event.metaKey) && event.key.toLowerCase() === "k";

    if (isCmdK || (isSlash && !isEditableElement(event.target))) {
      const input = document.getElementById(inputId);
      if (input) {
        event.preventDefault();
        input.focus();
        if (typeof input.select === "function") {
          input.select();
        }
      }
      return;
    }

    if (event.key === "Escape") {
      const input = document.getElementById(inputId);
      if (input && document.activeElement === input && input.value.length > 0) {
        return;
      }

      if (dotNetRef) {
        dotNetRef.invokeMethodAsync("HandleGlobalEscape").catch(() => {});
      }
    }
  };

  window.addEventListener("keydown", onKeyDown);
  cleanupListener = () => {
    window.removeEventListener("keydown", onKeyDown);
    cleanupListener = null;
  };
}

export function unregisterDraftShortcuts() {
  if (cleanupListener) {
    cleanupListener();
  }
}
