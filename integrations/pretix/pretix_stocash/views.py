import json
from decimal import Decimal, InvalidOperation

from django.db import transaction
from django.http import HttpResponse
from django.views.decorators.csrf import csrf_exempt
from django.views.decorators.http import require_POST
from pretix.base.models import OrderPayment, Quota

from .signature import verify


@csrf_exempt
@require_POST
def webhook(request, *args, **kwargs):
    """
    The events sto.cash posts for this event's payments. Only a call signed
    with the event's whsec_ key is read. payment.paid confirms the payment
    only when its amount and currency are the order payment's; anything else
    is logged on the order for a person, never a confirmation.
    """
    settings = request.event.settings
    secret = settings.get("payment_stocash_webhook_secret") or ""
    if not verify(request.headers.get("StoCash-Signature"), request.body, secret):
        return HttpResponse("invalid signature", status=401)

    try:
        event = json.loads(request.body)
        data = event["data"]
        code, _, local_id = data["reference"].rpartition("-P-")
    except (ValueError, KeyError, TypeError, AttributeError):
        return HttpResponse("malformed event", status=400)

    with transaction.atomic():
        payment = (
            OrderPayment.objects.select_for_update()
            .filter(
                order__event=request.event,
                order__code=code,
                local_id=local_id if local_id.isdigit() else -1,
                provider="stocash",
            )
            .select_related("order")
            .first()
        )
        if payment is None or payment.info_data.get("id") != data.get("id"):
            # Not this event's: acknowledged, so it is not retried for nothing.
            return HttpResponse("unknown payment")

        info = payment.info_data
        if event.get("id") in info.get("events", []):
            return HttpResponse("duplicate")
        info["events"] = (info.get("events", []) + [event.get("id")])[-20:]
        payment.info_data = info
        payment.save(update_fields=["info"])
        _apply(payment, event.get("type"), data, request.event.currency, bool(event.get("livemode")))

    return HttpResponse("ok")


def _apply(payment, kind, data, currency, livemode):
    order = payment.order
    if not livemode:
        order.log_action("pretix_stocash.test_event", data={"type": kind})

    if kind == "payment.paid":
        try:
            matches = Decimal(str(data.get("amount"))) == payment.amount
        except InvalidOperation:
            matches = False
        if not matches or str(data.get("currency", "")).upper() != currency.upper():
            order.log_action("pretix_stocash.amount_mismatch", data={"amount": data.get("amount")})
        elif payment.state in (OrderPayment.PAYMENT_STATE_CREATED, OrderPayment.PAYMENT_STATE_PENDING):
            try:
                payment.confirm()
            except Quota.QuotaExceededException:
                # The money is in; the tickets are gone. A person decides.
                order.log_action("pretix_stocash.quota_exceeded")
    elif kind == "payment.needs_review":
        order.log_action("pretix_stocash.needs_review")
    elif kind == "payment.expired":
        if payment.state in (OrderPayment.PAYMENT_STATE_CREATED, OrderPayment.PAYMENT_STATE_PENDING):
            payment.fail(info={"reason": "expired at sto.cash"})
