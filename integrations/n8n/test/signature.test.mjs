import { test } from "node:test";
import assert from "node:assert/strict";
import { createHmac } from "node:crypto";
import { createRequire } from "node:module";

const { verifySignature } = createRequire(import.meta.url)("../dist/nodes/StoCash/signature.js");

const secret = "whsec_test";
const body = '{"id":"evt_1","type":"payment.paid"}';
const sign = (t, payload = body, key = secret) =>
	`t=${t},v1=${createHmac("sha256", key).update(`${t}.${payload}`).digest("hex")}`;

test("a call signed with the key over its body verifies", () => {
	assert.equal(verifySignature(sign(1000), body, secret, 1000), true);
	assert.equal(verifySignature(sign(1000), Buffer.from(body), secret, 1100), true);
});

test("another body, another key or no header does not", () => {
	assert.equal(
		verifySignature(sign(1000, '{"type":"payment.expired"}'), body, secret, 1000),
		false,
	);
	assert.equal(verifySignature(sign(1000, body, "whsec_other"), body, secret, 1000), false);
	assert.equal(verifySignature(undefined, body, secret, 1000), false);
	assert.equal(verifySignature("t=1000,v1=zz", body, secret, 1000), false);
});

test("an old call cannot be replayed", () => {
	assert.equal(verifySignature(sign(1000), body, secret, 1000 + 301), false);
});
