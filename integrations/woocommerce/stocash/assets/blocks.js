// Registers the sto.cash gateway in the block checkout. No build step: plain
// globals WooCommerce and WordPress already load.
(function () {
	const { registerPaymentMethod } = window.wc.wcBlocksRegistry;
	const { getSetting } = window.wc.wcSettings;
	const { createElement } = window.wp.element;
	const { decodeEntities } = window.wp.htmlEntities;

	const settings = getSetting("stocash_data", {});
	const title = decodeEntities(settings.title || "Bank transfer");
	const Content = () => createElement("p", null, decodeEntities(settings.description || ""));

	registerPaymentMethod({
		name: "stocash",
		label: createElement("span", null, title),
		ariaLabel: title,
		content: createElement(Content),
		edit: createElement(Content),
		canMakePayment: () => true,
		supports: { features: ["products"] },
	});
})();
