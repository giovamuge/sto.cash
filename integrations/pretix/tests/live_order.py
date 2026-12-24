"""
Run by integrations/live.sh inside a pretix container. `place` confirms two
orders through the provider and pays the older one at sto.cash; `check` looks
at what the event did to both. Not collected by unittest: it needs pretix.
"""

import json
import os
import sys
import time
from datetime import timedelta
from decimal import Decimal

import django
import requests

os.environ.setdefault("DJANGO_SETTINGS_MODULE", "pretix.settings")
sys.path.insert(0, "/pretix/src")
django.setup()

from django.utils.timezone import now  # noqa: E402
from django_scopes import scopes_disabled  # noqa: E402
from pretix.base.models import Event, Order, OrderPayment, Organizer  # noqa: E402

API = "http://api:8080"


def expect(holds, what):
    if not holds:
        sys.exit(f"  failed: {what}")
    print(f"  ok {what}")


def call(path, body=None, session=None):
    headers = {"Authorization": f"Bearer {session}"} if session else {}
    response = requests.post(API + path, json=body, headers=headers, timeout=30)
    response.raise_for_status()
    return response.json() if response.content else None


def order(event):
    created = Order.objects.create(
        event=event,
        email="mario@example.com",
        status=Order.STATUS_PENDING,
        datetime=now(),
        expires=now() + timedelta(days=5),
        total=Decimal("12.50"),
        sales_channel=event.organizer.sales_channels.get(identifier="web"),
    )
    payment = created.payments.create(
        provider="stocash", amount=created.total, state=OrderPayment.PAYMENT_STATE_CREATED
    )
    url = payment.payment_provider.execute_payment(None, payment)
    expect(url.startswith("http://payer/pay/PAY"), f"the order sends to the payer page ({url})")
    page = payment.payment_provider.payment_pending_render(None, payment)
    expect(url in page, "the waiting order links to the payer page")
    return payment


def place():
    login = {"email": "tickets@example.com", "password": "a long password"}
    call("/auth/register", {**login, "displayName": "Tickets"})
    session = call("/auth/sign-in", login)["token"]
    call("/dev/auth/me/verify-email", session=session)

    organizer = Organizer.objects.create(name="Org", slug="org")
    event = Event.objects.create(
        organizer=organizer,
        name="Concert",
        slug="concert",
        date_from=now() + timedelta(days=30),
        currency="EUR",
        live=True,
        plugins="pretix_stocash",
    )
    secret = call("/webhooks/secret/rotate", session=session)["secret"]
    key = call("/api-keys", {"name": "Tickets", "scopes": ["payments:write"]}, session)["secret"]
    for name, value in {
        "_enabled": True,
        "api_url": API,
        "site_url": "http://payer",
        "api_key": key,
        "webhook_secret": secret,
    }.items():
        event.settings.set(f"payment_stocash_{name.lstrip('_')}" if name != "_enabled" else "payment_stocash__enabled", value)

    paid, waiting = order(event), order(event)
    call(f"/payments/{paid.info_data['id']}/mark-paid", session=session)
    with open("/tmp/live.json", "w") as file:
        json.dump([paid.pk, waiting.pk], file)

    for _ in range(60):
        try:
            forged = requests.post(
                "http://tickets/org/concert/_stocash/webhook/",
                data="{}",
                headers={"StoCash-Signature": f"t={int(time.time())},v1=00"},
                timeout=60,
            )
            break
        except requests.ConnectionError:
            time.sleep(1)
    expect(forged.status_code == 401, "an unsigned event is refused")


def check():
    with open("/tmp/live.json") as file:
        paid, waiting = (OrderPayment.objects.get(pk=pk) for pk in json.load(file))
    expect(paid.state == OrderPayment.PAYMENT_STATE_CONFIRMED, "the paid order's payment is confirmed")
    expect(paid.order.status == Order.STATUS_PAID, "the paid order is paid")
    expect(waiting.state == OrderPayment.PAYMENT_STATE_PENDING, "the other order still waits")


with scopes_disabled():
    {"place": place, "check": check}[sys.argv[1]]()
