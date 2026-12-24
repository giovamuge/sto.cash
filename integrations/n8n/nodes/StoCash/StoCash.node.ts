import type {
	IDataObject,
	IExecuteFunctions,
	INodeExecutionData,
	INodeType,
	INodeTypeDescription,
} from "n8n-workflow";
import { NodeConnectionTypes } from "n8n-workflow";

/**
 * Creates or reads a payment request. Creating is keyed by the order id
 * (Idempotency-Key), so a workflow that runs twice asks once.
 */
export class StoCash implements INodeType {
	description: INodeTypeDescription = {
		displayName: "sto.cash",
		name: "stoCash",
		icon: "file:stocash.svg",
		group: ["transform"],
		version: 1,
		subtitle: '={{$parameter["operation"]}}',
		description: "Ask for a bank transfer, or read where one stands",
		defaults: { name: "sto.cash" },
		inputs: [NodeConnectionTypes.Main],
		outputs: [NodeConnectionTypes.Main],
		credentials: [{ name: "stoCashApi", required: true }],
		properties: [
			{
				displayName: "Operation",
				name: "operation",
				type: "options",
				noDataExpression: true,
				options: [
					{ name: "Create Payment", value: "create", action: "Create a payment" },
					{ name: "Get Payment", value: "get", action: "Get a payment" },
				],
				default: "create",
			},
			{
				displayName: "Payment ID",
				name: "paymentId",
				type: "string",
				required: true,
				default: "",
				displayOptions: { show: { operation: ["get"] } },
			},
			{
				displayName: "Amount",
				name: "amount",
				type: "number",
				typeOptions: { numberPrecision: 2, minValue: 0.01 },
				required: true,
				default: 0,
				displayOptions: { show: { operation: ["create"] } },
			},
			{
				displayName: "Currency",
				name: "currency",
				type: "string",
				default: "EUR",
				displayOptions: { show: { operation: ["create"] } },
			},
			{
				displayName: "Reference",
				name: "reference",
				type: "string",
				default: "",
				description:
					"Your own id for it, such as the order id: returned in every event, and the Idempotency-Key",
				displayOptions: { show: { operation: ["create"] } },
			},
			{
				displayName: "Additional Fields",
				name: "additional",
				type: "collection",
				placeholder: "Add Field",
				default: {},
				displayOptions: { show: { operation: ["create"] } },
				options: [
					{
						displayName: "Callback URL",
						name: "callbackUrl",
						type: "string",
						default: "",
						description: "Where events are posted: a sto.cash Trigger's production URL",
					},
					{
						displayName: "Description",
						name: "description",
						type: "string",
						default: "",
					},
					{
						displayName: "Due Date",
						name: "dueDate",
						type: "string",
						default: "",
						placeholder: "2027-01-31",
					},
					{
						displayName: "Payer Email",
						name: "payerEmail",
						type: "string",
						placeholder: "name@email.com",
						default: "",
						description: "sto.cash emails the payer the link to pay, and reminders",
					},
					{ displayName: "Payer Name", name: "payerName", type: "string", default: "" },
					{
						displayName: "Payout Account ID",
						name: "payoutAccountId",
						type: "string",
						default: "",
					},
				],
			},
		],
	};

	async execute(this: IExecuteFunctions): Promise<INodeExecutionData[][]> {
		const items = this.getInputData();
		const credentials = await this.getCredentials("stoCashApi");
		const baseURL = String(credentials.apiUrl).replace(/\/+$/, "");
		const output: INodeExecutionData[] = [];

		for (let index = 0; index < items.length; index++) {
			const operation = this.getNodeParameter("operation", index) as string;
			const response =
				operation === "get"
					? await this.helpers.httpRequestWithAuthentication.call(this, "stoCashApi", {
							method: "GET",
							baseURL,
							url: `/payments/${encodeURIComponent(this.getNodeParameter("paymentId", index) as string)}`,
							json: true,
						})
					: await this.helpers.httpRequestWithAuthentication.call(
							this,
							"stoCashApi",
							createRequest(this, index, baseURL),
						);
			output.push({ json: response as IDataObject, pairedItem: { item: index } });
		}

		return [output];
	}
}

function createRequest(context: IExecuteFunctions, index: number, baseURL: string) {
	const reference = (context.getNodeParameter("reference", index) as string).trim();
	const additional = context.getNodeParameter("additional", index) as IDataObject;
	const body: IDataObject = {
		amount: context.getNodeParameter("amount", index),
		currency: context.getNodeParameter("currency", index),
	};
	if (reference) {
		body.reference = reference;
	}
	for (const [key, value] of Object.entries(additional)) {
		if (value !== "" && value !== undefined) {
			body[key] = value;
		}
	}

	return {
		method: "POST" as const,
		baseURL,
		url: "/payments",
		headers: reference ? { "Idempotency-Key": reference } : {},
		body,
		json: true,
	};
}
