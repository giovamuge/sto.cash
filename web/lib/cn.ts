import { clsx, type ClassValue } from "clsx"
import { extendTailwindMerge } from "tailwind-merge"

/*
 * tailwind-merge only knows Tailwind's default scale. Without the console's own
 * font sizes it reads `text-lead` as a colour and keeps the `text-base` it
 * should replace, so the size a caller asks for silently loses to the default.
 * Keep this list in step with `fontSize` in tailwind.config.ts.
 */
const twMerge = extendTailwindMerge({
	extend: {
		classGroups: {
			"font-size": [
				{
					text: [
						"2xs",
						"body",
						"meta",
						"title",
						"stat",
						"lead",
						"callout",
						"display-xs",
						"display-sm",
						"display",
						"display-md",
						"display-lg",
						"display-xl",
						"display-2xl",
					],
				},
			],
		},
	},
})

/** Merges Tailwind class names so a later class wins over an earlier one. */
export function cn(...inputs: ClassValue[]) {
	return twMerge(clsx(inputs))
}
