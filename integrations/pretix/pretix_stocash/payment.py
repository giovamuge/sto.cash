import logging
from collections import OrderedDict

import requests
from django import forms
from django.template.loader import get_template
from django.utils.translation import gettext_lazy as _
from pretix.base.models import OrderPayment
from pretix.base.payment import BasePaymentProvider, PaymentException
from pretix.multidomain.urlreverse import build_absolute_uri

logger = logging.getLogger(__name__)


class StoCashProvider(BasePaymentProvider):
    """
    Pay by bank transfer. Confirming the order asks sto.cash for a payment of
    this order payment's amount (keyed by it, so a retry asks once) and leaves
    it pending; the buyer is sent to the payer page with the IBAN and the
    reference, which brings them back to the order.
    sto.cash posts payment.paid when the transfer is seen, and views.webhook
    confirms the payment.
    """

    identifier = "stocash"
    verbose_name = _("Bank transfer (sto.cash)")
    abort_pending_allowed = True
    execute_payment_needs_user = False

    @property
    def settings_form_fields(self):
        return OrderedDict(
            list(super().settings_form_fields.items())
            + [
                ("api_url", forms.URLField(label=_("API URL"), initial="https://api.sto.cash")),
                ("site_url", forms.URLField(label=_("Payer page URL"), initial="https://sto.cash")),
                (
                    "api_key",
                    forms.CharField(
                        label=_("API key"),
                        help_text=_("A key with the payments:write scope; a test key (sk_test_) to try it."),
                        widget=forms.PasswordInput(render_value=True),
                    ),
                ),
                (
                    "webhook_secret",
                    forms.CharField(
                        label=_("Signing key"),
                        help_text=_("The whsec_ key from POST /webhooks/secret/rotate. Events are refused without it."),
                        widget=forms.PasswordInput(render_value=True),
                    ),
                ),
                ("payout_account", forms.CharField(label=_("Payout account id"), required=False)),
            ]
        )

    def payment_form_render(self, request, total, order=None):
        return str(_("After the order you get the IBAN and the reference to use."))

    def checkout_confirm_render(self, request, order=None, info_data=None):
        return self.payment_form_render(request, None)

    def payment_is_valid_session(self, request):
        return True

    def execute_payment(self, request, payment: OrderPayment):
        order = payment.order
        body = {
            "amount": str(payment.amount),
            "currency": self.event.currency,
            "reference": payment.full_id,
            "metadata": {"order": order.code, "source": "pretix"},
            "description": f"{self.event.name} – {order.code}",
            "callbackUrl": build_absolute_uri(self.event, "plugins:pretix_stocash:webhook"),
            # Hosted checkout: from the payer page back to the order, paid or not.
            "successUrl": self._order_url(order),
            "cancelUrl": self._order_url(order),
        }
        if order.email:
            body["payerEmail"] = order.email
        if self.settings.payout_account:
            body["payoutAccountId"] = self.settings.payout_account

        try:
            response = requests.post(
                self.settings.api_url.rstrip("/") + "/payments",
                json=body,
                headers={
                    "Authorization": f"Bearer {self.settings.api_key}",
                    "Idempotency-Key": f"pretix-{self.event.pk}-{payment.full_id}",
                },
                timeout=20,
            )
            response.raise_for_status()
            created = response.json()
        except (requests.RequestException, ValueError) as error:
            logger.warning("sto.cash refused the payment: %s", error)
            raise PaymentException(_("The transfer could not be prepared. Try again in a moment."))

        payment.info_data = {"id": created["id"], "token": created["token"], "events": []}
        payment.state = OrderPayment.PAYMENT_STATE_PENDING
        payment.save(update_fields=["info", "state"])
        return self.payer_page(payment)

    def _order_url(self, order):
        return build_absolute_uri(
            self.event,
            "presale:event.order",
            kwargs={"order": order.code, "secret": order.secret},
        )

    def payer_page(self, payment: OrderPayment):
        token = payment.info_data.get("token")
        return f"{self.settings.site_url.rstrip('/')}/pay/{token}" if token else None

    def payment_pending_render(self, request, payment: OrderPayment):
        return get_template("pretix_stocash/pending.html").render(
            {"url": self.payer_page(payment)}
        )

    def order_pending_mail_render(self, order, payment: OrderPayment):
        url = self.payer_page(payment)
        return str(_("Pay by bank transfer: {url}")).format(url=url) if url else ""
