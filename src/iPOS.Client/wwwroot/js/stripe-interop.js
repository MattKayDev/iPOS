window.iPosStripe = (function () {
    let stripe = null;
    let elements = null;
    let paymentElement = null;
    let stripeLoadPromise = null;

    function ensureStripeLoaded() {
        if (window.Stripe) return Promise.resolve(true);
        if (stripeLoadPromise) return stripeLoadPromise;

        stripeLoadPromise = new Promise((resolve) => {
            const script = document.createElement('script');
            script.src = 'https://js.stripe.com/v3/';
            script.async = true;
            const timeout = setTimeout(() => resolve(false), 6000);
            script.onload = () => { clearTimeout(timeout); resolve(!!window.Stripe); };
            script.onerror = () => { clearTimeout(timeout); resolve(false); };
            document.head.appendChild(script);
        });
        return stripeLoadPromise;
    }

    return {
        mountPaymentElement: async function (publishableKey, clientSecret, containerId) {
            if (!publishableKey) {
                return { ok: false, error: 'Stripe publishable key unavailable.' };
            }
            const loaded = await ensureStripeLoaded();
            if (!loaded || !window.Stripe) {
                return { ok: false, error: 'Stripe.js unavailable (offline or blocked).' };
            }
            stripe = window.Stripe(publishableKey);
            elements = stripe.elements({
                clientSecret: clientSecret,
                appearance: {
                    theme: 'stripe',
                    variables: { colorPrimary: '#E65100', borderRadius: '8px' }
                }
            });
            paymentElement = elements.create('payment', {
                wallets: { applePay: 'auto', googlePay: 'auto' }
            });
            const el = document.getElementById(containerId);
            if (!el) return { ok: false, error: 'Payment container not found.' };
            el.innerHTML = '';
            paymentElement.mount('#' + containerId);
            return { ok: true };
        },

        confirmPayment: async function (returnUrl) {
            if (!stripe || !elements) {
                return { ok: false, error: 'Stripe Elements not initialized.' };
            }
            const result = await stripe.confirmPayment({
                elements: elements,
                confirmParams: { return_url: returnUrl },
                redirect: 'if_required'
            });
            if (result.error) {
                return { ok: false, error: result.error.message || 'Payment failed.' };
            }
            return { ok: true, status: result.paymentIntent ? result.paymentIntent.status : 'succeeded' };
        }
    };
})();
