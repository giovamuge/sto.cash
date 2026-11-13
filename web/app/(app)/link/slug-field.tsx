"use client"

import { useEffect, useState, useTransition } from "react"
import { useTranslations } from "next-intl"

import {
	checkSlugAction,
	type SlugCheck,
} from "@/app/(app)/link/actions"
import { FormRow } from "@/components/ui/form-rows"
import { finalSlug, toSlug } from "@/lib/link/slug"

/**
 * The link name, checked against the server a moment after typing stops, so
 * "already taken" is known before pressing save rather than after. Accents
 * and spaces are folded as they are typed: "Mario Rossì" becomes mario-rossi,
 * which is what the owner would have had to work out by hand.
 */
export function SlugField({
	initial,
	host,
	unchanged,
}: {
	initial: string
	/** The public address the name is appended to, without the scheme. */
	host: string
	/** The owner's current slug, which is always "available" to them. */
	unchanged?: string
}) {
	const t = useTranslations("link")
	const [slug, setSlug] = useState(initial)
	const [check, setCheck] = useState<SlugCheck | null>(null)
	const [pending, startTransition] = useTransition()
	const final = finalSlug(slug)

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
		<FormRow
			label={t("slug")}
			htmlFor="slug"
			hintId="slug-status"
			hint={
				<span
					aria-live="polite"
					className={
						status === "available" || status === "current"
							? "font-bold text-moss-700"
							: status === "taken" ||
								  status === "invalid"
								? "font-bold text-ember-600"
								: undefined
					}
				>
					{t(`slugStatus.${status}`)}
				</span>
			}
		>
			<div className="flex min-w-0 flex-1 basis-60 items-stretch overflow-hidden rounded-row border-2 border-transparent bg-paper-150 focus-within:border-ink focus-within:bg-paper-50">
				<span className="flex items-center pl-2.5 font-mono text-meta text-ink-600">
					{host}/
				</span>
				<input
					id="slug"
					name="slug"
					value={slug}
					onChange={(event) =>
						setSlug(toSlug(event.target.value))
					}
					onBlur={() => setSlug(final)}
					aria-describedby="slug-status"
					className="min-w-0 flex-1 bg-transparent py-1.5 pr-2.5 font-mono text-base font-bold outline-none sm:text-meta"
					autoComplete="off"
					autoCapitalize="none"
					spellCheck={false}
					required
				/>
			</div>
		</FormRow>
	)
}
