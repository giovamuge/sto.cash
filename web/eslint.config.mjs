import coreWebVitals from "eslint-config-next/core-web-vitals"
import typescript from "eslint-config-next/typescript"

// eslint-config-next ships flat configs natively as of v16, so it is spread
// directly — wrapping it in FlatCompat, as older setups did, breaks it.
const config = [
	...coreWebVitals,
	...typescript,
	{
		ignores: [".next/**", "node_modules/**", "next-env.d.ts"],
	},
	{
		rules: {
			// The React Compiler handles memoization, but a wrong dependency
			// array is still a real bug rather than a style preference.
			"react-hooks/exhaustive-deps": "error",
		},
	},
]

export default config
