import { clsx, type ClassValue } from "clsx"
import { twMerge } from "tailwind-merge"

/** Merges Tailwind class names so a later class wins over an earlier one. */
export function cn(...inputs: ClassValue[]) {
	return twMerge(clsx(inputs))
}
