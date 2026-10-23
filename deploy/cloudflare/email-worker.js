// Cloudflare Email Worker: the catch-all on the ingest domain hands every
// message here, and it is pushed to StoCash as raw MIME with the SMTP envelope
// recipient, signed so StoCash can prove both came from this relay.
//
// Why a Worker rather than Email Routing's plain forward to a mailbox: a
// forwarded copy loses the envelope. The destination inbox writes its own
// Delivered-To on top, and the alias survives only as an X-Original-To header
// that anyone able to mail that inbox directly could also write. Here the
// recipient is `message.to` — the address Cloudflare's MX accepted the message
// for — and it is signed together with the bytes.
//
// Signed string: `${unixSeconds}.${recipient}.${hex(sha256(raw))}`,
// HMAC-SHA256 with INGEST_SECRET, hex. StoCash.Email/Inbound/RelaySignature.cs
// verifies exactly this.
//
// Variables (wrangler.toml / dashboard):
//   INGEST_URL     https://api.example/inbound/email
//   INGEST_SECRET  secret, same value as the API's Ingest__RelaySecret
//   FALLBACK_TO    optional, a verified Email Routing destination address that
//                  keeps a copy whenever StoCash cannot take the message
//                  (API down, misconfigured secret). Strongly recommended:
//                  without it such a message is lost.

const encoder = new TextEncoder();

function hex(buffer) {
	return [...new Uint8Array(buffer)].map((b) => b.toString(16).padStart(2, "0")).join("");
}

async function sign(secret, text) {
	const key = await crypto.subtle.importKey(
		"raw",
		encoder.encode(secret),
		{ name: "HMAC", hash: "SHA-256" },
		false,
		["sign"],
	);
	return hex(await crypto.subtle.sign("HMAC", key, encoder.encode(text)));
}

async function push(message, env) {
	const raw = await new Response(message.raw).arrayBuffer();
	const digest = hex(await crypto.subtle.digest("SHA-256", raw));
	const timestamp = Math.floor(Date.now() / 1000).toString();
	const recipient = message.to;

	return fetch(env.INGEST_URL, {
		method: "POST",
		headers: {
			"Content-Type": "message/rfc822",
			"X-StoCash-Recipient": recipient,
			"X-StoCash-Timestamp": timestamp,
			"X-StoCash-Signature": await sign(env.INGEST_SECRET, `${timestamp}.${recipient}.${digest}`),
		},
		body: raw,
	});
}

export default {
	async email(message, env) {
		let status = 0;
		try {
			status = (await push(message, env)).status;
		} catch (error) {
			console.error("stocash: push failed", error);
		}

		// 202 is the only success: StoCash accepts every signed message, even
		// for an address nobody holds, and discards it itself.
		if (status === 202) {
			return;
		}

		console.error(`stocash: not accepted (HTTP ${status}) for ${message.to}`);
		if (env.FALLBACK_TO) {
			await message.forward(env.FALLBACK_TO);
			return;
		}

		// No fallback configured: make the failure visible in the Worker's
		// logs rather than dropping the message silently.
		throw new Error(`StoCash did not accept the message (HTTP ${status})`);
	},
};
