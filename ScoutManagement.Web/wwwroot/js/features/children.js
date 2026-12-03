
document.addEventListener("DOMContentLoaded", () => {
    initializeCreateChild();
    initializeEditChild();
});

function initializeCreateChild() {
    const form = document.getElementById("createChildForm");

    if (!form) return;

    const page = document.getElementById("childrenPage");
    const tableBody = document.getElementById("childrenTableBody");
    const mobileList = document.getElementById("childrenMobileList");

    const modalElement = document.getElementById("createChildModal");
    const modal = bootstrap.Modal.getOrCreateInstance(modalElement);

    const toastElement = document.getElementById("appToast");
    const toastMessage = document.getElementById("appToastMessage");
    const toast = bootstrap.Toast.getOrCreateInstance(toastElement);

    const submitButton = form.querySelector('button[type="submit"]');
    const operationFailedMessage = page.dataset.operationFailed;

    const schoolStageSelect = form.querySelector('[name="SchoolStage"]');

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

            const selectedStageLabel =
                schoolStageSelect.selectedOptions[0]?.textContent.trim() ?? "";

            addChildRow(result.data, selectedStageLabel);

            modal.hide();
            form.reset();
            clearValidationErrors();
            clearFormError();

            showToast(result.message, true);

        } catch (error) {
            console.error("Create child failed:", error);
            showToast(operationFailedMessage, false);

        } finally {
            setSubmitLoading(false);
        }
    });

    // Clear field validation when the user edits the input.
    form.addEventListener("input", event => {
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

    // Reset form when modal is closed.
    modalElement.addEventListener("hidden.bs.modal", () => {
        form.reset();
        clearValidationErrors();
        clearFormError();
    });

    function addChildRow(child, schoolStageLabel) {
        const searchTerm = page.dataset.searchTerm?.trim() ?? "";

        // Do not add a row that does not match the active search.
        if (
            searchTerm &&
            !child.name.toLocaleLowerCase().includes(
                searchTerm.toLocaleLowerCase()
            )
        ) {
            return;
        }

        document.getElementById("emptyChildrenMessage")?.remove();
        document.getElementById("emptyChildrenMobileMessage")?.remove();

        const row = document.createElement("tr");

        row.dataset.childId = child.id;
        row.dataset.childName = child.name;

        const indexCell = document.createElement("td");

        const nameCell = document.createElement("td");
        nameCell.className = "fw-semibold";
        nameCell.textContent = child.name;

        const schoolStageCell = document.createElement("td");
        schoolStageCell.textContent = schoolStageLabel;

        const pointsCell = document.createElement("td");
        pointsCell.className = "text-center";

        const pointsBadge = document.createElement("span");
        pointsBadge.className = "badge bg-light text-dark";
        pointsBadge.textContent = child.totalPoints ?? 0;

        pointsCell.appendChild(pointsBadge);

        // Create action cell.
        const actionsCell = document.createElement("td");
        actionsCell.className = "text-center";

        const editButton = document.createElement("button");
        editButton.type = "button";
        editButton.className = "btn btn-sm btn-outline-primary edit-child-btn";
        editButton.dataset.bsToggle = "modal";
        editButton.dataset.bsTarget = "#editChildModal";
        editButton.dataset.childId = child.id;
        const editIcon = document.createElement("i");
        editIcon.className = "bi bi-pencil-square";

        editButton.appendChild(editIcon);
        actionsCell.appendChild(editButton);

        row.append(
            indexCell,
            nameCell,
            schoolStageCell,
            pointsCell,
            actionsCell
        );

        // Keep the same alphabetical ordering returned by the service.
        const existingRows = Array.from(
            tableBody.querySelectorAll("tr[data-child-id]")
        );

        const nextRow = existingRows.find(existingRow =>
            child.name.localeCompare(
                existingRow.dataset.childName,
                "ar"
            ) < 0
        );

        if (nextRow) {
            tableBody.insertBefore(row, nextRow);
        } else {
            tableBody.appendChild(row);
        }

        const mobileCard = createMobileCard(
            child,
            schoolStageLabel,
            mobileList.querySelectorAll(".child-mobile-card").length + 1
        );
        insertMobileCardInOrder(mobileCard);

        updateRowNumbers();
        updateMobileCardNumbers();
        updateChildrenCount(1);
    }

    function createMobileCard(child, schoolStageLabel, index) {
        const card = document.createElement("article");
        card.className = "child-mobile-card";
        card.dataset.childId = child.id;
        card.dataset.childName = child.name;

        const main = document.createElement("div");
        main.className = "child-mobile-card-main";

        const avatar = document.createElement("div");
        avatar.className = "child-mobile-avatar";
        avatar.setAttribute("aria-hidden", "true");
        const avatarIcon = document.createElement("i");
        avatarIcon.className = "bi bi-person-fill";
        avatar.appendChild(avatarIcon);

        const identity = document.createElement("div");
        identity.className = "child-mobile-identity";
        const name = document.createElement("h6");
        name.className = "child-mobile-name";
        name.textContent = child.name;
        const schoolStage = document.createElement("span");
        schoolStage.className = "child-mobile-school-stage";
        schoolStage.textContent = schoolStageLabel;
        identity.append(name, schoolStage);

        const number = document.createElement("span");
        number.className = "child-mobile-index";
        number.textContent = index;
        main.append(avatar, identity, number);

        const footer = document.createElement("div");
        footer.className = "child-mobile-card-footer";

        const points = document.createElement("div");
        points.className = "child-mobile-points";
        const pointsIcon = document.createElement("i");
        pointsIcon.className = "bi bi-star-fill";
        pointsIcon.setAttribute("aria-hidden", "true");
        const pointsValue = document.createElement("span");
        pointsValue.textContent = child.totalPoints ?? 0;
        const pointsLabel = document.createElement("small");
        pointsLabel.textContent = page.dataset.totalPointsLabel;
        points.append(pointsIcon, pointsValue, pointsLabel);

        const editButton = document.createElement("button");
        editButton.type = "button";
        editButton.className = "btn btn-outline-primary child-mobile-edit edit-child-btn";
        editButton.dataset.bsToggle = "modal";
        editButton.dataset.bsTarget = "#editChildModal";
        editButton.dataset.childId = child.id;
        const editIcon = document.createElement("i");
        editIcon.className = "bi bi-pencil-square";
        editIcon.setAttribute("aria-hidden", "true");
        editButton.append(editIcon, document.createTextNode(` ${page.dataset.editLabel}`));

        footer.append(points, editButton);
        card.append(main, footer);
        return card;
    }

    function insertMobileCardInOrder(card) {
        const existingCards = Array.from(
            mobileList.querySelectorAll(".child-mobile-card")
        );

        const nextCard = existingCards.find(existingCard =>
            card.dataset.childName.localeCompare(
                existingCard.dataset.childName,
                "ar"
            ) < 0
        );

        if (nextCard) {
            mobileList.insertBefore(card, nextCard);
        } else {
            mobileList.appendChild(card);
        }
    }

    function updateMobileCardNumbers() {
        mobileList.querySelectorAll(".child-mobile-card").forEach((card, index) => {
            card.querySelector(".child-mobile-index").textContent = index + 1;
        });
    }

    function updateRowNumbers() {
        const rows = tableBody.querySelectorAll("tr[data-child-id]");

        rows.forEach((row, index) => {
            row.cells[0].textContent = index + 1;
        });
    }

    function updateChildrenCount(increment) {
        const countElement = document.getElementById("childrenCount");

        const currentCount = Number(countElement.dataset.count ?? 0);
        const newCount = currentCount + increment;

        countElement.dataset.count = newCount;
        countElement.textContent =
            `${newCount} ${countElement.dataset.suffix}`;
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

function initializeEditChild() {
    const page = document.getElementById("childrenPage");
    const form = document.getElementById("editChildForm");

    if (!page || !form) return;

    const tableBody = document.getElementById("childrenTableBody");
    const mobileList = document.getElementById("childrenMobileList");
    const modalElement = document.getElementById("editChildModal");
    const modal = bootstrap.Modal.getOrCreateInstance(modalElement);

    const loadingElement = document.getElementById("editChildLoading");
    const fieldsElement = document.getElementById("editChildFields");
    const submitButton = document.getElementById("updateChildButton");

    const toastElement = document.getElementById("appToast");
    const toastMessage = document.getElementById("appToastMessage");
    const toast = bootstrap.Toast.getOrCreateInstance(toastElement);

    const detailsUrlTemplate = page.dataset.childDetailsUrlTemplate;
    const updateUrlTemplate = page.dataset.childUpdateUrlTemplate;
    const operationFailedMessage = page.dataset.operationFailed;

    $(form).removeData("validator");
    $(form).removeData("unobtrusiveValidation");
    $.validator.unobtrusive.parse(form);

    let currentChildId = null;

    // Load child details when the modal is opened.
    modalElement.addEventListener("show.bs.modal", async event => {
        const button = event.relatedTarget;

        if (!button) return;

        currentChildId = button.dataset.childId;

        const childId = currentChildId;

        if (!childId) {
            modal.hide();
            return;
        }

        resetForm();
        setLoading(true);

        try {
            const url = detailsUrlTemplate.replace("__id__", childId);

            const response = await fetch(url, {
                method: "GET",
                headers: {
                    Accept: "application/json"
                }
            });

            const result = await response.json();

            if (!response.ok || !result.isSuccess) {
                modal.hide();

                showToast(
                    result.message || operationFailedMessage,
                    false
                );

                return;
            }

            fillForm(result.data);

            form.action = updateUrlTemplate.replace("__id__", childId);

        } catch (error) {
            console.error("Get child details failed:", error);

            modal.hide();
            showToast(operationFailedMessage, false);

        } finally {
            setLoading(false);
        }
    });

    // Submit updated child.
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

            updateChildRow(result.data);

            modal.hide();

            showToast(result.message, true);

        } catch (error) {
            console.error("Update child failed:", error);
            showToast(operationFailedMessage, false);

        } finally {
            setSubmitLoading(false);
        }
    });

    form.addEventListener("input", clearFieldError);
    form.addEventListener("change", clearFieldError);

    modalElement.addEventListener("hidden.bs.modal", () => {
        resetForm();
        currentChildId = null;
    });

    function fillForm(child) {
        form.elements.namedItem("Name").value = child.name ?? "";
        form.elements.namedItem("StageId").value = child.stageId ?? "";

        form.elements.namedItem("Address").value = child.address ?? "";
        form.elements.namedItem("SchoolStage").value = child.schoolStage ?? "";

        form.elements.namedItem("DateOfBirth").value =
            child.dateOfBirth
                ? child.dateOfBirth.substring(0, 10)
                : "";

        form.elements.namedItem("PersonalPhoneNumber").value =
            child.personalPhoneNumber ?? "";

        form.elements.namedItem("GuardianPhoneNumber").value =
            child.guardianPhoneNumber ?? "";

        form.elements.namedItem("Notes").value = child.notes ?? "";
    }

    function updateChildRow(child) {
        if (!currentChildId) return;

        const tableRow = tableBody.querySelector(
            `tr[data-child-id="${currentChildId}"]`
        );
        const mobileCard = mobileList.querySelector(
            `.child-mobile-card[data-child-id="${currentChildId}"]`
        );

        const searchTerm = page.dataset.searchTerm?.trim() ?? "";
        const matchesSearch = !searchTerm ||
            child.name.toLocaleLowerCase().includes(
                searchTerm.toLocaleLowerCase()
            );

        if (!matchesSearch) {
            tableRow?.remove();
            mobileCard?.remove();
            updateChildrenCount(-1);
            updateRowNumbers();
            updateMobileCardNumbers();
            showEmptyState();
            currentChildId = null;
            return;
        }

        const schoolStageSelect = form.elements.namedItem("SchoolStage");
        const schoolStageLabel =
            schoolStageSelect.selectedOptions[0]?.textContent.trim() ?? "";

        if (tableRow) {
            tableRow.dataset.childName = child.name;
            tableRow.cells[1].textContent = child.name;
            tableRow.cells[2].textContent = schoolStageLabel;

            const pointsBadge = tableRow.cells[3].querySelector(".badge");
            if (pointsBadge) {
                pointsBadge.textContent = child.totalPoints ?? 0;
            }

            reorderElement(tableRow, tableBody, "tr[data-child-id]");
        }

        if (mobileCard) {
            mobileCard.dataset.childName = child.name;
            mobileCard.querySelector(".child-mobile-name").textContent = child.name;
            mobileCard.querySelector(".child-mobile-school-stage").textContent = schoolStageLabel;
            mobileCard.querySelector(".child-mobile-points span").textContent = child.totalPoints ?? 0;
            reorderElement(mobileCard, mobileList, ".child-mobile-card");
        }

        updateRowNumbers();
        updateMobileCardNumbers();
    }

    function reorderElement(element, container, selector) {
        const existingElements = Array.from(
            container.querySelectorAll(selector)
        ).filter(item => item !== element);

        const nextElement = existingElements.find(item =>
            element.dataset.childName.localeCompare(
                item.dataset.childName,
                "ar"
            ) < 0
        );

        if (nextElement) {
            container.insertBefore(element, nextElement);
        } else {
            container.appendChild(element);
        }
    }

    function updateRowNumbers() {
        tableBody
            .querySelectorAll("tr[data-child-id]")
            .forEach((row, index) => {
                row.cells[0].textContent = index + 1;
            });
    }

    function updateMobileCardNumbers() {
        mobileList
            .querySelectorAll(".child-mobile-card")
            .forEach((card, index) => {
                card.querySelector(".child-mobile-index").textContent = index + 1;
            });
    }

    function updateChildrenCount(change) {
        const countElement = document.getElementById("childrenCount");

        const currentCount = Number(countElement.dataset.count ?? 0);
        const newCount = Math.max(0, currentCount + change);

        countElement.dataset.count = newCount;
        countElement.textContent =
            `${newCount} ${countElement.dataset.suffix}`;
    }

    function showEmptyState() {
        const hasRows = tableBody.querySelector("tr[data-child-id]");

        if (hasRows) return;

        const isSearching = Boolean(page.dataset.searchTerm?.trim());

        const title = isSearching
            ? page.dataset.noResults
            : page.dataset.noChildren;

        const hint = isSearching
            ? page.dataset.noResultsHint
            : page.dataset.noChildrenHint;

        const row = document.createElement("tr");
        row.id = "emptyChildrenMessage";

        const cell = document.createElement("td");
        cell.colSpan = 5;
        cell.className = "text-center py-5";

        const wrapper = document.createElement("div");
        wrapper.className = "text-muted";

        const heading = document.createElement("h6");
        heading.className = "fw-bold";
        heading.textContent = title;

        const description = document.createElement("p");
        description.className = "small mb-0";
        description.textContent = hint;

        wrapper.append(heading, description);
        cell.appendChild(wrapper);
        row.appendChild(cell);

        tableBody.appendChild(row);

        if (!mobileList.querySelector("#emptyChildrenMobileMessage")) {
            const mobileEmpty = document.createElement("div");
            mobileEmpty.id = "emptyChildrenMobileMessage";
            mobileEmpty.className = "children-mobile-empty";

            const icon = document.createElement("i");
            icon.className = "bi bi-people";

            const mobileHeading = document.createElement("h6");
            mobileHeading.className = "fw-bold mb-1";
            mobileHeading.textContent = title;

            const mobileDescription = document.createElement("p");
            mobileDescription.className = "small text-muted mb-0";
            mobileDescription.textContent = hint;

            mobileEmpty.append(icon, mobileHeading, mobileDescription);
            mobileList.appendChild(mobileEmpty);
        }
    }

    function showValidationErrors(errors) {
        Object.entries(errors).forEach(([field, messages]) => {
            const input = form.elements.namedItem(field);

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

    function clearFieldError(event) {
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

    function resetForm() {
        form.reset();
        clearValidationErrors();
        clearFormError();
    }

    function setLoading(isLoading) {
        loadingElement.classList.toggle("d-none", !isLoading);
        fieldsElement.classList.toggle("d-none", isLoading);
        submitButton.disabled = isLoading;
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
