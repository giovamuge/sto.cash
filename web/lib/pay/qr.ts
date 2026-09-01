import "server-only"

import QRCode from "qrcode"

import { buildEpcPayload, type EpcInput } from "@/lib/pay/epc"

/**
 * Renders the EPC payload as an inline SVG, on the server.
 *
 * Server-side on purpose: the QR library never reaches the browser, so the
 * payer's page stays the small server-rendered document it is. The result is
 * markup, not an <img>, which means no second request and no layout shift
 * while it loads.
 *
 * Error correction is M rather than the library default: a payment QR is often
 * scanned off a phone screen at an angle, and M tolerates that without the
 * size penalty of Q or H.
 */
export async function renderEpcQrSvg(
	input: EpcInput,
): Promise<string | null> {
	try {
		return await QRCode.toString(buildEpcPayload(input), {
			type: "svg",
			errorCorrectionLevel: "M",
			margin: 1,
			width: 240,
		})
	} catch {
		// A payload the standard cannot express — an out-of-range amount, a
		// name and reference that together overflow 331 bytes. The page drops
		// the QR and still offers the IBAN in text, which is what the payer
		// actually needs.
		return null
	}
}

/**
 * The same treatment for a plain link — a PayPal or Satispay profile.
 *
 * There is no standard to satisfy here, only the practical case: the payer is
 * reading the page on a laptop and wants to finish on the phone that has the
 * app installed. Rendered identically so the two tabs look like one design
 * rather than a QR and an afterthought.
 */
export async function renderLinkQrSvg(
	url: string,
): Promise<string | null> {
	try {
		return await QRCode.toString(url, {
			type: "svg",
			errorCorrectionLevel: "M",
			margin: 1,
			width: 240,
		})
	} catch {
		return null
	}
}
