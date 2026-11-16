import { Bone } from "@/components/ui/skeleton"
import Link from "next/link"

import { cn } from "@/lib/cn"

/** The bold underlined text link the mail screens use for a quiet action. */
export const underlineLink =
	"text-meta font-bold text-ink underline decoration-2 underline-offset-[3px]"

/**
 * The one white section a mail screen is made of. Its parts are separated by
 * 2px ink rules (`MailPart`) and its list rows by hairlines, never by nested
 * panels.
 */
export function MailSection({
	className,
	...props
}: React.HTMLAttributes<HTMLElement>) {
	return (
		<section
			className={cn(
				"w-full rounded-section border-2 border-ink bg-paper-50 px-4.5 pb-2 pt-1.5",
				className,
			)}
			{...props}
		/>
	)
}

/** A part of a mail section, set off from the one above by an ink rule. */
export function MailPart({
	rule = true,
	className,
	...props
}: React.HTMLAttributes<HTMLDivElement> & { rule?: boolean }) {
	return (
		<div
			className={cn(
				"py-3",
				rule && "border-t-2 border-ink",
				className,
			)}
			{...props}
		/>
	)
}

/** A linked row of a mail list: hairline above, grey when hovered. */
export function MailRowLink({
	className,
	...props
}: React.ComponentProps<typeof Link>) {
	return (
		<Link
			className={cn(
				"-mx-1.5 flex items-center gap-3 rounded-row border-t-1.5 border-paper-300 px-1.5 py-2.5 no-underline hover:bg-paper-100 active:bg-paper-200",
				className,
			)}
			{...props}
		/>
	)
}

/** The title row of a part: an `<h2>` and what sits at the other end. */
export function MailPartTitle({
	children,
	aside,
}: {
	children: React.ReactNode
	aside?: React.ReactNode
}) {
	return (
		<div className="flex flex-wrap items-baseline justify-between gap-x-4 gap-y-1.5 pb-1.5">
			<h2 className="text-title font-bold">{children}</h2>
			{aside}
		</div>
	)
}

/**
 * A part still streaming in. Busy, so assistive tech (and the e2e baseline)
 * knows the section is not finished yet.
 */
export function MailPartSkeleton() {
	return (
		<MailPart role="status" aria-busy="true">
			<Bone className="h-16 w-full" />
		</MailPart>
	)
}
