const fallbackImage = "/images/food-fallback.svg";
const menuGrid = document.querySelector("#menu-grid");
const filters = document.querySelector("#category-filters");
const menuCount = document.querySelector("#menu-count");
const menuError = document.querySelector("#menu-error");
const cartItems = document.querySelector("#cart-items");
const cartTotal = document.querySelector("#cart-total");
const cartCount = document.querySelector("#cart-count");
const orderForm = document.querySelector("#order-form");
const orderMessage = document.querySelector("#order-message");
const submitOrder = document.querySelector("#submit-order");
const addressField = document.querySelector("#address-field");
const deliveryAddress = document.querySelector("#delivery-address");

let menu = [];
let selectedCategory = "All";
const cart = new Map();

function escapeHtml(value) {
  return String(value).replace(/[&<>"']/g, (character) => ({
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

function attachImageFallbacks(root = document) {
  root.querySelectorAll("img[data-food-image]").forEach((image) => {
    image.addEventListener("error", () => {
      if (image.dataset.fallbackApplied) return;
      image.dataset.fallbackApplied = "true";
      image.src = fallbackImage;
    }, { once: true });
  });
}

async function requestJson(url, options = {}) {
  const response = await fetch(url, {
    ...options,
    headers: {
      ...(options.body ? { "Content-Type": "application/json" } : {}),
      ...options.headers
    }
  });

  const body = await response.json().catch(() => null);
  if (!response.ok) {
    const validationMessages = body?.errors
      ? Object.values(body.errors).flat().join(" ")
      : "";
    throw new Error(validationMessages || body?.detail || "The request could not be completed.");
  }
  return body;
}

function renderFilters() {
  const categories = ["All", ...new Set(menu.map((item) => item.category).sort())];
  filters.innerHTML = categories.map((category) => `
    <button class="filter-button${category === selectedCategory ? " active" : ""}"
      type="button" data-category="${escapeHtml(category)}"
      aria-pressed="${category === selectedCategory}">
      ${escapeHtml(category)}
    </button>
  `).join("");
}

function renderMenu() {
  const visibleItems = selectedCategory === "All"
    ? menu
    : menu.filter((item) => item.category === selectedCategory);

  menuCount.textContent = `${visibleItems.length} ${visibleItems.length === 1 ? "dish" : "dishes"}`;
  if (visibleItems.length === 0) {
    menuGrid.innerHTML = '<p class="loading-state">No dishes in this category just yet.</p>';
    return;
  }

  menuGrid.innerHTML = visibleItems.map((item) => `
    <article class="menu-card">
      <div class="menu-card-image-wrap">
        <img class="menu-card-image" data-food-image src="${escapeHtml(item.imageUrl)}"
          alt="${escapeHtml(item.name)}" loading="lazy">
        <span class="menu-category-tag">${escapeHtml(item.category)}</span>
      </div>
      <div class="menu-card-content">
        <div class="menu-card-title-row">
          <h3>${escapeHtml(item.name)}</h3>
          <span class="menu-price">${formatCurrency(item.price)}</span>
        </div>
        <p class="menu-card-description">${escapeHtml(item.description)}</p>
        <button class="add-to-cart" type="button" data-add-item="${item.id}">
          <span aria-hidden="true">＋</span> Add to basket
        </button>
      </div>
    </article>
  `).join("");

  attachImageFallbacks(menuGrid);
}

function renderCart() {
  const selections = [...cart.entries()]
    .map(([id, quantity]) => ({ item: menu.find((entry) => entry.id === id), quantity }))
    .filter((selection) => selection.item && selection.quantity > 0);
  const itemCount = selections.reduce((total, selection) => total + selection.quantity, 0);
  const total = selections.reduce((sum, selection) => sum + selection.item.price * selection.quantity, 0);

  cartCount.textContent = `${itemCount} ${itemCount === 1 ? "item" : "items"}`;
  cartTotal.textContent = formatCurrency(total);

  if (selections.length === 0) {
    cartItems.innerHTML = '<p class="cart-empty">Your basket is waiting for something delicious.</p>';
    return;
  }

  cartItems.innerHTML = selections.map(({ item, quantity }) => `
    <div class="cart-row">
      <div>
        <div class="cart-row-name">${escapeHtml(item.name)}</div>
        <div class="cart-row-price">${formatCurrency(item.price * quantity)}</div>
      </div>
      <div class="cart-controls" aria-label="${escapeHtml(item.name)} quantity">
        <button class="quantity-button" type="button" data-cart-action="decrease" data-id="${item.id}" aria-label="Remove one ${escapeHtml(item.name)}">−</button>
        <span class="quantity-number">${quantity}</span>
        <button class="quantity-button" type="button" data-cart-action="increase" data-id="${item.id}" aria-label="Add one ${escapeHtml(item.name)}">+</button>
        <button class="cart-remove" type="button" data-cart-action="remove" data-id="${item.id}">Remove</button>
      </div>
    </div>
  `).join("");
}

function showOrderMessage(message, isSuccess = false) {
  orderMessage.textContent = message;
  orderMessage.classList.toggle("success", isSuccess);
}

filters.addEventListener("click", (event) => {
  const button = event.target.closest("[data-category]");
  if (!button) return;
  selectedCategory = button.dataset.category;
  renderFilters();
  renderMenu();
});

menuGrid.addEventListener("click", (event) => {
  const button = event.target.closest("[data-add-item]");
  if (!button) return;
  const itemId = Number(button.dataset.addItem);
  cart.set(itemId, (cart.get(itemId) ?? 0) + 1);
  renderCart();
  showOrderMessage("");
});

cartItems.addEventListener("click", (event) => {
  const button = event.target.closest("[data-cart-action]");
  if (!button) return;

  const itemId = Number(button.dataset.id);
  const quantity = cart.get(itemId) ?? 0;
  if (button.dataset.cartAction === "remove" || (button.dataset.cartAction === "decrease" && quantity <= 1)) {
    cart.delete(itemId);
  } else if (button.dataset.cartAction === "decrease") {
    cart.set(itemId, quantity - 1);
  } else if (button.dataset.cartAction === "increase" && quantity < 20) {
    cart.set(itemId, quantity + 1);
  }
  renderCart();
});

document.querySelector("#fulfillment").addEventListener("change", (event) => {
  const isDelivery = event.target.value === "Delivery";
  addressField.hidden = !isDelivery;
  deliveryAddress.required = isDelivery;
  if (!isDelivery) deliveryAddress.value = "";
});

orderForm.addEventListener("submit", async (event) => {
  event.preventDefault();
  showOrderMessage("");

  if (cart.size === 0) {
    showOrderMessage("Add at least one dish to your basket before placing an order.");
    return;
  }

  if (!orderForm.reportValidity()) return;

  const formData = new FormData(orderForm);
  const request = {
    customerName: formData.get("customerName"),
    phone: formData.get("phone"),
    email: formData.get("email") || null,
    fulfillment: formData.get("fulfillment"),
    address: formData.get("address") || null,
    notes: formData.get("notes") || null,
    items: [...cart.entries()].map(([menuItemId, quantity]) => ({ menuItemId, quantity }))
  };

  submitOrder.disabled = true;
  submitOrder.textContent = "Sending your order...";
  try {
    const result = await requestJson("/api/orders", {
      method: "POST",
      body: JSON.stringify(request)
    });
    cart.clear();
    renderCart();
    orderForm.reset();
    addressField.hidden = true;
    deliveryAddress.required = false;
    showOrderMessage(`Thank you! Order ${result.orderNumber} was received. Estimated total: ${formatCurrency(result.totalAmount)}.`, true);
    document.querySelector("#order-message").scrollIntoView({ behavior: "smooth", block: "nearest" });
  } catch (error) {
    showOrderMessage(error.message);
  } finally {
    submitOrder.disabled = false;
    submitOrder.innerHTML = 'Place order <span aria-hidden="true">→</span>';
  }
});

document.querySelector("#mobile-menu-toggle").addEventListener("click", (event) => {
  const nav = document.querySelector(".main-nav");
  const isOpen = nav.classList.toggle("is-open");
  event.currentTarget.setAttribute("aria-expanded", String(isOpen));
  event.currentTarget.setAttribute("aria-label", isOpen ? "Close navigation" : "Open navigation");
});

document.querySelector(".hero-photo").addEventListener("error", (event) => {
  event.currentTarget.src = fallbackImage;
});

async function loadMenu() {
  try {
    menu = await requestJson("/api/menu");
    renderFilters();
    renderMenu();
    renderCart();
  } catch (error) {
    menuGrid.innerHTML = "";
    menuError.hidden = false;
    menuError.textContent = `The menu could not be loaded: ${error.message} Check that the ASP.NET app and database are running, then refresh.`;
  }
}

loadMenu();
