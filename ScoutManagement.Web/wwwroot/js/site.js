document.addEventListener("DOMContentLoaded", () => {
    initializeCreateSector();
    initializeUpdateSector();
});

function initializeCreateSector() {
    const form = document.getElementById("createSectorForm");

    if (!form) return;

    const tableBody = document.getElementById("sectorsTableBody");
    const toastElement = document.getElementById("appToast");
    const toastMessage = document.getElementById("appToastMessage");
    const pageContainer = document.querySelector(".container-fluid");

    const modalElement = document.getElementById("createSectorModal");
    const modal = bootstrap.Modal.getOrCreateInstance(modalElement);
    const toast = bootstrap.Toast.getOrCreateInstance(toastElement);

    const operationFailedMessage =
        pageContainer.dataset.operationFailed;

    const submitButton = form.querySelector('button[type="submit"]');

    // Client-side validation
    $(form).removeData("validator");
    $(form).removeData("unobtrusiveValidation");
    $.validator.unobtrusive.parse(form);

    form.addEventListener("submit", async (event) => {
        event.preventDefault();

        if (!$(form).valid()) {
            return;
        }

        setSubmitLoading(true);

        try {
            const response = await fetch(form.action, {
                method: "POST",
                body: new FormData(form),
                headers: {
                    "Accept": "application/json"
                }
            });

            const result = await response.json();

            if (!response.ok) {
                if (result.errors) {
                    showValidationErrors(form, result.errors);
                }

                showToast(
                    result.message || operationFailedMessage,
                    false
                );

                return;
            }

            addSectorRow(result.data);

            modal.hide();
            form.reset();
            clearValidationErrors(form);

            showToast(result.message, true);

        } catch (error) {
            showToast(operationFailedMessage, false);

            console.error("Create sector failed:", error);

        } finally {
            setSubmitLoading(false);
        }
    });

    // Clear field validation when the user edits the input.
    form.addEventListener("input", (event) => {
        const input = event.target;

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
    });

    function setSubmitLoading(isLoading) {
        submitButton.disabled = isLoading;

        if (isLoading) {
            submitButton.dataset.originalText =
                submitButton.innerHTML;

            submitButton.innerHTML =
                `<span class="spinner-border spinner-border-sm me-1"
                       role="status"
                       aria-hidden="true"></span>`;
        } else {
            submitButton.innerHTML =
                submitButton.dataset.originalText;
        }
    }

    function showValidationErrors(form, errors) {
        Object.entries(errors).forEach(([field, messages]) => {
            const input = form.querySelector(
                `[name="${field}"]`
            );

            const validationMessage = form.querySelector(
                `[data-valmsg-for="${field}"]`
            );

            if (input) {
                input.classList.add("input-validation-error");
            }

            if (validationMessage) {
                validationMessage.textContent = messages.join(" ");
                validationMessage.classList.remove(
                    "field-validation-valid"
                );
                validationMessage.classList.add(
                    "field-validation-error"
                );
            }
        });
    }

    function clearValidationErrors(form) {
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

    function addSectorRow(sector) {
        const emptyMessage =
            document.getElementById("emptySectorsMessage");

        emptyMessage?.remove();

        const row = document.createElement("tr");

        row.dataset.sectorId = sector.id;
        row.dataset.sectorName = sector.name;

        const indexCell = document.createElement("td");

        const nameCell = document.createElement("td");
        nameCell.className = "fw-semibold sector-name";
        nameCell.textContent = sector.name;

        const actionsCell = document.createElement("td");
        actionsCell.className = "text-center";

        const editButton = document.createElement("button");
        editButton.type = "button";
        editButton.className =
            "btn btn-sm btn-outline-primary edit-sector-btn";

        editButton.dataset.bsToggle = "modal";
        editButton.dataset.bsTarget = "#editSectorModal";

        const icon = document.createElement("i");
        icon.className = "bi bi-pencil-square";

        editButton.append(
            icon,
            document.createTextNode(
                ` ${tableBody.dataset.editLabel}`
            )
        );

        actionsCell.appendChild(editButton);

        row.append(
            indexCell,
            nameCell,
            actionsCell
        );

        // Insert alphabetically to preserve the current table order.
        const existingRows = Array.from(
            tableBody.querySelectorAll("tr[data-sector-id]")
        );

        const nextRow = existingRows.find(existingRow =>
            sector.name.localeCompare(
                existingRow.dataset.sectorName,
                "ar"
            ) < 0
        );

        if (nextRow) {
            tableBody.insertBefore(row, nextRow);
        } else {
            tableBody.appendChild(row);
        }

        updateRowNumbers();
    }

    function updateRowNumbers() {
        const rows = tableBody.querySelectorAll(
            "tr[data-sector-id]"
        );

        rows.forEach((row, index) => {
            row.cells[0].textContent = index + 1;
        });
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

            function initializeUpdateSector() {
    const form = document.getElementById("editSectorForm");

    if (!form) return;

    const page = document.getElementById("sectorsPage");
    const tableBody = document.getElementById("sectorsTableBody");

    const modalElement = document.getElementById("editSectorModal");
    const modal = bootstrap.Modal.getOrCreateInstance(modalElement);

    const toastElement = document.getElementById("appToast");
    const toastMessage = document.getElementById("appToastMessage");
    const toast = bootstrap.Toast.getOrCreateInstance(toastElement);

    const nameInput = form.querySelector('[name="Name"]');
    const submitButton = form.querySelector('button[type="submit"]');

    const operationFailedMessage = page.dataset.operationFailed;
    const updateUrlTemplate = page.dataset.updateUrlTemplate;

    let currentRow = null;

    // Initialize client-side validation.
    $(form).removeData("validator");
    $(form).removeData("unobtrusiveValidation");
    $.validator.unobtrusive.parse(form);

    // Load selected sector data into the modal.
    modalElement.addEventListener("show.bs.modal", (event) => {
        const editButton = event.relatedTarget;

        currentRow = editButton?.closest("tr[data-sector-id]");

        if (!currentRow) return;

        const sectorId = currentRow.dataset.sectorId;

        nameInput.value = currentRow.dataset.sectorName;

        form.action = updateUrlTemplate.replace(
            "__id__",
            encodeURIComponent(sectorId)
        );

        clearValidationErrors();
    });

    form.addEventListener("submit", async (event) => {
        event.preventDefault();

        if (!$(form).valid()) {
            return;
        }

        setSubmitLoading(true);

        try {
            const response = await fetch(form.action, {
                method: "POST",
                body: new FormData(form),
                headers: {
                    "Accept": "application/json"
                }
            });

            const result = await response.json();

            if (!response.ok) {
                if (result.errors) {
                    showValidationErrors(result.errors);
                }

                showToast(
                    result.message || operationFailedMessage,
                    false
                );

                return;
            }

            updateSectorRow(result.data);

            modal.hide();

            clearValidationErrors();

            showToast(result.message, true);

        } catch (error) {
            console.error("Update sector failed:", error);

            showToast(operationFailedMessage, false);

        } finally {
            setSubmitLoading(false);
        }
    });

    // Clear the field error when the user starts editing.
    form.addEventListener("input", (event) => {
        const input = event.target;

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
    });

    function updateSectorRow(sector) {
        if (!currentRow) return;

        currentRow.dataset.sectorId = sector.id;
        currentRow.dataset.sectorName = sector.name;

        currentRow.querySelector(".sector-name").textContent =
            sector.name;

        // Reorder the row alphabetically after renaming.
        currentRow.remove();

        const existingRows = Array.from(
            tableBody.querySelectorAll("tr[data-sector-id]")
        );

        const nextRow = existingRows.find(row =>
            sector.name.localeCompare(
                row.dataset.sectorName,
                "ar"
            ) < 0
        );

        if (nextRow) {
            tableBody.insertBefore(currentRow, nextRow);
        } else {
            tableBody.appendChild(currentRow);
        }

        updateRowNumbers();
    }

    function updateRowNumbers() {
        const rows = tableBody.querySelectorAll(
            "tr[data-sector-id]"
        );

        rows.forEach((row, index) => {
            row.cells[0].textContent = index + 1;
        });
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

                validationMessage.classList.remove(
                    "field-validation-valid"
                );

                validationMessage.classList.add(
                    "field-validation-error"
                );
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

    function setSubmitLoading(isLoading) {
        submitButton.disabled = isLoading;

        if (isLoading) {
            submitButton.dataset.originalText =
                submitButton.innerHTML;

            submitButton.innerHTML =
                `<span class="spinner-border spinner-border-sm"
                       role="status"
                       aria-hidden="true"></span>`;
        } else {
            submitButton.innerHTML =
                submitButton.dataset.originalText;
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
}function initializeUpdateSector() {
    const form = document.getElementById("editSectorForm");

    if (!form) return;

    const page = document.getElementById("sectorsPage");
    const tableBody = document.getElementById("sectorsTableBody");

    const modalElement = document.getElementById("editSectorModal");
    const modal = bootstrap.Modal.getOrCreateInstance(modalElement);

    const toastElement = document.getElementById("appToast");
    const toastMessage = document.getElementById("appToastMessage");
    const toast = bootstrap.Toast.getOrCreateInstance(toastElement);

    const nameInput = form.querySelector('[name="Name"]');
    const submitButton = form.querySelector('button[type="submit"]');

    const operationFailedMessage = page.dataset.operationFailed;
    const updateUrlTemplate = page.dataset.updateUrlTemplate;

    let currentRow = null;

    // Initialize client-side validation.
    $(form).removeData("validator");
    $(form).removeData("unobtrusiveValidation");
    $.validator.unobtrusive.parse(form);

    // Load selected sector data into the modal.
    modalElement.addEventListener("show.bs.modal", (event) => {
        const editButton = event.relatedTarget;

        currentRow = editButton?.closest("tr[data-sector-id]");

        if (!currentRow) return;

        const sectorId = currentRow.dataset.sectorId;

        nameInput.value = currentRow.dataset.sectorName;

        form.action = updateUrlTemplate.replace(
            "__id__",
            encodeURIComponent(sectorId)
        );

        clearValidationErrors();
    });

    form.addEventListener("submit", async (event) => {
        event.preventDefault();

        if (!$(form).valid()) {
            return;
        }

        setSubmitLoading(true);

        try {
            const response = await fetch(form.action, {
                method: "POST",
                body: new FormData(form),
                headers: {
                    "Accept": "application/json"
                }
            });

            const result = await response.json();

            if (!response.ok) {
                if (result.errors) {
                    showValidationErrors(result.errors);
                }

                showToast(
                    result.message || operationFailedMessage,
                    false
                );

                return;
            }

            updateSectorRow(result.data);

            modal.hide();

            clearValidationErrors();

            showToast(result.message, true);

        } catch (error) {
            console.error("Update sector failed:", error);

            showToast(operationFailedMessage, false);

        } finally {
            setSubmitLoading(false);
        }
    });

    // Clear the field error when the user starts editing.
    form.addEventListener("input", (event) => {
        const input = event.target;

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
    });

    function updateSectorRow(sector) {
        if (!currentRow) return;

        currentRow.dataset.sectorId = sector.id;
        currentRow.dataset.sectorName = sector.name;

        currentRow.querySelector(".sector-name").textContent =
            sector.name;

        // Reorder the row alphabetically after renaming.
        currentRow.remove();

        const existingRows = Array.from(
            tableBody.querySelectorAll("tr[data-sector-id]")
        );

        const nextRow = existingRows.find(row =>
            sector.name.localeCompare(
                row.dataset.sectorName,
                "ar"
            ) < 0
        );

        if (nextRow) {
            tableBody.insertBefore(currentRow, nextRow);
        } else {
            tableBody.appendChild(currentRow);
        }

        updateRowNumbers();
    }

    function updateRowNumbers() {
        const rows = tableBody.querySelectorAll(
            "tr[data-sector-id]"
        );

        rows.forEach((row, index) => {
            row.cells[0].textContent = index + 1;
        });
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

                validationMessage.classList.remove(
                    "field-validation-valid"
                );

                validationMessage.classList.add(
                    "field-validation-error"
                );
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

    function setSubmitLoading(isLoading) {
        submitButton.disabled = isLoading;

        if (isLoading) {
            submitButton.dataset.originalText =
                submitButton.innerHTML;

            submitButton.innerHTML =
                `<span class="spinner-border spinner-border-sm"
                       role="status"
                       aria-hidden="true"></span>`;
        } else {
            submitButton.innerHTML =
                submitButton.dataset.originalText;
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