import type {
	IAuthenticateGeneric,
	ICredentialTestRequest,
	ICredentialType,
	INodeProperties,
} from "n8n-workflow";

export class StoCashApi implements ICredentialType {
	name = "stoCashApi";

	displayName = "sto.cash API";

	documentationUrl = "https://sto.cash";

	properties: INodeProperties[] = [
		{
			displayName: "API URL",
			name: "apiUrl",
			type: "string",
			default: "https://api.sto.cash",
			description: "Your installation's API, without a trailing slash",
		},
		{
			displayName: "API Key",
			name: "apiKey",
			type: "string",
			typeOptions: { password: true },
			default: "",
			description:
				"A key with the payments:write scope. A test key (sk_test_) creates test payments nothing settles.",
		},
		{
			displayName: "Webhook Signing Key",
			name: "webhookSecret",
			type: "string",
			typeOptions: { password: true },
			default: "",
			description:
				"The whsec_ key from POST /webhooks/secret/rotate. The trigger refuses unsigned calls when it is set.",
		},
	];

	authenticate: IAuthenticateGeneric = {
		type: "generic",
		properties: {
			headers: { Authorization: "=Bearer {{$credentials.apiKey}}" },
		},
	};

	test: ICredentialTestRequest = {
		request: { baseURL: "={{$credentials.apiUrl}}", url: "/payments?limit=1" },
	};
}
