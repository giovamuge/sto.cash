import { getTranslations } from "next-intl/server"

import { CopyableValue } from "@/components/copyable-value"
import { publicUrl } from "@/lib/public-url"

/** The code's public link, ready to paste into a form, a page or a poster. */
export async function CodeLink({
	slug,
	code,
	variant = "plain",
}: {
	slug: string
	code: string
	variant?: "plain" | "row"
}) {
	const common = await getTranslations("common")
	const url = publicUrl(`/${slug}/${code}`)

	return (
		<CopyableValue
			value={url}
			copy={common("copy")}
			copied={common("copied")}
			accessibleLabel={common("copyNamed", { name: code })}
			variant={variant}
		/>
	)
}
