import type { Metadata } from "next"
import { notFound, redirect } from "next/navigation"
import { getFormatter, getTranslations } from "next-intl/server"

import { CodeRequestForm } from "@/app/[slug]/[code]/code-request-form"
import { PayerServiceUnavailable } from "@/app/pay/[token]/service-unavailable"
import { Messages } from "@/components/messages"
import { PublicCard } from "@/components/public-card"
import { getPublicCode } from "@/lib/api/public-code"
import { formatMoney } from "@/lib/format"
import { isSlug } from "@/lib/link/slug"

/**
 * sto.cash/{slug}/{code}: one price, set by its owner, that anyone with the
 * link can ask to pay. The query string only prefills labels — ?ref= (the
 * sender's own id), name, email, qty — so a form, a ticketing page or a
 * poster can link here without being able to change what is owed.
 *
 * Nothing is written until the payer presses the button; then they go to the
 * payment's own page, which is where the money is actually sent from.
 */
export const metadata: Metadata = {
	robots: { index: false, follow: false },
}

type Query = Record<string, string | string[] | undefined>

function one(query: Query, key: string): string | undefined {
	const value = query[key]
	const first = Array.isArray(value) ? value[0] : value
	const trimmed = first?.trim()
	return trimmed ? trimmed : undefined
}

export default async function CodePage({
	params,
	searchParams,
}: {
	params: Promise<{ slug: string; code: string }>
	searchParams: Promise<Query>
}) {
	const { slug: rawSlug, code: rawCode } = await params
	const slug = rawSlug.toLowerCase()
	const code = rawCode.toUpperCase()
	const query = await searchParams
	if (!isSlug(slug)) {
		notFound()
	}

	if (slug !== rawSlug || code !== rawCode) {
		const search = new URLSearchParams()
		for (const key of ["ref", "name", "email", "qty"]) {
			const value = one(query, key)
			if (value) {
				search.set(key, value)
			}
		}
		const suffix = search.size > 0 ? `?${search}` : ""
		redirect(`/${slug}/${encodeURIComponent(code)}${suffix}`)
	}

	const result = await getPublicCode(slug, code)
	if (result.kind === "unavailable") {
		return <PayerServiceUnavailable />
	}

	if (result.kind === "notFound") {
		notFound()
	}

	const t = await getTranslations("codePage")
	const format = await getFormatter()
	const view = result.code
	const quantity = Math.min(
		Math.max(
			Number.parseInt(one(query, "qty") ?? "1", 10) || 1,
			1,
		),
		view.maxQuantity,
	)

	return (
		<PublicCard footer={t("footer", { name: view.displayName })}>
			<div>
				<p className="text-meta text-ink-600">
					{t("paying", { name: view.displayName })}
				</p>
				<h1 className="text-display-xs font-bold leading-tight tracking-title">
					{view.title}
				</h1>
				<p className="mt-1 text-lead font-bold tabular-nums">
					{view.maxQuantity > 1
						? t("each", {
								amount: formatMoney(
									format,
									view.amount,
									view.currency,
								),
							})
						: formatMoney(
								format,
								view.amount,
								view.currency,
							)}
				</p>
			</div>

			{view.availability === "Available" ? (
				<section className="section-shell p-5.5">
					<h2 className="sr-only">{t("formTitle")}</h2>
					<Messages namespaces={["codePage"]}>
						<CodeRequestForm
							slug={slug}
							code={code}
							maxQuantity={view.maxQuantity}
							prefill={{
								reference: one(query, "ref")?.slice(
									0,
									100,
								),
								name: one(query, "name")?.slice(
									0,
									120,
								),
								email: one(query, "email")?.slice(
									0,
									254,
								),
								quantity,
							}}
						/>
					</Messages>
				</section>
			) : (
				<p
					role="status"
					className="section-shell p-5.5 text-lead font-semibold"
				>
					{t(`closed.${view.availability}`)}
				</p>
			)}
		</PublicCard>
	)
}
