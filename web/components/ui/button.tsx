import * as React from "react"
import Link from "next/link"
import { cva, type VariantProps } from "class-variance-authority"

import { cn } from "@/lib/cn"

/**
 * Every button in the console is a pill with an ink rule, and every one of them
 * answers a press by shrinking into itself. The variants differ only in how
 * much they insist:
 *
 * - `cta` writes something (ink fill, ember shadow, both trading places on
 *   hover);
 * - `share` sends something outward (the same trade, started from ember);
 * - `honey` is the affirmative row action — confirm, verify;
 * - `outline` is its neutral sibling — dismiss, cancel, fetch;
 * - `danger` revokes;
 * - `ghost` carries no weight at all.
 */
const buttonVariants = cva(
	"inline-flex items-center justify-center gap-2 whitespace-nowrap rounded-full font-bold tracking-button focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ink focus-visible:ring-offset-2 focus-visible:ring-offset-paper-100 disabled:pointer-events-none disabled:opacity-50",
	{
		variants: {
			variant: {
				cta: "cta",
				share: "cta-ember",
				honey: "press border-2 border-ink bg-honey text-ink hover:bg-ink hover:text-paper-100",
				outline:
					"press border-2 border-ink bg-transparent text-ink hover:bg-ink hover:text-paper-100",
				danger: "press border-2 border-ember-600 bg-ember-600 text-paper-50 hover:bg-ink hover:border-ink",
				ghost: "press border-2 border-transparent bg-transparent text-ink hover:bg-honey",
			},
			size: {
				default: "h-10 px-5 text-xs",
				sm: "h-8 px-3 text-xs",
				xs: "h-7 px-2.5 text-xs",
				lg: "h-11 px-6 text-sm",
			},
		},
		defaultVariants: { variant: "cta", size: "default" },
	},
)

export type ButtonProps =
	React.ButtonHTMLAttributes<HTMLButtonElement> &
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
		buttonVariants({ variant, size }),
		"no-underline",
		className,
	)

	if (href.startsWith("/") && !props.target) {
		return <Link href={href} className={classes} {...props} />
	}

	return <a href={href} className={classes} {...props} />
}

export { buttonVariants }
