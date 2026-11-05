import { useTranslations } from "next-intl"

import { cn } from "@/lib/cn"

/**
 * A grey bar where text will be. Sized by the caller, so a skeleton keeps the
 * shape of the page it stands in for and nothing jumps when the real one lands.
 */
export function Bone({ className }: { className?: string }) {
	return (
		<div
			aria-hidden
			className={cn(
				"anim-busy rounded-full bg-paper-300",
				className,
			)}
		/>
	)
}

/**
 * One section still on its way, for a page that streams its secondary parts
 * in behind the main one (inside a Suspense boundary). Announced like a page
 * skeleton, so the page is not "done" to a screen reader until it lands.
 */
export function SectionSkeleton() {
	const t = useTranslations("common")

	return (
		<div role="status" aria-busy="true" className="section-shell">
			<span className="sr-only">{t("loading")}</span>
			<div className="section-strip">
				<Bone className="h-3 w-32" />
			</div>
			<div className="space-y-3 p-4">
				<Bone className="h-4 w-3/4" />
				<Bone className="h-4 w-1/2" />
			</div>
		</div>
	)
}

/** The place the mailbox heartbeat will be, so the header does not jump. */
export function PollSkeleton() {
	return <Bone className="h-8.5 w-44" />
}

/**
 * What a console route shows while its data is on the way: the page header and
 * as many empty sections as the page has. It is announced once, as a status,
 * rather than leaving a screen reader on a silent blank.
 */
export function PageSkeleton({
	label,
	sections = 2,
}: {
	label: string
	sections?: number
}) {
	return (
		<div role="status" aria-busy="true">
			<span className="sr-only">{label}</span>
			<div className="space-y-3 border-b-2 border-ink bg-paper-50 px-6 py-4">
				<Bone className="h-8 w-56" />
				<Bone className="h-3 w-80 max-w-full" />
			</div>
			<div className="flex w-full max-w-[1000px] flex-col gap-4.5 p-6 pb-16">
				{Array.from({ length: sections }, (_, index) => (
					<div key={index} className="section-shell">
						<div className="section-strip">
							<Bone className="h-3 w-32" />
						</div>
						<div className="space-y-3 p-4">
							<Bone className="h-4 w-3/4" />
							<Bone className="h-4 w-1/2" />
							<Bone className="h-4 w-2/3" />
						</div>
					</div>
				))}
			</div>
		</div>
	)
}

/**
 * The same for a public page: the card a payer is about to see, empty.
 */
export function PublicSkeleton({ label }: { label: string }) {
	return (
		<main
			role="status"
			aria-busy="true"
			className="flex min-h-dvh justify-center sm:items-center sm:px-4 sm:py-10"
		>
			<span className="sr-only">{label}</span>
			<div className="flex w-full flex-col items-center gap-4 bg-paper-50 px-5 py-10 sm:max-w-[540px] sm:rounded-card sm:border-2 sm:border-ink">
				<Bone className="h-9 w-48" />
				<Bone className="h-12 w-40" />
				<Bone className="h-4 w-56" />
				<Bone className="mt-4 h-40 w-full rounded-section" />
			</div>
		</main>
	)
}

/**
 * A sign-in style card, empty: the auth pages are one centred form each.
 */
export function CardSkeleton({ label }: { label: string }) {
	return (
		<div
			role="status"
			aria-busy="true"
			className="space-y-4 rounded-section border-2 border-ink bg-paper-50 p-5"
		>
			<span className="sr-only">{label}</span>
			<Bone className="h-6 w-32" />
			<Bone className="h-10 w-full" />
			<Bone className="h-10 w-full" />
			<Bone className="h-10 w-28" />
		</div>
	)
}
