from django.urls import path

from .views import webhook

# Per event, so the webhook reads that event's signing key.
event_patterns = [
    path("_stocash/webhook/", webhook, name="webhook"),
]
