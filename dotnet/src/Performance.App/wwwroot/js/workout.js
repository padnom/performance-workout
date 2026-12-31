window.performanceWorkout = {
    /** Scrolls the exercise in progress just below the sticky toolbar, unless the user is already typing in a card. */
    revealExercise(id) {
        const card = [...document.querySelectorAll(".exercise-card")].find(item => item.dataset.exercise === id);
        if (!card || document.activeElement?.closest(".set-row")) return;
        const toolbar = document.querySelector(".workout-toolbar");
        card.style.scrollMarginTop = `${(toolbar?.offsetHeight ?? 0) + 12}px`;
        const reducedMotion = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
        card.scrollIntoView({ block: "start", behavior: reducedMotion ? "auto" : "smooth" });
    }
};
