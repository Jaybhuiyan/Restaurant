const fallbackImage = "/images/food-fallback.svg";
const loginPanel = document.querySelector("#login-panel");
const dashboard = document.querySelector("#dashboard");
const loginForm = document.querySelector("#login-form");
const loginMessage = document.querySelector("#login-message");
const menuForm = document.querySelector("#menu-form");
const menuGrid = document.querySelector("#manager-menu-grid");
const ordersList = document.querySelector("#orders-list");
const dashboardMessage = document.querySelector("#dashboard-message");
const logoutButton = document.querySelector("#logout-button");

let menuItems = [];
let orders = [];

function escapeHtml(value) {
  return String(value ?? "").replace(/[&<>"']/g, (character) => ({
    "&": "&amp;",
    "<": "&lt;",
    ">": "&gt;",
    '"': "&quot;",
    "'": "&#39;"
  })[character]);
}

function formatCurrency(value) {
  return new Intl.NumberFormat("en-CA", { style: "currency", currency: "CAD" }).format(value);
}

function formatDate(value) {
  return new Intl.DateTimeFormat("en-CA", {
    dateStyle: "medium",
    timeStyle: "short"
  }).format(new Date(value));
}

async function api(url, options = {}) {
  const response = await fetch(url, {
    ...options,
    credentials: "same-origin",
    headers: {
      ...(options.body ? { "Content-Type": "application/json" } : {}),
      ...options.headers
    }
  });
  const body = response.status === 204 ? null : await response.json().catch(() => null);
  if (!response.ok) {
    const validationMessages = body?.errors ? Object.values(body.errors).flat().join(" ") : "";
    throw new Error(validationMessages || body?.detail || `Request failed (${response.status}).`);
  }
  return body;
}

function setMessage(element, message, isSuccess = false) {
  element.textContent = message;
  element.classList.toggle("success", isSuccess);
}

function setSignedIn(isSignedIn) {
  loginPanel.hidden = isSignedIn;
  dashboard.hidden = !isSignedIn;
  logoutButton.hidden = !isSignedIn;
}

function attachImageFallbacks() {
  menuGrid.querySelectorAll("img[data-food-image]").forEach((image) => {
    image.addEventListener("error", () => {
      if (image.dataset.fallbackApplied) return;
      image.dataset.fallbackApplied = "true";
      image.src = fallbackImage;
    }, { once: true });
  });
}

function renderMenuItems() {
  if (menuItems.length === 0) {
    menuGrid.innerHTML = '<p class="loading-state">No menu items have been added.</p>';
    return;
  }

  menuGrid.innerHTML = menuItems.map((item) => `
    <article class="manager-item-card">
      <img class="manager-item-image" data-food-image src="${escapeHtml(item.imageUrl)}" alt="${escapeHtml(item.name)}" loading="lazy">
      <div class="manager-item-details">
        <h3>${escapeHtml(item.name)}</h3>
        <p class="manager-item-meta">${escapeHtml(item.category)} · ${formatCurrency(item.price)}</p>
        <span class="availability-tag${item.isAvailable ? "" : " unavailable"}">${item.isAvailable ? "Available" : "Hidden from menu"}</span>
        <div class="manager-item-actions">
          <button type="button" data-menu-action="edit" data-id="${item.id}">Edit</button>
          <button type="button" data-menu-action="toggle" data-id="${item.id}">${item.isAvailable ? "Remove" : "Restore"}</button>
        </div>
      </div>
    </article>
  `).join("");
  attachImageFallbacks();
  document.querySelector("#stat-available").textContent = menuItems.filter((item) => item.isAvailable).length;
}

