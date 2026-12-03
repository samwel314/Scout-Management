
document.addEventListener("DOMContentLoaded", () => {
    initializeOpenSession();
    initializeSessionTimer();
    initializeAttendance();
});

function initializeOpenSession() {
    const page = document.getElementById("sessionsPage");
    const form = document.getElementById("openSessionForm");

    if (!page || !form) return;

    const modalElement = document.getElementById("openSessionModal");
    const modal = bootstrap.Modal.getOrCreateInstance(modalElement);

    const toastElement = document.getElementById("appToast");
    const toastMessage = document.getElementById("appToastMessage");
    const toast = bootstrap.Toast.getOrCreateInstance(toastElement);

    const submitButton = form.querySelector('button[type="submit"]');

    const operationFailedMessage = page.dataset.operationFailed;
    const detailsUrlTemplate = page.dataset.detailsUrlTemplate;

    // Initialize client-side validation.
    $(form).removeData("validator");
    $(form).removeData("unobtrusiveValidation");
    $.validator.unobtrusive.parse(form);

    form.addEventListener("submit", async event => {
        event.preventDefault();

        if (!$(form).valid()) return;

        setSubmitLoading(true);
        clearFormError();

        try {
            const response = await fetch(form.action, {
                method: "POST",
                body: new FormData(form),
                headers: {
                    Accept: "application/json"
                }
            });

            const result = await response.json();

            if (!response.ok || !result.isSuccess) {
                if (result.errors) {
                    showValidationErrors(result.errors);
                }

                showFormError(result.message);

                showToast(
                    result.message || operationFailedMessage,
                    false
                );

                return;
            }

            showToast(result.message, true);

            modal.hide();

            const sessionId = result.data?.id;

            if (!sessionId) {
                console.error(
                    "Session opened, but the response did not contain its ID."
                );

                return;
            }

            const detailsUrl = detailsUrlTemplate.replace(
                "__id__",
                encodeURIComponent(sessionId)
            );

            window.location.href = detailsUrl;

        } catch (error) {
            console.error("Open session failed:", error);

            showToast(operationFailedMessage, false);

        } finally {
            setSubmitLoading(false);
        }
    });

    // Clear field validation when the user edits the input.
    form.addEventListener("input", event => {
        clearFieldValidation(event.target);
    });

    form.addEventListener("change", event => {
        clearFieldValidation(event.target);
    });

    // Reset form when modal is closed.
    modalElement.addEventListener("hidden.bs.modal", () => {
        form.reset();
        clearValidationErrors();
        clearFormError();
    });

    function clearFieldValidation(input) {
        if (!input.name) return;

        const validationMessage = form.querySelector(
            `[data-valmsg-for="${input.name}"]`
        );

        if (validationMessage) {
            validationMessage.textContent = "";
            validationMessage.classList.remove("field-validation-error");
            validationMessage.classList.add("field-validation-valid");
        }

        input.classList.remove("input-validation-error");
    }

    function showValidationErrors(errors) {
        Object.entries(errors).forEach(([field, messages]) => {
            const input = form.querySelector(`[name="${field}"]`);

            const validationMessage = form.querySelector(
                `[data-valmsg-for="${field}"]`
            );

            if (input) {
                input.classList.add("input-validation-error");
            }

            if (validationMessage) {
                validationMessage.textContent = messages.join(" ");
                validationMessage.classList.remove("field-validation-valid");
                validationMessage.classList.add("field-validation-error");
            }
        });
    }

    function clearValidationErrors() {
        form.querySelectorAll("[data-valmsg-for]").forEach(element => {
            element.textContent = "";
            element.classList.remove("field-validation-error");
            element.classList.add("field-validation-valid");
        });

        form.querySelectorAll(".input-validation-error").forEach(input => {
            input.classList.remove("input-validation-error");
        });

        $(form).validate().resetForm();
    }

    function showFormError(message) {
        const errorElement = form.querySelector("[data-form-error]");

        if (errorElement) {
            errorElement.textContent = message ?? "";
        }
    }

    function clearFormError() {
        const errorElement = form.querySelector("[data-form-error]");

        if (errorElement) {
            errorElement.textContent = "";
        }
    }

    function setSubmitLoading(isLoading) {
        submitButton.disabled = isLoading;

        if (isLoading) {
            submitButton.dataset.originalText = submitButton.innerHTML;

            submitButton.innerHTML = `
                <span class="spinner-border spinner-border-sm me-1"
                      role="status"
                      aria-hidden="true"></span>`;
        } else {
            submitButton.innerHTML = submitButton.dataset.originalText;
        }
    }

    function showToast(message, isSuccess) {
        toastElement.classList.remove(
            "text-bg-success",
            "text-bg-danger"
        );

        toastElement.classList.add(
            isSuccess ? "text-bg-success" : "text-bg-danger"
        );

        toastMessage.textContent = message;
        toast.show();
    }
}

