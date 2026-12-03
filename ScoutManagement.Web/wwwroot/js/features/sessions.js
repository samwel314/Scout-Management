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

    form.addEventListener("input", event => {
        clearFieldValidation(event.target);
    });

    form.addEventListener("change", event => {
        clearFieldValidation(event.target);
    });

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

    if (!Number.isFinite(elapsedSeconds) || elapsedSeconds < 0) {
        elapsedSeconds = 0;
    }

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
            const remaining = Math.max(
                0,
                completionRemainingAtLoad - additionalSeconds
            );

            completionButton.disabled = remaining > 0;

            if (remaining === 0 && completionMessage) {
                completionMessage.classList.remove("text-muted");
                completionMessage.classList.add("text-success");
                completionMessage.textContent =
                    page.dataset.completionAvailableText;
            }
        }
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

    const toastElement = document.getElementById("sessionToast");
    const toastMessage = document.getElementById("sessionToastMessage");

    let toast = null;

    if (toastElement && toastMessage && window.bootstrap) {
        toast = bootstrap.Toast.getOrCreateInstance(toastElement);
    }

    page.addEventListener("click", async event => {
        const button = event.target.closest(".js-toggle-attendance");

        if (!button || button.disabled) return;

        const childId = button.dataset.childId;

        if (!childId) return;

        const wasPresent = button.dataset.isPresent === "true";
        const requestedPresence = !wasPresent;

        const relatedButtons = getAttendanceButtons(childId);

        relatedButtons.forEach(item => {
            item.disabled = true;
        });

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
                    Accept: "application/json"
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

            if (wasPresent !== actualPresence) {
                presentCount += actualPresence ? 1 : -1;
                absentCount += actualPresence ? -1 : 1;
            }

            updateAttendanceCounts();
            updateAttendanceRepresentations(attendance);
            updateActivityChildOption(attendance);

            showAttendanceToast(result.message, true);

        } catch (error) {
            console.error("Attendance request failed:", error);

            showAttendanceToast(
                page.dataset.operationFailed,
                false
            );

        } finally {
            getAttendanceButtons(childId).forEach(item => {
                item.disabled = false;
            });
        }
    });

    function getAttendanceButtons(childId) {
        return Array.from(
            page.querySelectorAll(".js-toggle-attendance")
        ).filter(button => button.dataset.childId === childId);
    }

    function updateAttendanceCounts() {
        page.dataset.presentCount = presentCount;
        page.dataset.absentCount = absentCount;

        if (presentCountElement) {
            presentCountElement.textContent =
                `${page.dataset.presentLabel}: ${presentCount}`;
        }

        if (absentCountElement) {
            absentCountElement.textContent =
                `${page.dataset.absentLabel}: ${absentCount}`;
        }
    }

    function updateAttendanceRepresentations(attendance) {
        const isPresent = attendance.isPresent;

        const representations = Array.from(
            page.querySelectorAll("[data-child-id]")
        ).filter(element =>
            element.dataset.childId === attendance.childId &&
            (
                element.matches("tr") ||
                element.classList.contains("session-attendance-card")
            )
        );

        representations.forEach(row => {
            const statusElement = row.querySelector(".attendance-status");
            const pointsElement = row.querySelector(".attendance-points");
            const timeElement = row.querySelector(".attendance-time");
            const button = row.querySelector(".js-toggle-attendance");

            if (statusElement) {
                statusElement.className = isPresent
                    ? "badge bg-success-subtle text-success attendance-status"
                    : "badge bg-secondary-subtle text-secondary attendance-status";

                statusElement.textContent = isPresent
                    ? page.dataset.presentStatus
                    : page.dataset.absentStatus;
            }

            if (pointsElement) {
                pointsElement.textContent =
                    attendance.pointsAwarded ?? "—";
            }

            if (timeElement) {
                timeElement.textContent = attendance.attendedAt
                    ? new Date(attendance.attendedAt).toLocaleTimeString([], {
                        hour: "2-digit",
                        minute: "2-digit"
                    })
                    : "—";
            }

            if (!button) return;

            button.dataset.isPresent = isPresent.toString();

            button.classList.toggle(
                "btn-outline-success",
                !isPresent
            );

            button.classList.toggle(
                "btn-outline-danger",
                isPresent
            );

            button.innerHTML = isPresent
                ? `<i class="bi bi-x-circle me-1"></i>
                   ${page.dataset.cancelAttendanceLabel}`
                : `<i class="bi bi-check-circle me-1"></i>
                   ${page.dataset.markPresentLabel}`;
        });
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

            const identifier =
                attendance.personalPhoneNumber ||
                attendance.guardianPhoneNumber;

            option.textContent = `${attendance.childName}` +
                (identifier
                    ? ` — ${identifier}`
                    : ` — ${attendance.schoolStage}`);

            childSelect.appendChild(option);

        } else if (!attendance.isPresent && existingOption) {
            existingOption.remove();
        }

        const hasPresentChildren = childSelect.options.length > 1;

        childSelect.disabled = !hasPresentChildren;

        if (recordButton) {
            recordButton.disabled = !hasPresentChildren;
        }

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

    if (!page || !button || !modalElement || !confirmButton || !window.bootstrap) {
        return;
    }

    const token = page.querySelector(
        'input[name="__RequestVerificationToken"]'
    )?.value;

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

        const spinner = `
            <span class="spinner-border spinner-border-sm me-1"
                  role="status"
                  aria-hidden="true"></span>`;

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
                    Accept: "application/json"
                },
                body
            });

            const result = await response.json();

            if (!response.ok || !result.isSuccess) {
                showSessionToast(
                    result.message || page.dataset.operationFailed,
                    false
                );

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

            showSessionToast(
                page.dataset.operationFailed,
                false
            );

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

    const token = page.querySelector(
        'input[name="__RequestVerificationToken"]'
    )?.value;

    const tableBody = document.getElementById("sessionActivitiesTableBody");
    const mobileList = document.getElementById("sessionActivitiesMobileList");

    const countElement = document.getElementById("sessionActivityCount");

    const removeModalElement = document.getElementById("removeSessionActivityModal");
    const confirmRemoveButton = document.getElementById("confirmRemoveSessionActivityButton");

    let recordCount = Number.parseInt(
        countElement?.textContent ?? "0",
        10
    ) || 0;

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

            const submitButton = document.getElementById(
                "recordSessionActivityButton"
            );

            if (!childId || !activityId || !token || !submitButton || submitButton.disabled) {
                return;
            }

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
                        Accept: "application/json"
                    },
                    body
                });

                const result = await response.json();

                if (!response.ok || !result.isSuccess || !result.data) {
                    showSessionToast(
                        result.message || page.dataset.operationFailed,
                        false
                    );

                    return;
                }

                appendSessionActivity(result.data);

                form.querySelector('[name="activityId"]').value = "";

                showSessionToast(
                    result.message || page.dataset.activityRecorded,
                    true
                );

            } catch (error) {
                console.error("Record session activity failed:", error);

                showSessionToast(
                    page.dataset.operationFailed,
                    false
                );

            } finally {
                submitButton.disabled = false;
            }
        });
    }

    // Open confirmation modal for removing an activity record.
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

    // Remove activity after confirmation.
    if (confirmRemoveButton) {
        confirmRemoveButton.addEventListener("click", async () => {
            if (!pendingRemoveButton || confirmRemoveButton.disabled || !token) {
                return;
            }

            const button = pendingRemoveButton;
            const recordId = button.dataset.recordId;

            const relatedButtons = getActivityRemoveButtons(recordId);

            const originalButtonHtml = confirmRemoveButton.innerHTML;

            const spinner = `
                <span class="spinner-border spinner-border-sm me-1"
                      role="status"
                      aria-hidden="true"></span>`;

            relatedButtons.forEach(item => {
                item.disabled = true;
            });

            confirmRemoveButton.disabled = true;
            confirmRemoveButton.innerHTML = spinner;

            try {
                const body = new URLSearchParams();

                body.append("id", page.dataset.sessionId);
                body.append("recordId", recordId);
                body.append("__RequestVerificationToken", token);

                const response = await fetch(page.dataset.removeActivityUrl, {
                    method: "POST",
                    headers: {
                        "Content-Type": "application/x-www-form-urlencoded",
                        Accept: "application/json"
                    },
                    body
                });

                const result = await response.json();

                if (!response.ok || !result.isSuccess) {
                    showSessionToast(
                        result.message || page.dataset.operationFailed,
                        false
                    );

                    relatedButtons.forEach(item => {
                        item.disabled = false;
                    });

                    return;
                }

                removeActivityRepresentations(recordId);

                recordCount = Math.max(0, recordCount - 1);

                updateActivityCount();

                if (recordCount === 0) {
                    showEmptyActivityState();
                }

                removeModal?.hide();

                pendingRemoveButton = null;

                showSessionToast(result.message, true);

            } catch (error) {
                console.error("Remove session activity failed:", error);

                showSessionToast(
                    page.dataset.operationFailed,
                    false
                );

                relatedButtons.forEach(item => {
                    item.disabled = false;
                });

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

    function getActivityRemoveButtons(recordId) {
        return Array.from(
            page.querySelectorAll(".js-remove-session-activity")
        ).filter(button => button.dataset.recordId === recordId);
    }

    function updateActivityCount() {
        if (countElement) {
            countElement.textContent = recordCount;
        }
    }

    function removeActivityRepresentations(recordId) {
        const representations = Array.from(
            page.querySelectorAll("[data-session-activity-id]")
        ).filter(element =>
            element.dataset.sessionActivityId === recordId
        );

        representations.forEach(element => element.remove());
    }

    function showEmptyActivityState() {
        if (tableBody && !document.getElementById("noSessionActivitiesRow")) {
            const emptyRow = document.createElement("tr");

            emptyRow.id = "noSessionActivitiesRow";

            const cell = document.createElement("td");

            cell.colSpan = 5;
            cell.className = "text-center text-muted py-4";
            cell.textContent = page.dataset.noActivityRecords;

            emptyRow.appendChild(cell);

            tableBody.appendChild(emptyRow);
        }

        if (mobileList && !document.getElementById("noSessionActivitiesMobile")) {
            const emptyState = document.createElement("div");

            emptyState.id = "noSessionActivitiesMobile";
            emptyState.className = "session-activities-empty";

            const icon = document.createElement("i");

            icon.className = "bi bi-clipboard-check";

            const text = document.createElement("span");

            text.textContent = page.dataset.noActivityRecords;

            emptyState.append(icon, text);

            mobileList.appendChild(emptyState);
        }
    }

    function removeEmptyActivityState() {
        document.getElementById("noSessionActivitiesRow")?.remove();
        document.getElementById("noSessionActivitiesMobile")?.remove();
    }

    function appendSessionActivity(record) {
        removeEmptyActivityState();

        if (tableBody) {
            appendDesktopActivityRow(record);
        }

        if (mobileList) {
            appendMobileActivityCard(record);
        }

        recordCount++;

        updateActivityCount();
    }

    function createChildProfileLink(record) {
        const link = document.createElement("a");

        link.className = "text-decoration-none";

        link.href = page.dataset.childProfileUrlTemplate.replace(
            "__id__",
            encodeURIComponent(record.childId)
        );

        link.textContent = record.childName;

        return link;
    }

    function createRemoveButton(record) {
        const button = document.createElement("button");

        button.type = "button";
        button.className = "btn btn-sm btn-outline-danger js-remove-session-activity";
        button.dataset.recordId = record.id;

        button.innerHTML =
            '<i class="bi bi-trash me-1"></i>' +
            (page.dataset.removeActivityLabel || "Remove");

        return button;
    }

    function appendDesktopActivityRow(record) {
        const row = document.createElement("tr");

        row.dataset.sessionActivityId = record.id;

        const childCell = document.createElement("td");

        childCell.className = "fw-semibold";
        childCell.appendChild(createChildProfileLink(record));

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

        actionsCell.appendChild(createRemoveButton(record));

        row.append(
            childCell,
            activityCell,
            pointsCell,
            timeCell,
            actionsCell
        );

        tableBody.prepend(row);
    }

    function appendMobileActivityCard(record) {
        const card = document.createElement("div");

        card.className = "session-activity-card";
        card.dataset.sessionActivityId = record.id;

        const header = document.createElement("div");

        header.className = "session-activity-card-header";

        const childContainer = document.createElement("div");

        childContainer.className = "session-activity-child";

        const childLabel = document.createElement("span");

        childLabel.className = "session-activity-label";
        childLabel.textContent = " ";

        const childLink = createChildProfileLink(record);

        childLink.className = "session-activity-child-name";

        childContainer.append(childLabel, childLink);

        const points = document.createElement("span");

        points.className = "session-activity-points";
        points.textContent = `+${record.pointsAwarded}`;

        header.append(childContainer, points);

        const body = document.createElement("div");

        body.className = "session-activity-card-body";

        const activityContainer = document.createElement("div");

        const activityLabel = document.createElement("span");

        activityLabel.className = "session-activity-label";
        activityLabel.textContent = " ";

        const activityName = document.createElement("strong");

        activityName.textContent = record.activityName;

        activityContainer.append(activityLabel, activityName);

        const timeContainer = document.createElement("div");

        const timeLabel = document.createElement("span");

        timeLabel.className = "session-activity-label";
        timeLabel.textContent = " ";

        const timeValue = document.createElement("strong");

        timeValue.textContent = new Date(record.recordedAt).toLocaleTimeString([], {
            hour: "2-digit",
            minute: "2-digit"
        });

        timeContainer.append(timeLabel, timeValue);

        body.append(activityContainer, timeContainer);

        const removeButton = createRemoveButton(record);

        removeButton.className =
            "btn btn-outline-danger w-100 js-remove-session-activity";

        card.append(header, body, removeButton);

        mobileList.prepend(card);
    }
}

function showSessionToast(message, isSuccess) {
    const toastElement = document.getElementById("sessionToast");
    const toastMessage = document.getElementById("sessionToastMessage");

    if (!toastElement || !toastMessage || !window.bootstrap) {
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

    toastMessage.textContent = message ?? "";

    bootstrap.Toast.getOrCreateInstance(toastElement).show();
}