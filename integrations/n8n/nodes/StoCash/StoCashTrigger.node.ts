import type {
	IDataObject,
	INodeType,
	INodeTypeDescription,
	IWebhookFunctions,
	IWebhookResponseData,
} from "n8n-workflow";
import { NodeConnectionTypes } from "n8n-workflow";

import { verifySignature } from "./signature";

/**
 * Receives the events sto.cash posts to a payment's callbackUrl. Give this
 * node's production URL as the Callback URL when creating the payment.
 *
 * With a signing key in the credentials, a call whose StoCash-Signature does
 * not verify is answered 401 and starts nothing. Before fulfilling an order,
 * check that data.amount and data.currency are the order's.
 */
export class StoCashTrigger implements INodeType {
	description: INodeTypeDescription = {
		displayName: "sto.cash Trigger",
		name: "stoCashTrigger",
		icon: "file:stocash.svg",
		group: ["trigger"],
		version: 1,
		description: "Starts when a payment is paid, needs review or expires",
		defaults: { name: "sto.cash Trigger" },
		inputs: [],
		outputs: [NodeConnectionTypes.Main],
		credentials: [{ name: "stoCashApi", required: true }],
		webhooks: [
			{ name: "default", httpMethod: "POST", responseMode: "onReceived", path: "stocash" },
		],
		properties: [
			{
				displayName: "Events",
				name: "events",
				type: "multiOptions",
				options: [
					{ name: "Paid", value: "payment.paid" },
					{ name: "Needs Review", value: "payment.needs_review" },
					{ name: "Expired", value: "payment.expired" },
				],
				default: ["payment.paid"],
			},
		],
	};

	async webhook(this: IWebhookFunctions): Promise<IWebhookResponseData> {
		const request = this.getRequestObject() as ReturnType<
			IWebhookFunctions["getRequestObject"]
		> & {
			rawBody?: Buffer;
		};
		const credentials = await this.getCredentials("stoCashApi");
		const secret = String(credentials.webhookSecret ?? "");
		if (secret) {
			const raw = request.rawBody ?? Buffer.from(JSON.stringify(request.body ?? {}));
			if (!verifySignature(request.header("stocash-signature"), raw, secret)) {
				this.getResponseObject().status(401).send("invalid signature");
				return { noWebhookResponse: true };
			}
		}

		const event = this.getBodyData() as IDataObject;
		const wanted = this.getNodeParameter("events") as string[];
		if (!wanted.includes(String(event.type))) {
			// Acknowledged, so sto.cash does not retry an event nobody wants.
			return { webhookResponse: "ignored" };
		}

		return { workflowData: [this.helpers.returnJsonArray([event])] };
	}
}