function initializeSessionTimer() {
    const timer = document.getElementById("sessionTimer");

    if (!timer) return;

    let elapsedSeconds = Number.parseInt(
        timer.dataset.elapsedSeconds,
        10
    );

    if (!Number.isFinite(elapsedSeconds) || elapsedSeconds < 0) {
        elapsedSeconds = 0;
    }

    const isRunning = timer.dataset.isRunning === "true";

    // Use a monotonic clock instead of the client's system clock.
    const startedAt = performance.now();

    function updateTimer() {
        const additionalSeconds = isRunning
            ? Math.floor((performance.now() - startedAt) / 1000)
            : 0;

        const totalSeconds = elapsedSeconds + additionalSeconds;

        const hours = Math.floor(totalSeconds / 3600);
        const minutes = Math.floor((totalSeconds % 3600) / 60);
        const seconds = totalSeconds % 60;

        const pad = value => String(value).padStart(2, "0");

        timer.textContent =
            `${pad(hours)}:${pad(minutes)}:${pad(seconds)}`;
    }

    updateTimer();

    if (isRunning) {
        window.setInterval(updateTimer, 1000);
    }
}

function initializeAttendance() {
    const page = document.getElementById("sessionDetailsPage");

    if (!page) return;

    const attendanceUrl = page.dataset.attendanceUrl;
    const sessionId = page.dataset.sessionId;

    const token = page.querySelector(
        'input[name="__RequestVerificationToken"]'
    )?.value;

    if (!attendanceUrl || !sessionId || !token) {
        console.error("Attendance configuration is missing.");
        return;
    }

    const presentCountElement = document.getElementById("presentCount");
    const absentCountElement = document.getElementById("absentCount");

    let presentCount = Number(page.dataset.presentCount);
    let absentCount = Number(page.dataset.absentCount);

    const toastElement = document.getElementById("appToast");
    const toastMessage = document.getElementById("appToastMessage");

    let toast = null;

    if (toastElement && toastMessage && window.bootstrap) {
        toast = bootstrap.Toast.getOrCreateInstance(toastElement);
    }

    page.addEventListener("click", async event => {
        const button = event.target.closest(".js-toggle-attendance");

        if (!button || button.disabled) return;

        const row = button.closest("tr");

        if (!row) return;

        const childId = button.dataset.childId;
        const wasPresent = button.dataset.isPresent === "true";
        const requestedPresence = !wasPresent;

        button.disabled = true;

        try {
            const formData = new URLSearchParams();

            formData.append("id", sessionId);
            formData.append("childId", childId);
            formData.append("isPresent", requestedPresence.toString());
            formData.append("__RequestVerificationToken", token);

            const response = await fetch(attendanceUrl, {
                method: "POST",
                headers: {
                    "Content-Type": "application/x-www-form-urlencoded",
                    "Accept": "application/json"
                },
                body: formData
            });

            const result = await response.json();

            if (!response.ok || !result.isSuccess || !result.data) {
                showAttendanceToast(
                    result.message || page.dataset.operationFailed,
                    false
                );

                return;
            }

            const attendance = result.data;
            const actualPresence = attendance.isPresent;

            // Update counters only if the state actually changed.
            if (wasPresent !== actualPresence) {
                presentCount += actualPresence ? 1 : -1;
                absentCount += actualPresence ? -1 : 1;
            }

            updateAttendanceCounts();

            updateAttendanceRow(row, button, attendance);

            showAttendanceToast(result.message, true);

        } catch (error) {
            console.error("Attendance request failed:", error);

            showAttendanceToast(
                page.dataset.operationFailed,
                false
            );

        } finally {
            button.disabled = false;
        }
    });

    function updateAttendanceCounts() {
        page.dataset.presentCount = presentCount;
        page.dataset.absentCount = absentCount;

        presentCountElement.textContent =
            `${page.dataset.presentLabel}: ${presentCount}`;

        absentCountElement.textContent =
            `${page.dataset.absentLabel}: ${absentCount}`;
    }

    function updateAttendanceRow(row, button, attendance) {
        const isPresent = attendance.isPresent;

        const statusElement = row.querySelector(".attendance-status");
        const pointsElement = row.querySelector(".attendance-points");
        const timeElement = row.querySelector(".attendance-time");

        // Update attendance status.
        statusElement.className = isPresent
            ? "badge bg-success-subtle text-success attendance-status"
            : "badge bg-secondary-subtle text-secondary attendance-status";

        statusElement.textContent = isPresent
            ? page.dataset.presentStatus
            : page.dataset.absentStatus;

        // Update awarded points.
        pointsElement.textContent =
            attendance.pointsAwarded ?? "—";

        // Update attendance time.
        timeElement.textContent = attendance.attendedAt
            ? new Date(attendance.attendedAt).toLocaleTimeString([], {
                hour: "2-digit",
                minute: "2-digit"
            })
            : "—";

        // Update button state.
        button.dataset.isPresent = isPresent.toString();

        button.classList.toggle(
            "btn-outline-success",
            !isPresent
        );

        button.classList.toggle(
            "btn-outline-danger",
            isPresent
        );

        if (isPresent) {
            button.innerHTML = `
                <i class="bi bi-x-circle me-1"></i>
                ${page.dataset.cancelAttendanceLabel}`;
        } else {
            button.innerHTML = `
                <i class="bi bi-check-circle me-1"></i>
                ${page.dataset.markPresentLabel}`;
        }
    }

    function showAttendanceToast(message, isSuccess) {
        if (!toast || !toastElement || !toastMessage) {
            console.warn(message);
            return;
        }

        toastElement.classList.remove(
            "text-bg-success",
            "text-bg-danger"
        );

        toastElement.classList.add(
            isSuccess ? "text-bg-success" : "text-bg-danger"
        );

        toastMessage.textContent = message;
        toast.show();
    }
}
