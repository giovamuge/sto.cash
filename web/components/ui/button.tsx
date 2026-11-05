import * as React from "react"
import Link from "next/link"
import { cva, type VariantProps } from "class-variance-authority"

import { cn } from "@/lib/cn"

/**
 * Every button has a 2px ink rule and a 14px radius; the ones that do
 * something sit on a hard shadow and travel into it when pressed. The variants
 * differ only in how much they insist:
 *
 * - `cta` writes something (honey, hard shadow);
 * - `share` and `outline` are its white twin: send outward, dismiss, cancel;
 * - `honey` is the affirmative row action — confirm, verify;
 * - `success` settles a payment (moss, ink text);
 * - `danger` revokes;
 * - `ghost` is a bold underlined text button with no box at all.
 */
const buttonVariants = cva(
	"inline-flex items-center justify-center gap-2 whitespace-nowrap rounded-button border-2 font-bold focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ink focus-visible:ring-offset-2 focus-visible:ring-offset-paper-100 disabled:pointer-events-none disabled:opacity-50",
	{
		variants: {
			variant: {
				cta: "cta",
				share: "cta-ember",
				honey: "press border-ink bg-honey text-ink hover:text-ink shadow-hard [--press:4px] active:shadow-none",
				outline:
					"press border-ink bg-paper-50 text-ink hover:text-ink shadow-hard [--press:4px] active:shadow-none",
				success:
					"press border-ink bg-moss text-ink hover:text-ink shadow-hard [--press:4px] active:shadow-none",
				danger: "press border-ink bg-ember text-paper-50 hover:text-paper-50 shadow-hard [--press:4px] active:shadow-none",
				ghost: "border-transparent bg-transparent px-1 text-ink underline decoration-2 underline-offset-[3px] hover:text-ember",
			},
			size: {
				default: "h-11 px-4.5 text-lead",
				sm: "h-9 px-3.5 text-meta",
				xs: "h-8 px-3 text-meta",
				lg: "h-12 px-6 text-lead",
			},
		},
		compoundVariants: [
			// Small buttons travel 3px, not 4px.
			{
				variant: ["cta", "share", "honey", "outline", "success", "danger"],
				size: ["sm", "xs"],
				className: "shadow-hard-sm [--press:3px]",
			},
		],
		defaultVariants: { variant: "cta", size: "default" },
	},
)

export type ButtonProps = React.ComponentProps<"button"> &
	VariantProps<typeof buttonVariants>

export function Button({
	className,
	variant,
	size,
	...props
}: ButtonProps) {
	return (
		<button
			className={cn(
				buttonVariants({ variant, size }),
				className,
			)}
			{...props}
		/>
	)
}

/**
 * The same surface as a button, for a link that acts like one. An internal
 * path goes through next/link, so it navigates client-side and prefetches
 * instead of reloading the whole document.
 */
export function ButtonLink({
	className,
	variant,
	size,
	href = "",
	...props
}: React.AnchorHTMLAttributes<HTMLAnchorElement> &
	VariantProps<typeof buttonVariants>) {
	const classes = cn(
		"no-underline",
		buttonVariants({ variant, size }),
		className,
	)

	if (href.startsWith("/") && !props.target) {
		return <Link href={href} className={classes} {...props} />
	}

	return <a href={href} className={classes} {...props} />
}

export { buttonVariants }
