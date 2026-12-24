/**
 * sto.cash for Google Forms: every response becomes a payment request.
 *
 * On submit, this creates a payment through the sto.cash API with the
 * response's id as both the Idempotency-Key and the reference, so a trigger
 * that fires twice creates one payment. sto.cash emails the payer the link to
 * pay (the form must collect email addresses, or name a question holding one).
 *
 * Settings live in Script properties (Project Settings → Script properties),
 * never in this file:
 *   STOCASH_API_URL    the API, e.g. https://api.sto.cash
 *   STOCASH_API_KEY    an API key with the `payments` scope (sk_test_… to try it)
 *   STOCASH_AMOUNT     the amount, e.g. 25.00
 *   STOCASH_CURRENCY   optional, EUR by default
 *   STOCASH_DESCRIPTION     optional, what the payer reads on their page
 *   STOCASH_NAME_QUESTION   optional, the title of the question with the name
 *   STOCASH_EMAIL_QUESTION  optional, when the form does not collect emails
 *   STOCASH_PAYOUT_ACCOUNT  optional, a payout account id (the default otherwise)
 *
 * Install: Extensions → Apps Script on the form, paste this file, set the
 * properties, run `install` once and grant the permissions it asks for.
 */

function install() {
	const form = FormApp.getActiveForm()
	ScriptApp.getProjectTriggers()
		.filter((trigger) => trigger.getHandlerFunction() === "onFormSubmit")
		.forEach((trigger) => ScriptApp.deleteTrigger(trigger))
	ScriptApp.newTrigger("onFormSubmit").forForm(form).onFormSubmit().create()
}

function onFormSubmit(event) {
	const settings = stocashSettings_(
		PropertiesService.getScriptProperties().getProperties(),
	)
	const response = event.response
	const answers = {}
	response.getItemResponses().forEach((answer) => {
		answers[answer.getItem().getTitle()] = String(answer.getResponse())
	})

	const payment = stocashPaymentFor_(settings, {
		id: response.getId(),
		email: response.getRespondentEmail() || "",
		answers: answers,
	})
	return stocashCreate_(settings, response.getId(), payment)
}

/** Reads and checks the Script properties; a missing one stops here, by name. */
function stocashSettings_(properties) {
	for (const key of ["STOCASH_API_URL", "STOCASH_API_KEY", "STOCASH_AMOUNT"]) {
		if (!properties[key]) {
			throw new Error(`sto.cash: set the ${key} script property`)
		}
	}
	const amount = Number(properties.STOCASH_AMOUNT)
	if (!(amount > 0)) {
		throw new Error("sto.cash: STOCASH_AMOUNT must be a positive number")
	}
	return {
		apiUrl: properties.STOCASH_API_URL.replace(/\/+$/, ""),
		apiKey: properties.STOCASH_API_KEY,
		amount: amount,
		currency: properties.STOCASH_CURRENCY || "EUR",
		description: properties.STOCASH_DESCRIPTION || null,
		nameQuestion: properties.STOCASH_NAME_QUESTION || null,
		emailQuestion: properties.STOCASH_EMAIL_QUESTION || null,
		payoutAccountId: properties.STOCASH_PAYOUT_ACCOUNT || null,
	}
}

/** The body of POST /payments for one response. */
function stocashPaymentFor_(settings, response) {
	const email =
		(settings.emailQuestion && response.answers[settings.emailQuestion]) ||
		response.email
	const name = settings.nameQuestion
		? response.answers[settings.nameQuestion]
		: null
	const body = {
		amount: settings.amount,
		currency: settings.currency,
		reference: response.id.slice(0, 100),
		metadata: { source: "google-forms" },
	}
	if (email) {
		body.payerEmail = email.trim()
	}
	if (name) {
		body.payerName = name.trim().slice(0, 200)
	}
	if (settings.description) {
		body.description = settings.description
	}
	if (settings.payoutAccountId) {
		body.payoutAccountId = settings.payoutAccountId
	}
	return body
}

function stocashCreate_(settings, idempotencyKey, payment) {
	const result = UrlFetchApp.fetch(`${settings.apiUrl}/payments`, {
		method: "post",
		contentType: "application/json",
		headers: {
			Authorization: `Bearer ${settings.apiKey}`,
			"Idempotency-Key": idempotencyKey,
		},
		payload: JSON.stringify(payment),
		muteHttpExceptions: true,
	})
	const status = result.getResponseCode()
	if (status !== 200 && status !== 201) {
		// Thrown, so the failure shows in the trigger's executions and its
		// email digest rather than vanishing.
		throw new Error(`sto.cash answered ${status}: ${result.getContentText()}`)
	}
	return JSON.parse(result.getContentText())
}
