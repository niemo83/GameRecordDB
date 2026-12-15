document.addEventListener("submit", (event) => {
    if (!(event.target instanceof HTMLFormElement)) {
        return;
    }

    const message = event.target.dataset.confirmMessage;
    if (message && !window.confirm(message)) {
        event.preventDefault();
    }
});
