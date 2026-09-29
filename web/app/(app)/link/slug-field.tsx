"use client"

import { useEffect, useState, useTransition } from "react"
import { useTranslations } from "next-intl"

import {
	checkSlugAction,
	type SlugCheck,
} from "@/app/(app)/link/actions"
import { Field, Input } from "@/components/ui/field"

/** What a slug can contain, applied as the owner types rather than after. */
export function toSlug(value: string): string {
	return value
		.normalize("NFD")
		.replace(/[̀-ͯ]/g, "")
		.toLowerCase()
		.replace(/[^a-z0-9]+/g, "-")
		.replace(/^-+/, "")
		.slice(0, 32)
}

/**
 * The link name, checked against the server a moment after typing stops, so
 * "already taken" is known before pressing save rather than after. Accents
 * and spaces are folded as they are typed: "Mario Rossì" becomes mario-rossi,
 * which is what the owner would have had to work out by hand.
 */
export function SlugField({
	initial,
	origin,
	unchanged,
}: {
	initial: string
	origin: string
	/** The owner's current slug, which is always "available" to them. */
	unchanged?: string
}) {
	const t = useTranslations("link")
	const [slug, setSlug] = useState(initial)
	const [check, setCheck] = useState<SlugCheck | null>(null)
	const [pending, startTransition] = useTransition()
	const final = slug.replace(/-+$/, "")

	useEffect(() => {
		if (final.length < 3 || final === unchanged) {
			return
		}

		const timer = window.setTimeout(() => {
			startTransition(async () =>
				setCheck(await checkSlugAction(final)),
			)
		}, 350)
		return () => window.clearTimeout(timer)
	}, [final, unchanged])

	const status =
		final === unchanged
			? "current"
			: final.length < 3
				? "short"
				: pending || check === null
					? "checking"
					: check.available
						? "available"
						: check.reason === "Taken"
							? "taken"
							: "invalid"

	return (
		<Field label={t("slug")} htmlFor="slug">
			<div className="flex items-stretch overflow-hidden rounded-xl border-2 border-ink bg-paper-100 focus-within:ring-2 focus-within:ring-ink">
				<span className="flex items-center bg-paper-200 px-2.5 font-mono text-[12px] text-ink-600">
					{origin.replace(/^https?:\/\//, "")}/
				</span>
				<Input
					id="slug"
					name="slug"
					value={slug}
					onChange={(event) =>
						setSlug(toSlug(event.target.value))
					}
					onBlur={() => setSlug(final)}
					className="rounded-none border-0 font-mono text-[15px] font-bold focus:ring-0"
					autoComplete="off"
					autoCapitalize="none"
					spellCheck={false}
					required
				/>
			</div>
			<p
				aria-live="polite"
				className={
					status === "available" || status === "current"
						? "text-[11px] font-bold text-moss"
						: status === "taken" || status === "invalid"
							? "text-[11px] font-bold text-ember-600"
							: "text-[11px] text-ink-600"
				}
			>
				{t(`slugStatus.${status}`)}
			</p>
		</Field>
	)
}
