"""StoCash-Signature: t=<seconds>,v1=<hex>, an HMAC-SHA256 keyed with the
account's whsec_ key over "{t}.{raw body}", at most five minutes old."""

import hashlib
import hmac
import time

TOLERANCE_SECONDS = 300


def verify(header: str | None, body: bytes, secret: str, now: int | None = None) -> bool:
    if not header or not secret:
        return False

    parts = dict(
        part.strip().split("=", 1) for part in header.split(",") if "=" in part
    )
    timestamp, given = parts.get("t", ""), parts.get("v1", "").lower()
    if not timestamp.isdigit() or not given:
        return False
    if abs((now if now is not None else int(time.time())) - int(timestamp)) > TOLERANCE_SECONDS:
        return False

    expected = hmac.new(
        secret.encode(), timestamp.encode() + b"." + body, hashlib.sha256
    ).hexdigest()
    return hmac.compare_digest(expected, given)