function renderOrders() {
  const pendingCount = orders.filter((order) => !["Completed", "Cancelled"].includes(order.status)).length;
  document.querySelector("#stat-orders").textContent = orders.filter((order) =>
    new Date(order.createdUtc).toDateString() === new Date().toDateString()).length;
  document.querySelector("#stat-pending").textContent = pendingCount;
  document.querySelector("#orders-tab-count").textContent = pendingCount;

  if (orders.length === 0) {
    ordersList.innerHTML = '<p class="loading-state">No orders yet. New customer orders will appear here.</p>';
    return;
  }

  const statuses = ["Received", "Confirmed", "Preparing", "Ready", "Completed", "Cancelled"];
  ordersList.innerHTML = orders.map((order) => `
    <article class="order-manager-card">
      <div class="order-manager-header">
        <div>
          <h3>${escapeHtml(order.orderNumber)}</h3>
          <p>${escapeHtml(formatDate(order.createdUtc))} · ${escapeHtml(order.fulfillment)}</p>
        </div>
        <span class="order-manager-total">${formatCurrency(order.totalAmount)}</span>
      </div>
      <div class="order-manager-body">
        <ul class="order-manager-items">
          ${order.items.map((item) => `<li><strong>${item.quantity}×</strong> ${escapeHtml(item.itemName)} — ${formatCurrency(item.unitPrice * item.quantity)}</li>`).join("")}
        </ul>
        <div class="order-contact">
          <strong>${escapeHtml(order.customerName)}</strong><br>
          ${escapeHtml(order.phone)}${order.email ? `<br>${escapeHtml(order.email)}` : ""}
          ${order.address ? `<br>${escapeHtml(order.address)}` : ""}
          ${order.notes ? `<br>Note: ${escapeHtml(order.notes)}` : ""}
        </div>
      </div>
      <div class="order-manager-footer">
        <label>Order status
          <select data-order-status data-id="${escapeHtml(order.id)}" aria-label="Status for ${escapeHtml(order.orderNumber)}">
            ${statuses.map((status) => `<option value="${status}"${status === order.status ? " selected" : ""}>${status}</option>`).join("")}
          </select>
        </label>
      </div>
    </article>
  `).join("");
}

async function loadDashboard() {
  dashboardMessage.textContent = "";
  const [loadedMenu, loadedOrders] = await Promise.all([
    api("/api/manager/menu"),
    api("/api/manager/orders")
  ]);
  menuItems = loadedMenu;
  orders = loadedOrders;
  renderMenuItems();
  renderOrders();
}

function showEditor(item = null) {
  menuForm.reset();
  menuForm.elements.namedItem("id").value = item?.id ?? "";
  menuForm.elements.namedItem("name").value = item?.name ?? "";
  menuForm.elements.namedItem("category").value = item?.category ?? "";
  menuForm.elements.namedItem("description").value = item?.description ?? "";
  menuForm.elements.namedItem("price").value = item?.price ?? "";
  menuForm.elements.namedItem("imageUrl").value = item?.imageUrl ?? "";
  menuForm.elements.namedItem("isAvailable").checked = item?.isAvailable ?? true;
  document.querySelector("#editor-title").textContent = item ? "Edit dish" : "Add a dish";
  document.querySelector("#save-menu-item").textContent = item ? "Save changes" : "Add dish";
  setMessage(document.querySelector("#menu-form-message"), "");
  menuForm.hidden = false;
  menuForm.scrollIntoView({ behavior: "smooth", block: "start" });
  menuForm.elements.namedItem("name").focus();
}

function hideEditor() {
  menuForm.hidden = true;
  menuForm.reset();
}

loginForm.addEventListener("submit", async (event) => {
  event.preventDefault();
  setMessage(loginMessage, "");
  if (!loginForm.reportValidity()) return;

  const values = new FormData(loginForm);
  const button = loginForm.querySelector('button[type="submit"]');
  button.disabled = true;
  try {
    await api("/api/manager/login", {
      method: "POST",
      body: JSON.stringify({
        username: values.get("username"),
        password: values.get("password"),
        rememberMe: values.has("rememberMe")
      })
    });
    loginForm.reset();
    setSignedIn(true);
    await loadDashboard();
  } catch (error) {
    setMessage(loginMessage, error.message);
  } finally {
    button.disabled = false;
  }
});

logoutButton.addEventListener("click", async () => {
  try {
    await api("/api/manager/logout", { method: "POST" });
    setSignedIn(false);
  } catch (error) {
    setMessage(dashboardMessage, error.message);
  }
});

