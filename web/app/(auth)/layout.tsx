import { getTranslations } from "next-intl/server"

import { Messages } from "@/components/messages"

export default async function AuthLayout({
	children,
}: {
	children: React.ReactNode
}) {
	const t = await getTranslations("app")

	return (
		<main className="mx-auto flex min-h-dvh max-w-md flex-col justify-center gap-6 px-4 py-10">
			<header className="text-center">
				<h1 className="text-3xl font-extrabold">
					{t("name")}
				</h1>
				<p className="mt-2 text-sm text-neutral-700">
					{t("tagline")}
				</p>
			</header>
			<Messages namespaces={["common", "auth"]}>
				{children}
			</Messages>
		</main>
	)
}
