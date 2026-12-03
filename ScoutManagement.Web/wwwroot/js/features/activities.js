
document.addEventListener("DOMContentLoaded", () => {
    const page = document.getElementById("activitiesPage");
    if (!page) return;

    const tableBody = document.getElementById("activitiesTableBody");
    const createForm = document.getElementById("createActivityForm");
    const editForm = document.getElementById("editActivityForm");

    const countElement = document.getElementById("activitiesCount");

    const toastElement = document.getElementById("appToast");
    const toastMessage = document.getElementById("appToastMessage");

    const createModalElement = document.getElementById("createActivityModal");
    const editModalElement = document.getElementById("editActivityModal");

    const updateUrlTemplate = page.dataset.updateUrlTemplate;
    const setActiveUrl = page.dataset.setActiveUrl;

    const currentFilter = page.dataset.currentFilter || "all";

    const operationFailedMessage =
        page.dataset.operationFailed || "حدث خطأ أثناء تنفيذ العملية.";

    const emptyMessage =
        page.dataset.emptyMessage || "لا توجد أنشطة.";

    const pointsSuffix =
        page.dataset.pointsSuffix || "نقطة";

    const toast = toastElement
        ? bootstrap.Toast.getOrCreateInstance(toastElement)
        : null;

    let isSubmitting = false;

    if (!tableBody) return;

    // --------------------------------------------------
    // Helpers
    // --------------------------------------------------

    function getValue(object, camelCase, pascalCase) {
        return object?.[camelCase] ?? object?.[pascalCase];
    }

    function showToast(message, isError = false) {
        if (!toast || !toastMessage) return;

        toastMessage.textContent = message || operationFailedMessage;

        toastElement.classList.toggle("text-bg-danger", isError);
        toastElement.classList.toggle("text-bg-success", !isError);

        toast.show();
    }

    function escapeHtml(value) {
        const element = document.createElement("div");
        element.textContent = value ?? "";
        return element.innerHTML;
    }

    function getAntiForgeryToken() {
        return document.querySelector(
            'input[name="__RequestVerificationToken"]'
        )?.value;
    }

    async function readResponse(response) {
        try {
            return await response.json();
        } catch {
            return {};
        }
    }

    function isSuccessful(result) {
        const value = getValue(result, "isSuccess", "IsSuccess");

        return value !== false;
    }

    function getMessage(result) {
        return getValue(result, "message", "Message")
            || operationFailedMessage;
    }

    function getData(result) {
        return getValue(result, "data", "Data");
    }

    function getErrors(result) {
        return getValue(result, "errors", "Errors") || {};
    }

    function setFormLoading(form, loading) {
        const button = form.querySelector('button[type="submit"]');

        if (!button) return;

        if (loading) {
            button.dataset.originalHtml = button.innerHTML;
            button.disabled = true;

            button.innerHTML = `
                <span class="spinner-border spinner-border-sm"></span>
            `;
        } else {
            button.disabled = false;

            if (button.dataset.originalHtml) {
                button.innerHTML = button.dataset.originalHtml;
                delete button.dataset.originalHtml;
            }
        }
    }

    function clearFormErrors(form) {
        form.querySelectorAll(".is-invalid").forEach(input => {
            input.classList.remove("is-invalid");
        });

        form.querySelectorAll("[data-valmsg-for]").forEach(element => {
            element.textContent = "";
            element.classList.remove("field-validation-error");
            element.classList.add("field-validation-valid");
        });

        if (window.jQuery) {
            const validator = window.jQuery(form).data("validator");

            if (validator) {
                validator.resetForm();
            }
        }
    }

    function displayValidationErrors(form, errors) {
        Object.entries(errors).forEach(([key, messages]) => {
            const fieldName = key.split(".").pop();

            const input = form.querySelector(
                `[name="${CSS.escape(fieldName)}"]`
            );

            const messageElement = form.querySelector(
                `[data-valmsg-for="${CSS.escape(fieldName)}"]`
            );

            const message = Array.isArray(messages)
                ? messages[0]
                : messages;

            if (input) {
                input.classList.add("is-invalid");
            }

            if (messageElement) {
                messageElement.textContent = message || "";
                messageElement.classList.remove("field-validation-valid");
                messageElement.classList.add("field-validation-error");
            }
        });
    }

    function closeModal(modalElement) {
        if (!modalElement) return;

        bootstrap.Modal
            .getOrCreateInstance(modalElement)
            .hide();
    }

    async function sendForm(form) {
        const response = await fetch(form.action, {
            method: "POST",
            body: new FormData(form),
            headers: {
                "X-Requested-With": "XMLHttpRequest"
            }
        });

        const result = await readResponse(response);

        if (!response.ok || !isSuccessful(result)) {
            throw { result };
        }

        return result;
    }

    // --------------------------------------------------
    // Table management
    // --------------------------------------------------

    function getActivityRows() {
        return Array.from(
            tableBody.querySelectorAll("tr[data-activity-id]")
        );
    }

    function updateCount() {
        if (!countElement) return;

        const count = getActivityRows().length;
        const suffix = countElement.dataset.suffix || "";

        countElement.dataset.count = count;
        countElement.textContent = `${count} ${suffix}`;
    }

    function updateRowNumbers() {
        getActivityRows().forEach((row, index) => {
            const numberCell = row.querySelector("td:first-child");

            if (numberCell) {
                numberCell.textContent = index + 1;
            }
        });
    }

    function updateEmptyState() {
        let emptyRow = document.getElementById("emptyActivitiesMessage");

        const hasRows = getActivityRows().length > 0;

        if (hasRows) {
            emptyRow?.remove();
            return;
        }

        if (!emptyRow) {
            emptyRow = document.createElement("tr");
            emptyRow.id = "emptyActivitiesMessage";

            emptyRow.innerHTML = `
                <td colspan="5" class="text-center py-5">
                    <div class="text-muted">
                        <i class="bi bi-award fs-2 d-block mb-2"></i>
                        <h6 class="fw-bold">${escapeHtml(emptyMessage)}</h6>
                    </div>
                </td>
            `;

            tableBody.appendChild(emptyRow);
        }
    }

    function refreshTable() {
        updateRowNumbers();
        updateCount();
        updateEmptyState();
    }

    function matchesCurrentFilter(isActive) {
        if (currentFilter === "all") return true;
        if (currentFilter === "true") return isActive;
        if (currentFilter === "false") return !isActive;

        return true;
    }

    // --------------------------------------------------
    // Create row
    // --------------------------------------------------

    function createActivityRow(activity) {
        const id = getValue(activity, "id", "Id");
        const name = getValue(activity, "name", "Name");
        const points = getValue(activity, "points", "Points");
        const isActive = getValue(activity, "isActive", "IsActive");

        const row = document.createElement("tr");

        row.dataset.activityId = id;
        row.dataset.activityName = name;
        row.dataset.activityPoints = points;
        row.dataset.activityActive = isActive;

        const activeLabel =
            tableBody.dataset.activeLabel || "نشط";

        const inactiveLabel =
            tableBody.dataset.inactiveLabel || "غير نشط";

        const editLabel =
            tableBody.dataset.editLabel || "تعديل";

        const activateLabel =
            tableBody.dataset.activateLabel || "تفعيل";

        const deactivateLabel =
            tableBody.dataset.deactivateLabel || "إيقاف";

        row.innerHTML = `
            <td></td>

            <td class="fw-semibold activity-name">
                ${escapeHtml(name)}
            </td>

            <td class="text-center">
                <span class="badge bg-light text-dark activity-points">
                    ${escapeHtml(points)} ${escapeHtml(pointsSuffix)}
                </span>
            </td>

            <td class="text-center">
                <span class="badge activity-status ${isActive
                ? "bg-success-subtle text-success"
                : "bg-secondary-subtle text-secondary"
            }">
                    ${escapeHtml(isActive ? activeLabel : inactiveLabel)}
                </span>
            </td>

            <td class="text-center">
                <div class="d-flex justify-content-center gap-2 flex-wrap">

                    <button type="button"
                            class="btn btn-sm btn-outline-primary edit-activity-btn"
                            data-bs-toggle="modal"
                            data-bs-target="#editActivityModal"
                            data-activity-id="${escapeHtml(id)}">

                        <i class="bi bi-pencil-square"></i>
                        ${escapeHtml(editLabel)}
                    </button>

                    <button type="button"
                            class="btn btn-sm ${isActive
                ? "btn-outline-danger"
                : "btn-outline-success"
            } toggle-activity-btn"
                            data-activity-id="${escapeHtml(id)}"
                            data-is-active="${isActive}">

                        <i class="bi ${isActive
                ? "bi-pause-circle"
                : "bi-play-circle"
            }"></i>

                        ${escapeHtml(isActive ? deactivateLabel : activateLabel)}
                    </button>

                </div>
            </td>
        `;

        return row;
    }

    // --------------------------------------------------
    // Create Activity
    // --------------------------------------------------

    if (createForm) {
        createForm.addEventListener("submit", async event => {
            event.preventDefault();

            if (isSubmitting) return;

            clearFormErrors(createForm);

            if (
                window.jQuery &&
                window.jQuery.validator &&
                !window.jQuery(createForm).valid()
            ) {
                return;
            }

            isSubmitting = true;
            setFormLoading(createForm, true);

            try {
                const result = await sendForm(createForm);
                const activity = getData(result);

                if (!activity) {
                    throw { result: {} };
                }

                const isActive = getValue(
                    activity,
                    "isActive",
                    "IsActive"
                );

                if (matchesCurrentFilter(isActive)) {
                    const row = createActivityRow(activity);

                    document.getElementById(
                        "emptyActivitiesMessage"
                    )?.remove();

                    tableBody.appendChild(row);
                }

                refreshTable();

                createForm.reset();
                closeModal(createModalElement);

                showToast(getMessage(result));
            } catch (error) {
                const result = error.result || {};

                displayValidationErrors(
                    createForm,
                    getErrors(result)
                );

                showToast(getMessage(result), true);
            } finally {
                isSubmitting = false;
                setFormLoading(createForm, false);
            }
        });
    }

    // --------------------------------------------------
    // Edit Activity - Open Modal
    // --------------------------------------------------

    page.addEventListener("click", event => {
        const button = event.target.closest(".edit-activity-btn");

        if (!button) return;

        const row = button.closest("tr[data-activity-id");

        if (!row || !editForm) return;

        const id = row.dataset.activityId;

        clearFormErrors(editForm);

        editForm.action = updateUrlTemplate.replace(
            "__id__",
            encodeURIComponent(id)
        );

        editForm.querySelector('[name="Name"]').value =
            row.dataset.activityName || "";

        editForm.querySelector('[name="Points"]').value =
            row.dataset.activityPoints || "";
    });

    // --------------------------------------------------
    // Edit Activity - Submit
    // --------------------------------------------------

    if (editForm) {
        editForm.addEventListener("submit", async event => {
            event.preventDefault();

            if (isSubmitting) return;

            clearFormErrors(editForm);

            if (
                window.jQuery &&
                window.jQuery.validator &&
                !window.jQuery(editForm).valid()
            ) {
                return;
            }

            isSubmitting = true;
            setFormLoading(editForm, true);

            try {
                const result = await sendForm(editForm);
                const activity = getData(result);

                if (!activity) {
                    throw { result: {} };
                }

                const id = getValue(activity, "id", "Id");

                const row = getActivityRows().find(
                    item => item.dataset.activityId === id
                );

                if (!row) {
                    throw { result: {} };
                }

                const name = getValue(activity, "name", "Name");
                const points = getValue(activity, "points", "Points");

                row.dataset.activityName = name;
                row.dataset.activityPoints = points;

                row.querySelector(".activity-name").textContent = name;

                row.querySelector(".activity-points").textContent =
                    `${points} ${pointsSuffix}`;

                refreshTable();

                closeModal(editModalElement);

                showToast(getMessage(result));
            } catch (error) {
                const result = error.result || {};

                displayValidationErrors(
                    editForm,
                    getErrors(result)
                );

                showToast(getMessage(result), true);
            } finally {
                isSubmitting = false;
                setFormLoading(editForm, false);
            }
        });
    }

    // --------------------------------------------------
    // Activate / Deactivate
    // Single click - No confirmation
    // --------------------------------------------------

    page.addEventListener("click", async event => {
        const button = event.target.closest(".toggle-activity-btn");

        if (!button || button.disabled) return;

        const row = button.closest("tr[data-activity-id]");

        if (!row) return;

        const id = row.dataset.activityId;

        const currentStatus = button.dataset.isActive === "true";
        const newStatus = !currentStatus;

        const originalHtml = button.innerHTML;

        button.disabled = true;

        button.innerHTML = `
            <span class="spinner-border spinner-border-sm"></span>
        `;

        try {
            const token = getAntiForgeryToken();

            const headers = {
                "Content-Type": "application/x-www-form-urlencoded",
                "X-Requested-With": "XMLHttpRequest"
            };

            if (token) {
                headers["RequestVerificationToken"] = token;
            }

            const body = new URLSearchParams({
                id: id,
                isActive: String(newStatus)
            });

            const response = await fetch(setActiveUrl, {
                method: "POST",
                headers,
                body
            });

            const result = await readResponse(response);

            if (!response.ok || !isSuccessful(result)) {
                throw { result };
            }

            const data = getData(result);

            const confirmedStatus = getValue(
                data,
                "isActive",
                "IsActive"
            ) ?? newStatus;

            // Update the row only after server confirmation.
            row.dataset.activityActive = confirmedStatus;
            button.dataset.isActive = confirmedStatus;

            const statusElement = row.querySelector(".activity-status");

            const activeLabel =
                tableBody.dataset.activeLabel || "نشط";

            const inactiveLabel =
                tableBody.dataset.inactiveLabel || "غير نشط";

            const activateLabel =
                tableBody.dataset.activateLabel || "تفعيل";

            const deactivateLabel =
                tableBody.dataset.deactivateLabel || "إيقاف";

            if (statusElement) {
                statusElement.textContent = confirmedStatus
                    ? activeLabel
                    : inactiveLabel;

                statusElement.classList.toggle(
                    "bg-success-subtle",
                    confirmedStatus
                );

                statusElement.classList.toggle(
                    "text-success",
                    confirmedStatus
                );

                statusElement.classList.toggle(
                    "bg-secondary-subtle",
                    !confirmedStatus
                );

                statusElement.classList.toggle(
                    "text-secondary",
                    !confirmedStatus
                );
            }

            button.classList.toggle(
                "btn-outline-danger",
                confirmedStatus
            );

            button.classList.toggle(
                "btn-outline-success",
                !confirmedStatus
            );

            button.innerHTML = `
                <i class="bi ${confirmedStatus
                    ? "bi-pause-circle"
                    : "bi-play-circle"
                }"></i>

                ${escapeHtml(
                    confirmedStatus
                        ? deactivateLabel
                        : activateLabel
                )}
            `;

            // Remove it from the table if it no longer matches the filter.
            if (!matchesCurrentFilter(confirmedStatus)) {
                row.remove();
            }

            refreshTable();

            showToast(getMessage(result));

        } catch (error) {
            // Keep the previous state if the server request fails.
            button.innerHTML = originalHtml;

            showToast(
                getMessage(error.result || {}),
                true
            );

        } finally {
            button.disabled = false;
        }
    });

    // --------------------------------------------------
    // Initial rendering
    // --------------------------------------------------

    refreshTable();
});
