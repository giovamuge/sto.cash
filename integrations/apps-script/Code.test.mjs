// Runs Code.gs against fake Google services: node --test
import { test } from "node:test";
import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import vm from "node:vm";

function load(properties, reply = { code: 201, body: '{"id":"p1","token":"PAYX7K29Q4M"}' }) {
	const calls = [];
	const context = {
		PropertiesService: {
			getScriptProperties: () => ({ getProperties: () => properties }),
		},
		UrlFetchApp: {
			fetch: (url, options) => {
				calls.push({ url, options });
				return {
					getResponseCode: () => reply.code,
					getContentText: () => reply.body,
				};
			},
		},
	};
	vm.createContext(context);
	vm.runInContext(readFileSync(new URL("./Code.gs", import.meta.url), "utf8"), context);
	return { context, calls };
}

const answer = (title, value) => ({
	getItem: () => ({ getTitle: () => title }),
	getResponse: () => value,
});
const submit = (email, answers) => ({
	response: {
		getId: () => "2_ABaOnud",
		getRespondentEmail: () => email,
		getItemResponses: () => answers,
	},
});
const settings = {
	STOCASH_API_URL: "https://api.example/",
	STOCASH_API_KEY: "sk_test_abc",
	STOCASH_AMOUNT: "25.00",
};

test("a response becomes one payment, keyed and labelled by its id", () => {
	const { context, calls } = load({ ...settings, STOCASH_NAME_QUESTION: "Nome" });
	const payment = context.onFormSubmit(
		submit("anna@example.com", [answer("Nome", " Anna Bianchi ")]),
	);

	assert.equal(payment.token, "PAYX7K29Q4M");
	assert.equal(calls.length, 1);
	assert.equal(calls[0].url, "https://api.example/payments");
	assert.equal(calls[0].options.headers["Idempotency-Key"], "2_ABaOnud");
	assert.equal(calls[0].options.headers.Authorization, "Bearer sk_test_abc");
	assert.deepEqual(JSON.parse(calls[0].options.payload), {
		amount: 25,
		currency: "EUR",
		reference: "2_ABaOnud",
		metadata: { source: "google-forms" },
		payerEmail: "anna@example.com",
		payerName: "Anna Bianchi",
	});
});

test("an email question is used when the form does not collect emails", () => {
	const { context, calls } = load({ ...settings, STOCASH_EMAIL_QUESTION: "Email" });
	context.onFormSubmit(submit("", [answer("Email", "luca@example.com")]));
	assert.equal(JSON.parse(calls[0].options.payload).payerEmail, "luca@example.com");
});

test("a missing setting is named before anything is sent", () => {
	const { context, calls } = load({ STOCASH_API_URL: "https://api.example" });
	assert.throws(() => context.onFormSubmit(submit("", [])), /STOCASH_API_KEY/);
	assert.equal(calls.length, 0);
});

test("a refusal fails the run with sto.cash's answer", () => {
	const { context } = load(settings, { code: 403, body: '{"code":"scope"}' });
	assert.throws(() => context.onFormSubmit(submit("a@example.com", [])), /403/);
});
