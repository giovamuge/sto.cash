import { describe, expect, it } from "vitest"

import { pageQuery } from "@/lib/api/paging"

describe("pageQuery", () => {
	it("always carries a limit, so the API pages", () => {
		expect(pageQuery({})).toBe("?limit=50")
	})

	it("keeps the filters, skips the empty ones and encodes the cursor", () => {
		expect(
			pageQuery(
				{ status: "Paid", mailbox: undefined },
				"a-b_c=",
				5,
			),
		).toBe("?status=Paid&limit=5&cursor=a-b_c%3D")
	})
})
