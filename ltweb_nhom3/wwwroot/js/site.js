// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

document.addEventListener('DOMContentLoaded', () => {
    updateCartCountHeader();
});

async function updateCartCountHeader() {
    const badge = document.querySelector('.cart-count-badge');
    if (!badge) return;

    try {
        const res = await fetch('/api/cart');
        if (res.ok) {
            const data = await res.json();
            badge.innerText = data.totalItems;
            if (data.totalItems > 0) {
                badge.classList.remove('d-none');
            } else {
                badge.classList.add('d-none');
            }
        }
    } catch (e) {
        console.log('Fail to load header count', e);
    }
}

function showToast(message) {
    const toastEl = document.getElementById('cart-toast');
    const msgEl = document.getElementById('toast-message');
    if (!toastEl || !msgEl) return;
    msgEl.innerText = message;
    
    if (window.bootstrap && window.bootstrap.Toast) {
        const toast = new window.bootstrap.Toast(toastEl);
        toast.show();
    } else {
        toastEl.classList.add('show');
        setTimeout(() => {
            toastEl.classList.remove('show');
        }, 3000);
    }
}
