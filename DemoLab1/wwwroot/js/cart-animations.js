// Cart Animations and Interactions for Phở Anh Ba

// Quantity increase/decrease buttons
function initQuantityControls() {
    document.querySelectorAll('.qty-increase, .qty-decrease').forEach(btn => {
        btn.addEventListener('click', async function() {
            const itemId = this.getAttribute('data-item-id');
            const qtyDisplay = document.getElementById(`qty-${itemId}`);
            const itemTotal = document.getElementById(`total-${itemId}`);
            const cartItem = this.closest('.cart-item-card');
            const price = parseFloat(cartItem.getAttribute('data-price'));
            
            let currentQty = parseInt(qtyDisplay.textContent);
            const isIncrease = this.classList.contains('qty-increase');
            
            let newQty = isIncrease ? currentQty + 1 : currentQty - 1;
            if (newQty < 1) return;

            try {
                const response = await fetch(`/order-management/update-quantity/${itemId}/${newQty}`, {
                    method: 'POST'
                });
                
                const contentType = response.headers.get('content-type');
                let data;
                
                if (contentType && contentType.includes('application/json')) {
                    data = await response.json();
                } else {
                    const text = await response.text();
                    console.error('Response không phải JSON:', text);
                    showError('Có lỗi xảy ra khi cập nhật số lượng');
                    return;
                }
                
                if (data.success) {
                    // Add pulse animation
                    qtyDisplay.classList.add('quantity-pulse');
                    setTimeout(() => qtyDisplay.classList.remove('quantity-pulse'), 300);
                    
                    // Update quantity display
                    qtyDisplay.textContent = newQty;
                    
                    // Update item total with fade animation
                    const newTotal = (price * newQty).toLocaleString('vi-VN') + ' đ';
                    itemTotal.style.opacity = '0';
                    setTimeout(() => {
                        itemTotal.textContent = newTotal;
                        itemTotal.style.opacity = '1';
                    }, 150);
                    
                    updateCartTotals();
                } else {
                    showError('Lỗi: ' + data.message);
                }
            } catch (error) {
                console.error('Error:', error);
                showError('Có lỗi xảy ra');
            }
        });
    });
}

// Remove item from cart with animation
function initRemoveButtons() {
    document.querySelectorAll('.remove-item').forEach(btn => {
        btn.addEventListener('click', async function() {
            const itemId = this.getAttribute('data-item-id');
            if (!confirm('Bạn chắc chắn muốn xóa sản phẩm này?')) return;

            const cartItem = this.closest('.cart-item-card');

            try {
                const response = await fetch(`/order-management/remove-item/${itemId}`, {
                    method: 'POST'
                });
                
                const contentType = response.headers.get('content-type');
                let data;
                
                if (contentType && contentType.includes('application/json')) {
                    data = await response.json();
                } else {
                    const text = await response.text();
                    console.error('Response không phải JSON:', text);
                    showError('Có lỗi xảy ra khi xóa sản phẩm');
                    return;
                }
                
                if (data.success) {
                    // Animate removal
                    cartItem.classList.add('cart-item-remove');
                    setTimeout(() => {
                        cartItem.remove();
                        updateCartTotals();
                        
                        // If cart is empty, reload page
                        if (document.querySelectorAll('.cart-item-card').length === 0) {
                            setTimeout(() => location.reload(), 500);
                        }
                    }, 300);
                } else {
                    showError('Lỗi: ' + data.message);
                }
            } catch (error) {
                console.error('Error:', error);
                showError('Có lỗi xảy ra');
            }
        });
    });
}

// Update cart totals with animation
function updateCartTotals() {
    let total = 0;
    document.querySelectorAll('.cart-item-card').forEach(card => {
        const price = parseFloat(card.getAttribute('data-price'));
        const itemId = card.getAttribute('data-item-id');
        const quantity = parseInt(document.getElementById(`qty-${itemId}`).textContent);
        total += price * quantity;
    });

    // Animate total change
    const subtotalEl = document.getElementById('subtotal');
    const totalPriceEl = document.getElementById('totalPrice');
    const checkoutTotalEl = document.getElementById('checkoutTotal');
    const transferAmountEl = document.getElementById('transferAmount');
    
    const newTotal = total.toLocaleString('vi-VN') + ' đ';
    
    [subtotalEl, totalPriceEl, checkoutTotalEl].forEach(el => {
        if (el) {
            el.style.transition = 'opacity 0.15s';
            el.style.opacity = '0';
            setTimeout(() => {
                el.textContent = newTotal;
                el.style.opacity = '1';
                el.classList.add('pulse');
                setTimeout(() => el.classList.remove('pulse'), 600);
            }, 150);
        }
    });
    
    if (transferAmountEl) {
        transferAmountEl.style.transition = 'opacity 0.15s';
        transferAmountEl.style.opacity = '0';
        setTimeout(() => {
            transferAmountEl.textContent = total.toLocaleString('vi-VN');
            transferAmountEl.style.opacity = '1';
        }, 150);
    }
}

