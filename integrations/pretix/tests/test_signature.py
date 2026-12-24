import hashlib
import hmac
import sys
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "pretix_stocash"))
from signature import verify  # noqa: E402

SECRET = "whsec_test"
BODY = b'{"id":"evt_1","type":"payment.paid"}'


def sign(t, body=BODY, key=SECRET):
    mac = hmac.new(key.encode(), str(t).encode() + b"." + body, hashlib.sha256)
    return f"t={t},v1={mac.hexdigest()}"


class SignatureTests(unittest.TestCase):
    def test_a_call_signed_over_its_body_verifies(self):
        self.assertTrue(verify(sign(1000), BODY, SECRET, now=1100))

    def test_another_body_key_or_header_does_not(self):
        self.assertFalse(verify(sign(1000, b"{}"), BODY, SECRET, now=1000))
        self.assertFalse(verify(sign(1000, key="whsec_other"), BODY, SECRET, now=1000))
        self.assertFalse(verify(None, BODY, SECRET, now=1000))
        self.assertFalse(verify("t=x,v1=00", BODY, SECRET, now=1000))
        self.assertFalse(verify(sign(1000), BODY, "", now=1000))

    def test_an_old_call_cannot_be_replayed(self):
        self.assertFalse(verify(sign(1000), BODY, SECRET, now=1301))


if __name__ == "__main__":
    unittest.main()
