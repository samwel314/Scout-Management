document.addEventListener("DOMContentLoaded", () => {
    initializeOpenSession();
    initializeSessionTimer();
    initializeAttendance();
    initializeCompleteSession();
    initializeSessionActivities();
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

    let elapsedSeconds = Number.parseInt(timer.dataset.elapsedSeconds, 10);
    if (!Number.isFinite(elapsedSeconds) || elapsedSeconds < 0) elapsedSeconds = 0;

    const isRunning = timer.dataset.isRunning === "true";
    const completionButton = document.getElementById("completeSessionButton");
    const completionMessage = document.getElementById("completionAvailabilityMessage");
    const page = document.getElementById("sessionDetailsPage");
    const startedAt = performance.now();
    const completionRemainingAtLoad = Number.parseInt(
        timer.dataset.completionRemainingSeconds ?? "0",
        10
    ) || 0;

    function updateTimer() {
        const additionalSeconds = isRunning
            ? Math.floor((performance.now() - startedAt) / 1000)
            : 0;

        const totalSeconds = elapsedSeconds + additionalSeconds;
        const hours = Math.floor(totalSeconds / 3600);
        const minutes = Math.floor((totalSeconds % 3600) / 60);
        const seconds = totalSeconds % 60;
        const pad = value => String(value).padStart(2, "0");

        timer.textContent = `${pad(hours)}:${pad(minutes)}:${pad(seconds)}`;

        if (completionButton && isRunning) {
            const remaining = Math.max(0, completionRemainingAtLoad - additionalSeconds);
            completionButton.disabled = remaining > 0;

            if (remaining === 0 && completionMessage) {
                completionMessage.classList.remove("text-muted");
                completionMessage.classList.add("text-success");
                completionMessage.textContent = page.dataset.completionAvailableText;
            }
        }
    }

    updateTimer();
    if (isRunning) window.setInterval(updateTimer, 1000);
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

    const toastElement = document.getElementById("sessionToast");
    const toastMessage = document.getElementById("sessionToastMessage");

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
            updateActivityChildOption(attendance);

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

    function updateActivityChildOption(attendance) {
        const childSelect = document.getElementById("activityChildId");
        const recordButton = document.getElementById("recordSessionActivityButton");
        const firstAttendanceMessage = document.getElementById("markAttendanceFirstMessage");

        if (!childSelect) return;

        const existingOption = Array.from(childSelect.options).find(
            option => option.value === attendance.childId
        );

        if (attendance.isPresent && !existingOption) {
            const option = document.createElement("option");
            option.value = attendance.childId;

            const identifier = attendance.personalPhoneNumber || attendance.guardianPhoneNumber;
            option.textContent = `${attendance.childName}` +
                (identifier ? ` — ${identifier}` : ` — ${attendance.schoolStage}`);

            childSelect.appendChild(option);
        } else if (!attendance.isPresent && existingOption) {
            existingOption.remove();
        }

        const hasPresentChildren = childSelect.options.length > 1;
        childSelect.disabled = !hasPresentChildren;
        if (recordButton) recordButton.disabled = !hasPresentChildren;
        if (firstAttendanceMessage) {
            firstAttendanceMessage.hidden = hasPresentChildren;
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

function initializeCompleteSession() {
    const page = document.getElementById("sessionDetailsPage");
    const button = document.getElementById("completeSessionButton");
    const modalElement = document.getElementById("completeSessionModal");
    const confirmButton = document.getElementById("confirmCompleteSessionButton");

    if (!page || !button || !modalElement || !confirmButton || !window.bootstrap) return;

    const token = page.querySelector('input[name="__RequestVerificationToken"]')?.value;
    if (!token) return;

    const modal = bootstrap.Modal.getOrCreateInstance(modalElement);

    button.addEventListener("click", () => {
        if (button.disabled) return;
        modal.show();
    });

    confirmButton.addEventListener("click", async () => {
        if (button.disabled || confirmButton.disabled) return;

        button.disabled = true;
        confirmButton.disabled = true;
        const originalButtonHtml = button.innerHTML;
        const originalConfirmHtml = confirmButton.innerHTML;
        const spinner = '<span class="spinner-border spinner-border-sm me-1" role="status" aria-hidden="true"></span>';
        button.innerHTML = spinner;
        confirmButton.innerHTML = spinner;

        try {
            const body = new URLSearchParams();
            body.append("id", page.dataset.sessionId);
            body.append("__RequestVerificationToken", token);

            const response = await fetch(page.dataset.completeUrl, {
                method: "POST",
                headers: {
                    "Content-Type": "application/x-www-form-urlencoded",
                    "Accept": "application/json"
                },
                body
            });

            const result = await response.json();
            if (!response.ok || !result.isSuccess) {
                showSessionToast(result.message || page.dataset.operationFailed, false);
                button.disabled = false;
                confirmButton.disabled = false;
                button.innerHTML = originalButtonHtml;
                confirmButton.innerHTML = originalConfirmHtml;
                return;
            }

            modal.hide();
            showSessionToast(result.message, true);
            window.location.reload();
        } catch (error) {
            console.error("Complete session failed:", error);
            showSessionToast(page.dataset.operationFailed, false);
            button.disabled = false;
            confirmButton.disabled = false;
            button.innerHTML = originalButtonHtml;
            confirmButton.innerHTML = originalConfirmHtml;
        }
    });
}

function initializeSessionActivities() {
    const page = document.getElementById("sessionDetailsPage");
    const form = document.getElementById("sessionActivityForm");

    if (!page) return;

    const token = page.querySelector('input[name="__RequestVerificationToken"]')?.value;
    const tableBody = document.getElementById("sessionActivitiesTableBody");
    const countElement = document.getElementById("sessionActivityCount");
    const removeModalElement = document.getElementById("removeSessionActivityModal");
    const confirmRemoveButton = document.getElementById("confirmRemoveSessionActivityButton");

    let recordCount = Number.parseInt(countElement?.textContent ?? "0", 10) || 0;
    let pendingRemoveButton = null;
    let removeModal = null;

    if (removeModalElement && window.bootstrap) {
        removeModal = bootstrap.Modal.getOrCreateInstance(removeModalElement);
    }

    if (form) {
        form.addEventListener("submit", async event => {
            event.preventDefault();

            const childId = form.querySelector('[name="childId"]')?.value;
            const activityId = form.querySelector('[name="activityId"]')?.value;
            const submitButton = document.getElementById("recordSessionActivityButton");

            if (!childId || !activityId || !token || !submitButton || submitButton.disabled) return;

            submitButton.disabled = true;

            try {
                const body = new URLSearchParams();
                body.append("id", page.dataset.sessionId);
                body.append("childId", childId);
                body.append("activityId", activityId);
                body.append("__RequestVerificationToken", token);

                const response = await fetch(page.dataset.recordActivityUrl, {
                    method: "POST",
                    headers: {
                        "Content-Type": "application/x-www-form-urlencoded",
                        "Accept": "application/json"
                    },
                    body
                });

                const result = await response.json();
                if (!response.ok || !result.isSuccess || !result.data) {
                    showSessionToast(result.message || page.dataset.operationFailed, false);
                    return;
                }

                appendSessionActivityRow(result.data);
                form.querySelector('[name="activityId"]').value = "";
                showSessionToast(result.message || page.dataset.activityRecorded, true);
            } catch (error) {
                console.error("Record session activity failed:", error);
                showSessionToast(page.dataset.operationFailed, false);
            } finally {
                submitButton.disabled = false;
            }
        });
    }

    // Open the Bootstrap confirmation modal for removing an activity record.
    page.addEventListener("click", event => {
        const button = event.target.closest(".js-remove-session-activity");
        if (!button || button.disabled) return;

        if (!removeModal || !confirmRemoveButton) {
            console.error("Remove activity confirmation modal is not available.");
            return;
        }

        pendingRemoveButton = button;
        removeModal.show();
    });

    // Execute the removal only after the user confirms in the modal.
    if (confirmRemoveButton) {
        confirmRemoveButton.addEventListener("click", async () => {
            if (!pendingRemoveButton || confirmRemoveButton.disabled || !token) return;

            const button = pendingRemoveButton;
            const row = button.closest("tr");
            const originalButtonHtml = confirmRemoveButton.innerHTML;
            const spinner = '<span class="spinner-border spinner-border-sm me-1" role="status" aria-hidden="true"></span>';

            button.disabled = true;
            confirmRemoveButton.disabled = true;
            confirmRemoveButton.innerHTML = spinner;

            try {
                const body = new URLSearchParams();
                body.append("id", page.dataset.sessionId);
                body.append("recordId", button.dataset.recordId);
                body.append("__RequestVerificationToken", token);

                const response = await fetch(page.dataset.removeActivityUrl, {
                    method: "POST",
                    headers: {
                        "Content-Type": "application/x-www-form-urlencoded",
                        "Accept": "application/json"
                    },
                    body
                });

                const result = await response.json();
                if (!response.ok || !result.isSuccess) {
                    showSessionToast(result.message || page.dataset.operationFailed, false);
                    button.disabled = false;
                    return;
                }

                row?.remove();
                recordCount = Math.max(0, recordCount - 1);
                if (countElement) countElement.textContent = recordCount;

                if (recordCount === 0 && tableBody) {
                    const emptyRow = document.createElement("tr");
                    emptyRow.id = "noSessionActivitiesRow";
                    const cell = document.createElement("td");
                    cell.colSpan = 5;
                    cell.className = "text-center text-muted py-4";
                    cell.textContent = page.dataset.noActivityRecords;
                    emptyRow.appendChild(cell);
                    tableBody.appendChild(emptyRow);
                }

                removeModal?.hide();
                pendingRemoveButton = null;
                showSessionToast(result.message, true);
            } catch (error) {
                console.error("Remove session activity failed:", error);
                showSessionToast(page.dataset.operationFailed, false);
                button.disabled = false;
            } finally {
                confirmRemoveButton.disabled = false;
                confirmRemoveButton.innerHTML = originalButtonHtml;
            }
        });
    }

    if (removeModalElement) {
        removeModalElement.addEventListener("hidden.bs.modal", () => {
            pendingRemoveButton = null;
        });
    }

    function appendSessionActivityRow(record) {
        if (!tableBody) return;

        document.getElementById("noSessionActivitiesRow")?.remove();

        const row = document.createElement("tr");
        row.dataset.sessionActivityId = record.id;

        const childCell = document.createElement("td");
        childCell.className = "fw-semibold";
        const childLink = document.createElement("a");
        childLink.className = "text-decoration-none";
        childLink.href = page.dataset.childProfileUrlTemplate.replace(
            "__id__",
            encodeURIComponent(record.childId)
        );
        childLink.textContent = record.childName;
        childCell.appendChild(childLink);

        const activityCell = document.createElement("td");
        activityCell.textContent = record.activityName;

        const pointsCell = document.createElement("td");
        pointsCell.className = "fw-bold";
        pointsCell.textContent = `+${record.pointsAwarded}`;

        const timeCell = document.createElement("td");
        timeCell.textContent = new Date(record.recordedAt).toLocaleTimeString([], {
            hour: "2-digit",
            minute: "2-digit"
        });

        const actionsCell = document.createElement("td");
        const removeButton = document.createElement("button");
        removeButton.type = "button";
        removeButton.className = "btn btn-sm btn-outline-danger js-remove-session-activity";
        removeButton.dataset.recordId = record.id;
        removeButton.innerHTML = '<i class="bi bi-trash me-1"></i>' +
            (page.dataset.removeActivityLabel || "Remove");
        actionsCell.appendChild(removeButton);

        row.append(childCell, activityCell, pointsCell, timeCell, actionsCell);
        tableBody.prepend(row);

        recordCount++;
        if (countElement) countElement.textContent = recordCount;
    }
}

function showSessionToast(message, isSuccess) {
    const toastElement = document.getElementById("sessionToast");
    const toastMessage = document.getElementById("sessionToastMessage");

    if (!toastElement || !toastMessage || !window.bootstrap) {
        console.warn(message);
        return;
    }

    toastElement.classList.remove("text-bg-success", "text-bg-danger");
    toastElement.classList.add(isSuccess ? "text-bg-success" : "text-bg-danger");
    toastMessage.textContent = message ?? "";
    bootstrap.Toast.getOrCreateInstance(toastElement).show();
}