// Update delivery address via modal
function initAddressForm() {
    const addressForm = document.getElementById('addressForm');
    if (addressForm) {
        addressForm.addEventListener('submit', async function(e) {
            e.preventDefault();
            const address = document.getElementById('deliveryAddress').value;

            try {
                const response = await fetch('/order-management/update-delivery-address', {
                    method: 'POST',
                    headers: {
                        'Content-Type': 'application/json',
                    },
                    body: JSON.stringify({ DeliveryAddress: address })
                });
                
                const contentType = response.headers.get('content-type');
                let data;
                
                if (contentType && contentType.includes('application/json')) {
                    data = await response.json();
                } else {
                    const text = await response.text();
                    console.error('Response không phải JSON:', text);
                    showError('Có lỗi xảy ra khi cập nhật địa chỉ');
                    return;
                }

                if (data.success) {
                    document.getElementById('currentAddress').innerHTML = address.replace(/\n/g, '<br/>');
                    const checkoutAddress = document.getElementById('checkoutAddress');
                    if (checkoutAddress) {
                        checkoutAddress.innerHTML = address.replace(/\n/g, '<br/>');
                    }
                    
                    const addressModal = bootstrap.Modal.getInstance(document.getElementById('addressModal'));
                    addressModal.hide();
                    
                    showSuccess('Cập nhật địa chỉ thành công!');
                } else {
                    showError('Lỗi: ' + data.message);
                }
            } catch (error) {
                console.error('Error:', error);
                showError('Có lỗi xảy ra');
            }
        });
    }
}

// Show/hide bank transfer info based on payment method
function initPaymentMethodToggle() {
    document.querySelectorAll('input[name="paymentMethod"]').forEach(radio => {
        radio.addEventListener('change', function() {
            const bankInfo = document.getElementById('bankInfo');
            if (bankInfo) {
                if (this.value === 'Bank') {
                    bankInfo.style.display = 'block';
                    bankInfo.classList.add('fade-in');
                } else {
                    bankInfo.style.display = 'none';
                    bankInfo.classList.remove('fade-in');
                }
            }
        });
    });
}

// Handle checkout form submission
function initCheckoutForm() {
    const checkoutForm = document.getElementById('checkoutForm');
    if (checkoutForm) {
        checkoutForm.addEventListener('submit', async function(e) {
            e.preventDefault();

            const address = document.getElementById('deliveryAddress').value;
            if (!address || address.trim() === '') {
                showError('Vui lòng chọn địa chỉ giao hàng!');
                return;
            }

            const paymentMethod = document.querySelector('input[name="paymentMethod"]:checked').value;
            
            // Show loading
            const submitBtn = this.querySelector('button[type="submit"]');
            const originalBtnText = submitBtn.innerHTML;
            submitBtn.disabled = true;
            submitBtn.innerHTML = '<span class="spinner-border spinner-border-sm me-2"></span>Đang xử lý...';

            try {
                const response = await fetch('/order-management/finalize-checkout', {
                    method: 'POST',
                    headers: {
                        'Content-Type': 'application/json',
                    },
                    body: JSON.stringify({
                        PaymentMethod: paymentMethod,
                        DeliveryAddress: address
                    })
                });
                
                const contentType = response.headers.get('content-type');
                let data;
                
                if (contentType && contentType.includes('application/json')) {
                    data = await response.json();
                } else {
                    const text = await response.text();
                    console.error('Response không phải JSON:', text);
                    showError('Có lỗi xảy ra khi thanh toán');
                    submitBtn.disabled = false;
                    submitBtn.innerHTML = originalBtnText;
                    return;
                }

                if (data.success) {
                    const checkoutModal = bootstrap.Modal.getInstance(document.getElementById('checkoutModal'));
                    checkoutModal.hide();
                    
                    showSuccess('Đơn hàng đã được tạo thành công!');
                    setTimeout(() => {
                        window.location.href = '/order-management/my-orders';
                    }, 1500);
                } else {
                    showError('Lỗi: ' + data.message);
                    submitBtn.disabled = false;
                    submitBtn.innerHTML = originalBtnText;
                }
            } catch (error) {
                console.error('Error:', error);
                showError('Có lỗi xảy ra');
                submitBtn.disabled = false;
                submitBtn.innerHTML = originalBtnText;
            }
        });
    }
}

// Validate checkout - check if address exists
function initCheckoutValidation() {
    const checkoutBtn = document.getElementById('checkoutBtn');
    if (checkoutBtn) {
        checkoutBtn.addEventListener('click', function() {
            const address = document.getElementById('deliveryAddress').value;
            if (!address || address.trim() === '') {
                showError('Vui lòng chọn địa chỉ giao hàng trước!');
                return false;
            }
        });
    }
}

// Helper functions for notifications
function showSuccess(message) {
    const alertDiv = document.createElement('div');
    alertDiv.className = 'alert alert-success alert-dismissible fade show position-fixed top-0 start-50 translate-middle-x mt-3 scale-in';
    alertDiv.style.zIndex = '9999';
    alertDiv.innerHTML = `
        <i class="bi bi-check-circle-fill me-2"></i>${message}
        <button type="button" class="btn-close" data-bs-dismiss="alert"></button>
    `;
    document.body.appendChild(alertDiv);
    setTimeout(() => {
        alertDiv.classList.remove('show');
        setTimeout(() => alertDiv.remove(), 150);
    }, 3000);
}

function showError(message) {
    const alertDiv = document.createElement('div');
    alertDiv.className = 'alert alert-danger alert-dismissible fade show position-fixed top-0 start-50 translate-middle-x mt-3 shake';
    alertDiv.style.zIndex = '9999';
    alertDiv.innerHTML = `
        <i class="bi bi-exclamation-circle-fill me-2"></i>${message}
        <button type="button" class="btn-close" data-bs-dismiss="alert"></button>
    `;
    document.body.appendChild(alertDiv);
    setTimeout(() => {
        alertDiv.classList.remove('show');
        setTimeout(() => alertDiv.remove(), 150);
    }, 3000);
}

// Initialize all cart functions when DOM is loaded
document.addEventListener('DOMContentLoaded', function() {
    initQuantityControls();
    initRemoveButtons();
    initAddressForm();
    initPaymentMethodToggle();
    initCheckoutForm();
    initCheckoutValidation();
});