document.querySelector("#new-item-button").addEventListener("click", () => showEditor());
document.querySelector("#cancel-edit").addEventListener("click", hideEditor);
document.querySelector("#cancel-edit-secondary").addEventListener("click", hideEditor);
document.querySelector("#refresh-dashboard").addEventListener("click", async () => {
  try {
    await loadDashboard();
  } catch (error) {
    setMessage(dashboardMessage, error.message);
  }
});

menuForm.addEventListener("submit", async (event) => {
  event.preventDefault();
  if (!menuForm.reportValidity()) return;

  const values = new FormData(menuForm);
  const id = values.get("id");
  const request = {
    name: values.get("name").trim(),
    category: values.get("category").trim(),
    description: values.get("description").trim(),
    price: Number(values.get("price")),
    imageUrl: values.get("imageUrl").trim(),
    isAvailable: values.has("isAvailable")
  };
  const saveButton = document.querySelector("#save-menu-item");
  saveButton.disabled = true;

  try {
    await api(id ? `/api/manager/menu/${id}` : "/api/manager/menu", {
      method: id ? "PUT" : "POST",
      body: JSON.stringify(request)
    });
    hideEditor();
    await loadDashboard();
    setMessage(dashboardMessage, id ? "Menu item updated." : "Menu item added.", true);
  } catch (error) {
    setMessage(document.querySelector("#menu-form-message"), error.message);
  } finally {
    saveButton.disabled = false;
  }
});

menuGrid.addEventListener("click", async (event) => {
  const button = event.target.closest("[data-menu-action]");
  if (!button) return;

  const item = menuItems.find((entry) => entry.id === Number(button.dataset.id));
  if (!item) return;

  if (button.dataset.menuAction === "edit") {
    showEditor(item);
    return;
  }

  const action = item.isAvailable ? "remove" : "restore";
  if (item.isAvailable && !window.confirm(`Remove ${item.name} from the public menu? Past orders will be kept.`)) return;

  try {
    if (item.isAvailable) {
      await api(`/api/manager/menu/${item.id}`, { method: "DELETE" });
    } else {
      await api(`/api/manager/menu/${item.id}`, {
        method: "PUT",
        body: JSON.stringify({ ...item, isAvailable: true })
      });
    }
    await loadDashboard();
    setMessage(dashboardMessage, `${item.name} ${action === "remove" ? "removed from" : "restored to"} the public menu.`, true);
  } catch (error) {
    setMessage(dashboardMessage, error.message);
  }
});

ordersList.addEventListener("change", async (event) => {
  const select = event.target.closest("[data-order-status]");
  if (!select) return;

  const previous = orders.find((order) => order.id === select.dataset.id)?.status;
  select.disabled = true;
  try {
    await api(`/api/manager/orders/${select.dataset.id}/status`, {
      method: "PATCH",
      body: JSON.stringify({ status: select.value })
    });
    await loadDashboard();
    setMessage(dashboardMessage, "Order status updated.", true);
  } catch (error) {
    select.value = previous ?? "Received";
    setMessage(dashboardMessage, error.message);
  } finally {
    select.disabled = false;
  }
});

document.querySelector("#tab-menu").addEventListener("click", () => setActiveTab("menu"));
document.querySelector("#tab-orders").addEventListener("click", () => setActiveTab("orders"));

function setActiveTab(tab) {
  const menuSelected = tab === "menu";
  document.querySelector("#tab-menu").classList.toggle("active", menuSelected);
  document.querySelector("#tab-menu").setAttribute("aria-selected", String(menuSelected));
  document.querySelector("#tab-orders").classList.toggle("active", !menuSelected);
  document.querySelector("#tab-orders").setAttribute("aria-selected", String(!menuSelected));
  document.querySelector("#menu-panel").hidden = !menuSelected;
  document.querySelector("#orders-panel").hidden = menuSelected;
}

async function checkSession() {
  try {
    const session = await api("/api/manager/session");
    if (!session.authenticated) {
      setSignedIn(false);
      return;
    }

    setSignedIn(true);
    await loadDashboard();
  } catch (error) {
    setSignedIn(false);
    setMessage(loginMessage, error.message);
  }
}

checkSession();
