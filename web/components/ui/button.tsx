import * as React from "react"
import { cva, type VariantProps } from "class-variance-authority"

import { cn } from "@/lib/cn"

/**
 * Neobrutalist button: 2px black border, hard offset shadow, and a press that
 * slides the element into its own shadow. All of it is CSS — no animation
 * library, and nothing to hydrate.
 */
const buttonVariants = cva(
	"inline-flex items-center justify-center gap-2 whitespace-nowrap border-2 border-black text-sm font-bold transition-all focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-black focus-visible:ring-offset-2 disabled:pointer-events-none disabled:opacity-50",
	{
		variants: {
			variant: {
				primary: "bg-golden-bell-500 text-black tap-nbrtlsm",
				outline: "bg-white text-black tap-nbrtlsm",
				danger: "bg-red-500 text-white tap-nbrtlsm",
				ghost: "border-transparent bg-transparent hover:bg-golden-bell-100",
			},
			size: {
				default: "h-10 px-4 py-2",
				sm: "h-8 px-3 text-xs",
				lg: "h-12 px-8 text-base",
			},
		},
		defaultVariants: { variant: "primary", size: "default" },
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

export { buttonVariants }
